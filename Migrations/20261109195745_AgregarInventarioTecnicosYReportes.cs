using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_reparacion_telefonos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarInventarioTecnicosYReportes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdTecnicoResponsable",
                table: "Reparaciones",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConfiguracionNegocio",
                columns: table => new
                {
                    IdConfiguracionNegocio = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Rnc = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LogotipoUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    PrefijoFactura = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    ProximaFactura = table.Column<long>(type: "bigint", nullable: false),
                    PorcentajeImpuesto = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionNegocio", x => x.IdConfiguracionNegocio);
                });

            migrationBuilder.CreateTable(
                name: "HistorialReparaciones",
                columns: table => new
                {
                    IdHistorialReparacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdReparacion = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nota = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TecnicoUserId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialReparaciones", x => x.IdHistorialReparacion);
                    table.ForeignKey(
                        name: "FK_HistorialReparaciones_AspNetUsers_TecnicoUserId",
                        column: x => x.TecnicoUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_HistorialReparaciones_Reparaciones_IdReparacion",
                        column: x => x.IdReparacion,
                        principalTable: "Reparaciones",
                        principalColumn: "IdReparacion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Repuestos",
                columns: table => new
                {
                    IdRepuesto = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PrecioCompra = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PrecioVenta = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CantidadDisponible = table.Column<int>(type: "int", nullable: false),
                    StockMinimo = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Repuestos", x => x.IdRepuesto);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosInventario",
                columns: table => new
                {
                    IdMovimientoInventario = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRepuesto = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Nota = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    TecnicoUserId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosInventario", x => x.IdMovimientoInventario);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_AspNetUsers_TecnicoUserId",
                        column: x => x.TecnicoUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Repuestos_IdRepuesto",
                        column: x => x.IdRepuesto,
                        principalTable: "Repuestos",
                        principalColumn: "IdRepuesto",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReparacionesRepuestos",
                columns: table => new
                {
                    IdReparacionRepuesto = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdReparacion = table.Column<int>(type: "int", nullable: false),
                    IdRepuesto = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaUso = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TecnicoUserId = table.Column<string>(type: "nvarchar(450)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReparacionesRepuestos", x => x.IdReparacionRepuesto);
                    table.ForeignKey(
                        name: "FK_ReparacionesRepuestos_AspNetUsers_TecnicoUserId",
                        column: x => x.TecnicoUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ReparacionesRepuestos_Reparaciones_IdReparacion",
                        column: x => x.IdReparacion,
                        principalTable: "Reparaciones",
                        principalColumn: "IdReparacion",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReparacionesRepuestos_Repuestos_IdRepuesto",
                        column: x => x.IdRepuesto,
                        principalTable: "Repuestos",
                        principalColumn: "IdRepuesto",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ConfiguracionNegocio",
                columns: new[] { "IdConfiguracionNegocio", "Correo", "Direccion", "LogotipoUrl", "Nombre", "PorcentajeImpuesto", "PrefijoFactura", "ProximaFactura", "Rnc", "Telefono" },
                values: new object[] { 1, "", "", null, "R&H Reparaciones", 0m, "FAC", 1L, "", "" });

            migrationBuilder.CreateIndex(
                name: "IX_Reparaciones_IdTecnicoResponsable",
                table: "Reparaciones",
                column: "IdTecnicoResponsable");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialReparaciones_IdReparacion",
                table: "HistorialReparaciones",
                column: "IdReparacion");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialReparaciones_TecnicoUserId",
                table: "HistorialReparaciones",
                column: "TecnicoUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_IdRepuesto",
                table: "MovimientosInventario",
                column: "IdRepuesto");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_TecnicoUserId",
                table: "MovimientosInventario",
                column: "TecnicoUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReparacionesRepuestos_IdReparacion",
                table: "ReparacionesRepuestos",
                column: "IdReparacion");

            migrationBuilder.CreateIndex(
                name: "IX_ReparacionesRepuestos_IdRepuesto",
                table: "ReparacionesRepuestos",
                column: "IdRepuesto");

            migrationBuilder.CreateIndex(
                name: "IX_ReparacionesRepuestos_TecnicoUserId",
                table: "ReparacionesRepuestos",
                column: "TecnicoUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Repuestos_Codigo",
                table: "Repuestos",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Reparaciones_AspNetUsers_IdTecnicoResponsable",
                table: "Reparaciones",
                column: "IdTecnicoResponsable",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reparaciones_AspNetUsers_IdTecnicoResponsable",
                table: "Reparaciones");

            migrationBuilder.DropTable(
                name: "ConfiguracionNegocio");

            migrationBuilder.DropTable(
                name: "HistorialReparaciones");

            migrationBuilder.DropTable(
                name: "MovimientosInventario");

            migrationBuilder.DropTable(
                name: "ReparacionesRepuestos");

            migrationBuilder.DropTable(
                name: "Repuestos");

            migrationBuilder.DropIndex(
                name: "IX_Reparaciones_IdTecnicoResponsable",
                table: "Reparaciones");

            migrationBuilder.DropColumn(
                name: "IdTecnicoResponsable",
                table: "Reparaciones");
        }
    }
}
