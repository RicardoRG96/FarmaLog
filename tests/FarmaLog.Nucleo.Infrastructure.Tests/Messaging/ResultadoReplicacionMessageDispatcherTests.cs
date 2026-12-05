using FarmaLog.Nucleo.Application.Tests.Doubles;
using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Infrastructure.Messaging;
using static FarmaLog.Nucleo.Application.Tests.Doubles.SolicitudMother;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Messaging
{
    [TestClass]
    public class ResultadoReplicacionMessageDispatcherTests
    {
        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_TheBodyIsNotValidJson()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string brokenBody = "{ esto no es json }";

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                brokenBody, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
        }
    }
}
