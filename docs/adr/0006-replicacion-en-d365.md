# ADR-0006: Cómo replico un pedido en D365 y registro el resultado

**Estado:** aceptado
**Ámbito:** integración con el ERP

## Contexto

El outbox deja el comando `ReplicarPedidoEnD365` en la cola `replicar-pedido-d365` (ADR-0005). Falta crear el pedido en D365 y que el Núcleo se entere de qué pasó.

Hay tres dificultades:

- D365 es un sistema externo. Puede rechazar el pedido, no responder, o crearlo y que la respuesta se pierda en el camino.
- Service Bus puede entregar el mismo mensaje más de una vez.
- El estado de la solicitud es del Núcleo. Quien habla con D365 no puede escribir en su base.

## Decisión

Una Azure Function sin estado recibe el comando, llama a D365 y publica el resultado en el tópico `resultado-replicacion`. El Núcleo lo recibe por su propia suscripción y actualiza la solicitud.

Usé un tópico y no una cola porque el resultado le interesa a más de uno: hoy al Núcleo y más adelante a las notificaciones por correo. Para sumar otro interesado agrego una suscripción, sin tocar la Function.

### Qué hace la Function con cada respuesta

| Qué pasó | Qué publica | Qué hace con el comando |
|---|---|---|
| D365 acepta el pedido | `Aceptada`, con el número de pedido | Lo completa |
| D365 lo rechaza por una regla de negocio | `Rechazada`, con los motivos | Lo completa: un rechazo es una respuesta, no una falla |
| D365 dice que el pedido ya existe | `Aceptada`, con el número que ya tenía | Lo completa |
| D365 no responde o devuelve un error | Nada | Lo reintenta |
| El comando viene mal formado | Nada | Lo manda a la dead-letter |

El caso más delicado es el del pedido que ya existe. Supongamos que D365 crea el pedido, pero la respuesta no llega. La Function reintenta y D365 contesta que ese pedido ya existe, y lo informa como un rechazo. Si lo tomara como tal, el Núcleo diría `Rechazada` mientras la bodega prepara el despacho. Por eso lo cuento como aceptado.

### Cómo reintenta la Function

| Opción | Resultado |
|---|---|
| Dejar que la excepción salga de la Function | Descartada. Service Bus reentrega de inmediato y los intentos se gastan en segundos, antes de que D365 se recupere |
| Completar el comando y programar una copia para más tarde | Descartada. La copia lleva el mismo `MessageId`, y la detección de duplicados la elimina sin avisar |
| No completar el comando y esperar a que venza su lock | Elegida. El comando vuelve solo después de un minuto |

Con cinco intentos, el sistema tolera una caída de D365 de unos cuatro minutos. Lo comprobé simulando una caída con el D365 Fake.

### Cómo registra el Núcleo el resultado

- Busca la solicitud por el `CorrelationId`, que es su Id.
- El caso de uso no consulta el estado antes de actuar. Le pide a la solicitud que se acepte o se rechace, y ella decide si corresponde.
- Un resultado repetido no cambia nada. Si una solicitud ya está aceptada, conserva el primer número de pedido.
- Van a la dead-letter los resultados que fallarían igual en cada reintento: los mal formados, los de una solicitud que no existe y los que contradicen a uno anterior. Este último necesita a una persona, porque D365 y el Núcleo dicen cosas distintas sobre el mismo pedido.

### Quién confirma los cambios

Este caso de uso fue el primero de Application que modifica una solicitud ya guardada, y con él pagué una deuda del ADR-0005: el repositorio también confirmaba la transacción, incluida la fila del outbox, que no es suya.

Ahora el repositorio solo agrega y busca, y la unidad de trabajo confirma. Si el delivery ya existe, devuelve `AlreadyExists` y descarta lo que quedó pendiente. Solo traduce la violación del índice único. Un Id de solicitud repetido es un bug, y ahí dejo que la excepción suba.

Descarté dos alternativas:

- **Lanzar una excepción propia para el duplicado.** Un delivery repetido es parte de la operación normal, no algo excepcional.
- **Consultar antes de insertar.** Entre la consulta y la inserción, otro proceso puede guardar el mismo delivery.

## Consecuencias

A favor:

- Si D365 se cae, los pedidos se siguen ingresando y esperan en la cola.
- Todo lo que depende del formato de D365 está en la Function. Si cambia, el Núcleo no se entera.

Supuestos que pueden fallar:

- **D365 no crea dos pedidos con el mismo laboratorio y delivery.** Si lo hiciera, el segundo número se perdería sin aviso.
- **El texto con que D365 avisa que un pedido ya existe no cambia.** La Function lo reconoce por ese texto. Si cambia, un pedido que existe quedaría como rechazado.
- **Un pedido que ya existe viene de un reintento.** Si alguien lo digitó a mano en D365, la Function no nota la diferencia.

Deudas que acepto:

| Deuda | Qué puede pasar | Cuándo la pago |
|---|---|---|
| KEDA solo mira la cola de entrada | Si el Worker está en cero réplicas, un resultado espera hasta que llegue otro pedido | Antes de desplegar, con una segunda regla sobre la suscripción |
| La tabla de solicitudes no tiene control de concurrencia | El Worker puede llegar a tres réplicas. Dos resultados contradictorios al mismo tiempo dejarían una solicitud rechazada con número de pedido | Antes de desplegar, con una columna `rowversion` |
| Nadie revisa la dead-letter | Si un mensaje termina ahí, la solicitud queda en `Recibida` para siempre | Con una alerta y una forma de reprocesar |
| El motivo en la dead-letter es genérico | Hay que leer el mensaje para saber qué falló | Cuando el volumen lo pida |
| El reintento es cada un minuto, sin espera creciente | Una caída larga de D365 manda todos los pedidos a la dead-letter | Cuando conozca cuánto duran las caídas reales |
| El Núcleo no comprueba que el laboratorio y el delivery del resultado sean los de la solicitud | Un `CorrelationId` equivocado actualizaría otra solicitud | Si aparece otro publicador |
| Si `EsCenabast` o `Urgencia` no vienen en el comando, se leen como `false` | Un error en el contrato pasaría sin aviso | Con el test de contrato |
| El outbox corta la traza | No se puede seguir un pedido de punta a punta con un solo identificador de traza | Con el despliegue, guardando la traza en la fila del outbox |

La Function y el D365 Fake corren en local, contra el Service Bus y la base de datos de Azure. Los textos de rechazo del Fake son provisionales, salvo el del pedido que ya existe, que es el real.
