using FarmaLog.Nucleo.Application.Ports;

namespace FarmaLog.Nucleo.Infrastructure.Identity
{
    public sealed class IdGenerator : IIdGenerator
    {
        public Guid NewId() => Guid.CreateVersion7();
    }
}
