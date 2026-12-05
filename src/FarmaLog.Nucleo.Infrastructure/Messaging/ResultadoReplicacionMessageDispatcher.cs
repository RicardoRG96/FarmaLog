namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class ResultadoReplicacionMessageDispatcher(
        ResultadoReplicacionMessageHandler messageHandler)
    {
        public async Task<MessageDestination> DispatchAsync(string body, string? correlationId, CancellationToken ct)
        {
            return MessageDestination.DeadLetter;
        }
    }
}
