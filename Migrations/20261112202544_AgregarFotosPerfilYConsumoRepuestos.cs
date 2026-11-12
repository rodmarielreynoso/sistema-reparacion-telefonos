using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_reparacion_telefonos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarFotosPerfilYConsumoRepuestos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdReparacion",
                table: "MovimientosInventario",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FotoPerfilUrl",
                table: "Clientes",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdReparacion",
                table: "MovimientosInventario",
                column: "IdReparacion");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_Reparaciones_IdReparacion",
                table: "MovimientosInventario",
                column: "IdReparacion",
                principalTable: "Reparaciones",
                principalColumn: "IdReparacion",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_Reparaciones_IdReparacion",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_IdReparacion",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "IdReparacion",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "FotoPerfilUrl",
                table: "Clientes");
        }
    }
}
