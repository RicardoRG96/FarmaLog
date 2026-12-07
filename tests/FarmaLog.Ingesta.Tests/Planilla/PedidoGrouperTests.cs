using FarmaLog.Ingesta.Planilla;

namespace FarmaLog.Ingesta.Tests.Planilla
{
    [TestClass]
    public class PedidoGrouperTests
    {
        [TestMethod]
        public void PedidoGrouper_Should_GroupRowsSharingDeliveryNumber()
        {
            //Arrange
            PlanillaRow[] rows =
            [
                PlanillaRows.One(rowNumber: 2, delivery: "DEL-1", sku: "SKU-A"),
                PlanillaRows.One(rowNumber: 3, delivery: "DEL-2", sku: "SKU-B"),
                PlanillaRows.One(rowNumber: 4, delivery: "DEL-1", sku: "SKU-C"),
            ];

            //Act
            IReadOnlyList<PedidoGroup> pedidos = PedidoGrouper.Group(rows);

            //Assert
            Assert.HasCount(2, pedidos);
            Assert.HasCount(2, pedidos.Single(p => p.NumeroDelivery == "DEL-1").Rows);
        }

        [TestMethod]
        public void PedidoGrouper_Should_PreserveFirstAppearanceOrder()
        {
            //Arrange
            PlanillaRow[] rows =
            [
                PlanillaRows.One(rowNumber: 2, delivery: "DEL-9"),
                PlanillaRows.One(rowNumber: 3, delivery: "DEL-1"),
                PlanillaRows.One(rowNumber: 4, delivery: "DEL-9"),
            ];

            //Act
            IReadOnlyList<PedidoGroup> pedidos = PedidoGrouper.Group(rows);

            //Assert
            CollectionAssert.AreEqual(
                new[] { "DEL-9", "DEL-1" },
                pedidos.Select(p => p.NumeroDelivery).ToArray(),
                "El orden de los errores en pantalla debe seguir al archivo, no al alfabeto.");
        }
    }
}
