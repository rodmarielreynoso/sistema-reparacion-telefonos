using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;
using sistema_reparacion_telefonos.Services;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize]
    public class FacturasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly DocumentoPdfService _pdfService;

        public FacturasController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            DocumentoPdfService pdfService)
        {
            _context = context;
            _userManager = userManager;
            _pdfService = pdfService;
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        [HttpGet]
        public async Task<IActionResult> Generar(int id)
        {
            var facturaExistente = await _context.Facturas
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.ReparacionId == id);
            if (facturaExistente != null)
            {
                return RedirectToAction(nameof(Detalles), new { id = facturaExistente.Id });
            }

            var reparacion = await ObtenerReparacionParaFacturaAsync(id);
            if (reparacion == null)
            {
                return NotFound();
            }

            var configuracion = await _context.ConfiguracionNegocio
                .AsNoTracking()
                .SingleAsync(c => c.Id == 1);
            ViewBag.Configuracion = configuracion;
            return View(CrearVistaPrevia(reparacion, configuracion, 0m));
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generar(GenerarFacturaViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return await MostrarVistaPreviaConErroresAsync(model);
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var existente = await _context.Facturas
                .FirstOrDefaultAsync(f => f.ReparacionId == model.ReparacionId);
            if (existente != null)
            {
                await transaction.RollbackAsync();
                return RedirectToAction(nameof(Detalles), new { id = existente.Id });
            }

            var reparacion = await ObtenerReparacionParaFacturaAsync(model.ReparacionId);
            if (reparacion == null)
            {
                return NotFound();
            }

            var configuracion = await _context.ConfiguracionNegocio
                .FirstAsync(c => c.Id == 1);
            var vistaPrevia = CrearVistaPrevia(reparacion, configuracion, model.Descuento);

            if (model.Descuento > vistaPrevia.Subtotal)
            {
                ModelState.AddModelError(
                    nameof(model.Descuento),
                    "El descuento no puede superar el subtotal.");
            }

            var montoPagado = await _context.Pagos
                .Where(p => p.ReparacionId == model.ReparacionId)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;

            if (vistaPrevia.Total < montoPagado)
            {
                ModelState.AddModelError(
                    nameof(model.Descuento),
                    $"El total de la factura no puede ser menor que lo ya pagado ({montoPagado:N2}).");
            }

            if (!ModelState.IsValid)
            {
                await transaction.RollbackAsync();
                return await MostrarVistaPreviaConErroresAsync(model);
            }

            if (configuracion.ProximaFactura == long.MaxValue)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError(string.Empty, "Se agotó la numeración de facturas.");
                return await MostrarVistaPreviaConErroresAsync(model);
            }

            var fecha = DateTime.Now;
            var numero = $"{configuracion.PrefijoFactura}-{configuracion.ProximaFactura:D8}";
            configuracion.ProximaFactura++;

            var factura = new Factura
            {
                ReparacionId = reparacion.Id,
                NumeroFactura = numero,
                FechaEmision = fecha,
                NombreNegocio = configuracion.Nombre,
                DireccionNegocio = configuracion.Direccion,
                TelefonoNegocio = configuracion.Telefono,
                CorreoNegocio = configuracion.Correo,
                RncNegocio = configuracion.Rnc,
                LogotipoNegocioUrl = configuracion.LogotipoUrl ?? "/images/logo-negocio.png",
                NombreCliente = reparacion.Dispositivo?.Cliente?.Nombre ?? "Cliente",
                DireccionCliente = reparacion.Dispositivo?.Cliente?.Direccion ?? string.Empty,
                TelefonoCliente = reparacion.Dispositivo?.Cliente?.Telefono ?? string.Empty,
                CorreoCliente = reparacion.Dispositivo?.Cliente?.Correo ?? string.Empty,
                MarcaDispositivo = reparacion.Dispositivo?.Marca ?? string.Empty,
                ModeloDispositivo = reparacion.Dispositivo?.Modelo ?? string.Empty,
                CodigoSeguimiento = reparacion.CodigoSeguimiento,
                DescripcionReparacion = $"{reparacion.Problema} {reparacion.Diagnostico}".Trim(),
                CodigoMoneda = configuracion.CodigoMoneda,
                ManoObra = vistaPrevia.ManoObra,
                Subtotal = vistaPrevia.Subtotal,
                Descuento = vistaPrevia.Descuento,
                TasaImpuesto = vistaPrevia.TasaImpuesto,
                Impuesto = vistaPrevia.Impuesto,
                Total = vistaPrevia.Total
            };

            if (vistaPrevia.ManoObra > 0)
            {
                factura.Detalles.Add(new DetalleFactura
                {
                    Descripcion = "Mano de obra y servicio",
                    Cantidad = 1,
                    PrecioUnitario = vistaPrevia.ManoObra,
                    Total = vistaPrevia.ManoObra
                });
            }

            foreach (var uso in reparacion.Repuestos)
            {
                factura.Detalles.Add(new DetalleFactura
                {
                    Descripcion = uso.Repuesto?.Nombre ?? "Repuesto",
                    Cantidad = uso.Cantidad,
                    PrecioUnitario = uso.PrecioUnitario,
                    Total = uso.Cantidad * uso.PrecioUnitario
                });
            }

            _context.Facturas.Add(factura);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RedirectToAction(nameof(Detalles), new { id = factura.Id });
        }

        public async Task<IActionResult> Detalles(int id)
        {
            var factura = await ObtenerFacturaAsync(id);
            if (factura == null)
            {
                return NotFound();
            }

            if (!await PuedeVerReparacionAsync(factura.Reparacion))
            {
                return Forbid();
            }

            return View(factura);
        }

        public async Task<IActionResult> Pdf(int id)
        {
            var factura = await ObtenerFacturaAsync(id);
            if (factura == null)
            {
                return NotFound();
            }

            if (!await PuedeVerReparacionAsync(factura.Reparacion))
            {
                return Forbid();
            }

            var pdf = _pdfService.CrearFactura(factura);
            return File(pdf, "application/pdf", $"Factura-{factura.NumeroFactura}.pdf");
        }

        private async Task<Factura?> ObtenerFacturaAsync(int id)
        {
            return await _context.Facturas
                .AsNoTracking()
                .Include(f => f.Detalles)
                .Include(f => f.Reparacion)
                    .ThenInclude(r => r!.Pagos)
                        .ThenInclude(p => p.FormaPago)
                .Include(f => f.Reparacion)
                    .ThenInclude(r => r!.Dispositivo)
                        .ThenInclude(d => d!.Cliente)
                .FirstOrDefaultAsync(f => f.Id == id);
        }

        private Task<Reparacion?> ObtenerReparacionParaFacturaAsync(int id) =>
            _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente)
                .Include(r => r.Pagos)
                .Include(r => r.Repuestos)
                    .ThenInclude(rr => rr.Repuesto)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    (User.IsInRole("Administrador") ||
                        (User.IsInRole("Tecnico") &&
                            r.TecnicoResponsableId == _userManager.GetUserId(User) &&
                            r.Dispositivo != null &&
                            r.Dispositivo.Cliente != null &&
                            r.Dispositivo.Cliente.TecnicoResponsableId ==
                                _userManager.GetUserId(User))));

        private async Task<IActionResult> MostrarVistaPreviaConErroresAsync(
            GenerarFacturaViewModel model)
        {
            var reparacion = await ObtenerReparacionParaFacturaAsync(model.ReparacionId);
            if (reparacion == null)
            {
                return NotFound();
            }

            var configuracion = await _context.ConfiguracionNegocio
                .AsNoTracking()
                .SingleAsync(c => c.Id == 1);
            var preview = CrearVistaPrevia(reparacion, configuracion, model.Descuento);
            ViewBag.Configuracion = configuracion;
            return View(nameof(Generar), preview);
        }

        private static GenerarFacturaViewModel CrearVistaPrevia(
            Reparacion reparacion,
            ConfiguracionNegocio configuracion,
            decimal descuento)
        {
            var partes = reparacion.Repuestos
                .Select(uso => new DetalleFacturaPreviewViewModel
                {
                    Descripcion = uso.Repuesto?.Nombre ?? "Repuesto",
                    Cantidad = uso.Cantidad,
                    PrecioUnitario = uso.PrecioUnitario,
                    Total = uso.Cantidad * uso.PrecioUnitario
                })
                .ToList();
            var totalPartes = partes.Sum(p => p.Total);
            var subtotal = reparacion.Precio;
            var manoObra = Math.Max(subtotal - totalPartes, 0m);
            var baseImponible = Math.Max(subtotal - descuento, 0m);
            var impuesto = decimal.Round(
                baseImponible * configuracion.PorcentajeImpuesto / 100m,
                2,
                MidpointRounding.AwayFromZero);
            var total = baseImponible + impuesto;
            var montoPagado = reparacion.Pagos.Sum(p => p.Monto);

            if (manoObra > 0)
            {
                partes.Insert(0, new DetalleFacturaPreviewViewModel
                {
                    Descripcion = "Mano de obra y servicio",
                    Cantidad = 1,
                    PrecioUnitario = manoObra,
                    Total = manoObra
                });
            }

            return new GenerarFacturaViewModel
            {
                ReparacionId = reparacion.Id,
                Descuento = descuento,
                CodigoSeguimiento = reparacion.CodigoSeguimiento,
                NombreCliente = reparacion.Dispositivo?.Cliente?.Nombre ?? "Cliente",
                TelefonoCliente = reparacion.Dispositivo?.Cliente?.Telefono ?? string.Empty,
                CorreoCliente = reparacion.Dispositivo?.Cliente?.Correo ?? string.Empty,
                DireccionCliente = reparacion.Dispositivo?.Cliente?.Direccion ?? string.Empty,
                MarcaDispositivo = reparacion.Dispositivo?.Marca ?? string.Empty,
                ModeloDispositivo = reparacion.Dispositivo?.Modelo ?? string.Empty,
                DescripcionReparacion = $"{reparacion.Problema} {reparacion.Diagnostico}".Trim(),
                ManoObra = manoObra,
                Subtotal = subtotal,
                TasaImpuesto = configuracion.PorcentajeImpuesto,
                Impuesto = impuesto,
                Total = total,
                MontoPagado = montoPagado,
                SaldoPendiente = Math.Max(total - montoPagado, 0m),
                CodigoMoneda = configuracion.CodigoMoneda,
                Detalles = partes
            };
        }

        private async Task<bool> PuedeVerReparacionAsync(Reparacion? reparacion)
        {
            if (reparacion == null)
            {
                return false;
            }

            if (User.IsInRole("Administrador"))
            {
                return true;
            }

            var userId = _userManager.GetUserId(User);
            if (User.IsInRole("Tecnico"))
            {
                return userId != null &&
                    reparacion.TecnicoResponsableId == userId &&
                    reparacion.Dispositivo?.Cliente?.TecnicoResponsableId == userId;
            }

            return userId != null &&
                reparacion.Dispositivo?.Cliente?.IdentityUserId == userId;
        }
    }
}
