using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarSolicitudDeIngreso;
using FarmaLog.Nucleo.Infrastructure.Messaging;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Messaging
{
    [TestClass]
    public class RegistrarSolicitudMessageHandlerTests
    {
        [TestMethod]
        public async Task RegistrarSolicitudMessageHandler_ShouldReturnComplete_When_TheMessageIsValid()
        {
            //Arrange
            RegistrarSolicitudMessage message = new(
                CodigoLaboratorio: "53",
                CuentaCliente: "53-0778903451",
                DireccionDespacho: "53-778903451D1",
                TipoOrdenVenta: "53F1",
                EsCenabast: false,
                DocumentoVentaCenabast: null,
                Observacion: null,
                FechaEntrega: new DateOnly(2026, 8, 4),
                NumeroDelivery: "123456789",
                OrdenCompra: "800567",
                Urgencia: false,
                Lineas: new[] { new LineaMessage("SKU-1", 10, "DISPONIBLE", null) });

            InMemorySolicitudRepository repository = new();
            FixedClock clock = new(new DateOnly(2026, 8, 1));
            FixedIdGenerator generator = new(
                Guid.Parse("11111111-1111-1111-1111-111111111111"));
            DomainEventDispatcherSpy eventDispatcher = new();

            RegistrarSolicitudDeIngresoHandler applicationHandler = new(repository, clock, generator, eventDispatcher, new UnitOfWorkSpy());

            RegistrarSolicitudMessageHandler handler = new(applicationHandler);

            //Act
            MessageDestination destination = await handler.HandleAsync(message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.Complete, destination);
            Assert.HasCount(1, repository.Added);
        }

        [TestMethod]
        public async Task RegistrarSolicitudMessageHandler_ShouldReturnDeadLetter_When_TheMessageViolatesAnInvariant()
        {
            //Arrange
            RegistrarSolicitudMessage message = new(
                CodigoLaboratorio: "53",
                CuentaCliente: "53-0778903451",
                DireccionDespacho: "53-778903451D1",
                TipoOrdenVenta: "53F1",
                EsCenabast: true,
                DocumentoVentaCenabast: null,
                Observacion: null,
                FechaEntrega: new DateOnly(2026, 8, 4),
                NumeroDelivery: "123456789",
                OrdenCompra: "800567",
                Urgencia: false,
                Lineas: new[] { new LineaMessage("SKU-1", 10, "DISPONIBLE", null) });

            InMemorySolicitudRepository repository = new();
            FixedClock clock = new(new DateOnly(2026, 8, 1));
            FixedIdGenerator generator = new(
                Guid.Parse("11111111-1111-1111-1111-111111111111"));
            DomainEventDispatcherSpy eventDispatcher = new();

            RegistrarSolicitudDeIngresoHandler applicationHandler = new(repository, clock, generator, eventDispatcher, new UnitOfWorkSpy());

            RegistrarSolicitudMessageHandler handler = new(applicationHandler);

            //Act
            MessageDestination destination = await handler.HandleAsync(message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.HasCount(0, repository.Added);
        }

        [TestMethod]
        public async Task RegistrarSolicitudMessageHandler_ShouldReturnComplete_When_TheDeliveryIsDuplicated()
        {
            //Arrange
            RegistrarSolicitudMessage message = new(
                CodigoLaboratorio: "53",
                CuentaCliente: "53-0778903451",
                DireccionDespacho: "53-778903451D1",
                TipoOrdenVenta: "53F1",
                EsCenabast: false,
                DocumentoVentaCenabast: null,
                Observacion: null,
                FechaEntrega: new DateOnly(2026, 8, 4),
                NumeroDelivery: "123456789",
                OrdenCompra: "800567",
                Urgencia: false,
                Lineas: new[] { new LineaMessage("SKU-1", 10, "DISPONIBLE", null) });

            RegistrarSolicitudDeIngresoHandler applicationHandler = new(
                new InMemorySolicitudRepository(),
                new FixedClock(new DateOnly(2026, 8, 1)),
                new FixedIdGenerator(Guid.Parse("11111111-1111-1111-1111-111111111111")),
                new DomainEventDispatcherSpy(),
                new UnitOfWorkSpy(SaveResult.AlreadyExists));

            RegistrarSolicitudMessageHandler handler = new(applicationHandler);

            //Act
            MessageDestination destination = await handler.HandleAsync(message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.Complete, destination);
        }
    }
}
