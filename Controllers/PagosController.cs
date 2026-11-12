using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize]
    public class PagosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public PagosController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        public async Task<IActionResult> Index()
        {
            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            IQueryable<Pago> consultaPagos = _context.Pagos;
            IQueryable<SolicitudPagoCliente> consultaSolicitudes =
                _context.SolicitudesPagoCliente;
            if (!esAdministrador)
            {
                consultaPagos = consultaPagos.Where(p =>
                    p.Reparacion != null &&
                    p.Reparacion.TecnicoResponsableId == userId &&
                    p.Reparacion.Dispositivo != null &&
                    p.Reparacion.Dispositivo.Cliente != null &&
                    p.Reparacion.Dispositivo.Cliente.TecnicoResponsableId == userId);
                consultaSolicitudes = consultaSolicitudes.Where(s =>
                    s.Reparacion != null &&
                    s.Reparacion.TecnicoResponsableId == userId &&
                    s.Reparacion.Dispositivo != null &&
                    s.Reparacion.Dispositivo.Cliente != null &&
                    s.Reparacion.Dispositivo.Cliente.TecnicoResponsableId == userId);
            }

            var pagos = await consultaPagos
                .AsNoTracking()
                .Include(p => p.Reparacion)
                    .ThenInclude(r => r!.Dispositivo)
                        .ThenInclude(d => d!.Cliente)
                .Include(p => p.FormaPago)
                .OrderByDescending(p => p.FechaPago)
                .ToListAsync();

            var solicitudes = await consultaSolicitudes
                .AsNoTracking()
                .Include(s => s.Reparacion)
                    .ThenInclude(r => r!.Dispositivo)
                        .ThenInclude(d => d!.Cliente)
                .Include(s => s.FormaPago)
                .OrderBy(s => s.Estado == "Pendiente" ? 0 : 1)
                .ThenByDescending(s => s.FechaSolicitud)
                .ToListAsync();

            return View(new GestionPagosViewModel
            {
                Pagos = pagos,
                Solicitudes = solicitudes
            });
        }

        public async Task<IActionResult> Historial(int id)
        {
            var esAdministrador = User.IsInRole("Administrador");
            var esTecnico = User.IsInRole("Tecnico") && !esAdministrador;
            var userId = _userManager.GetUserId(User);
            if (esTecnico && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Pagos)
                    .ThenInclude(p => p.FormaPago)
                .Include(r => r.Pagos)
                    .ThenInclude(p => p.Recibo)
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente)
                .Include(r => r.Factura)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    (!esTecnico ||
                        (r.TecnicoResponsableId == userId &&
                            r.Dispositivo != null &&
                            r.Dispositivo.Cliente != null &&
                            r.Dispositivo.Cliente.TecnicoResponsableId == userId)));

            if (reparacion == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Administrador") && !User.IsInRole("Tecnico"))
            {
                var clienteUserId = _userManager.GetUserId(User);
                if (clienteUserId == null ||
                    reparacion.Dispositivo?.Cliente?.IdentityUserId != clienteUserId)
                {
                    return Forbid();
                }
            }
            else if (esTecnico && reparacion.TecnicoResponsableId != userId)
            {
                return Forbid();
            }

            return View(reparacion);
        }

        [Authorize(Roles = "Cliente")]
        [HttpGet]
        public async Task<IActionResult> Solicitar(int id)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await ObtenerReparacionDelClienteAsync(id, userId);
            if (reparacion == null)
            {
                return NotFound();
            }

            var saldoDisponible = await ObtenerSaldoDisponibleParaSolicitudesAsync(reparacion);
            if (saldoDisponible <= 0)
            {
                TempData["MensajePago"] = "No hay saldo disponible para solicitar un pago.";
                return RedirectToAction(nameof(Historial), new { id });
            }

            var formasPago = await CargarFormasPagoDisponiblesAsync();
            if (formasPago.Count == 0)
            {
                TempData["MensajePago"] =
                    "No hay formas de pago activas disponibles en este momento.";
                return RedirectToAction(nameof(Historial), new { id });
            }

            return View(new SolicitudPagoViewModel
            {
                ReparacionId = reparacion.Id,
                CodigoSeguimiento = reparacion.CodigoSeguimiento,
                SaldoDisponible = saldoDisponible,
                CodigoMoneda = reparacion.Factura?.CodigoMoneda ?? "DOP",
                Monto = saldoDisponible
            });
        }

        [Authorize(Roles = "Cliente")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Solicitar(SolicitudPagoViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                await PrepararSolicitudConErroresAsync(model, userId);
                return View(model);
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var reparacion = await ObtenerReparacionDelClienteAsync(
                model.ReparacionId,
                userId);
            if (reparacion == null)
            {
                return NotFound();
            }

            var formaPago = await _context.FormasPago
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == model.FormaPagoId && f.Activa);
            if (formaPago == null)
            {
                ModelState.AddModelError(
                    nameof(model.FormaPagoId),
                    "Selecciona una forma de pago activa.");
                await transaction.RollbackAsync();
                await PrepararSolicitudConErroresAsync(model, userId);
                return View(model);
            }

            var saldoDisponible = await ObtenerSaldoDisponibleParaSolicitudesAsync(reparacion);
            if (await _context.SolicitudesPagoCliente.AnyAsync(s =>
                s.ReparacionId == reparacion.Id && s.Estado == "Pendiente"))
            {
                TempData["MensajePago"] =
                    "Ya existe una solicitud pendiente de revisión para esta reparación.";
                await transaction.RollbackAsync();
                return RedirectToAction(
                    nameof(Historial),
                    new { id = reparacion.Id });
            }

            if (model.Monto > saldoDisponible)
            {
                ModelState.AddModelError(
                    nameof(model.Monto),
                    $"El monto supera el saldo disponible ({saldoDisponible:N2}).");
                await transaction.RollbackAsync();
                model.SaldoDisponible = saldoDisponible;
                await CargarFormasPagoDisponiblesAsync();
                return View(model);
            }

            _context.SolicitudesPagoCliente.Add(new SolicitudPagoCliente
            {
                ReparacionId = reparacion.Id,
                FormaPagoId = formaPago.Id,
                ClienteUserId = userId,
                Monto = model.Monto,
                Referencia = model.Referencia?.Trim(),
                Estado = "Pendiente",
                FechaSolicitud = DateTime.Now
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["MensajePago"] =
                "La solicitud quedó pendiente de verificación. El saldo no se considera pagado todavía.";
            return RedirectToAction(nameof(Historial), new { id = reparacion.Id });
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevisarSolicitud(
            int id,
            bool aprobar,
            string? nota)
        {
            nota = nota?.Trim();
            if (nota?.Length > 500)
            {
                TempData["ErrorSolicitudPago"] = "La nota no puede superar 500 caracteres.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var solicitud = await _context.SolicitudesPagoCliente
                .Include(s => s.Reparacion)
                    .ThenInclude(r => r!.Factura)
                .Include(s => s.Reparacion)
                    .ThenInclude(r => r!.Pagos)
                .Include(s => s.Reparacion)
                    .ThenInclude(r => r!.Dispositivo)
                        .ThenInclude(d => d!.Cliente)
                .Include(s => s.FormaPago)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (solicitud == null)
            {
                return NotFound();
            }

            if (!PuedeGestionarReparacion(solicitud.Reparacion))
            {
                await transaction.RollbackAsync();
                return Forbid();
            }

            if (solicitud.Estado != "Pendiente" ||
                solicitud.Reparacion == null ||
                solicitud.FormaPago == null)
            {
                await transaction.RollbackAsync();
                return BadRequest("La solicitud ya fue revisada o está incompleta.");
            }

            if (aprobar)
            {
                var reparacion = solicitud.Reparacion;
                var totalPagado = await _context.Pagos
                    .Where(p => p.ReparacionId == reparacion.Id)
                    .SumAsync(p => (decimal?)p.Monto) ?? 0m;
                var otrasSolicitudesPendientes = await _context.SolicitudesPagoCliente
                    .Where(s => s.ReparacionId == reparacion.Id &&
                        s.Estado == "Pendiente" &&
                        s.Id != solicitud.Id)
                    .SumAsync(s => (decimal?)s.Monto) ?? 0m;
                var totalACobrar = reparacion.Factura?.Total ?? reparacion.Precio;
                var saldoDisponible =
                    Math.Max(totalACobrar - totalPagado - otrasSolicitudesPendientes, 0m);

                if (solicitud.Monto > saldoDisponible)
                {
                    await transaction.RollbackAsync();
                    TempData["ErrorSolicitudPago"] =
                        $"No se puede aprobar: el saldo disponible ahora es {saldoDisponible:N2}. Rechaza o ajusta la solicitud.";
                    return RedirectToAction(nameof(Index));
                }

                var pago = await CrearPagoYReciboAsync(
                    reparacion,
                    solicitud.FormaPago,
                    solicitud.Monto,
                    totalPagado);
                solicitud.PagoId = pago.Id;
                solicitud.Estado = "Aprobada";
            }
            else
            {
                solicitud.Estado = "Rechazada";
            }

            solicitud.FechaRevision = DateTime.Now;
            solicitud.TecnicoUserId = _userManager.GetUserId(User);
            solicitud.NotaRevision = nota;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["MensajeSolicitudPago"] = aprobar
                ? "Solicitud aprobada y pago registrado. Se generó su recibo."
                : "Solicitud rechazada; el saldo de la reparación no cambió.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        [HttpGet]
        public async Task<IActionResult> Registrar(int id)
        {
            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Pagos)
                .Include(r => r.Factura)
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    (esAdministrador ||
                        (r.TecnicoResponsableId == userId &&
                            r.Dispositivo != null &&
                            r.Dispositivo.Cliente != null &&
                            r.Dispositivo.Cliente.TecnicoResponsableId == userId)));

            if (reparacion == null)
            {
                return NotFound();
            }

            if (reparacion.SaldoPendiente <= 0)
            {
                TempData["MensajePago"] = "La reparación ya está pagada.";
                return RedirectToAction(nameof(Historial), new { id });
            }

            await PrepararFormularioAsync(reparacion);
            return View(new RegistroPagoViewModel());
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar(
            int id,
            RegistroPagoViewModel model)
        {
            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                return await MostrarFormularioConErroresAsync(id, model);
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var reparacion = await _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Factura)
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    (esAdministrador ||
                        (r.TecnicoResponsableId == userId &&
                            r.Dispositivo != null &&
                            r.Dispositivo.Cliente != null &&
                            r.Dispositivo.Cliente.TecnicoResponsableId == userId)));

            if (reparacion == null)
            {
                return NotFound();
            }

            var formaPago = await _context.FormasPago
                .AsNoTracking()
                .FirstOrDefaultAsync(f =>
                    f.Id == model.FormaPagoId && f.Activa);

            if (formaPago == null)
            {
                ModelState.AddModelError(
                    nameof(model.FormaPagoId),
                    "La forma de pago seleccionada no está disponible.");

                await transaction.RollbackAsync();
                return await MostrarFormularioConErroresAsync(id, model);
            }

            var totalPagado = await _context.Pagos
                .Where(p => p.ReparacionId == id)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
            var totalACobrar = reparacion.Factura?.Total ?? reparacion.Precio;
            var saldoPendiente = Math.Max(totalACobrar - totalPagado, 0m);

            if (saldoPendiente <= 0)
            {
                await transaction.RollbackAsync();
                TempData["MensajePago"] = "La reparación ya está pagada.";
                return RedirectToAction(nameof(Historial), new { id });
            }

            if (model.Monto > saldoPendiente)
            {
                ModelState.AddModelError(
                    nameof(model.Monto),
                    $"El pago no puede superar el saldo pendiente de {saldoPendiente:N2}.");

                await transaction.RollbackAsync();
                return await MostrarFormularioConErroresAsync(id, model);
            }

            var pago = await CrearPagoYReciboAsync(
                reparacion,
                formaPago,
                model.Monto,
                totalPagado);
            await transaction.CommitAsync();

            TempData["MensajePago"] = $"Pago registrado. Recibo REC-{pago.Id:D8} creado.";
            return RedirectToAction(nameof(Historial), new { id });
        }

        private async Task<IActionResult> MostrarFormularioConErroresAsync(
            int id,
            RegistroPagoViewModel model)
        {
            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Pagos)
                .Include(r => r.Factura)
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    (esAdministrador ||
                        (r.TecnicoResponsableId == userId &&
                            r.Dispositivo != null &&
                            r.Dispositivo.Cliente != null &&
                            r.Dispositivo.Cliente.TecnicoResponsableId == userId)));

            if (reparacion == null)
            {
                return NotFound();
            }

            await PrepararFormularioAsync(reparacion);
            return View(nameof(Registrar), model);
        }

        private bool PuedeGestionarReparacion(Reparacion? reparacion)
        {
            if (User.IsInRole("Administrador"))
            {
                return true;
            }

            var userId = _userManager.GetUserId(User);
            return User.IsInRole("Tecnico") &&
                userId != null &&
                reparacion?.TecnicoResponsableId == userId &&
                reparacion.Dispositivo?.Cliente?.TecnicoResponsableId == userId;
        }

        private async Task PrepararFormularioAsync(Reparacion reparacion)
        {
            ViewBag.Reparacion = reparacion;
            ViewBag.FormasPago = await _context.FormasPago
                .AsNoTracking()
                .Where(f => f.Activa)
                .OrderBy(f => f.Nombre)
                .ToListAsync();
        }

        private Task<Reparacion?> ObtenerReparacionDelClienteAsync(
            int id,
            string userId) =>
            _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Factura)
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Dispositivo != null &&
                    r.Dispositivo.Cliente != null &&
                    r.Dispositivo.Cliente.IdentityUserId == userId);

        private async Task<decimal> ObtenerSaldoDisponibleParaSolicitudesAsync(
            Reparacion reparacion)
        {
            var totalPagado = await _context.Pagos
                .Where(p => p.ReparacionId == reparacion.Id)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
            var totalSolicitadoPendiente = await _context.SolicitudesPagoCliente
                .Where(s => s.ReparacionId == reparacion.Id && s.Estado == "Pendiente")
                .SumAsync(s => (decimal?)s.Monto) ?? 0m;
            var totalACobrar = reparacion.Factura?.Total ?? reparacion.Precio;

            return Math.Max(
                totalACobrar - totalPagado - totalSolicitadoPendiente,
                0m);
        }

        private async Task PrepararSolicitudConErroresAsync(
            SolicitudPagoViewModel model,
            string userId)
        {
            var reparacion = await ObtenerReparacionDelClienteAsync(
                model.ReparacionId,
                userId);
            if (reparacion != null)
            {
                model.CodigoSeguimiento = reparacion.CodigoSeguimiento;
                model.SaldoDisponible =
                    await ObtenerSaldoDisponibleParaSolicitudesAsync(reparacion);
                model.CodigoMoneda = reparacion.Factura?.CodigoMoneda ?? "DOP";
            }

            await CargarFormasPagoDisponiblesAsync();
        }

        private async Task<List<FormaPago>> CargarFormasPagoDisponiblesAsync()
        {
            var formasPago = await _context.FormasPago
                .AsNoTracking()
                .Where(f => f.Activa)
                .OrderBy(f => f.Nombre)
                .ToListAsync();
            ViewBag.FormasPago = formasPago;
            return formasPago;
        }

        private async Task<Pago> CrearPagoYReciboAsync(
            Reparacion reparacion,
            FormaPago formaPago,
            decimal monto,
            decimal totalPagado)
        {
            var fechaPago = DateTime.Now;
            var pago = new Pago
            {
                ReparacionId = reparacion.Id,
                FormaPagoId = formaPago.Id,
                Monto = monto,
                FechaPago = fechaPago
            };
            _context.Pagos.Add(pago);
            await _context.SaveChangesAsync();

            var configuracion = await _context.ConfiguracionNegocio
                .AsNoTracking()
                .SingleAsync(c => c.Id == 1);
            var totalACobrar = reparacion.Factura?.Total ?? reparacion.Precio;
            var montoTotalPagado = totalPagado + pago.Monto;
            var saldoTrasPago = Math.Max(totalACobrar - montoTotalPagado, 0m);
            var estadoPago = totalACobrar > 0 && montoTotalPagado >= totalACobrar
                ? "Pagada"
                : "Parcialmente pagada";

            _context.RecibosPago.Add(new Models.ReciboPago
            {
                PagoId = pago.Id,
                NumeroRecibo = $"REC-{pago.Id:D8}",
                NumeroFactura = reparacion.Factura?.NumeroFactura,
                FechaEmision = fechaPago,
                NombreNegocio = configuracion.Nombre,
                DireccionNegocio = configuracion.Direccion,
                TelefonoNegocio = configuracion.Telefono,
                CorreoNegocio = configuracion.Correo,
                RncNegocio = configuracion.Rnc,
                LogotipoNegocioUrl = configuracion.LogotipoUrl ?? "/images/logo-negocio.png",
                NombreCliente = reparacion.Dispositivo?.Cliente?.Nombre ?? "Cliente",
                CorreoCliente = reparacion.Dispositivo?.Cliente?.Correo ?? string.Empty,
                CodigoSeguimiento = reparacion.CodigoSeguimiento,
                FormaPago = formaPago.Nombre,
                CodigoMoneda = configuracion.CodigoMoneda,
                Monto = pago.Monto,
                SaldoPendiente = saldoTrasPago,
                EstadoPago = estadoPago
            });
            await _context.SaveChangesAsync();

            return pago;
        }
    }
}
