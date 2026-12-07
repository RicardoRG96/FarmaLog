using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Domain.Tests.Solicitudes;
using FarmaLog.Nucleo.Infrastructure.Persistence;
using static FarmaLog.Nucleo.Infrastructure.Tests.Persistence.SqlServerTestDatabase;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Persistence;

[TestClass]
[DoNotParallelize]
public class SolicitudRepositoryTests
{
    [TestInitialize]
    public void Initialize() => Reset();

    [TestMethod]
    public async Task SolicitudRepository_ShouldRehydrateAnIdenticalSolicitud_When_ASolicitudIsAddedAndSaved()
    {
        // Arrange
        SolicitudDeIngresoPedido solicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();

        await using NucleoDbContext writingContext = new(Options());
        SolicitudRepository repository = new(writingContext);

        // Act
        repository.Add(solicitud);
        await new EfUnitOfWork(writingContext).SaveChangesAsync(CancellationToken.None);

        await using NucleoDbContext readingContext = new(Options());
        SolicitudDeIngresoPedido rehydratedSolicitud = readingContext
            .Solicitudes
            .Single(s => s.Id == solicitud.Id);

        // Assert
        Assert.AreEqual(solicitud.Id, rehydratedSolicitud.Id);
        Assert.AreEqual(solicitud.Estado, rehydratedSolicitud.Estado);
        Assert.AreEqual(solicitud.CodigoLaboratorio, rehydratedSolicitud.CodigoLaboratorio);
        Assert.AreEqual(solicitud.NumeroDelivery, rehydratedSolicitud.NumeroDelivery);
        Assert.AreEqual(solicitud.FechaEntregaSolicitada, rehydratedSolicitud.FechaEntregaSolicitada);
        Assert.HasCount(solicitud.Lineas.Count, rehydratedSolicitud.Lineas);
    }

    [TestMethod]
    public async Task SolicitudRepository_ShouldReturnTheSolicitudWithItsLineas_When_GetByIdAsyncIsCalledWithAnExistingId()
    {
        //Arrange
        SolicitudDeIngresoPedido solicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();

        await using NucleoDbContext writingContext = new(Options());
        new SolicitudRepository(writingContext).Add(solicitud);
        await new EfUnitOfWork(writingContext).SaveChangesAsync(CancellationToken.None);

        await using NucleoDbContext readingContext = new(Options());
        SolicitudRepository repository = new(readingContext);

        //Act
        SolicitudDeIngresoPedido? found = await repository.GetByIdAsync(solicitud.Id, CancellationToken.None);

        //Assert
        Assert.IsNotNull(found);
        Assert.AreEqual(solicitud.Id, found.Id);
        Assert.HasCount(solicitud.Lineas.Count, found.Lineas);
    }

    [TestMethod]
    public async Task SolicitudRepository_ShouldReturnNull_When_GetByIdAsyncIsCalledWithANonExistentId()
    {
        //Arrange
        await using NucleoDbContext context = new(Options());
        SolicitudRepository repository = new(context);

        //Act
        SolicitudDeIngresoPedido? found = await repository.GetByIdAsync(Guid.NewGuid(), CancellationToken.None);

        //Assert
        Assert.IsNull(found);
    }
}