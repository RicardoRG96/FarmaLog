using System.Text.Json;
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
        private const string Motivo = "El articulo SKU-1 no existe";

        private SolicitudDeIngresoPedido _solicitud = null!;
        private ResultadoReplicacionMessageDispatcher _dispatcher = null!;

        [TestInitialize]
        public void Initialize()
        {
            _solicitud = CreateRecibida();

            InMemorySolicitudRepository repository = new();
            repository.Add(_solicitud);

            RegistrarResultadoDeReplicacionHandler applicationHandler = new(repository, new UnitOfWorkSpy());
            _dispatcher = new(new ResultadoReplicacionMessageHandler(applicationHandler));
        }

        // Arma el cuerpo como lo haría el productor; los parámetros permiten nulos para probar el contrato roto
        private static string Body(
            string? resultado,
            string? numeroPedidoD365,
            string[]? motivosDeRechazo,
            string? codigoLaboratorio = "53",
            string? numeroDelivery = "123456789") =>
            JsonSerializer.Serialize(new
            {
                Resultado = resultado,
                NumeroPedidoD365 = numeroPedidoD365,
                CodigoLaboratorio = codigoLaboratorio,
                NumeroDelivery = numeroDelivery,
                MotivosDeRechazo = motivosDeRechazo
            });

        private Task<MessageDestination> DispatchAsync(string body) =>
            _dispatcher.DispatchAsync(body, _solicitud.Id.ToString(), CancellationToken.None);

        private void AssertSolicitudUntouched()
        {
            Assert.AreEqual(EstadoSolicitud.Recibida, _solicitud.Estado);
            Assert.IsNull(_solicitud.NumeroPedidoD365);
            Assert.IsEmpty(_solicitud.MotivosDeRechazo);
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnComplete_When_TheMessageIsValidAndTheSolicitudExists()
        {
            MessageDestination destination = await DispatchAsync(Body(ResultadoReplicacionValues.Aceptada, "PV-0001", []));

            Assert.AreEqual(MessageDestination.Complete, destination);
            Assert.AreEqual(EstadoSolicitud.Aceptada, _solicitud.Estado);
            Assert.AreEqual("PV-0001", _solicitud.NumeroPedidoD365);
        }

        [TestMethod]
        [DataRow("{ esto no es json }")]
        [DataRow("null")]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_TheBodyIsNotAMessage(string body)
        {
            MessageDestination destination = await DispatchAsync(body);

            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            AssertSolicitudUntouched();
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("no-es-guid")]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_CorrelationIdIsNotValid(string? correlationId)
        {
            MessageDestination destination = await _dispatcher.DispatchAsync(
                Body(ResultadoReplicacionValues.Aceptada, "PV-0001", []), correlationId, CancellationToken.None);

            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            AssertSolicitudUntouched();
        }

        [TestMethod]
        [DataRow("Aceptado")]
        [DataRow(null)]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_TheResultadoIsUnknown(string? resultado)
        {
            MessageDestination destination = await DispatchAsync(Body(resultado, "PV-0001", []));

            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            AssertSolicitudUntouched();
        }

        [TestMethod]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_MotivosDeRechazoAreNull()
        {
            MessageDestination destination = await DispatchAsync(Body(ResultadoReplicacionValues.Aceptada, "PV-0001", null));

            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            AssertSolicitudUntouched();
        }

        [TestMethod]
        [DataRow(null, "123456789")]
        [DataRow("53", null)]
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_AnIdentifierIsNull(
            string? codigoLaboratorio, string? numeroDelivery)
        {
            MessageDestination destination = await DispatchAsync(
                Body(ResultadoReplicacionValues.Aceptada, "PV-0001", [], codigoLaboratorio, numeroDelivery));

            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            AssertSolicitudUntouched();
        }

        [TestMethod]
        [DataRow(ResultadoReplicacionValues.Aceptada)]   // aceptada con motivos
        [DataRow(ResultadoReplicacionValues.Rechazada)]  // rechazada con número
        public async Task ResultadoReplicacionMessageDispatcher_Should_ReturnDeadLetter_When_TheResultadoCombinationIsImpossible(string resultado)
        {
            MessageDestination destination = await DispatchAsync(Body(resultado, "PV-0001", [Motivo]));

            Assert.AreEqual(MessageDestination.DeadLetter, destination);
            AssertSolicitudUntouched();
        }
    }
}
