using FarmaLog.Nucleo.Application.Common;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Events
{
    public sealed class ThrowingDomainEventHandler : IDomainEventHandler<TestEvent>
    {
        public Task HandleAsync(TestEvent domainEvent, CancellationToken ct)
        {
            throw new DomainExceptionDePrueba("Used for testing purposes");
        }
    }
}
