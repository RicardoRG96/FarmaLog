using System.Text.Json;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageDispatcher(
        ResultadoReplicacionMessageHandler messageHandler)
    {
        private readonly string[] _knownResults = ["Aceptada", "Rechazada"];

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

                if (!_knownResults.Contains(message.Resultado))
                {
                    return MessageDestination.DeadLetter;
                }

                if (string.IsNullOrWhiteSpace(correlationId) || 
                    !Guid.TryParse(correlationId, out Guid parsedGuid))
                {
                    return MessageDestination.DeadLetter;
                }

                if (message.Resultado == "Aceptada" && message.MotivosDeRechazo.Count > 0)
                {
                    return MessageDestination.DeadLetter;
                }

                if (message.Resultado == "Rechazada" && message.NumeroPedidoD365 is not null)
                {
                    return MessageDestination.DeadLetter;
                }

                return await messageHandler.HandleAsync(parsedGuid, message, ct);
            }
            catch (JsonException)
            {
                return MessageDestination.DeadLetter;
            }
        }
    }
}
