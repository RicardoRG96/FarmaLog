using FarmaLog.Nucleo.Application.Ports;

namespace FarmaLog.Nucleo.Application.Tests.Doubles
{
    public sealed class FixedClock : IClock
    {
        public FixedClock(DateOnly hoy) => Hoy = hoy;
        public DateOnly Hoy { get; }
    }
}
