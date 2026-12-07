using FarmaLog.Nucleo.Application.Ports;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Domain.Tests.Solicitudes;
using FarmaLog.Nucleo.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using static FarmaLog.Nucleo.Application.Tests.Doubles.SolicitudMother;
using static FarmaLog.Nucleo.Infrastructure.Tests.Persistence.SqlServerTestDatabase;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Persistence
{
    [TestClass]
    [DoNotParallelize]
    public class EfUnitOfWorkTests
    {
        [TestInitialize]
        public void Initialize() => Reset();

        [TestMethod]
        public async Task EfUnitOfWork_ShouldPersistTheAceptacion_When_SaveChangesAsyncIsCalled()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            await using (NucleoDbContext writingContext = new(Options()))
            {
                new SolicitudRepository(writingContext).Add(solicitud);
                await new EfUnitOfWork(writingContext).SaveChangesAsync(CancellationToken.None);
            }

            await using NucleoDbContext context = new(Options());
            SolicitudDeIngresoPedido? loaded =
                await new SolicitudRepository(context).GetByIdAsync(solicitud.Id, CancellationToken.None);
            loaded!.Aceptar("PV-0000000001");

            //Act
            await new EfUnitOfWork(context).SaveChangesAsync(CancellationToken.None);

            //Assert
            await using NucleoDbContext verifyingContext = new(Options());
            SolicitudDeIngresoPedido? reloaded =
                await new SolicitudRepository(verifyingContext).GetByIdAsync(solicitud.Id, CancellationToken.None);
            Assert.AreEqual(EstadoSolicitud.Aceptada, reloaded!.Estado);
            Assert.AreEqual("PV-0000000001", reloaded.NumeroPedidoD365);
        }

        [TestMethod]
        public async Task EfUnitOfWork_ShouldPersistTheRechazo_When_SaveChangesAsyncIsCalled()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateRecibida();
            await using (NucleoDbContext writingContext = new(Options()))
            {
                new SolicitudRepository(writingContext).Add(solicitud);
                await new EfUnitOfWork(writingContext).SaveChangesAsync(CancellationToken.None);
            }

            await using NucleoDbContext context = new(Options());
            SolicitudDeIngresoPedido? loaded =
                await new SolicitudRepository(context).GetByIdAsync(solicitud.Id, CancellationToken.None);
            loaded!.Rechazar(["El articulo SKU-INEXISTENTE-1 no existe"]);

            //Act
            await new EfUnitOfWork(context).SaveChangesAsync(CancellationToken.None);

            //Assert
            await using NucleoDbContext verifyingContext = new(Options());
            SolicitudDeIngresoPedido? reloaded =
                await new SolicitudRepository(verifyingContext).GetByIdAsync(solicitud.Id, CancellationToken.None);
            Assert.AreEqual(EstadoSolicitud.Rechazada, reloaded!.Estado);
            string motivo = Assert.ContainsSingle(reloaded.MotivosDeRechazo);
            Assert.AreEqual("El articulo SKU-INEXISTENTE-1 no existe", motivo);
        }

        [TestMethod]
        public async Task EfUnitOfWork_ShouldReturnAlreadyExists_When_TheSameDeliveryAndCodigoLaboratorioIsAddedTwice()
        {
            //Arrange
            SolicitudDeIngresoPedido firstSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();
            SolicitudDeIngresoPedido secondSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud(
                id: Guid.Parse("22222222-2222-2222-2222-222222222222"));

            await using NucleoDbContext firstContext = new(Options());
            await using NucleoDbContext secondContext = new(Options());
            new SolicitudRepository(firstContext).Add(firstSolicitud);
            new SolicitudRepository(secondContext).Add(secondSolicitud);

            //Act
            SaveResult firstResult = await new EfUnitOfWork(firstContext).SaveChangesAsync(CancellationToken.None);
            SaveResult secondResult = await new EfUnitOfWork(secondContext).SaveChangesAsync(CancellationToken.None);

            //Assert
            Assert.AreEqual(SaveResult.Saved, firstResult);
            Assert.AreEqual(SaveResult.AlreadyExists, secondResult);
        }

        [TestMethod]
        public async Task EfUnitOfWork_Should_LeaveNoTrackedEntries_When_TheDeliveryIsDuplicated()
        {
            //Arrange
            SolicitudDeIngresoPedido firstSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();
            SolicitudDeIngresoPedido secondSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud(
                id: Guid.Parse("22222222-2222-2222-2222-222222222222"));
            OutboxMessage outboxMessage = new(
                Destination: "cola-de-prueba", MessageId: secondSolicitud.Id.ToString(), Payload: "test");

            await using NucleoDbContext firstContext = new(Options());
            new SolicitudRepository(firstContext).Add(firstSolicitud);
            await new EfUnitOfWork(firstContext).SaveChangesAsync(CancellationToken.None);

            await using NucleoDbContext secondContext = new(Options());
            new SolicitudRepository(secondContext).Add(secondSolicitud);
            new EfOutbox(secondContext, TimeProvider.System).Add(outboxMessage);

            //Act
            await new EfUnitOfWork(secondContext).SaveChangesAsync(CancellationToken.None);

            //Assert
            // Sin el Clear, la fila del outbox quedaría Added y un SaveChanges posterior la publicaría (decisión 84)
            Assert.IsEmpty(secondContext.ChangeTracker.Entries());
        }

        [TestMethod]
        public async Task EfUnitOfWork_Should_PropagateTheException_When_TheSolicitudIdIsDuplicated()
        {
            //Arrange
            await using NucleoDbContext firstContext = new(Options());
            new SolicitudRepository(firstContext).Add(SolicitudDeIngresoPedidoTests.CreateSolicitud());
            await new EfUnitOfWork(firstContext).SaveChangesAsync(CancellationToken.None);

            await using NucleoDbContext secondContext = new(Options());
            new SolicitudRepository(secondContext).Add(SolicitudDeIngresoPedidoTests.CreateSolicitud(
                numeroDelivery: NumeroDelivery.Create("987654321")));

            //Act + Assert
            await Assert.ThrowsExactlyAsync<DbUpdateException>(
                () => new EfUnitOfWork(secondContext).SaveChangesAsync(CancellationToken.None));
        }
    }
}
