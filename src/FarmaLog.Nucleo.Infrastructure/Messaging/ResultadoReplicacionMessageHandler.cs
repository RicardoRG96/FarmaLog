using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Common;
using System.Diagnostics;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageHandler(RegistrarResultadoDeReplicacionHandler handler)
    {
        public async Task<MessageDestination> HandleAsync(
            Guid solicitudId, ResultadoReplicacionMessage message, CancellationToken ct)
        {
            try
            {
                RegistrarResultadoDeReplicacionOutcome outcome = 
                    await handler.HandleAsync(Map(solicitudId, message), ct);

                return outcome switch
                {
                    RegistrarResultadoDeReplicacionOutcome.Registered => MessageDestination.Complete,
                    RegistrarResultadoDeReplicacionOutcome.SolicitudNotFound => MessageDestination.DeadLetter,
                    _ => throw new UnreachableException()
                };
            }
            catch (DomainException)
            {
                return MessageDestination.DeadLetter;
            }
        }

        private static RegistrarResultadoDeReplicacionCommand Map(
            Guid solicitudId, ResultadoReplicacionMessage message) =>
            new(solicitudId, message.Resultado switch
            {
                ResultadoReplicacionValues.Aceptada => new ResultadoReplicacion.Aceptada(message.NumeroPedidoD365!),
                ResultadoReplicacionValues.Rechazada => new ResultadoReplicacion.Rechazada(message.MotivosDeRechazo),
                _ => throw new UnreachableException()
            });
    }
}
