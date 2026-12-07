using Azure.Messaging.ServiceBus;
using FarmaLog.Nucleo.Infrastructure.Messaging;
using System.Diagnostics;

namespace FarmaLog.Nucleo.Worker
{
    public sealed class ResultadoReplicacionWorker(
        ServiceBusClient client,
        IServiceScopeFactory scopeFactory,
        ILogger<ResultadoReplicacionWorker> logger) : BackgroundService
    {
        private const string TopicName = "resultado-replicacion";
        private const string SubscriptionName = "nucleo";

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await using ServiceBusProcessor processor = client.CreateProcessor(
                TopicName,
                SubscriptionName,
                new ServiceBusProcessorOptions
                {
                    AutoCompleteMessages = false,
                    MaxConcurrentCalls = 1
                });

            processor.ProcessMessageAsync += ProcessMessageAsync;
            processor.ProcessErrorAsync += ProcessErrorAsync;

            await processor.StartProcessingAsync(stoppingToken);
            logger.LogInformation("Escuchando al tópico {Topic}, suscripción {Subscription}.", TopicName, SubscriptionName);

            try
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException)
            {

            }

            await processor.StopProcessingAsync(CancellationToken.None);
        }

        private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            ResultadoReplicacionMessageDispatcher dispatcher =
                scope.ServiceProvider.GetRequiredService<ResultadoReplicacionMessageDispatcher>();

            MessageDestination destination;

            try
            {
                destination = await dispatcher.DispatchAsync(
                    args.Message.Body.ToString(), args.Message.CorrelationId, args.CancellationToken);
            }
            catch (Exception ex)
            {
                // Falla no clasificada = transitoria hasta que se demuestre lo contrario.
                // NO se hace settlement: el lock expira y Service Bus reentrega en LockDuration.
                // Dejar escapar la excepcion haria que el SDK abandone el mensaje
                // (lo hace siempre, sin importar AutoCompleteMessages) y lo reentregue
                // al instante, quemando los tres intentos en segundos.
                logger.LogError(ex,
                    "Falla no clasificada procesando {MessageId} de la solicitud {SolicitudId}, (intento {DeliveryCount}). Se deja expirar el lock.",
                    args.Message.MessageId, args.Message.CorrelationId, args.Message.DeliveryCount);
                return;
            }

            switch (destination)
            {
                case MessageDestination.Complete:
                    await args.CompleteMessageAsync(args.Message, args.CancellationToken);
                    break;

                case MessageDestination.DeadLetter:
                    await args.DeadLetterMessageAsync(
                        args.Message,
                        "FallaDeterminista",
                        "Falla determinista: el mensaje no puede procesarse en ningun reintento.",
                        args.CancellationToken);
                    break;

                default:
                    throw new UnreachableException();
            }
        }

        private Task ProcessErrorAsync(ProcessErrorEventArgs args)
        {
            logger.LogError(args.Exception,
                "Error en {ErrorSource} de {EntityPath}.",
                args.ErrorSource, args.EntityPath);
            return Task.CompletedTask;
        }
    }
}
