using FarmaLog.Nucleo.Domain.Solicitudes;

namespace FarmaLog.Nucleo.Application.Ports
{
    public interface ISolicitudRepository
    {
        void Add(SolicitudDeIngresoPedido solicitud);
        Task<SolicitudDeIngresoPedido?> GetByIdAsync(Guid id, CancellationToken ct = default);
    }
}
