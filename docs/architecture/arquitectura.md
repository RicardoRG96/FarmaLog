# Arquitectura de FarmaLog

Sistema que ingresa los pedidos de los laboratorios al ERP (D365) y reemplaza la carga manual.

## 1. Vista de servicios

```mermaid
flowchart TB
    OPS(["Operaciones<br/>sube la planilla"])

    subgraph S1["FarmaLog.Portal (Blazor Server)"]
        UI["Pantalla de carga<br/>laboratorio, tipo de orden y planilla"]
    end

    subgraph S2["FarmaLog.Ingesta (Minimal API)"]
        PIPE["Lectura, agrupación,<br/>validación y ACL"]
    end

    COLA[["Cola registrar-solicitud-ingreso<br/>MaxDelivery 3, Lock 1 min, dedup 10 min"]]

    subgraph S3["FarmaLog.Nucleo (Worker en Container Apps)"]
        W["RegistrarSolicitudWorker<br/>KEDA: 0 a 3 réplicas"]
        RW["ResultadoReplicacionWorker"]
        AGG["Agregado<br/>SolicitudDeIngresoPedido"]
        OP["OutboxPublisherWorker<br/>barre cada 5 segundos"]
    end

    COLA2[["Cola replicar-pedido-d365<br/>MaxDelivery 5, Lock 1 min, dedup 10 min"]]

    subgraph S4["FarmaLog.Replicacion (Azure Function)"]
        F["ReplicarPedidoEnD365Function"]
    end

    ERP(["D365<br/>(hoy, D365 Fake)"])
    TOPICO[["Tópico resultado-replicacion"]]

    DB[("Azure SQL farmalog-nucleo<br/>único dueño de los datos")]
    DLQ[["Dead-letter queue"]]

    OPS --> UI
    UI -->|"HTTP multipart<br/>POST /cargas"| PIPE
    PIPE -.->|"respuesta inmediata:<br/>publicados y errores"| UI
    PIPE -->|"comando<br/>RegistrarSolicitudIngreso"| COLA
    COLA -->|"escala según<br/>mensajes en cola"| W
    W --> AGG --> DB
    DB -->|"filas pendientes<br/>del outbox"| OP
    OP -->|"comando<br/>ReplicarPedidoEnD365"| COLA2
    COLA2 --> F
    F -->|"HTTP"| ERP
    F -->|"aceptada o rechazada"| TOPICO
    TOPICO -->|"suscripción nucleo"| RW
    RW --> AGG
    COLA -.->|"después de 3 intentos"| DLQ

    classDef actor fill:#FFFFFF,stroke:#424242,color:#212121
    classDef portal fill:#ECEFF1,stroke:#455A64,color:#1C2833
    classDef ingesta fill:#FFF3E0,stroke:#E65100,color:#3E2723
    classDef nucleo fill:#E3F2FD,stroke:#1565C0,color:#0D2A4A
    classDef replicacion fill:#F3E5F5,stroke:#6A1B9A,color:#311B45
    classDef infra fill:#E8F5E9,stroke:#2E7D32,color:#1B3A1F
    classDef error fill:#FFEBEE,stroke:#C62828,color:#4A0E0E

    class OPS actor
    class UI portal
    class PIPE ingesta
    class W,RW,AGG,OP nucleo
    class F,ERP replicacion
    class COLA,COLA2,TOPICO,DB infra
    class DLQ error

    style S1 fill:#F7F9FA,stroke:#455A64,color:#1C2833
    style S2 fill:#FFF8F0,stroke:#E65100,color:#3E2723
    style S3 fill:#F3F9FE,stroke:#1565C0,color:#0D2A4A
    style S4 fill:#FBF5FC,stroke:#6A1B9A,color:#311B45
```

Cada frontera tiene su razón:

| Frontera | Por qué es así |
|---|---|
| Portal ↔ Ingesta | HTTP sincrónico y no una cola, porque hay una persona esperando la respuesta en pantalla. Con un canal asíncrono tendría que inventar otro camino de vuelta solo para mostrar los errores. |
| Ingesta ↔ Núcleo | Cola y no HTTP. Una vez aceptado el pedido, su registro no tiene por qué depender de que el Núcleo esté disponible en ese momento. Además permite escalar según la carga. |
| Núcleo ↔ Azure SQL | El Núcleo es el único dueño de los datos. Ningún otro servicio escribe en esa base. |
| Núcleo → Replicación | Cola, porque es un comando con un solo responsable. Sale por el outbox para que ninguna solicitud guardada quede sin enviarse. Ver [ADR-0005](../adr/0005-uso-outbox-transaccional.md). |
| Replicación → Núcleo | Tópico, porque el resultado le interesa a más de uno. Hoy lo lee el Núcleo y más adelante lo leerán las notificaciones. Ver [ADR-0006](../adr/0006-replicacion-en-d365.md). |

El ACL (`CodigosD365Mapper`) está dentro de Ingesta, en `Publishing/`, pero fuera de `Publishing/Contracts/`. Lo separé así a propósito: el traductor y lo que se traduce son cosas distintas.

## 2. Flujo interno de Ingesta

```mermaid
flowchart TD
    XLSX["Planilla .xlsx"] --> R["PlanillaReader<br/>(ClosedXML)"]
    R -->|"PlanillaRow[]"| G["PedidoGrouper<br/>agrupa por NumeroDelivery"]
    G -->|"PedidoGroup[]"| V{"FormatValidator"}
    V -->|"hay algún error"| STOP["No se publica ningún mensaje<br/>errores por pedido a la pantalla"]
    V -->|"todo válido"| M["CodigosD365Mapper<br/>(ACL)"]
    M --> P["Publicación en la cola"]

    classDef paso fill:#ECEFF1,stroke:#455A64,color:#1C2833
    classDef decision fill:#FFF8E1,stroke:#F9A825,color:#3E2E00
    classDef error fill:#FFEBEE,stroke:#C62828,color:#4A0E0E
    classDef ok fill:#E8F5E9,stroke:#2E7D32,color:#1B3A1F

    class XLSX,R,G,M paso
    class V decision
    class STOP error
    class P ok
```

En este diagrama se ven tres decisiones:

1. **El lector solo lee.** `PlanillaReader` no valida nada: entrega las filas tal como vienen. La validación es un paso aparte.
2. **Primero se agrupa y después se valida,** porque los errores se informan por pedido. No puedo decir "el pedido X tiene la fecha mal" sin saber antes qué filas forman el pedido X.
3. **Todo o nada.** Desde el validador hay un solo camino hacia la publicación. Si el archivo tiene un error, no se publica nada, igual que en el sistema real.

El validador revisa en dos niveles. Las reglas de cabecera se evalúan una sola vez sobre la primera fila, y las de línea usan `Any` sobre todas las filas. Como un `bool` solo puede dar cero o un error, cada mensaje aparece una sola vez por cómo está planteada la pregunta, sin necesidad de un `Distinct()` al final.

## 3. Lo que queda declarado

- **Portal, Ingesta y Replicación corren en local** contra recursos reales de Azure. Desplegué primero el Worker, que ya muestra la parte de contenedores y escalado.
- **Los contratos están duplicados** a ambos lados de la cola, a propósito. Ver [ADR-0002](../adr/0002-contratos-duplicados-por-servicio.md).
- **D365 es un doble** (`FarmaLog.D365Fake`). Imita las respuestas del ERP real: acepta, rechaza con motivos, avisa que un pedido ya existe y puede simular una caída.