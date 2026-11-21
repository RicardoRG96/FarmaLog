using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;

namespace FarmaLog.Nucleo.Application.UseCases.RegistrarSolicitudDeIngreso
{
    public sealed class RegistrarSolicitudDeIngresoHandler
    {
        private readonly ISolicitudRepository _repository;
        private readonly IClock _clock;
        private readonly IIdGenerator _generator;
        private readonly IDomainEventDispatcher _eventDispatcher;

        public RegistrarSolicitudDeIngresoHandler(
            ISolicitudRepository repository, 
            IClock clock, 
            IIdGenerator generator,
            IDomainEventDispatcher eventDispatcher)
        {
            _repository = repository;
            _clock = clock;
            _generator = generator;
            _eventDispatcher = eventDispatcher;
        }

        public async Task Handle(RegistrarSolicitudDeIngresoCommand command)
        {
            DateOnly hoy = _clock.Hoy;

            Guid id = _generator.NewId();

            IReadOnlyCollection<LineaSolicitud> lineas = command.Lineas
                .Select(x => LineaSolicitud.Create(x.Sku, x.Cantidad, x.EstadoInventario, x.Lote))
                .ToArray();

            SolicitudDeIngresoPedido solicitud = SolicitudDeIngresoPedido.Create(
                id,
                CodigoLaboratorio.Create(command.CodigoLaboratorio),
                CuentaCliente.Create(command.CuentaCliente),
                DireccionDespacho.Create(command.DireccionDespacho),
                TipoOrdenVenta.Create(command.TipoOrdenVenta),
                command.EsCenabast,
                MapDocumentoCenabast(command.DocumentoVentaCenabast),
                lineas,
                command.Observacion,
                command.FechaEntregaSolicitada,
                hoy,
                NumeroDelivery.Create(command.NumeroDelivery),
                command.OrdenCompra,
                command.Urgencia);

            await _eventDispatcher.DispatchAsync(solicitud.DomainEvents);

            await _repository.SaveAsync(solicitud);
        }

        private static DocumentoVentaCenabast? MapDocumentoCenabast(string? value) =>
            value is null ? null : DocumentoVentaCenabast.Create(value);
    }
}
