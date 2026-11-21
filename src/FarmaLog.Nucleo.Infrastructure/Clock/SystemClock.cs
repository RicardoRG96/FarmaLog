using FarmaLog.Nucleo.Application.Ports;

namespace FarmaLog.Nucleo.Infrastructure.Clock
{
    public sealed class SystemClock : IClock
    {
        private readonly TimeProvider _time;
        private readonly TimeZoneInfo _operationArea;

        public SystemClock(
            TimeProvider time)
        {
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _operationArea = TimeZoneInfo.FindSystemTimeZoneById("America/Santiago");
        }

        public DateOnly Hoy =>
            DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTimeFromUtc(_time.GetUtcNow().UtcDateTime, _operationArea));
    }
}
