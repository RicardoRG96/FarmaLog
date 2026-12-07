using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;
using System.Diagnostics;

namespace FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion
{
    public sealed class RegistrarResultadoDeReplicacionHandler(
        ISolicitudRepository repository,
        IUnitOfWork unitOfWork)
    {
        public async Task<RegistrarResultadoDeReplicacionOutcome> HandleAsync(
            RegistrarResultadoDeReplicacionCommand command, CancellationToken cancellationToken)
        {
            SolicitudDeIngresoPedido? solicitud = await repository.GetByIdAsync(command.SolicitudId, cancellationToken);

            if (solicitud is null)
            {
                return RegistrarResultadoDeReplicacionOutcome.SolicitudNotFound;
            }

            switch (command.Resultado)
            {
                case ResultadoReplicacion.Aceptada aceptada:
                    solicitud.Aceptar(aceptada.NumeroPedidoD365);
                    break;

                case ResultadoReplicacion.Rechazada rechazada:
                    solicitud.Rechazar(rechazada.MotivosDeRechazo);
                    break;

                default:
                    throw new UnreachableException();
            }

            SaveResult saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);

            return saveResult switch
            {
                SaveResult.Saved => RegistrarResultadoDeReplicacionOutcome.Registered,
                // Un cambio de estado no toca el índice único (Laboratorio, Delivery)
                _ => throw new UnreachableException()
            };
        }
    }
}
