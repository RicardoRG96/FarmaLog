using FarmaLog.Nucleo.Application.Ports;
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
    public void Inicializar() => Reset();

    [TestMethod]
    public async Task SolicitudRepository_ShouldRehydrateAnIdenticalSolicitud_When_ASolicitudIsSaved()
    {
        // Arrange
        SolicitudDeIngresoPedido solicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();

        await using NucleoDbContext writingContext = new(Options());
        SolicitudRepository repository = new(writingContext);

        // Act
        await repository.SaveAsync(solicitud, CancellationToken.None);

        await using NucleoDbContext readingContext = new(Options());
        SolicitudDeIngresoPedido rehidratedSolicitud = readingContext
            .Solicitudes
            .Single(s => s.Id == solicitud.Id);

        // Assert
        Assert.AreEqual(solicitud.Id, rehidratedSolicitud.Id);
        Assert.AreEqual(solicitud.Estado, rehidratedSolicitud.Estado);
        Assert.AreEqual(solicitud.CodigoLaboratorio, rehidratedSolicitud.CodigoLaboratorio);
        Assert.AreEqual(solicitud.NumeroDelivery, rehidratedSolicitud.NumeroDelivery);
        Assert.AreEqual(solicitud.FechaEntregaSolicitada, rehidratedSolicitud.FechaEntregaSolicitada);
        Assert.HasCount(solicitud.Lineas.Count, rehidratedSolicitud.Lineas);
    }

    [TestMethod]
    public async Task SolicitudRepository_ShouldReturnAlreadyExists_When_TheSameDeliveryAndCodigoLaboratorioIsSavedTwice()
    {
        // Arrange
        SolicitudDeIngresoPedido firstSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();
        SolicitudDeIngresoPedido secondSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud(
            id: Guid.Parse("22222222-2222-2222-2222-222222222222"));

        await using NucleoDbContext firstContext = new(Options());
        await using NucleoDbContext secondContext = new(Options());

        // Act
        SaveResult firstResult =
            await new SolicitudRepository(firstContext).SaveAsync(firstSolicitud, CancellationToken.None);

        SaveResult secondResult =
            await new SolicitudRepository(secondContext).SaveAsync(secondSolicitud, CancellationToken.None);

        // Assert
        Assert.AreEqual(SaveResult.Saved, firstResult);
        Assert.AreEqual(SaveResult.AlreadyExists, secondResult);
    }

    [TestMethod]
    public async Task SolicitudRepository_Should_LeaveNoTrackedEntries_When_SolicitudIsDuplicated()
    {
        //Arrange
        SolicitudDeIngresoPedido firstSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud();
        SolicitudDeIngresoPedido secondSolicitud = SolicitudDeIngresoPedidoTests.CreateSolicitud(
            id: Guid.Parse("22222222-2222-2222-2222-222222222222"));
        OutboxMessage outboxMessage = new(
            Destination: "cola-de-prueba", MessageId: firstSolicitud.Id.ToString(), Payload: "test");

        await using NucleoDbContext firstContext = new(Options());
        await using NucleoDbContext secondContext = new(Options());
        EfOutbox outbox = new(secondContext, TimeProvider.System);

        //Act
        await new SolicitudRepository(firstContext).SaveAsync(firstSolicitud, CancellationToken.None);
        outbox.Add(outboxMessage);
        await new SolicitudRepository(secondContext).SaveAsync(secondSolicitud, CancellationToken.None);

        //Assert
        Assert.IsEmpty(secondContext.ChangeTracker.Entries());
    }
}