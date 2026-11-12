using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Services
{
    public class DocumentoPdfService
    {
        private readonly IWebHostEnvironment _environment;

        public DocumentoPdfService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public byte[] CrearFactura(Factura factura)
        {
            var logo = LeerLogotipo(factura.LogotipoNegocioUrl);
            return Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(36);
                    page.DefaultTextStyle(style => style.FontSize(9));
                    page.Header().Element(container =>
                        Encabezado(container, factura.NombreNegocio,
                            factura.DireccionNegocio, factura.TelefonoNegocio,
                            factura.CorreoNegocio, factura.RncNegocio, logo,
                            "FACTURA", factura.NumeroFactura, factura.FechaEmision));
                    page.Content().PaddingVertical(18).Column(column =>
                    {
                        column.Spacing(10);
                        column.Item().Text($"Cliente: {factura.NombreCliente}").Bold();
                        column.Item().Text($"Dirección: {factura.DireccionCliente}");
                        column.Item().Text($"Teléfono: {factura.TelefonoCliente} · Correo: {factura.CorreoCliente}");
                        column.Item().Text($"Reparación: {factura.CodigoSeguimiento}");
                        column.Item().Text($"Dispositivo: {factura.MarcaDispositivo} {factura.ModeloDispositivo}");
                        column.Item().Text($"Descripción: {factura.DescripcionReparacion}");
                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(5);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                CeldaEncabezado(header.Cell(), "Descripción");
                                CeldaEncabezado(header.Cell(), "Cant.");
                                CeldaEncabezado(header.Cell(), "Precio");
                                CeldaEncabezado(header.Cell(), "Total");
                            });

                            foreach (var detalle in factura.Detalles)
                            {
                                table.Cell().Element(Celda).Text(detalle.Descripcion);
                                table.Cell().Element(Celda).AlignRight().Text(detalle.Cantidad.ToString());
                                table.Cell().Element(Celda).AlignRight().Text(Formatear(detalle.PrecioUnitario, factura.CodigoMoneda));
                                table.Cell().Element(Celda).AlignRight().Text(Formatear(detalle.Total, factura.CodigoMoneda));
                            }
                        });

                        column.Item().AlignRight().Column(totales =>
                        {
                            totales.Item().Text($"Subtotal: {Formatear(factura.Subtotal, factura.CodigoMoneda)}");
                            totales.Item().Text($"Descuento: {Formatear(factura.Descuento, factura.CodigoMoneda)}");
                            totales.Item().Text($"Impuesto ({factura.TasaImpuesto:N2}%): {Formatear(factura.Impuesto, factura.CodigoMoneda)}");
                            totales.Item().Text($"TOTAL: {Formatear(factura.Total, factura.CodigoMoneda)}").Bold().FontSize(12);
                            totales.Item().Text($"Pagado: {Formatear(factura.MontoPagado, factura.CodigoMoneda)}");
                            totales.Item().Text($"Saldo pendiente: {Formatear(factura.SaldoPendiente, factura.CodigoMoneda)}");
                            totales.Item().Text($"Estado del pago: {factura.EstadoPago}");
                        });

                        if (factura.Reparacion?.Pagos.Count > 0)
                        {
                            column.Item().PaddingTop(8).Text("Pagos recibidos").Bold();
                            foreach (var pago in factura.Reparacion.Pagos.OrderBy(p => p.FechaPago))
                            {
                                column.Item().Text(
                                    $"{pago.FechaPago:dd/MM/yyyy HH:mm} · {pago.FormaPago?.Nombre} · {Formatear(pago.Monto, factura.CodigoMoneda)}");
                            }
                        }
                    });
                    Pie(page.Footer());
                });
            }).GeneratePdf();
        }

        public byte[] CrearRecibo(ReciboPago recibo)
        {
            var logo = LeerLogotipo(recibo.LogotipoNegocioUrl);
            return Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(36);
                    page.DefaultTextStyle(style => style.FontSize(10));
                    page.Header().Element(container =>
                        Encabezado(container, recibo.NombreNegocio,
                            recibo.DireccionNegocio, recibo.TelefonoNegocio,
                            recibo.CorreoNegocio, recibo.RncNegocio, logo,
                            "RECIBO DE PAGO", recibo.NumeroRecibo, recibo.FechaEmision));
                    page.Content().PaddingVertical(24).Column(column =>
                    {
                        column.Spacing(12);
                        column.Item().Text($"Recibimos de: {recibo.NombreCliente}").Bold();
                        column.Item().Text($"Reparación: {recibo.CodigoSeguimiento}");
                        column.Item().Text($"Forma de pago: {recibo.FormaPago}");
                        column.Item().Text($"Factura: {recibo.NumeroFactura ?? "No emitida"}");
                        column.Item().Text($"Monto recibido: {Formatear(recibo.Monto, recibo.CodigoMoneda)}")
                            .Bold().FontSize(16);
                        column.Item().Text($"Saldo pendiente al emitir el recibo: {Formatear(recibo.SaldoPendiente, recibo.CodigoMoneda)}");
                        column.Item().Text($"Estado del pago: {recibo.EstadoPago}");
                    });
                    Pie(page.Footer());
                });
            }).GeneratePdf();
        }

        private static void Encabezado(
            IContainer container,
            string negocio,
            string direccion,
            string telefono,
            string correo,
            string rnc,
            byte[]? logo,
            string tipo,
            string numero,
            DateTime fecha)
        {
            container.Row(row =>
            {
                if (logo != null)
                {
                    row.ConstantItem(65).Height(55).Image(logo).FitArea();
                }

                row.RelativeItem().Column(column =>
                {
                    column.Item().Text(negocio).Bold().FontSize(16);
                    if (!string.IsNullOrWhiteSpace(direccion))
                    {
                        column.Item().Text(direccion);
                    }
                    column.Item().Text($"{telefono} · {correo}");
                    if (!string.IsNullOrWhiteSpace(rnc))
                    {
                        column.Item().Text($"RNC: {rnc}");
                    }
                });

                row.ConstantItem(150).AlignRight().Column(column =>
                {
                    column.Item().Text(tipo).Bold().FontSize(14);
                    column.Item().Text(numero);
                    column.Item().Text(fecha.ToString("dd/MM/yyyy HH:mm"));
                });
            });
        }

        private static IContainer Celda(IContainer container) =>
            container.BorderBottom(1)
                .BorderColor(Colors.Grey.Lighten2)
                .PaddingVertical(5)
                .PaddingHorizontal(3);

        private static void CeldaEncabezado(IContainer container, string text) =>
            container.Background(Colors.Grey.Lighten3)
                .Padding(5)
                .Text(text)
                .Bold();

        private static void Pie(IContainer container) =>
            container.AlignCenter()
                .Text(text =>
                {
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });

        private byte[]? LeerLogotipo(string? url)
        {
            const string prefix = "/uploads/negocio/";
            const string defaultLogo = "/images/logo-negocio.png";
            if (string.IsNullOrWhiteSpace(url))
            {
                url = defaultLogo;
            }

            string path;
            if (url.StartsWith(prefix, StringComparison.Ordinal))
            {
                var fileName = Path.GetFileName(url);
                path = Path.Combine(_environment.WebRootPath, "uploads", "negocio", fileName);
            }
            else if (url == defaultLogo)
            {
                path = Path.Combine(_environment.WebRootPath, "images", "logo-negocio.png");
            }
            else
            {
                return null;
            }

            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }

        private static string Formatear(decimal amount, string currency) =>
            $"{currency} {amount.ToString("N2", CultureInfo.InvariantCulture)}";
    }
}
