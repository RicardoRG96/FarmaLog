using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Domain.Solicitudes.Exceptions;

namespace FarmaLog.Nucleo.Application.Tests.UseCases.RegistrarResultadoDeReplicacion
{
    [TestClass]
    public class RegistrarResultadoDeReplicacionHandlerTests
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
        public async Task RegistrarResultadoDeReplicacionHandler_Should_AceptarTheSolicitudAndSaveChanges_When_ResultadoIsAceptada()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateSolicitud();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler handler = new(repository, unitOfWork);
            RegistrarResultadoDeReplicacionCommand command = new(
                solicitud.Id, new ResultadoReplicacion.Aceptada("PV-0000000001"));

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            RegistrarResultadoDeReplicacionOutcome outcome = await handler.HandleAsync(command, CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarResultadoDeReplicacionOutcome.Registered, outcome);
            Assert.AreEqual(EstadoSolicitud.Aceptada, solicitud.Estado);
            Assert.AreEqual("PV-0000000001", solicitud.NumeroPedidoD365);
            Assert.AreEqual(1, unitOfWork.SaveChangesCount);
        }

        [TestMethod]
        public async Task RegistrarResultadoDeReplicacionHandler_Should_RechazarTheSolicitudAndSaveChanges_When_ResultadoIsRechazada()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateSolicitud();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler handler = new(repository, unitOfWork);
            RegistrarResultadoDeReplicacionCommand command = new(
                solicitud.Id, new ResultadoReplicacion.Rechazada(["El articulo SKU-1 no existe"]));

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            RegistrarResultadoDeReplicacionOutcome outcome = await handler.HandleAsync(command, CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarResultadoDeReplicacionOutcome.Registered, outcome);
            Assert.AreEqual(EstadoSolicitud.Rechazada, solicitud.Estado);
            string motivo = Assert.ContainsSingle(solicitud.MotivosDeRechazo);
            Assert.AreEqual("El articulo SKU-1 no existe", motivo);
            Assert.AreEqual(1, unitOfWork.SaveChangesCount);
        }

        [TestMethod]
        public async Task RegistrarResultadoDeReplicacionHandler_Should_ReturnSolicitudNotFoundWithoutSaving_When_SolicitudDoesNotExist()
        {
            //Arrange
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler handler = new(repository, unitOfWork);
            RegistrarResultadoDeReplicacionCommand command = new(
                Guid.Parse("33333333-3333-3333-3333-333333333333"), new ResultadoReplicacion.Aceptada("PV-0000000001"));

            //Act
            RegistrarResultadoDeReplicacionOutcome outcome = await handler.HandleAsync(command, CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarResultadoDeReplicacionOutcome.SolicitudNotFound, outcome);
            Assert.AreEqual(0, unitOfWork.SaveChangesCount);
        }

        [TestMethod]
        public async Task RegistrarResultadoDeReplicacionHandler_Should_PropagateTheDomainExceptionWithoutSaving_When_ResultadoContradictsTheSolicitud()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateSolicitud();
            solicitud.Rechazar(["El articulo SKU-1 no existe"]);
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler handler = new(repository, unitOfWork);
            RegistrarResultadoDeReplicacionCommand command = new(
                solicitud.Id, new ResultadoReplicacion.Aceptada("PV-0000000001"));

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act + Assert
            await Assert.ThrowsExactlyAsync<SolicitudYaResueltaException>(
                () => handler.HandleAsync(command, CancellationToken.None));

            Assert.AreEqual(0, unitOfWork.SaveChangesCount);
        }
    }
}
