namespace FarmaLog.Nucleo.Application.Ports
{
    public interface IUnitOfWork
    {
        Task<SaveResult> SaveChangesAsync(CancellationToken ct = default);
    }
}
