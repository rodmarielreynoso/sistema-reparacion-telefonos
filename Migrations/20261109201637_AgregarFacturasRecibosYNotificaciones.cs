using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_reparacion_telefonos.Migrations
{
    /// <inheritdoc />
    public partial class AgregarFacturasRecibosYNotificaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoMoneda",
                table: "ConfiguracionNegocio",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "DOP");

            migrationBuilder.CreateTable(
                name: "Facturas",
                columns: table => new
                {
                    IdFactura = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdReparacion = table.Column<int>(type: "int", nullable: false),
                    NumeroFactura = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FechaEmision = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NombreNegocio = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DireccionNegocio = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TelefonoNegocio = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CorreoNegocio = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RncNegocio = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LogotipoNegocioUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NombreCliente = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DireccionCliente = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TelefonoCliente = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CorreoCliente = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MarcaDispositivo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ModeloDispositivo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CodigoSeguimiento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DescripcionReparacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CodigoMoneda = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "DOP"),
                    ManoObra = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TasaImpuesto = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Impuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Facturas", x => x.IdFactura);
                    table.ForeignKey(
                        name: "FK_Facturas_Reparaciones_IdReparacion",
                        column: x => x.IdReparacion,
                        principalTable: "Reparaciones",
                        principalColumn: "IdReparacion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificacionesReparacion",
                columns: table => new
                {
                    IdNotificacionReparacion = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdReparacion = table.Column<int>(type: "int", nullable: false),
                    Asunto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Destinatario = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    EstadoEnvio = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ErrorEnvio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificacionesReparacion", x => x.IdNotificacionReparacion);
                    table.ForeignKey(
                        name: "FK_NotificacionesReparacion_Reparaciones_IdReparacion",
                        column: x => x.IdReparacion,
                        principalTable: "Reparaciones",
                        principalColumn: "IdReparacion",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecibosPago",
                columns: table => new
                {
                    IdReciboPago = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPago = table.Column<int>(type: "int", nullable: false),
                    NumeroRecibo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NumeroFactura = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FechaEmision = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NombreNegocio = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DireccionNegocio = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TelefonoNegocio = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CorreoNegocio = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RncNegocio = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    LogotipoNegocioUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    NombreCliente = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CorreoCliente = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CodigoSeguimiento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FormaPago = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CodigoMoneda = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EstadoPago = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecibosPago", x => x.IdReciboPago);
                    table.ForeignKey(
                        name: "FK_RecibosPago_Pagos_IdPago",
                        column: x => x.IdPago,
                        principalTable: "Pagos",
                        principalColumn: "IdPago",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DetallesFactura",
                columns: table => new
                {
                    IdDetalleFactura = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdFactura = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DetallesFactura", x => x.IdDetalleFactura);
                    table.ForeignKey(
                        name: "FK_DetallesFactura_Facturas_IdFactura",
                        column: x => x.IdFactura,
                        principalTable: "Facturas",
                        principalColumn: "IdFactura",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "ConfiguracionNegocio",
                keyColumn: "IdConfiguracionNegocio",
                keyValue: 1,
                column: "CodigoMoneda",
                value: "DOP");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesFactura_IdFactura",
                table: "DetallesFactura",
                column: "IdFactura");

            migrationBuilder.CreateIndex(
                name: "IX_Facturas_IdReparacion",
                table: "Facturas",
                column: "IdReparacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Facturas_NumeroFactura",
                table: "Facturas",
                column: "NumeroFactura",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificacionesReparacion_IdReparacion",
                table: "NotificacionesReparacion",
                column: "IdReparacion");

            migrationBuilder.CreateIndex(
                name: "IX_RecibosPago_IdPago",
                table: "RecibosPago",
                column: "IdPago",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecibosPago_NumeroRecibo",
                table: "RecibosPago",
                column: "NumeroRecibo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DetallesFactura");

            migrationBuilder.DropTable(
                name: "NotificacionesReparacion");

            migrationBuilder.DropTable(
                name: "RecibosPago");

            migrationBuilder.DropTable(
                name: "Facturas");

            migrationBuilder.DropColumn(
                name: "CodigoMoneda",
                table: "ConfiguracionNegocio");
        }
    }
}
