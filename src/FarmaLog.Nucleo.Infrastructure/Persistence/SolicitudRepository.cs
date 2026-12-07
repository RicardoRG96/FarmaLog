using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FarmaLog.Nucleo.Infrastructure.Persistence
{
    public sealed class SolicitudRepository(NucleoDbContext context) : ISolicitudRepository
    {
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;

        public async Task<SaveResult> SaveAsync(
            SolicitudDeIngresoPedido solicitud, CancellationToken cancellationToken)
        {
            context.Solicitudes.Add(solicitud);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return SaveResult.Saved;
            }
            catch (DbUpdateException exception) when (IsDeliveryDuplicated(exception))
            {
                context.ChangeTracker.Clear();
                return SaveResult.AlreadyExists;
            }
        }

        public async Task<SolicitudDeIngresoPedido?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await context.Solicitudes.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        }

        public void Add(SolicitudDeIngresoPedido solicitud) => context.Solicitudes.Add(solicitud);

        private static bool IsDeliveryDuplicated(DbUpdateException exception) => 
            exception.InnerException is SqlException sql &&
            sql.Number is UniqueIndexViolation or UniqueConstraintViolation;
    }
}
