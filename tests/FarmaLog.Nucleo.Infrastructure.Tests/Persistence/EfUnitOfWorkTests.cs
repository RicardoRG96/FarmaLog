using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Domain.Tests.Solicitudes;
using FarmaLog.Nucleo.Infrastructure.Persistence;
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
            SolicitudDeIngresoPedido solicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();
            await using (NucleoDbContext writingContext = new(Options()))
            {
                await new SolicitudRepository(writingContext).SaveAsync(solicitud, CancellationToken.None);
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
            SolicitudDeIngresoPedido solicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();
            await using (NucleoDbContext writingContext = new(Options()))
            {
                await new SolicitudRepository(writingContext).SaveAsync(solicitud, CancellationToken.None);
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
    }
}
