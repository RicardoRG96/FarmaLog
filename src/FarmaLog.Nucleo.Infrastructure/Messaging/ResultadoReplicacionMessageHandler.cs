using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageHandler(RegistrarResultadoDeReplicacionHandler handler)
    {
        public async Task<MessageDestination> HandleAsync(
            Guid solicitudId, ResultadoReplicacionMessage message, CancellationToken ct)
        {
            await handler.HandleAsync(Map(solicitudId, message), ct);
            return MessageDestination.Complete;
        }

        private static RegistrarResultadoDeReplicacionCommand Map(
            Guid solicitudId, ResultadoReplicacionMessage message) =>
            new(
                solicitudId,
                message.Resultado == "Aceptada"
                ? new ResultadoReplicacion.Aceptada(message.NumeroPedidoD365!)
                : new ResultadoReplicacion.Rechazada(message.MotivosDeRechazo));
    }
}
