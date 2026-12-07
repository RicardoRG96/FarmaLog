using FarmaLog.Nucleo.Application.Common;
using FarmaLog.Nucleo.Infrastructure.Events;
using Microsoft.Extensions.DependencyInjection;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Events
{
    [TestClass]
    public class DomainEventDispatcherTests
    {
        [TestMethod]
        public async Task DomainEventDispatcher_Should_DeliverEventToItsHandler_When_HandlerIsRegistered()
        {
            //Arrange
            DomainEventHandlerSpy spy = new();
            ServiceCollection services = new();
            services.AddSingleton<IDomainEventHandler<TestEvent>>(spy);
            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            DomainEventDispatcher dispatcher = new(serviceProvider);
            TestEvent testEvent = new();

            //Act
            await dispatcher.DispatchAsync([testEvent], CancellationToken.None);

            //Assert
            TestEvent recibido = Assert.ContainsSingle(spy.Events);
            Assert.AreSame(testEvent, recibido);
        }

        [TestMethod]
        public async Task DomainEventDispatcher_Should_DeliverEventsToItsMultipleHandlers_When_HandlersAreRegistered()
        {
            //Arrange
            DomainEventHandlerSpy firstSpy = new();
            DomainEventHandlerSpy secondSpy = new();
            ServiceCollection services = new();
            services.AddSingleton<IDomainEventHandler<TestEvent>>(firstSpy);
            services.AddSingleton<IDomainEventHandler<TestEvent>>(secondSpy);
            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            DomainEventDispatcher dispatcher = new(serviceProvider);
            TestEvent testEvent = new();

            //Act
            await dispatcher.DispatchAsync([testEvent], CancellationToken.None);

            //Assert
            TestEvent receivedFirst = Assert.ContainsSingle(firstSpy.Events);
            TestEvent receivedSecond = Assert.ContainsSingle(secondSpy.Events);
            Assert.AreSame(testEvent, receivedFirst);
            Assert.AreSame(testEvent, receivedSecond);
        }

        [TestMethod]
        public async Task DomainEventDispatcher_ShouldNot_Throw_When_NoHandlerIsRegistered()
        {
            //Arrange
            ServiceCollection services = new();
            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            DomainEventDispatcher dispatcher = new(serviceProvider);
            TestEvent testEvent = new();

            //Act
            await dispatcher.DispatchAsync([testEvent], CancellationToken.None);
        }

        [TestMethod]
        public async Task DomainEventDispatcher_Should_PropagateHandlerExceptionUnwrapped_When_HandlerThrows()
        {
            //Arrange
            ThrowingDomainEventHandler throwingHandler = new();
            ServiceCollection services = new();
            services.AddSingleton<IDomainEventHandler<TestEvent>>(throwingHandler);
            using ServiceProvider serviceProvider = services.BuildServiceProvider();
            DomainEventDispatcher dispatcher = new(serviceProvider);
            TestEvent testEvent = new();

            //Act + Assert
            await Assert.ThrowsExactlyAsync<DomainExceptionDePrueba>(
                () => dispatcher.DispatchAsync([testEvent], CancellationToken.None));
        }
    }
}
