using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Common;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageHandler(RegistrarResultadoDeReplicacionHandler handler)
    {
        public async Task<MessageDestination> HandleAsync(
            Guid solicitudId, ResultadoReplicacionMessage message, CancellationToken ct)
        {
            RegistrarResultadoDeReplicacionOutcome outcome;
            
            try
            {
                outcome = await handler.HandleAsync(Map(solicitudId, message), ct);

                if (outcome == RegistrarResultadoDeReplicacionOutcome.SolicitudNotFound)
                {
                    return MessageDestination.DeadLetter;
                }
                return MessageDestination.Complete;
            }
            catch (DomainException)
            {
                return MessageDestination.DeadLetter;
            }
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
