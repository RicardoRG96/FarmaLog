using System.Text.Json;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageDispatcher(
        ResultadoReplicacionMessageHandler messageHandler)
    {
        private static readonly string[] KnownResultados = 
            [ResultadoReplicacionValues.Aceptada, ResultadoReplicacionValues.Rechazada];

        public async Task<MessageDestination> DispatchAsync(string body, string? correlationId, CancellationToken ct)
        {
            try
            {
                ResultadoReplicacionMessage? message =
                    JsonSerializer.Deserialize<ResultadoReplicacionMessage>(body);

                if (message is null ||
                    message.MotivosDeRechazo is null ||
                    message.CodigoLaboratorio is null ||
                    message.NumeroDelivery is null)
                {
                    return MessageDestination.DeadLetter;
                }

                if (!KnownResultados.Contains(message.Resultado))
                {
                    return MessageDestination.DeadLetter;
                }

                if (!Guid.TryParse(correlationId, out Guid solicitudId))
                {
                    return MessageDestination.DeadLetter;
                }

                if (IsImpossibleCombination(message))
                {
                    return MessageDestination.DeadLetter;
                }

                return await messageHandler.HandleAsync(solicitudId, message, ct);
            }
            catch (JsonException)
            {
                return MessageDestination.DeadLetter;
            }
        }

        private static bool IsImpossibleCombination(ResultadoReplicacionMessage message) =>
            (message.Resultado == ResultadoReplicacionValues.Aceptada && message.MotivosDeRechazo.Count > 0) ||
            (message.Resultado == ResultadoReplicacionValues.Rechazada && message.NumeroPedidoD365 is not null);
    }
}
