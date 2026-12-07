using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Infrastructure.Messaging;
using static FarmaLog.Nucleo.Application.Tests.Doubles.SolicitudMother;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Messaging
{
    [TestClass]
    public class ResultadoReplicacionMessageHandlerTests
    {
        [TestMethod]
        public async Task ResultadoReplicacionMessageHandler_Should_ReturnCompleteAndAceptarTheSolicitud_When_ResultadoIsAceptada()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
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

            repository.Add(solicitud);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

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
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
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

            repository.Add(solicitud);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            //Act
            MessageDestination destination = await handler.HandleAsync(solicitud.Id, message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.Complete, destination);
            Assert.AreEqual(EstadoSolicitud.Rechazada, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            string motivo = Assert.ContainsSingle(solicitud.MotivosDeRechazo);
            Assert.AreEqual("El articulo SKU-1 no existe", motivo);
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
                Guid.Parse("33333333-3333-3333-3333-333333333333"), message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageHandler_Should_ReturnDeadLetter_When_ResultadoContradictsTheSolicitud()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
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

            solicitud.Rechazar(["El articulo SKU-1 no existe"]);

            repository.Add(solicitud);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            //Act
            MessageDestination destination = await handler.HandleAsync(solicitud.Id, message, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Rechazada, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.HasCount(1, solicitud.MotivosDeRechazo);
        }
    }
}
