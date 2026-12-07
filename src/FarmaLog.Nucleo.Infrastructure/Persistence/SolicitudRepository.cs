using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;
using Microsoft.EntityFrameworkCore;

namespace FarmaLog.Nucleo.Infrastructure.Persistence
{
    public sealed class SolicitudRepository(NucleoDbContext context) : ISolicitudRepository
    {
        public void Add(SolicitudDeIngresoPedido solicitud) => context.Solicitudes.Add(solicitud);

        public async Task<SolicitudDeIngresoPedido?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await context.Solicitudes.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        }
    }
}
