using System.Data;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Administrador,Tecnico")]
    public class ReparacionesController : Controller
    {
        private static readonly HashSet<string> EstadosPermitidos =
            new(StringComparer.Ordinal)
            {
                "Recibido",
                "En reparación",
                "Reparado"
            };

        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ReparacionesController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Reparaciones
        public async Task<IActionResult> Index()
        {
            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var consulta = _context.Reparaciones.AsQueryable();
            if (!User.IsInRole("Administrador"))
            {
                consulta = consulta.Where(r =>
                    r.TecnicoResponsableId == userId &&
                    r.Dispositivo != null &&
                    r.Dispositivo.Cliente != null &&
                    r.Dispositivo.Cliente.TecnicoResponsableId == userId);
            }

            var reparaciones = await consulta
                .Include(r => r.Dispositivo)
                .ThenInclude(d => d!.Cliente)
                .Include(r => r.TecnicoResponsable)
                .ToListAsync();

            return View(reparaciones);
        }

        // GET: Reparaciones/Create
        public async Task<IActionResult> Create()
        {
            var model = new CrearReparacionViewModel();
            if (!User.IsInRole("Administrador"))
            {
                var userId = _userManager.GetUserId(User);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return Challenge();
                }

                model.Reparacion.TecnicoResponsableId = userId;
            }

            await CargarDispositivos();
            await CargarTecnicos();
            await CargarRepuestosAsync(model);

            return View(model);
        }

        // POST: Reparaciones/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CrearReparacionViewModel model)
        {
            var reparacion = model.Reparacion;
            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            if (!esAdministrador)
            {
                reparacion.TecnicoResponsableId = userId;
            }

            model.Repuestos ??= [];
            var repuestosSeleccionados = model.Repuestos
                .Where(r => r.Cantidad > 0)
                .ToList();
            var repuestoIds = repuestosSeleccionados
                .Select(r => r.RepuestoId)
                .ToList();
            if (repuestoIds.Count != repuestoIds.Distinct().Count())
            {
                ModelState.AddModelError(
                    nameof(model.Repuestos),
                    "No repitas un repuesto en la lista.");
            }

            if (ModelState.IsValid)
            {
                var dispositivo = await _context.Dispositivos
                    .Include(d => d.Cliente)
                    .FirstOrDefaultAsync(d =>
                        d.Id == reparacion.DispositivoId &&
                        (esAdministrador ||
                            d.Cliente != null &&
                            d.Cliente.TecnicoResponsableId == userId));

                if (dispositivo == null)
                {
                    if (!esAdministrador)
                    {
                        return Forbid();
                    }

                    ModelState.AddModelError(
                        nameof(reparacion.DispositivoId),
                        "Selecciona un dispositivo válido.");
                    await CargarDispositivos();
                    await CargarTecnicos();
                    await CargarRepuestosAsync(model);
                    return View(model);
                }

                reparacion.TecnicoResponsableId ??=
                    dispositivo.Cliente?.TecnicoResponsableId;

                if (!await TecnicoValidoAsync(reparacion.TecnicoResponsableId))
                {
                    ModelState.AddModelError(
                        nameof(reparacion.TecnicoResponsableId),
                        "Selecciona un técnico válido.");
                    await CargarDispositivos();
                    await CargarTecnicos();
                    await CargarRepuestosAsync(model);
                    return View(model);
                }

                await using var transaction = await _context.Database
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                var repuestos = repuestoIds.Count == 0
                    ? new List<Repuesto>()
                    : await _context.Repuestos
                        .Where(r => repuestoIds.Contains(r.Id) && r.Activo)
                        .ToListAsync();

                if (repuestos.Count != repuestoIds.Count)
                {
                    ModelState.AddModelError(
                        nameof(model.Repuestos),
                        "Uno o más repuestos ya no están disponibles. Actualiza la selección.");
                }

                foreach (var seleccion in repuestosSeleccionados)
                {
                    var repuesto = repuestos.FirstOrDefault(r =>
                        r.Id == seleccion.RepuestoId);
                    if (repuesto is not null &&
                        repuesto.CantidadDisponible < seleccion.Cantidad)
                    {
                        ModelState.AddModelError(
                            nameof(model.Repuestos),
                            $"Stock insuficiente para {repuesto.Nombre}. Disponible: {repuesto.CantidadDisponible}.");
                    }
                }

                var totalRepuestos = repuestosSeleccionados.Sum(seleccion =>
                {
                    var repuesto = repuestos.FirstOrDefault(r =>
                        r.Id == seleccion.RepuestoId);
                    return (repuesto?.PrecioVenta ?? 0m) * seleccion.Cantidad;
                });
                if (reparacion.Precio < totalRepuestos)
                {
                    ModelState.AddModelError(
                        nameof(reparacion.Precio),
                        $"El precio de la reparación no puede ser menor que el valor de los repuestos seleccionados ({totalRepuestos:N2}).");
                }

                if (!ModelState.IsValid)
                {
                    await transaction.RollbackAsync();
                    await CargarDispositivos();
                    await CargarTecnicos();
                    await CargarRepuestosAsync(model);
                    return View(model);
                }

                reparacion.CodigoSeguimiento = await GenerarCodigoSeguimiento();
                _context.Reparaciones.Add(reparacion);
                reparacion.Historial.Add(new HistorialReparacion
                {
                    Estado = reparacion.Estado,
                    Nota = "Reparación recibida.",
                    TecnicoUserId = userId
                });

                foreach (var seleccion in repuestosSeleccionados)
                {
                    var repuesto = repuestos.Single(r =>
                        r.Id == seleccion.RepuestoId);
                    repuesto.CantidadDisponible -= seleccion.Cantidad;
                    reparacion.Repuestos.Add(new ReparacionRepuesto
                    {
                        RepuestoId = repuesto.Id,
                        Cantidad = seleccion.Cantidad,
                        PrecioUnitario = repuesto.PrecioVenta,
                        FechaUso = DateTime.Now,
                        TecnicoUserId = userId
                    });
                    _context.MovimientosInventario.Add(new MovimientoInventario
                    {
                        RepuestoId = repuesto.Id,
                        Reparacion = reparacion,
                        Tipo = "Uso reparación",
                        Cantidad = seleccion.Cantidad,
                        Nota = $"Repuesto asignado al crear {reparacion.CodigoSeguimiento}.",
                        TecnicoUserId = userId
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["CodigoSeguimiento"] =
                    reparacion.CodigoSeguimiento;

                return RedirectToAction(
                    nameof(Details),
                    new { id = reparacion.Id });
            }

            await CargarDispositivos();
            await CargarTecnicos();
            await CargarRepuestosAsync(model);

            return View(model);
        }

        // GET: Reparaciones/Edit/5
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await _context.Reparaciones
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

            await CargarDispositivos();
            await CargarTecnicos();

            return View(reparacion);
        }

        // POST: Reparaciones/Edit/5
        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Reparacion reparacion)
        {
            if (id != reparacion.Id)
            {
                return NotFound();
            }

            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacionExistente = await _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Factura)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    (esAdministrador ||
                        (r.TecnicoResponsableId == userId &&
                            r.Dispositivo != null &&
                            r.Dispositivo.Cliente != null &&
                            r.Dispositivo.Cliente.TecnicoResponsableId == userId)));

            if (reparacionExistente == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                await using var transaction = await _context.Database
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                reparacionExistente = await _context.Reparaciones
                    .AsNoTracking()
                    .Include(r => r.Factura)
                    .FirstOrDefaultAsync(r =>
                        r.Id == id &&
                        (esAdministrador ||
                            (r.TecnicoResponsableId == userId &&
                                r.Dispositivo != null &&
                                r.Dispositivo.Cliente != null &&
                                r.Dispositivo.Cliente.TecnicoResponsableId == userId)));

                if (reparacionExistente == null)
                {
                    return NotFound();
                }

                if (!esAdministrador)
                {
                    var dispositivoValido = await _context.Dispositivos
                        .AnyAsync(d =>
                            d.Id == reparacion.DispositivoId &&
                            d.Cliente != null &&
                            d.Cliente.TecnicoResponsableId == userId);
                    if (!dispositivoValido)
                    {
                        await transaction.RollbackAsync();
                        return Forbid();
                    }

                    reparacion.TecnicoResponsableId =
                        reparacionExistente.TecnicoResponsableId;
                }

                if (!await TecnicoValidoAsync(reparacion.TecnicoResponsableId))
                {
                    ModelState.AddModelError(
                        nameof(reparacion.TecnicoResponsableId),
                        "Selecciona un técnico válido.");
                    await transaction.RollbackAsync();
                    await CargarDispositivos();
                    await CargarTecnicos();
                    return View(reparacion);
                }

                var totalPagado = await _context.Pagos
                    .Where(p => p.ReparacionId == id)
                    .SumAsync(p => (decimal?)p.Monto) ?? 0m;

                var totalRepuestos = await _context.ReparacionesRepuestos
                    .Where(rr => rr.ReparacionId == id)
                    .SumAsync(rr => (decimal?)(rr.Cantidad * rr.PrecioUnitario)) ?? 0m;

                if (reparacion.Precio < totalRepuestos)
                {
                    ModelState.AddModelError(
                        nameof(Reparacion.Precio),
                        $"El precio no puede ser menor que el costo de los repuestos utilizados ({totalRepuestos:N2}).");

                    await transaction.RollbackAsync();
                    await CargarDispositivos();
                    await CargarTecnicos();
                    return View(reparacion);
                }

                if (reparacionExistente.Factura == null &&
                    reparacion.Precio < totalPagado)
                {
                    ModelState.AddModelError(
                        nameof(Reparacion.Precio),
                        $"El precio no puede ser menor que el total pagado ({totalPagado:N2}).");

                    await transaction.RollbackAsync();
                    await CargarDispositivos();
                    return View(reparacion);
                }

                // Conservar el código de seguimiento original.
                reparacion.CodigoSeguimiento =
                    reparacionExistente.CodigoSeguimiento;

                _context.Update(reparacion);
                var estadoCambio = reparacionExistente.Estado != reparacion.Estado;
                var tecnicoCambio = reparacionExistente.TecnicoResponsableId != reparacion.TecnicoResponsableId;
                if (estadoCambio || tecnicoCambio)
                {
                    _context.HistorialReparaciones.Add(new HistorialReparacion
                    {
                        ReparacionId = id,
                        Estado = reparacion.Estado,
                        Nota = reparacionExistente.Estado != reparacion.Estado
                            ? $"Estado cambiado de {reparacionExistente.Estado} a {reparacion.Estado}."
                            : "Técnico responsable actualizado.",
                        TecnicoUserId = _userManager.GetUserId(User)
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return RedirectToAction(nameof(Index));
            }

            await CargarDispositivos();
            await CargarTecnicos();

            return View(reparacion);
        }

        [HttpGet]
        public async Task<IActionResult> CambiarEstado(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await _context.Reparaciones
                .AsNoTracking()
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

            return View(new EstadoReparacionViewModel
            {
                Id = reparacion.Id,
                Estado = reparacion.Estado
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(
            int id,
            EstadoReparacionViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await _context.Reparaciones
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

            if (string.IsNullOrWhiteSpace(model.Estado) ||
                !EstadosPermitidos.Contains(model.Estado))
            {
                ModelState.AddModelError(
                    nameof(model.Estado),
                    "Selecciona un estado válido.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (reparacion.Estado != model.Estado)
            {
                _context.HistorialReparaciones.Add(new HistorialReparacion
                {
                    ReparacionId = reparacion.Id,
                    Estado = model.Estado,
                    Nota = $"Estado cambiado de {reparacion.Estado} a {model.Estado}.",
                    TecnicoUserId = userId
                });
                reparacion.Estado = model.Estado;
                await _context.SaveChangesAsync();
            }

            TempData["MensajeEstado"] = "El estado se actualizó correctamente.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Reparaciones/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var reparacion = await _context.Reparaciones
                .Include(r => r.Dispositivo)
                .ThenInclude(d => d!.Cliente)
                .Include(r => r.Repuestos)
                .ThenInclude(rr => rr.Repuesto)
                .Include(r => r.Pagos)
                .Include(r => r.Factura)
                .Include(r => r.TecnicoResponsable)
                .Include(r => r.Historial)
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

            return View(reparacion);
        }

        // Generar un código de seguimiento aleatorio y único.
        private async Task<string> GenerarCodigoSeguimiento()
        {
            string codigo;

            do
            {
                codigo = $"REP-{Convert.ToHexString(
                    RandomNumberGenerator.GetBytes(6))}";

            } while (await _context.Reparaciones
                .AnyAsync(r => r.CodigoSeguimiento == codigo));

            return codigo;
        }

        // Cargar dispositivos para los formularios.
        private async Task CargarDispositivos()
        {
            var dispositivos = _context.Dispositivos.AsQueryable();
            if (!User.IsInRole("Administrador"))
            {
                var userId = _userManager.GetUserId(User);
                dispositivos = dispositivos.Where(d =>
                    d.Cliente != null &&
                    d.Cliente.TecnicoResponsableId == userId);
            }

            ViewBag.Dispositivos = await dispositivos
                .Include(d => d.Cliente)
                .ToListAsync();
        }

        private async Task CargarTecnicos()
        {
            if (!User.IsInRole("Administrador"))
            {
                ViewBag.Tecnicos = Array.Empty<IdentityUser>();
                return;
            }

            ViewBag.Tecnicos = (await _userManager.GetUsersInRoleAsync("Tecnico"))
                .OrderBy(t => t.Email)
                .ToList();
        }

        private async Task CargarRepuestosAsync(CrearReparacionViewModel model)
        {
            var disponibles = await _context.Repuestos
                .AsNoTracking()
                .Where(r => r.Activo && r.CantidadDisponible > 0)
                .OrderBy(r => r.Nombre)
                .ToListAsync();

            var cantidades = model.Repuestos
                .GroupBy(r => r.RepuestoId)
                .ToDictionary(g => g.Key, g => g.First().Cantidad);

            model.Repuestos = disponibles
                .Select(repuesto => new RepuestoSeleccionadoViewModel
                {
                    RepuestoId = repuesto.Id,
                    Cantidad = cantidades.GetValueOrDefault(repuesto.Id)
                })
                .ToList();

            ViewBag.RepuestosDisponibles = disponibles;
        }

        private async Task<bool> TecnicoValidoAsync(string? tecnicoId)
        {
            if (tecnicoId == null)
            {
                return true;
            }

            var tecnico = await _userManager.FindByIdAsync(tecnicoId);
            return tecnico != null &&
                await _userManager.IsInRoleAsync(tecnico, "Tecnico");
        }

    }
}