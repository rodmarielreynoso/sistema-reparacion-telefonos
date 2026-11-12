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
    public class InventarioController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public InventarioController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Index()
        {
            var repuestos = await _context.Repuestos
                .AsNoTracking()
                .OrderBy(r => r.Nombre)
                .ToListAsync();

            var reportes = await _context.MovimientosInventario
                .AsNoTracking()
                .Where(m => m.Tipo == "Uso reparación")
                .Include(m => m.Repuesto)
                .Include(m => m.Reparacion)
                    .ThenInclude(r => r!.Dispositivo)
                        .ThenInclude(d => d!.Cliente)
                .OrderByDescending(m => m.Fecha)
                .Take(50)
                .ToListAsync();

            var userIds = reportes
                .Where(m => m.TecnicoUserId != null)
                .Select(m => m.TecnicoUserId!)
                .Distinct()
                .ToList();
            ViewBag.Tecnicos = userIds.Count == 0
                ? new Dictionary<string, string>()
                : await _userManager.Users
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(
                        u => u.Id,
                        u => u.Email ?? u.UserName ?? "Usuario");
            ViewBag.Reportes = reportes;

            return View(repuestos);
        }

        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public IActionResult Crear()
        {
            return View(new Repuesto());
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(Repuesto repuesto)
        {
            repuesto.Codigo = repuesto.Codigo.Trim();
            repuesto.Nombre = repuesto.Nombre.Trim();
            repuesto.Descripcion = repuesto.Descripcion.Trim();

            if (await _context.Repuestos.AnyAsync(r => r.Codigo == repuesto.Codigo))
            {
                ModelState.AddModelError(
                    nameof(repuesto.Codigo),
                    "Ya existe un repuesto con ese código.");
            }

            if (!ModelState.IsValid)
            {
                return View(repuesto);
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var cantidadInicial = repuesto.CantidadDisponible;
            repuesto.Activo = true;
            _context.Repuestos.Add(repuesto);
            if (cantidadInicial > 0)
            {
                repuesto.Movimientos.Add(new MovimientoInventario
                {
                    Tipo = "Entrada",
                    Cantidad = cantidadInicial,
                    Nota = "Existencia inicial del repuesto.",
                    TecnicoUserId = _userManager.GetUserId(User)
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["MensajeInventario"] = "El repuesto se agregó al inventario.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var repuesto = await _context.Repuestos
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);
            if (repuesto == null)
            {
                return NotFound();
            }

            return View(CrearModeloEdicion(repuesto));
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(
            int id,
            EditarRepuestoViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            model.Codigo = model.Codigo.Trim();
            model.Nombre = model.Nombre.Trim();
            model.Descripcion = model.Descripcion.Trim();

            var repuesto = await _context.Repuestos
                .FirstOrDefaultAsync(r => r.Id == id);
            if (repuesto == null)
            {
                return NotFound();
            }

            if (await _context.Repuestos.AnyAsync(r =>
                r.Id != id && r.Codigo == model.Codigo))
            {
                ModelState.AddModelError(
                    nameof(model.Codigo),
                    "Ya existe un repuesto con ese código.");
            }

            if (!ModelState.IsValid)
            {
                model.CantidadDisponible = repuesto.CantidadDisponible;
                return View(model);
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var diferenciaStock = model.CantidadDisponible -
                repuesto.CantidadDisponible;
            repuesto.Codigo = model.Codigo;
            repuesto.Nombre = model.Nombre;
            repuesto.Descripcion = model.Descripcion;
            repuesto.PrecioCompra = model.PrecioCompra;
            repuesto.PrecioVenta = model.PrecioVenta;
            repuesto.StockMinimo = model.StockMinimo;
            repuesto.Activo = model.Activo;
            repuesto.CantidadDisponible = model.CantidadDisponible;

            if (diferenciaStock != 0)
            {
                _context.MovimientosInventario.Add(new MovimientoInventario
                {
                    RepuestoId = repuesto.Id,
                    Tipo = diferenciaStock > 0
                        ? "Ajuste entrada"
                        : "Ajuste salida",
                    Cantidad = Math.Abs(diferenciaStock),
                    Nota = $"Ajuste de existencia: {model.CantidadDisponible - diferenciaStock} a {model.CantidadDisponible} unidades.",
                    TecnicoUserId = _userManager.GetUserId(User)
                });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["MensajeInventario"] = "El repuesto se actualizó correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public async Task<IActionResult> AgregarStock(int id)
        {
            var repuesto = await _context.Repuestos
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);
            if (repuesto == null)
            {
                return NotFound();
            }

            ViewBag.Repuesto = repuesto;
            return View(new AgregarStockViewModel { RepuestoId = id });
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarStock(
            int id,
            AgregarStockViewModel model)
        {
            if (id != model.RepuestoId)
            {
                return NotFound();
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var repuesto = await _context.Repuestos
                .FirstOrDefaultAsync(r => r.Id == id);
            if (repuesto == null)
            {
                return NotFound();
            }

            if (int.MaxValue - repuesto.CantidadDisponible < model.Cantidad)
            {
                ModelState.AddModelError(
                    nameof(model.Cantidad),
                    "La cantidad supera el máximo permitido para el inventario.");
            }

            if (!ModelState.IsValid)
            {
                await transaction.RollbackAsync();
                ViewBag.Repuesto = repuesto;
                return View(model);
            }

            repuesto.CantidadDisponible += model.Cantidad;
            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                RepuestoId = repuesto.Id,
                Tipo = "Entrada",
                Cantidad = model.Cantidad,
                Nota = string.IsNullOrWhiteSpace(model.Nota)
                    ? "Reposición de inventario."
                    : model.Nota.Trim(),
                TecnicoUserId = _userManager.GetUserId(User)
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["MensajeInventario"] = "La existencia se actualizó correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        [HttpGet]
        public async Task<IActionResult> ReportarUso(int id)
        {
            var reparacion = await ObtenerReparacionPermitidaAsync(id);
            if (reparacion == null)
            {
                return NotFound();
            }

            await CargarFormularioUsoAsync(reparacion);
            return View(new ReportarUsoRepuestoViewModel
            {
                ReparacionId = reparacion.Id
            });
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportarUso(
            int id,
            ReportarUsoRepuestoViewModel model)
        {
            if (id != model.ReparacionId)
            {
                return NotFound();
            }

            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                var reparacionParaErrores =
                    await ObtenerReparacionPermitidaAsync(id);
                if (reparacionParaErrores == null)
                {
                    return NotFound();
                }

                await CargarFormularioUsoAsync(reparacionParaErrores);
                return View(model);
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            var reparacion = await ObtenerReparacionPermitidaAsync(id);
            if (reparacion == null)
            {
                return NotFound();
            }

            var repuesto = await _context.Repuestos
                .FirstOrDefaultAsync(r =>
                    r.Id == model.RepuestoId &&
                    r.Activo);
            if (repuesto == null)
            {
                ModelState.AddModelError(
                    nameof(model.RepuestoId),
                    "Selecciona un repuesto activo.");
            }
            else if (repuesto.CantidadDisponible < model.Cantidad)
            {
                ModelState.AddModelError(
                    nameof(model.Cantidad),
                    $"Solo hay {repuesto.CantidadDisponible} unidades disponibles.");
            }

            if (!ModelState.IsValid || repuesto == null)
            {
                await transaction.RollbackAsync();
                await CargarFormularioUsoAsync(reparacion);
                return View(model);
            }

            repuesto.CantidadDisponible -= model.Cantidad;
            _context.ReparacionesRepuestos.Add(new ReparacionRepuesto
            {
                ReparacionId = reparacion.Id,
                RepuestoId = repuesto.Id,
                Cantidad = model.Cantidad,
                PrecioUnitario = repuesto.PrecioVenta,
                FechaUso = DateTime.Now,
                TecnicoUserId = userId
            });
            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                RepuestoId = repuesto.Id,
                ReparacionId = reparacion.Id,
                Tipo = "Uso reparación",
                Cantidad = model.Cantidad,
                Nota = $"Consumo reportado para {reparacion.CodigoSeguimiento}.",
                TecnicoUserId = userId
            });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["MensajeInventario"] =
                "El uso se registró, se descontó del stock y quedó disponible para el administrador.";
            return RedirectToAction(
                "Details",
                "Reparaciones",
                new { id = reparacion.Id });
        }

        private async Task<Reparacion?> ObtenerReparacionPermitidaAsync(int id)
        {
            var consulta = _context.Reparaciones
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente)
                .AsQueryable();

            if (!User.IsInRole("Administrador"))
            {
                var userId = _userManager.GetUserId(User);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return null;
                }

                consulta = consulta.Where(r =>
                    r.TecnicoResponsableId == userId &&
                    r.Dispositivo != null &&
                    r.Dispositivo.Cliente != null &&
                    r.Dispositivo.Cliente.TecnicoResponsableId == userId);
            }

            return await consulta.FirstOrDefaultAsync(r => r.Id == id);
        }

        private async Task CargarFormularioUsoAsync(Reparacion reparacion)
        {
            ViewBag.Reparacion = reparacion;
            ViewBag.Repuestos = await _context.Repuestos
                .AsNoTracking()
                .Where(r => r.Activo && r.CantidadDisponible > 0)
                .OrderBy(r => r.Nombre)
                .ToListAsync();
        }

        private static EditarRepuestoViewModel CrearModeloEdicion(Repuesto repuesto) =>
            new()
            {
                Id = repuesto.Id,
                Codigo = repuesto.Codigo,
                Nombre = repuesto.Nombre,
                Descripcion = repuesto.Descripcion,
                PrecioCompra = repuesto.PrecioCompra,
                PrecioVenta = repuesto.PrecioVenta,
                StockMinimo = repuesto.StockMinimo,
                Activo = repuesto.Activo,
                CantidadDisponible = repuesto.CantidadDisponible
            };
    }
}
