using FarmaLog.Nucleo.Application.Ports;

namespace FarmaLog.Nucleo.Application.Tests.Doubles
{
    public sealed class UnitOfWorkSpy(SaveResult result = SaveResult.Saved) : IUnitOfWork
    {
        public int SaveChangesCount { get; private set; }

        public Task<SaveResult> SaveChangesAsync(CancellationToken ct = default)
        {
            SaveChangesCount++;
            return Task.FromResult(result);
        }
    }
}