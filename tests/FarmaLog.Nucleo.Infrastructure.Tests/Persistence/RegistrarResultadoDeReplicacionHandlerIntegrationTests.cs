using FarmaLog.Nucleo.Application.UseCases.RegistrarResultadoDeReplicacion;
using FarmaLog.Nucleo.Domain.Solicitudes;
using FarmaLog.Nucleo.Infrastructure.DependencyInjection;
using FarmaLog.Nucleo.Infrastructure.Messaging;
using FarmaLog.Nucleo.Infrastructure.Persistence;
using FarmaLog.Nucleo.Infrastructure.Tests.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using static FarmaLog.Nucleo.Infrastructure.Tests.Persistence.SqlServerTestDatabase;

namespace FarmaLog.Nucleo.Infrastructure.Tests.Persistence
{
    [TestClass]
    [DoNotParallelize]
    public class RegistrarResultadoDeReplicacionHandlerIntegrationTests
    {
        private static ServiceProvider CreateProvider()
        {
            FakeTimeProvider time = new(new DateTimeOffset(2026, 10, 16, 15, 0, 0, TimeSpan.Zero));

            ServiceCollection services = new();

            services.AddSingleton<TimeProvider>(time);
            services.AddLogging();
            services.AddSingleton<IOutboxMessageSender>(new OutboxMessageSenderSpy());
            services.AddNucleo(ConnectionString);

            return services.BuildServiceProvider(
                new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static SolicitudDeIngresoPedido CreateSolicitud() =>
            SolicitudDeIngresoPedido.Create(
                id: Guid.Parse("22222222-2222-2222-2222-222222222222"),
                codigoLaboratorio: CodigoLaboratorio.Create("53"),
                cuentaCliente: CuentaCliente.Create("53-0778903451"),
                direccionDespacho: DireccionDespacho.Create("53-778903451D1"),
                tipoOrdenVenta: TipoOrdenVenta.Create("53F1"),
                esCenabast: false,
                documentoVentaCenabast: null,
                lineas: new[] { LineaSolicitud.Create("SKU-1", 10, "DISPONIBLE", null) },
                observacion: null,
                fechaEntrega: null,
                hoy: new DateOnly(2026, 8, 1),
                numeroDelivery: NumeroDelivery.Create("123456789"),
                ordenCompra: null,
                urgencia: false);

        [TestInitialize]
        public void Initialize() => Reset();

        [TestMethod]
        public async Task RegistrarResultadoDeReplicacionHandler_Should_PersistTheAceptacion_When_ResolvedFromTheContainer()
        {
            //Arrange
            SolicitudDeIngresoPedido solicitud = CreateSolicitud();

            await using (NucleoDbContext seedingContext = new(Options()))
            {
                seedingContext.Add(solicitud);
                await seedingContext.SaveChangesAsync();
            }

            using ServiceProvider serviceProvider = CreateProvider();
            await using AsyncServiceScope scope = serviceProvider.CreateAsyncScope();

            RegistrarResultadoDeReplicacionHandler handler =
                scope.ServiceProvider.GetRequiredService<RegistrarResultadoDeReplicacionHandler>();

            RegistrarResultadoDeReplicacionCommand command = new(
                solicitud.Id, new ResultadoReplicacion.Aceptada("PV-0000000001"));

            //Act
            RegistrarResultadoDeReplicacionOutcome outcome =
                await handler.HandleAsync(command, CancellationToken.None);

            //Assert
            Assert.AreEqual(RegistrarResultadoDeReplicacionOutcome.Registered, outcome);

            await using NucleoDbContext readingContext = new(Options());
            SolicitudDeIngresoPedido persisted = readingContext.Set<SolicitudDeIngresoPedido>().Single();

            Assert.AreEqual(EstadoSolicitud.Aceptada, persisted.Estado);
            Assert.AreEqual("PV-0000000001", persisted.NumeroPedidoD365);
        }
    }
}
