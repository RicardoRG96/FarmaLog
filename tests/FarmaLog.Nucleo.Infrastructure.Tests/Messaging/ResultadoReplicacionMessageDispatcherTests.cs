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
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnComplete_When_TheMessageIsValidAndTheSolicitudExists()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = """
            {
                "Resultado": "Aceptada",
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": []
            }
            """;

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.Complete, destination);
            Assert.AreEqual(EstadoSolicitud.Aceptada, solicitud.Estado);
            Assert.AreEqual("PV-0001", solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("no-es-guid")]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_CorrelationIdIsNotValid(
            string? correlationId)
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = """
            {
                "Resultado": "Aceptada",
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": []
            }
            """;

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, correlationId, CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_TheResultadoIsUnknown()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = """
            {
                "Resultado": "Aceptado",
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": []
            }
            """;

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_TheBodyDeserializesToNull()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = "null";

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_MotivosDeRechazoAreNull()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = """
            {
                "Resultado": "Rechazada",
                "NumeroPedidoD365": null,
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": null
            }
            """;

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_ResultadoIsNull()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = """
            {
                "Resultado": null,
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": []
            }
            """;

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_CodigoLaboratorioIsNull()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = """
            {
                "Resultado": "Aceptada",
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": null,
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": []
            }
            """;

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_NumeroDeliveryIsNull()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);
            string body = """
            {
                "Resultado": "Aceptada",
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": "23",
                "NumeroDelivery": null,
                "MotivosDeRechazo": []
            }
            """;

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        [DataRow("""
            {
                "Resultado": "Aceptada",
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": ["El articulo SKU-1 no existe"]
            }
            """)]
        [DataRow("""
            {
                "Resultado": "Rechazada",
                "NumeroPedidoD365": "PV-0001",
                "CodigoLaboratorio": "23",
                "NumeroDelivery": "123456789",
                "MotivosDeRechazo": ["El articulo SKU-1 no existe"]
            }
            """)]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_AResultadoCombinationIsImposible(
            string body)
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            InMemorySolicitudRepository repository = new();
            UnitOfWorkSpy unitOfWork = new();
            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, unitOfWork);
            ResultadoReplicacionMessageHandler messageHandler = new(applicationHandler);
            ResultadoReplicacionMessageDispatcher dispatcher = new(messageHandler);

            await repository.SaveAsync(solicitud, CancellationToken.None);

            //Act
            MessageDestination destination = await dispatcher.DispatchAsync(
                body, solicitud.Id.ToString(), CancellationToken.None);

            //Assert
            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            Assert.AreEqual(EstadoSolicitud.Recibida, solicitud.Estado);
            Assert.IsNull(solicitud.NumeroPedidoD365);
            Assert.IsEmpty(solicitud.MotivosDeRechazo);
        }
    }
}
