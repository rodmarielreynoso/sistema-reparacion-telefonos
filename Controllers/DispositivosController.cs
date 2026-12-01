using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Administrador,Tecnico")]
    public class DispositivosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public DispositivosController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Dispositivos
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Administrador") &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var dispositivos = await DispositivosVisibles(userId)
                .Include(d => d.Cliente)
                .ToListAsync();

            return View(dispositivos);
        }

        // GET: Dispositivos/Create
        public async Task<IActionResult> Create()
        {
            if (!await CargarClientesVisiblesAsync())
            {
                return Challenge();
            }

            return View();
        }

        // POST: Dispositivos/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Dispositivo dispositivo)
        {
            if (!await ClienteVisibleAsync(dispositivo.ClienteId))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                _context.Add(dispositivo);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await CargarClientesVisiblesAsync();

            return View(dispositivo);
        }

        // GET: Dispositivos/Edit/5
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Administrador") &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var dispositivo = await DispositivosVisibles(userId)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dispositivo == null)
            {
                return NotFound();
            }

            await CargarClientesVisiblesAsync();

            return View(dispositivo);
        }

        // POST: Dispositivos/Edit/5
        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Dispositivo dispositivo)
        {
            if (id != dispositivo.Id)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Administrador") &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var dispositivoExistente = await DispositivosVisibles(userId)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);
            if (dispositivoExistente == null)
            {
                return NotFound();
            }

            if (!await ClienteVisibleAsync(dispositivo.ClienteId))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                _context.Update(dispositivo);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await CargarClientesVisiblesAsync();

            return View(dispositivo);
        }

        // GET: Dispositivos/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Administrador") &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var dispositivo = await DispositivosVisibles(userId)
                .Include(d => d.Cliente)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (dispositivo == null)
            {
                return NotFound();
            }

            return View(dispositivo);
        }

        private IQueryable<Dispositivo> DispositivosVisibles(string? userId)
        {
            var dispositivos = _context.Dispositivos.AsQueryable();
            if (!User.IsInRole("Administrador"))
            {
                dispositivos = dispositivos.Where(d =>
                    d.Cliente != null &&
                    d.Cliente.TecnicoResponsableId == userId);
            }

            return dispositivos;
        }

        private async Task<bool> CargarClientesVisiblesAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Administrador") &&
                string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var clientes = _context.Clientes.AsQueryable();
            if (!User.IsInRole("Administrador"))
            {
                clientes = clientes.Where(c =>
                    c.TecnicoResponsableId == userId);
            }

            ViewBag.Clientes = await clientes.ToListAsync();
            return true;
        }

        private Task<bool> ClienteVisibleAsync(int clienteId)
        {
            var clientes = _context.Clientes.AsQueryable();
            if (!User.IsInRole("Administrador"))
            {
                var userId = _userManager.GetUserId(User);
                if (string.IsNullOrWhiteSpace(userId))
                {
                    return Task.FromResult(false);
                }

                clientes = clientes.Where(c =>
                    c.TecnicoResponsableId == userId);
            }

            return clientes.AnyAsync(c => c.Id == clienteId);
        }
    }
}