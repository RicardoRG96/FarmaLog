using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarSolicitudDeIngreso;
using FarmaLog.Nucleo.Infrastructure.Messaging;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Messaging
{
    [TestClass]
    public class RegistrarSolicitudMessageDispatcherTests
    {
        [TestMethod]
        public async Task RegistrarSolicitudMessageDispatcher_ShouldReturnDeadLetter_When_TheBodyIsNotValidJson()
        {
            //Arrange
            InMemorySolicitudRepository repository = new();
            FixedClock clock = new(new DateOnly(2026, 8, 1));
            FixedIdGenerator generator = new(
                Guid.Parse("11111111-1111-1111-1111-111111111111"));
            DomainEventDispatcherSpy eventDispatcher = new();

            RegistrarSolicitudDeIngresoHandler applicationHandler = new(repository, clock, generator, eventDispatcher, new UnitOfWorkSpy());

            RegistrarSolicitudMessageHandler messageHandler = new(applicationHandler);

            RegistrarSolicitudMessageDispatcher dispatcher = new(messageHandler);
            string brokenBody = "{ esto no es json }";

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(brokenBody, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.HasCount(0, repository.Added);
        }

        [TestMethod]
        public async Task RegistrarSolicitudMessageDispatcher_ShouldReturnDeadLetter_When_TheBodyDeserializesToNull()
        {
            //Arrange
            InMemorySolicitudRepository repository = new();
            FixedClock clock = new(new DateOnly(2026, 8, 1));
            FixedIdGenerator generator = new(
                Guid.Parse("11111111-1111-1111-1111-111111111111"));
            DomainEventDispatcherSpy eventDispatcher = new();

            RegistrarSolicitudDeIngresoHandler applicationHandler = new(repository, clock, generator, eventDispatcher, new UnitOfWorkSpy());

            RegistrarSolicitudMessageHandler messageHandler = new(applicationHandler);

            RegistrarSolicitudMessageDispatcher dispatcher = new(messageHandler);
            string nullBody = "null";

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(nullBody, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.HasCount(0, repository.Added);
        }

        [TestMethod]
        public async Task RegistrarSolicitudMessageDispatcher_ShouldReturnDeadLetter_When_ARequiredFieldIsMissing()
        {
            //Arrange
            InMemorySolicitudRepository repository = new();
            FixedClock clock = new(new DateOnly(2026, 8, 1));
            FixedIdGenerator generator = new(
                Guid.Parse("11111111-1111-1111-1111-111111111111"));
            DomainEventDispatcherSpy eventDispatcher = new();

            RegistrarSolicitudDeIngresoHandler applicationHandler = new(repository, clock, generator, eventDispatcher, new UnitOfWorkSpy());

            RegistrarSolicitudMessageHandler messageHandler = new(applicationHandler);

            RegistrarSolicitudMessageDispatcher dispatcher = new(messageHandler);
            string bodyWithoutNumeroDelivery = """
            {
                "CodigoLaboratorio": "23",
                "CuentaCliente": "23-0778903671",
                "DireccionDespacho": "23-778903671D1",
                "TipoOrdenVenta": "23F1",
                "EsCenabast": false,
                "DocumentoVentaCenabast": null,
                "Observacion": null,
                "FechaEntrega": "2026-08-15",
                "OrdenCompra": null,
                "Urgencia": false,
                "Lineas": [
                    { "Sku": "100234", "Cantidad": 5, "EstadoInventario": "DISPONIBLE", "Lote": null }
                ]
            }
            """;

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                bodyWithoutNumeroDelivery, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.HasCount(0, repository.Added);
        }

        [TestMethod]
        public async Task RegistrarSolicitudMessageDispatcher_ShouldReturnDeadLetter_When_TheMessageHasNoLines()
        {
            //Arrange
            InMemorySolicitudRepository repository = new();
            FixedClock clock = new(new DateOnly(2026, 8, 1));
            FixedIdGenerator generator = new(
                Guid.Parse("11111111-1111-1111-1111-111111111111"));
            DomainEventDispatcherSpy eventDispatcher = new();

            RegistrarSolicitudDeIngresoHandler applicationHandler = new(repository, clock, generator, eventDispatcher, new UnitOfWorkSpy());

            RegistrarSolicitudMessageHandler messageHandler = new(applicationHandler);

            RegistrarSolicitudMessageDispatcher dispatcher = new(messageHandler);
            string bodyWithoutLines = """
            {
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "CuentaCliente": "23-0778903671",
                "DireccionDespacho": "23-778903671D1",
                "TipoOrdenVenta": "23F1",
                "EsCenabast": false,
                "DocumentoVentaCenabast": null,
                "Observacion": null,
                "FechaEntrega": "2026-08-15",
                "OrdenCompra": null,
                "Urgencia": false
            }
            """;

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                bodyWithoutLines, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.HasCount(0, repository.Added);
        }

    }
}
