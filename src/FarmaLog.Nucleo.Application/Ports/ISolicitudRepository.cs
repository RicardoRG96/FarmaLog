using FarmaLog.Nucleo.Domain.Solicitudes;

namespace FarmaLog.Nucleo.Application.Ports
{
    public interface ISolicitudRepository
    {
        Task<SaveResult> SaveAsync(SolicitudDeIngresoPedido solicitud, CancellationToken ct = default);
        Task<SolicitudDeIngresoPedido?> GetByIdAsync(Guid id, CancellationToken ct = default);
        void Add(SolicitudDeIngresoPedido solicitud);
    }
}
