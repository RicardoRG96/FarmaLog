using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Domain.Solicitudes.Exceptions;
using static FarmaLog.Nucleo.Application.Tests.Doubles.SolicitudMother;

namespace FarmaLog.Nucleo.Application.Tests.UseCases.RegistrarResultadoDeReplicacion
{
    [TestClass]
    public class RegistrarResultadoDeReplicacionHandlerTests
    {
        [TestMethod]
        public async Task RegistrarResultadoDeReplicacionHandler_Should_AceptarTheSolicitudAndSaveChanges_When_ResultadoIsAceptada()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler handler = new(repository, unitOfWork);
            RegistrarResultadoDeReplicacionCommand command = new(
                solicitud.Id, new ResultadoReplicacion.Aceptada("PV-0000000001"));

            repository.Add(solicitud);
            SaveResult saveResult = await unitOfWork.SaveChangesAsync(CancellationToken.None);

            //Act
            RegistrarResultadoDeReplicacionOutcome outcome = await handler.HandleAsync(command, CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarResultadoDeReplicacionOutcome.Registered, outcome);
            Assert.AreEqual(EstadoSolicitud.Aceptada, solicitud.Estado);
            Assert.AreEqual("PV-0000000001", solicitud.NumeroPedidoD365);
            Assert.AreEqual(2, unitOfWork.SaveChangesCount);
        }

        [TestMethod]
        public async Task RegistrarResultadoDeReplicacionHandler_Should_RechazarTheSolicitudAndSaveChanges_When_ResultadoIsRechazada()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler handler = new(repository, unitOfWork);
            RegistrarResultadoDeReplicacionCommand command = new(
                solicitud.Id, new ResultadoReplicacion.Rechazada(["El articulo SKU-1 no existe"]));

            repository.Add(solicitud);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            //Act
            RegistrarResultadoDeReplicacionOutcome outcome = await handler.HandleAsync(command, CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarResultadoDeReplicacionOutcome.Registered, outcome);
            Assert.AreEqual(EstadoSolicitud.Rechazada, solicitud.Estado);
            string motivo = Assert.ContainsSingle(solicitud.MotivosDeRechazo);
            Assert.AreEqual("El articulo SKU-1 no existe", motivo);
            Assert.AreEqual(2, unitOfWork.SaveChangesCount);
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
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            solicitud.Rechazar(["El articulo SKU-1 no existe"]);
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler handler = new(repository, unitOfWork);
            RegistrarResultadoDeReplicacionCommand command = new(
                solicitud.Id, new ResultadoReplicacion.Aceptada("PV-0000000001"));

            repository.Add(solicitud);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            //Act + Assert
            await Assert.ThrowsExactlyAsync<SolicitudYaResueltaException>(
                () => handler.HandleAsync(command, CancellationToken.None));

            Assert.AreEqual(1, unitOfWork.SaveChangesCount);
        }
    }
}
