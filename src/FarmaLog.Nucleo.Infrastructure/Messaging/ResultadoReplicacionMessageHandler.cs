using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageHandler(RegistrarResultadoDeReplicacionHandler handler)
    {
        public async Task<MessageDestination> HandleAsync(
            Guid solicitudId, ResultadoReplicacionMessage message, CancellationToken ct)
        {
            await handler.HandleAsync(
                new RegistrarResultadoDeReplicacionCommand(solicitudId, new ResultadoReplicacion.Aceptada(message.NumeroPedidoD365!)), 
                ct);
            return MessageDestination.Complete;
        }
    }
}
