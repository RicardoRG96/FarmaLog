using FarmaLog.Nucleo.Domain.Solicitudes;

namespace FarmaLog.Nucleo.Application.Tests.Doubles
{
    public static class SolicitudMother
    {
        public static SolicitudDeIngresoPedido CreateRecibida() =>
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
    }
}
