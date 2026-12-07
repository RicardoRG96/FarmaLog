using FarmaLog.Nucleo.Application.Ports;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FarmaLog.Nucleo.Infrastructure.Persistence
{
    public sealed class EfUnitOfWork(NucleoDbContext context) : IUnitOfWork
    {
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;

        public async Task<SaveResult> SaveChangesAsync(CancellationToken ct = default)
        {
            try
            {
                await context.SaveChangesAsync(ct);
                return SaveResult.Saved;
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                // Quien confirma deshace: sin esto, la fila del outbox quedaría Added (decisión 84)
                context.ChangeTracker.Clear();
                return SaveResult.AlreadyExists;
            }
        }

        // El único índice único del modelo es UX_Solicitudes_Laboratorio_Delivery
        private static bool IsUniqueViolation(DbUpdateException exception) =>
            exception.InnerException is SqlException sql &&
            sql.Number is UniqueIndexViolation or UniqueConstraintViolation;
    }
}
