using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Administrador,Tecnico")]
    public class ClientesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ClientesController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Clientes
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Administrador") &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var clientes = _context.Clientes.AsQueryable();
            if (!User.IsInRole("Administrador"))
            {
                clientes = clientes.Where(c => c.TecnicoResponsableId == userId);
            }

            return View(await clientes
                .Include(c => c.TecnicoResponsable)
                .ToListAsync());
        }

        // GET: Clientes/Create
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Create()
        {
            await CargarTecnicosAsync();
            return View();
        }

        // POST: Clientes/Create
        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Cliente cliente)
        {
            if (ModelState.IsValid)
            {
                if (!await TecnicoValidoAsync(cliente.TecnicoResponsableId))
                {
                    ModelState.AddModelError(
                        nameof(cliente.TecnicoResponsableId),
                        "Selecciona un técnico válido.");
                    await CargarTecnicosAsync();
                    return View(cliente);
                }

                cliente.TecnicoResponsable = null;
                _context.Add(cliente);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            await CargarTecnicosAsync();
            return View(cliente);
        }

        // GET: Clientes/Edit/5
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

            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    (esAdministrador || c.TecnicoResponsableId == userId));

            if (cliente == null)
            {
                return NotFound();
            }

            if (esAdministrador)
            {
                await CargarTecnicosAsync();
            }

            return View(cliente);
        }

        // POST: Clientes/Edit/5
        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Cliente cliente)
        {
            if (id != cliente.Id)
            {
                return NotFound();
            }

            var esAdministrador = User.IsInRole("Administrador");
            var userId = _userManager.GetUserId(User);
            if (!esAdministrador && string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var clienteExistente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    (esAdministrador || c.TecnicoResponsableId == userId));

            if (clienteExistente == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                if (esAdministrador &&
                    !await TecnicoValidoAsync(cliente.TecnicoResponsableId))
                {
                    ModelState.AddModelError(
                        nameof(cliente.TecnicoResponsableId),
                        "Selecciona un técnico válido.");
                    await CargarTecnicosAsync();
                    return View(cliente);
                }

                if (!esAdministrador)
                {
                    cliente.TecnicoResponsableId =
                        clienteExistente.TecnicoResponsableId;
                }

                cliente.IdentityUserId = clienteExistente.IdentityUserId;
                cliente.TecnicoResponsable = null;

                _context.Update(cliente);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            if (esAdministrador)
            {
                await CargarTecnicosAsync();
            }

            return View(cliente);
        }

        // GET: Clientes/Details/5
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

            var cliente = await _context.Clientes
                .Include(c => c.TecnicoResponsable)
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    (esAdministrador || c.TecnicoResponsableId == userId));

            if (cliente == null)
            {
                return NotFound();
            }

            var recibos = await _context.RecibosPago
                .AsNoTracking()
                .Where(r => r.Pago != null &&
                    r.Pago.Reparacion != null &&
                    r.Pago.Reparacion.Dispositivo != null &&
                    r.Pago.Reparacion.Dispositivo.ClienteId == cliente.Id)
                .OrderByDescending(r => r.FechaEmision)
                .ToListAsync();

            return View(new ClienteDetallesViewModel
            {
                Cliente = cliente,
                Recibos = recibos
            });
        }

        private async Task CargarTecnicosAsync()
        {
            ViewBag.Tecnicos = (await _userManager.GetUsersInRoleAsync("Tecnico"))
                .OrderBy(tecnico => tecnico.Email)
                .ToList();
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