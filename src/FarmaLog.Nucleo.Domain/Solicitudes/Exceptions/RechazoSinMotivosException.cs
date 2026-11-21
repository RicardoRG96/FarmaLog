using FarmaLog.Nucleo.Domain.Common;

namespace FarmaLog.Nucleo.Domain.Solicitudes.Exceptions
{
    public sealed class RechazoSinMotivosException : DomainException
    {
        public RechazoSinMotivosException(string message) 
            : base(message) {}
    }
}
