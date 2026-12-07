using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Common;

namespace FarmaLog.Nucleo.Application.Tests.Doubles
{
    public sealed class DomainEventDispatcherSpy(UnitOfWorkSpy? unitOfWork = null) : IDomainEventDispatcher
    {
        private readonly List<IDomainEvent> _dispatched = new();
        
        public IReadOnlyList<IDomainEvent> Dispatched => _dispatched;
        public int? SaveChangesCountAtDispatch { get; private set; }

        public Task DispatchAsync(IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken ct = default)
        {
            SaveChangesCountAtDispatch = unitOfWork?.SaveChangesCount;
            _dispatched.AddRange(domainEvents);
            return Task.CompletedTask;
        }
    }
}
