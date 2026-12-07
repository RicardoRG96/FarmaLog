using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;

namespace FarmaLog.Nucleo.Application.Tests.Doubles
{
    public sealed class InMemorySolicitudRepository : ISolicitudRepository
    {
        private readonly List<SolicitudDeIngresoPedido> _saved = new();

        public IReadOnlyList<SolicitudDeIngresoPedido> Saved => _saved;

        public Task<SaveResult> SaveAsync(SolicitudDeIngresoPedido solicitud, CancellationToken ct = default)
        {
            _saved.Add(solicitud);
            return Task.FromResult(SaveResult.Saved);
        }

        public Task<SolicitudDeIngresoPedido?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return Task.FromResult(_saved.SingleOrDefault(s => s.Id == id));
        }

        public void Add(SolicitudDeIngresoPedido solicitud) => _saved.Add(solicitud);
    }
}
