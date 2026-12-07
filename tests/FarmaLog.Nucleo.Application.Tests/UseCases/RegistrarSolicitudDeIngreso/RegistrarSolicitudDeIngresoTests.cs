using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarSolicitudDeIngreso;
using FarmaLog.Nucleo.Domain.Common;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Domain.Solicitudes.Events;

namespace FarmaLog.Nucleo.Application.Tests.UseCases.RegistrarSolicitudDeIngreso
{
    [TestClass]
    public class RegistrarSolicitudDeIngresoTests
    {
        private static readonly Guid SolicitudId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        private static RegistrarSolicitudDeIngresoCommand CreateValidCommand() =>
            new(
                CodigoLaboratorio: "53",
                CuentaCliente: "53-0778903451",
                DireccionDespacho: "53-778903451D1",
                TipoOrdenVenta: "53F1",
                EsCenabast: false,
                DocumentoVentaCenabast: null,
                Observacion: null,
                FechaEntregaSolicitada: new DateOnly(2026, 8, 4),
                NumeroDelivery: "123456789",
                OrdenCompra: "800567",
                Urgencia: false,
                Lineas: new[] { new LineaDeSolicitudCommand("SKU-1", 10, "DISPONIBLE", null) });

        private static RegistrarSolicitudDeIngresoHandler CreateHandler(
            InMemorySolicitudRepository repository,
            UnitOfWorkSpy unitOfWork,
            DomainEventDispatcherSpy eventDispatcher) =>
            new(repository, new FixedClock(new DateOnly(2026, 8, 1)), new FixedIdGenerator(SolicitudId),
                eventDispatcher, unitOfWork);

        [TestMethod]
        public async Task RegistrarSolicitudDeIngresoHandler_Should_AddASolicitudRecibidaAndSaveChanges_When_CommandIsValid()
        {
            //Arrange
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarSolicitudDeIngresoHandler handler = CreateHandler(repository, unitOfWork, new DomainEventDispatcherSpy());

            //Act
            RegistrarSolicitudDeIngresoOutcome outcome =
                await handler.HandleAsync(CreateValidCommand(), CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarSolicitudDeIngresoOutcome.Registered, outcome);
            SolicitudDeIngresoPedido solicitud = Assert.ContainsSingle(repository.Added);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.AreEqual(1, unitOfWork.SaveChangesCount);
        }

        [TestMethod]
        public async Task RegistrarSolicitudDeIngresoHandler_Should_DeliverDomainEventsToDispatcher_When_CommandIsValid()
        {
            //Arrange
            DomainEventDispatcherSpy eventDispatcher = new();
            RegistrarSolicitudDeIngresoHandler handler =
                CreateHandler(new InMemorySolicitudRepository(), new UnitOfWorkSpy(), eventDispatcher);

            //Act
            await handler.HandleAsync(CreateValidCommand(), CancellationToken.None);

            //Assert
            IDomainEvent domainEvent = Assert.ContainsSingle(eventDispatcher.Dispatched);
            SolicitudDeIngresoRegistrada registrada =
                Assert.IsInstanceOfType<SolicitudDeIngresoRegistrada>(domainEvent);
            Assert.AreEqual(SolicitudId, registrada.SolicitudId);
        }

        [TestMethod]
        public async Task RegistrarSolicitudDeIngresoHandler_Should_DispatchEventsBeforeSavingChanges_When_CommandIsValid()
        {
            //Arrange
            UnitOfWorkSpy unitOfWork = new();
            DomainEventDispatcherSpy eventDispatcher = new(unitOfWork);
            RegistrarSolicitudDeIngresoHandler handler =
                CreateHandler(new InMemorySolicitudRepository(), unitOfWork, eventDispatcher);

            //Act
            await handler.HandleAsync(CreateValidCommand(), CancellationToken.None);

            //Assert
            // La fila del outbox entra en la misma transacción que la solicitud
            Assert.AreEqual(0, eventDispatcher.SaveChangesCountAtDispatch);
        }

        [TestMethod]
        public async Task RegistrarSolicitudDeIngresoHandler_Should_ReturnAlreadyRegistered_When_TheDeliveryAlreadyExists()
        {
            //Arrange
            UnitOfWorkSpy unitOfWork = new(SaveResult.AlreadyExists);
            RegistrarSolicitudDeIngresoHandler handler =
                CreateHandler(new InMemorySolicitudRepository(), unitOfWork, new DomainEventDispatcherSpy());

            //Act
            RegistrarSolicitudDeIngresoOutcome outcome =
                await handler.HandleAsync(CreateValidCommand(), CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarSolicitudDeIngresoOutcome.AlreadyRegistered, outcome);
        }
    }
}
