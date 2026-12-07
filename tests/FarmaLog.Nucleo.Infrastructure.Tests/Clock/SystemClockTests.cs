using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Infrastructure.Clock;
using Microsoft.Extensions.Time.Testing;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Clock
{
    [TestClass]
    public class SystemClockTests
    {
        [TestMethod]
        public void SystemClock_ShouldReturnThePreviousDay_When_UtcCrossedMidnightButSantiagoDidNot()
        {
            //Arrange
            FakeTimeProvider time = new FakeTimeProvider(
                new DateTimeOffset(2026, 8, 2, 2, 30, 0, TimeSpan.Zero));

            IClock clock = new SystemClock(time);

            //Act
            var hoy = clock.Hoy;

            //Assert
            Assert.AreEqual(new DateOnly(2026, 8, 1), hoy);
        }
    }
}
