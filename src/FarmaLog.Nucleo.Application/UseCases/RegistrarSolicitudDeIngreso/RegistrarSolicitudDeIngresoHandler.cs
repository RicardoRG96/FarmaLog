using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;
using System.Diagnostics;

namespace FarmaLog.Nucleo.Application.UseCases.RegistrarSolicitudDeIngreso
{
    public sealed class RegistrarSolicitudDeIngresoHandler(
        ISolicitudRepository repository,
        IClock clock,
        IIdGenerator generator,
        IDomainEventDispatcher eventDispatcher,
        IUnitOfWork unitOfWork)
    {
        public async Task<RegistrarSolicitudDeIngresoOutcome> HandleAsync(
            RegistrarSolicitudDeIngresoCommand command, CancellationToken cancellationToken)
        {
            DateOnly hoy = clock.Hoy;

            Guid id = generator.NewId();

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

            await eventDispatcher.DispatchAsync(solicitud.DomainEvents, cancellationToken);

            repository.Add(solicitud);

            SaveResult saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);

            return saveResult switch
            {
                SaveResult.Saved => RegistrarSolicitudDeIngresoOutcome.Registered,
                SaveResult.AlreadyExists => RegistrarSolicitudDeIngresoOutcome.AlreadyRegistered,
                _ => throw new UnreachableException()
            };
        }

        private static DocumentoVentaCenabast? MapDocumentoCenabast(string? value) =>
            value is null ? null : DocumentoVentaCenabast.Create(value);
    }
}
