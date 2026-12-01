using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Administrador,Tecnico")]
    public class TecnicosController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApplicationDbContext _context;

        public TecnicosController(
            UserManager<IdentityUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Index()
        {
            var tecnicos = await _userManager.GetUsersInRoleAsync("Tecnico");
            var usuarioActualId = _userManager.GetUserId(User);
            var esAdministrador = User.IsInRole("Administrador");
            ViewBag.PuedeCrearTecnicos = esAdministrador;
            ViewBag.PuedeEditarContactos = esAdministrador;
            ViewBag.UsuarioActualId = usuarioActualId;
            ViewBag.Asignaciones = await _context.Reparaciones
                .AsNoTracking()
                .Where(r => r.TecnicoResponsableId != null)
                .GroupBy(r => r.TecnicoResponsableId!)
                .Select(g => new { TecnicoId = g.Key, Total = g.Count() })
                .ToDictionaryAsync(g => g.TecnicoId, g => g.Total);

            return View(tecnicos.OrderBy(t => t.Email).ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Perfil()
        {
            var usuarioActualId = _userManager.GetUserId(User);
            if (usuarioActualId == null)
            {
                return Challenge();
            }

            var tecnico = await _userManager.FindByIdAsync(usuarioActualId);
            if (tecnico == null ||
                !await _userManager.IsInRoleAsync(tecnico, "Tecnico"))
            {
                return Forbid();
            }

            var perfil = await _context.PerfilesTecnicos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.TecnicoId == tecnico.Id);

            return View(new EditarPerfilTecnicoViewModel
            {
                Correo = tecnico.Email ?? string.Empty,
                Telefono = tecnico.PhoneNumber ?? string.Empty,
                Especialidad = perfil?.Especialidad ?? string.Empty,
                AniosExperiencia = perfil?.AniosExperiencia,
                Certificaciones = perfil?.Certificaciones,
                Biografia = perfil?.Biografia,
                Horario = perfil?.Horario
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Perfil(EditarPerfilTecnicoViewModel model)
        {
            var usuarioActualId = _userManager.GetUserId(User);
            if (usuarioActualId == null)
            {
                return Challenge();
            }

            var tecnico = await _userManager.FindByIdAsync(usuarioActualId);
            if (tecnico == null ||
                !await _userManager.IsInRoleAsync(tecnico, "Tecnico"))
            {
                return Forbid();
            }

            model.Correo = tecnico.Email ?? string.Empty;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var resultadoTelefono = await _userManager.SetPhoneNumberAsync(
                tecnico,
                model.Telefono.Trim());
            if (!resultadoTelefono.Succeeded)
            {
                foreach (var error in resultadoTelefono.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            var perfil = await _context.PerfilesTecnicos
                .FirstOrDefaultAsync(p => p.TecnicoId == tecnico.Id);
            if (perfil == null)
            {
                perfil = new PerfilTecnico { TecnicoId = tecnico.Id };
                _context.PerfilesTecnicos.Add(perfil);
            }

            perfil.Especialidad = model.Especialidad.Trim();
            perfil.AniosExperiencia = model.AniosExperiencia;
            perfil.Certificaciones = model.Certificaciones?.Trim();
            perfil.Biografia = model.Biografia?.Trim();
            perfil.Horario = model.Horario?.Trim();

            await _context.SaveChangesAsync();
            TempData["MensajeTecnico"] = "Tu perfil se actualizó correctamente.";
            return RedirectToAction(nameof(Perfil));
        }

        [HttpGet]
        public async Task<IActionResult> Crear()
        {
            if (!User.IsInRole("Administrador"))
            {
                return Forbid();
            }

            return View(new TecnicoViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(TecnicoViewModel model)
        {
            if (!User.IsInRole("Administrador"))
            {
                return Forbid();
            }

            model.Correo = model.Correo.Trim();
            model.Telefono = model.Telefono.Trim();
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var usuario = new IdentityUser
            {
                UserName = model.Correo,
                Email = model.Correo,
                PhoneNumber = model.Telefono,
                EmailConfirmed = true
            };

            var resultado = await _userManager.CreateAsync(usuario, model.Contrasena);
            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            var resultadoRol = await _userManager.AddToRoleAsync(usuario, "Tecnico");
            if (!resultadoRol.Succeeded)
            {
                await _userManager.DeleteAsync(usuario);
                foreach (var error in resultadoRol.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            TempData["MensajeTecnico"] = "Técnico creado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Editar(string id)
        {
            if (!User.IsInRole("Administrador"))
            {
                return Forbid();
            }

            var tecnico = await _userManager.FindByIdAsync(id);
            if (tecnico == null ||
                !await _userManager.IsInRoleAsync(tecnico, "Tecnico"))
            {
                return NotFound();
            }

            return View(new EditarTecnicoViewModel
            {
                Id = tecnico.Id,
                Correo = tecnico.Email ?? string.Empty,
                Telefono = tecnico.PhoneNumber ?? string.Empty
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(EditarTecnicoViewModel model)
        {
            if (!User.IsInRole("Administrador"))
            {
                return Forbid();
            }

            var tecnico = await _userManager.FindByIdAsync(model.Id);
            if (tecnico == null ||
                !await _userManager.IsInRoleAsync(tecnico, "Tecnico"))
            {
                return NotFound();
            }

            model.Correo = model.Correo.Trim();
            model.Telefono = model.Telefono.Trim();
            var usuarioConCorreo = await _userManager.FindByEmailAsync(model.Correo);
            if (usuarioConCorreo != null && usuarioConCorreo.Id != tecnico.Id)
            {
                ModelState.AddModelError(
                    nameof(model.Correo),
                    "Este correo ya está registrado.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            tecnico.Email = model.Correo;
            tecnico.UserName = model.Correo;
            tecnico.PhoneNumber = model.Telefono;

            var resultado = await _userManager.UpdateAsync(tecnico);
            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            TempData["MensajeTecnico"] = "Técnico actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(string id)
        {
            if (!User.IsInRole("Administrador"))
            {
                return Forbid();
            }

            var tecnico = await _userManager.FindByIdAsync(id);
            if (tecnico == null ||
                !await _userManager.IsInRoleAsync(tecnico, "Tecnico"))
            {
                return NotFound();
            }

            if (_userManager.GetUserId(User) == tecnico.Id)
            {
                TempData["ErrorTecnico"] =
                    "No puedes eliminar la cuenta con la que iniciaste sesión.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var clientesAsignados = await _context.Clientes
                .Where(c => c.TecnicoResponsableId == tecnico.Id)
                .ToListAsync();
            foreach (var cliente in clientesAsignados)
            {
                cliente.TecnicoResponsableId = null;
            }

            await _context.SaveChangesAsync();

            var resultado = await _userManager.DeleteAsync(tecnico);
            if (!resultado.Succeeded)
            {
                await transaction.RollbackAsync();
                TempData["ErrorTecnico"] = string.Join(
                    " ",
                    resultado.Errors.Select(error => error.Description));
                return RedirectToAction(nameof(Index));
            }

            await transaction.CommitAsync();
            TempData["MensajeTecnico"] = "Técnico eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarTelefono(TecnicoContactoViewModel model)
        {
            var usuarioActualId = _userManager.GetUserId(User);
            if (usuarioActualId == null)
            {
                return Challenge();
            }

            if (!User.IsInRole("Administrador") &&
                usuarioActualId != model.TecnicoId)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorTecnico"] =
                    "Escribe un número de teléfono válido para WhatsApp.";
                return RedirigirTrasActualizarTelefono();
            }

            var tecnico = await _userManager.FindByIdAsync(model.TecnicoId);
            if (tecnico == null || !await _userManager.IsInRoleAsync(tecnico, "Tecnico"))
            {
                return NotFound();
            }

            var resultado = await _userManager.SetPhoneNumberAsync(
                tecnico,
                model.Telefono.Trim());
            if (!resultado.Succeeded)
            {
                TempData["ErrorTecnico"] = string.Join(
                    " ",
                    resultado.Errors.Select(error => error.Description));
                return RedirigirTrasActualizarTelefono();
            }

            TempData["MensajeTecnico"] = "Teléfono de WhatsApp actualizado.";
            return RedirigirTrasActualizarTelefono();
        }

        public async Task<IActionResult> Historial(string id)
        {
            if (!User.IsInRole("Administrador") &&
                _userManager.GetUserId(User) != id)
            {
                return Forbid();
            }

            var tecnico = await _userManager.FindByIdAsync(id);
            if (tecnico == null || !await _userManager.IsInRoleAsync(tecnico, "Tecnico"))
            {
                return NotFound();
            }

            ViewBag.Tecnico = tecnico;
            IQueryable<Reparacion> consultaReparaciones = _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente);

            if (User.IsInRole("Administrador"))
            {
                consultaReparaciones = consultaReparaciones.Where(r =>
                    r.TecnicoResponsableId == id ||
                    r.Historial.Any(h => h.TecnicoUserId == id) ||
                    r.Repuestos.Any(rr => rr.TecnicoUserId == id));
            }
            else
            {
                consultaReparaciones = consultaReparaciones.Where(r =>
                    r.TecnicoResponsableId == id &&
                    r.Dispositivo != null &&
                    r.Dispositivo.Cliente != null &&
                    r.Dispositivo.Cliente.TecnicoResponsableId == id);
            }

            var reparaciones = await consultaReparaciones
                .OrderByDescending(r => r.FechaIngreso)
                .ToListAsync();

            return View(reparaciones);
        }

        private IActionResult RedirigirTrasActualizarTelefono() =>
            RedirectToAction(
                User.IsInRole("Administrador")
                    ? nameof(Index)
                    : nameof(Perfil));
    }
}
