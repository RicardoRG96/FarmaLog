using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Infrastructure.Messaging;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Messaging
{
    [TestClass]
    public class ResultadoReplicacionMessageHandlerTests
    {
        private static SolicitudDeIngresoPedido CreateSolicitud() =>
            SolicitudDeIngresoPedido.Create(
                id: Guid.Parse("22222222-2222-2222-2222-222222222222"),
                codigoLaboratorio: CodigoLaboratorio.Create("53"),
                cuentaCliente: CuentaCliente.Create("53-0778903451"),
                direccionDespacho: DireccionDespacho.Create("53-778903451D1"),
                tipoOrdenVenta: TipoOrdenVenta.Create("53F1"),
                esCenabast: false,
                documentoVentaCenabast: null,
                lineas: new[] { LineaSolicitud.Create("SKU-1", 10, "DISPONIBLE", null) },
                observacion: null,
                fechaEntrega: null,
                hoy: new DateOnly(2026, 8, 1),
                numeroDelivery: NumeroDelivery.Create("123456789"),
                ordenCompra: null,
                urgencia: false);

        [TestMethod]
        public async Task ResultadoReplicacionMessageHandler_Should_ReturnCompleteAndAceptarTheSolicitud_When_ResultadoIsAceptada()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateSolicitud();
            ResultadoReplicacionMessage message = new(
                "Aceptada",
                "PV-00001",
                "53",
                "123456789",
                []);
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler handler = new(applicationHandler);

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await handler.HandleAsync(solicitud.Id, message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.Complete, destination);
            Assert.AreEqual(EstadoSolicitud.Aceptada, solicitud.Estado);
            Assert.AreEqual("PV-00001", solicitud.NumeroPedidoD365);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageHandler_Should_ReturnCompleteAndRechazarTheSolicitud_When_ResultadoIsRechazada()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateSolicitud();
            ResultadoReplicacionMessage message = new(
                "Rechazada",
                null,
                "53",
                "123456789",
                ["El articulo SKU-1 no existe"]);
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler handler = new(applicationHandler);

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await handler.HandleAsync(solicitud.Id, message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.Complete, destination);
            Assert.AreEqual(EstadoSolicitud.Rechazada, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.HasCount(1, solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageHandler_Should_ReturnDeadLetter_When_SolicitudIdDoesNotExist()
        {
            //Arrange
            ResultadoReplicacionMessage message = new(
                "Rechazada",
                null,
                "53",
                "123456789",
                ["El articulo SKU-1 no existe"]);
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler handler = new(applicationHandler);

            //Act
            MessageDestination destination = await handler.HandleAsync(
                Guid.Parse("22222222-2222-2222-2222-222222222222"), message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageHandler_Should_ReturnDeadLetter_When_TheMessageViolatesAnInvariant()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateSolicitud();
            ResultadoReplicacionMessage message = new(
                "Aceptada",
                "PV-00002",
                "53",
                "123456789",
                []);
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler handler = new(applicationHandler);

            await repository.SaveAsync(solicitud, CancellationToken.None);
            solicitud.Rechazar(["El articulo SKU-1 no existe"]);

            //Act
            MessageDestination destination = await handler.HandleAsync(
                Guid.Parse("22222222-2222-2222-2222-222222222222"), message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Rechazada, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.HasCount(1, solicitud.MotivosDeRechazo);
        }
    }
}
