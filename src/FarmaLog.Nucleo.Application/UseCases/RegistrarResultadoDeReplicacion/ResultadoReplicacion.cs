namespace FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion
{
    public abstract record ResultadoReplicacion
    {
        private ResultadoReplicacion() {}

        public sealed record Aceptada(string NumeroPedidoD365) : ResultadoReplicacion;
        public sealed record Rechazada(IReadOnlyCollection<string> MotivosDeRechazo) : ResultadoReplicacion;
    }
}
