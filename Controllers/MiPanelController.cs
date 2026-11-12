using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Cliente")]
    public class MiPanelController : Controller
    {
        private const long MaxFotoPerfilBytes = 2 * 1024 * 1024;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public MiPanelController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var cliente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdentityUserId == userId);

            if (cliente == null)
            {
                return View(new MiPanelViewModel
                {
                    ClienteVinculado = false
                });
            }

            var dispositivos = await _context.Dispositivos
                .AsNoTracking()
                .Where(d => d.ClienteId == cliente.Id)
                .OrderBy(d => d.Marca)
                .ThenBy(d => d.Modelo)
                .ToListAsync();

            var reparaciones = await _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Dispositivo)
                .Include(r => r.Pagos)
                .Include(r => r.Factura)
                .Include(r => r.TecnicoResponsable)
                .Include(r => r.Historial)
                .Where(r => r.Dispositivo != null &&
                    r.Dispositivo.ClienteId == cliente.Id)
                .OrderByDescending(r => r.FechaIngreso)
                .ToListAsync();

            var facturas = await _context.Facturas
                .AsNoTracking()
                .Include(f => f.Reparacion)
                    .ThenInclude(r => r!.Pagos)
                .Where(f => f.Reparacion != null &&
                    f.Reparacion.Dispositivo != null &&
                    f.Reparacion.Dispositivo.ClienteId == cliente.Id)
                .OrderByDescending(f => f.FechaEmision)
                .ToListAsync();

            var recibos = await _context.RecibosPago
                .AsNoTracking()
                .Where(r => r.Pago != null &&
                    r.Pago.Reparacion != null &&
                    r.Pago.Reparacion.Dispositivo != null &&
                    r.Pago.Reparacion.Dispositivo.ClienteId == cliente.Id)
                .OrderByDescending(r => r.FechaEmision)
                .ToListAsync();

            var formasPago = await _context.FormasPago
                .AsNoTracking()
                .Where(f => f.Activa)
                .OrderBy(f => f.Nombre)
                .ToListAsync();

            var solicitudesPago = await _context.SolicitudesPagoCliente
                .AsNoTracking()
                .Include(s => s.Reparacion)
                .Include(s => s.FormaPago)
                .Where(s => s.ClienteUserId == userId)
                .OrderByDescending(s => s.FechaSolicitud)
                .ToListAsync();

            return View(new MiPanelViewModel
            {
                ClienteVinculado = true,
                Cliente = cliente,
                Dispositivos = dispositivos,
                Reparaciones = reparaciones,
                Facturas = facturas,
                Recibos = recibos,
                FormasPago = formasPago,
                SolicitudesPago = solicitudesPago
            });
        }

        [HttpGet]
        public async Task<IActionResult> EditarPerfil()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var cliente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdentityUserId == userId);
            if (cliente == null)
            {
                return NotFound();
            }

            return View(new EditarPerfilClienteViewModel
            {
                Nombre = cliente.Nombre,
                Telefono = cliente.Telefono,
                Direccion = cliente.Direccion,
                FotoPerfilUrl = cliente.FotoPerfilUrl
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxFotoPerfilBytes + 64 * 1024)]
        public async Task<IActionResult> EditarPerfil(
            EditarPerfilClienteViewModel model,
            IFormFile? fotoPerfil)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(c => c.IdentityUserId == userId);
            if (cliente == null)
            {
                return NotFound();
            }

            ModelState.Remove(nameof(model.FotoPerfilUrl));
            if (!ModelState.IsValid)
            {
                model.FotoPerfilUrl = cliente.FotoPerfilUrl;
                return View(model);
            }

            string? nuevaFotoUrl = null;
            if (fotoPerfil is { Length: > 0 })
            {
                var extension = Path.GetExtension(fotoPerfil.FileName)
                    .ToLowerInvariant();
                var tipoValido = extension switch
                {
                    ".png" => fotoPerfil.ContentType == "image/png",
                    ".jpg" or ".jpeg" => fotoPerfil.ContentType == "image/jpeg",
                    ".webp" => fotoPerfil.ContentType == "image/webp",
                    _ => false
                };

                if (fotoPerfil.Length > MaxFotoPerfilBytes ||
                    !tipoValido ||
                    !await TieneFirmaDeImagenValidaAsync(fotoPerfil, extension))
                {
                    ModelState.AddModelError(
                        nameof(model.FotoPerfilUrl),
                        "La foto debe ser PNG, JPG o WebP válida y no superar 2 MB.");
                    model.FotoPerfilUrl = cliente.FotoPerfilUrl;
                    return View(model);
                }

                var directorio = Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "clientes");
                Directory.CreateDirectory(directorio);
                var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
                var rutaArchivo = Path.Combine(directorio, nombreArchivo);
                await using (var stream = System.IO.File.Create(rutaArchivo))
                {
                    await fotoPerfil.CopyToAsync(stream);
                }

                nuevaFotoUrl = $"/uploads/clientes/{nombreArchivo}";
            }

            var fotoAnterior = cliente.FotoPerfilUrl;
            cliente.Nombre = model.Nombre.Trim();
            cliente.Telefono = model.Telefono.Trim();
            cliente.Direccion = model.Direccion.Trim();
            if (nuevaFotoUrl != null)
            {
                cliente.FotoPerfilUrl = nuevaFotoUrl;
            }

            await _context.SaveChangesAsync();

            if (nuevaFotoUrl != null)
            {
                EliminarFotoPerfilAnterior(fotoAnterior);
            }

            TempData["MensajePerfil"] = "Tu perfil se actualizó correctamente.";
            return RedirectToAction(nameof(Index));
        }

        private static async Task<bool> TieneFirmaDeImagenValidaAsync(
            IFormFile archivo,
            string extension)
        {
            var encabezado = new byte[12];
            await using var stream = archivo.OpenReadStream();
            var leidos = await stream.ReadAsync(encabezado);

            return extension switch
            {
                ".png" => leidos >= 8 &&
                    encabezado.AsSpan(0, 8).SequenceEqual(
                        new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                ".jpg" or ".jpeg" => leidos >= 3 &&
                    encabezado[0] == 255 &&
                    encabezado[1] == 216 &&
                    encabezado[2] == 255,
                ".webp" => leidos >= 12 &&
                    encabezado.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                    encabezado.AsSpan(8, 4).SequenceEqual("WEBP"u8),
                _ => false
            };
        }

        private void EliminarFotoPerfilAnterior(string? fotoUrl)
        {
            const string prefijoFoto = "/uploads/clientes/";
            if (fotoUrl == null ||
                !fotoUrl.StartsWith(prefijoFoto, StringComparison.Ordinal))
            {
                return;
            }

            var nombreArchivo = fotoUrl[prefijoFoto.Length..];
            if (nombreArchivo != Path.GetFileName(nombreArchivo))
            {
                return;
            }

            var rutaArchivo = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "clientes",
                nombreArchivo);
            if (System.IO.File.Exists(rutaArchivo))
            {
                System.IO.File.Delete(rutaArchivo);
            }
        }
    }
}
