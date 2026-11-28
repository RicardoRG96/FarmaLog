using FarmaLog.Nucleo.Application.Ports;

namespace FarmaLog.Nucleo.Application.Tests.Doubles
{
    public sealed class UnitOfWorkSpy : IUnitOfWork
    {
        private int _saveChangesCount = 0;

        public int SaveChangesCount => _saveChangesCount;

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            _saveChangesCount++;
            return Task.CompletedTask;
        }
    }
}
