using FarmaLog.Nucleo.Domain.Common;

namespace FarmaLog.Nucleo.Domain.Solicitudes.Exceptions
{
    public sealed class AceptacionSinNumeroPedidoException : DomainException
    {
        public AceptacionSinNumeroPedidoException(string message) 
            : base(message) {}
    }
}
