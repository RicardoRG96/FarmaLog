using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FarmaLog.Nucleo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AgregarNumeroPedidoD365 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NumeroPedidoD365",
                table: "Solicitudes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NumeroPedidoD365",
                table: "Solicitudes");
        }
    }
}
