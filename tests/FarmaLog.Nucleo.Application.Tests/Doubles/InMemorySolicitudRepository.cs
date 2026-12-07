using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;

namespace FarmaLog.Nucleo.Application.Tests.Doubles
{
    public sealed class InMemorySolicitudRepository : ISolicitudRepository
    {
        private readonly List<SolicitudDeIngresoPedido> _added = new();

        // "Added", no "Saved": confirmar es trabajo de la unidad de trabajo
        public IReadOnlyList<SolicitudDeIngresoPedido> Added => _added;

        public void Add(SolicitudDeIngresoPedido solicitud) => _added.Add(solicitud);

        public Task<SolicitudDeIngresoPedido?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return Task.FromResult(_added.SingleOrDefault(s => s.Id == id));
        }
    }
}
