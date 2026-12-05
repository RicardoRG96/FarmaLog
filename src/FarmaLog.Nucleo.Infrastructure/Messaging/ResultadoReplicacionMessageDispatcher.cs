using System.Text.Json;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageDispatcher(
        ResultadoReplicacionMessageHandler messageHandler)
    {
        public async Task<MessageDestination> DispatchAsync(string body, string? correlationId, CancellationToken ct)
        {
            try
            {
                ResultadoReplicacionMessage? message =
                    JsonSerializer.Deserialize<ResultadoReplicacionMessage>(body);

                return await messageHandler.HandleAsync(Guid.Parse(correlationId!), message!, ct);
            }
            catch (JsonException)
            {
                return MessageDestination.DeadLetter;
            }
        }
    }
}
