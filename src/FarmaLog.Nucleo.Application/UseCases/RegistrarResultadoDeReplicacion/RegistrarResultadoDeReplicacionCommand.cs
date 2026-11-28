namespace FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion
{
    public sealed record RegistrarResultadoDeReplicacionCommand(
        Guid SolicitudId, 
        ResultadoReplicacion Resultado);
}
