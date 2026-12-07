using FarmaLog.Nucleo.Application.Common;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Events
{
    public sealed class DomainEventHandlerSpy : IDomainEventHandler<TestEvent>
    {
        private readonly List<TestEvent> _events = new();

        public IReadOnlyCollection<TestEvent> Events => _events;

        public Task HandleAsync(TestEvent domainEvent, CancellationToken ct)
        {
            _events.Add(domainEvent);
            return Task.CompletedTask;
        }
    }
}
