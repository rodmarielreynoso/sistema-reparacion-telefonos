using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_reparacion_telefonos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarComprobantesTransferenciaYActualizarFormasPago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ComprobanteArchivo",
                table: "SolicitudesPagoCliente",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ComprobanteArchivo",
                table: "Pagos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "FormasPago",
                keyColumn: "IdFormaPago",
                keyValue: 3,
                column: "Nombre",
                value: "Tarjeta de crédito o débito");

            migrationBuilder.UpdateData(
                table: "FormasPago",
                keyColumn: "IdFormaPago",
                keyValue: 4,
                column: "Activa",
                value: false);

            migrationBuilder.UpdateData(
                table: "FormasPago",
                keyColumn: "IdFormaPago",
                keyValue: 5,
                column: "Activa",
                value: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ComprobanteArchivo",
                table: "SolicitudesPagoCliente");

            migrationBuilder.DropColumn(
                name: "ComprobanteArchivo",
                table: "Pagos");

            migrationBuilder.UpdateData(
                table: "FormasPago",
                keyColumn: "IdFormaPago",
                keyValue: 3,
                column: "Nombre",
                value: "Tarjeta de débito");

            migrationBuilder.UpdateData(
                table: "FormasPago",
                keyColumn: "IdFormaPago",
                keyValue: 4,
                column: "Activa",
                value: true);

            migrationBuilder.UpdateData(
                table: "FormasPago",
                keyColumn: "IdFormaPago",
                keyValue: 5,
                column: "Activa",
                value: true);
        }
    }
}
