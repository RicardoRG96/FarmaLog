using FarmaLog.Nucleo.Application.UseCases.RegistrarSolicitudDeIngreso;
using FarmaLog.Nucleo.Domain.Common;
using System.Diagnostics;

namespace FarmaLog.Nucleo.Infrastructure.Messaging
{
    public sealed class RegistrarSolicitudMessageHandler(RegistrarSolicitudDeIngresoHandler handler)
    {
        public async Task<MessageDestination> HandleAsync(
            RegistrarSolicitudMessage message, CancellationToken cancellationToken)
        {
            try
            {
                RegistrarSolicitudDeIngresoOutcome outcome = 
                    await handler.HandleAsync(Map(message), cancellationToken);

                return outcome switch
                {
                    RegistrarSolicitudDeIngresoOutcome.Registered => MessageDestination.Complete,
                    // Idempotencia de delivery (#13): el duplicado es un no-op, no un error
                    RegistrarSolicitudDeIngresoOutcome.AlreadyRegistered => MessageDestination.Complete,
                    _ => throw new UnreachableException()
                };
            }
            catch (DomainException)
            {
                return MessageDestination.DeadLetter;
            }
        }

        private static RegistrarSolicitudDeIngresoCommand Map(RegistrarSolicitudMessage message) =>
            new(
            message.CodigoLaboratorio,
            message.CuentaCliente,
            message.DireccionDespacho,
            message.TipoOrdenVenta,
            message.EsCenabast,
            message.DocumentoVentaCenabast,
            message.Observacion,
            message.FechaEntrega,
            message.NumeroDelivery,
            message.OrdenCompra,
            message.Urgencia,
            [.. message.Lineas.Select(l =>
                new LineaDeSolicitudCommand(l.Sku, l.Cantidad, l.EstadoInventario, l.Lote))]);
    }
}
