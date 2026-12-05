using System.Text.Json;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageDispatcher(
        ResultadoReplicacionMessageHandler messageHandler)
    {
        private readonly string[] _validResultados = ["Aceptada", "Rechazada"];

        public async Task<MessageDestination> DispatchAsync(string body, string? correlationId, CancellationToken ct)
        {
            try
            {
                ResultadoReplicacionMessage? message =
                    JsonSerializer.Deserialize<ResultadoReplicacionMessage>(body);

                if (string.IsNullOrWhiteSpace(correlationId) || 
                    !Guid.TryParse(correlationId, out Guid parsedGuid))
                {
                    return MessageDestination.DeadLetter;
                }

                if (!_validResultados.Contains(message!.Resultado))
                {
                    return MessageDestination.DeadLetter;
                }

                return await messageHandler.HandleAsync(parsedGuid, message!, ct);
            }
            catch (JsonException)
            {
                return MessageDestination.DeadLetter;
            }
        }
    }
}
