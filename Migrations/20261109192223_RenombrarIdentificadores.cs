using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_reparacion_telefonos.Migrations
{
    /// <inheritdoc />
    public partial class RenombrarIdentificadores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Dispositivos_Clientes_ClienteId",
                table: "Dispositivos");

            migrationBuilder.DropForeignKey(
                name: "FK_Reparaciones_Dispositivos_DispositivoId",
                table: "Reparaciones");

            migrationBuilder.RenameColumn(
                name: "DispositivoId",
                table: "Reparaciones",
                newName: "IdDispositivo");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Reparaciones",
                newName: "IdReparacion");

            migrationBuilder.RenameIndex(
                name: "IX_Reparaciones_DispositivoId",
                table: "Reparaciones",
                newName: "IX_Reparaciones_IdDispositivo");

            migrationBuilder.RenameColumn(
                name: "ClienteId",
                table: "Dispositivos",
                newName: "IdCliente");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Dispositivos",
                newName: "IdDispositivo");

            migrationBuilder.RenameIndex(
                name: "IX_Dispositivos_ClienteId",
                table: "Dispositivos",
                newName: "IX_Dispositivos_IdCliente");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Clientes",
                newName: "IdCliente");

            migrationBuilder.AddForeignKey(
                name: "FK_Dispositivos_Clientes_IdCliente",
                table: "Dispositivos",
                column: "IdCliente",
                principalTable: "Clientes",
                principalColumn: "IdCliente",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Reparaciones_Dispositivos_IdDispositivo",
                table: "Reparaciones",
                column: "IdDispositivo",
                principalTable: "Dispositivos",
                principalColumn: "IdDispositivo",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Dispositivos_Clientes_IdCliente",
                table: "Dispositivos");

            migrationBuilder.DropForeignKey(
                name: "FK_Reparaciones_Dispositivos_IdDispositivo",
                table: "Reparaciones");

            migrationBuilder.RenameColumn(
                name: "IdDispositivo",
                table: "Reparaciones",
                newName: "DispositivoId");

            migrationBuilder.RenameColumn(
                name: "IdReparacion",
                table: "Reparaciones",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_Reparaciones_IdDispositivo",
                table: "Reparaciones",
                newName: "IX_Reparaciones_DispositivoId");

            migrationBuilder.RenameColumn(
                name: "IdCliente",
                table: "Dispositivos",
                newName: "ClienteId");

            migrationBuilder.RenameColumn(
                name: "IdDispositivo",
                table: "Dispositivos",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "IX_Dispositivos_IdCliente",
                table: "Dispositivos",
                newName: "IX_Dispositivos_ClienteId");

            migrationBuilder.RenameColumn(
                name: "IdCliente",
                table: "Clientes",
                newName: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Dispositivos_Clientes_ClienteId",
                table: "Dispositivos",
                column: "ClienteId",
                principalTable: "Clientes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Reparaciones_Dispositivos_DispositivoId",
                table: "Reparaciones",
                column: "DispositivoId",
                principalTable: "Dispositivos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
