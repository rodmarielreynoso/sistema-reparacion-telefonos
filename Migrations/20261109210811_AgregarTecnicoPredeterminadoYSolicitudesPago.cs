using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_reparacion_telefonos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTecnicoPredeterminadoYSolicitudesPago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdTecnicoResponsable",
                table: "Clientes",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SolicitudesPagoCliente",
                columns: table => new
                {
                    IdSolicitudPagoCliente = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdReparacion = table.Column<int>(type: "int", nullable: false),
                    IdFormaPago = table.Column<int>(type: "int", nullable: false),
                    IdPago = table.Column<int>(type: "int", nullable: true),
                    ClienteUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TecnicoUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NotaRevision = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaSolicitud = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaRevision = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesPagoCliente", x => x.IdSolicitudPagoCliente);
                    table.ForeignKey(
                        name: "FK_SolicitudesPagoCliente_AspNetUsers_ClienteUserId",
                        column: x => x.ClienteUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesPagoCliente_AspNetUsers_TecnicoUserId",
                        column: x => x.TecnicoUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_SolicitudesPagoCliente_FormasPago_IdFormaPago",
                        column: x => x.IdFormaPago,
                        principalTable: "FormasPago",
                        principalColumn: "IdFormaPago",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesPagoCliente_Pagos_IdPago",
                        column: x => x.IdPago,
                        principalTable: "Pagos",
                        principalColumn: "IdPago",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesPagoCliente_Reparaciones_IdReparacion",
                        column: x => x.IdReparacion,
                        principalTable: "Reparaciones",
                        principalColumn: "IdReparacion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_IdTecnicoResponsable",
                table: "Clientes",
                column: "IdTecnicoResponsable");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesPagoCliente_ClienteUserId",
                table: "SolicitudesPagoCliente",
                column: "ClienteUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesPagoCliente_IdFormaPago",
                table: "SolicitudesPagoCliente",
                column: "IdFormaPago");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesPagoCliente_IdPago",
                table: "SolicitudesPagoCliente",
                column: "IdPago",
                unique: true,
                filter: "[IdPago] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesPagoCliente_IdReparacion_Estado",
                table: "SolicitudesPagoCliente",
                columns: new[] { "IdReparacion", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesPagoCliente_TecnicoUserId",
                table: "SolicitudesPagoCliente",
                column: "TecnicoUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clientes_AspNetUsers_IdTecnicoResponsable",
                table: "Clientes",
                column: "IdTecnicoResponsable",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clientes_AspNetUsers_IdTecnicoResponsable",
                table: "Clientes");

            migrationBuilder.DropTable(
                name: "SolicitudesPagoCliente");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_IdTecnicoResponsable",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "IdTecnicoResponsable",
                table: "Clientes");
        }
    }
}
