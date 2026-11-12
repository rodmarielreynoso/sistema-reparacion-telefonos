using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Administrador,Tecnico")]
    public class ConfiguracionNegocioController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ConfiguracionNegocioController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var configuracion = await ObtenerConfiguracionAsync();
            return View(configuracion);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            ConfiguracionNegocio model,
            IFormFile? logotipo)
        {
            var configuracion = await ObtenerConfiguracionAsync();
            ModelState.Remove(nameof(model.LogotipoUrl));
            ModelState.Remove(nameof(model.Id));

            if (!ModelState.IsValid)
            {
                model.Id = configuracion.Id;
                model.LogotipoUrl = configuracion.LogotipoUrl;
                return View(model);
            }

            if (logotipo is { Length: > 0 })
            {
                const long maxFileSize = 2 * 1024 * 1024;
                var extension = Path.GetExtension(logotipo.FileName).ToLowerInvariant();
                var contentTypeValido = extension switch
                {
                    ".png" => logotipo.ContentType == "image/png",
                    ".jpg" or ".jpeg" => logotipo.ContentType == "image/jpeg",
                    ".webp" => logotipo.ContentType == "image/webp",
                    _ => false
                };

                if (logotipo.Length > maxFileSize ||
                    !contentTypeValido ||
                    !await TieneFirmaDeImagenValidaAsync(logotipo, extension))
                {
                    ModelState.AddModelError(
                        nameof(model.LogotipoUrl),
                        "El logotipo debe ser una imagen PNG, JPG o WebP válida y no superar 2 MB.");
                    model.Id = configuracion.Id;
                    model.LogotipoUrl = configuracion.LogotipoUrl;
                    return View(model);
                }

                var uploadDirectory = Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "negocio");
                Directory.CreateDirectory(uploadDirectory);
                var fileName = $"{Guid.NewGuid():N}{extension}";
                var destination = Path.Combine(uploadDirectory, fileName);
                await using (var stream = System.IO.File.Create(destination))
                {
                    await logotipo.CopyToAsync(stream);
                }

                configuracion.LogotipoUrl = $"/uploads/negocio/{fileName}";
            }

            configuracion.Nombre = model.Nombre.Trim();
            configuracion.Direccion = model.Direccion?.Trim() ?? string.Empty;
            configuracion.Telefono = model.Telefono?.Trim() ?? string.Empty;
            configuracion.Correo = model.Correo?.Trim() ?? string.Empty;
            configuracion.Rnc = model.Rnc?.Trim() ?? string.Empty;
            configuracion.PrefijoFactura = model.PrefijoFactura.Trim();
            configuracion.CodigoMoneda = model.CodigoMoneda.Trim().ToUpperInvariant();
            configuracion.PorcentajeImpuesto = model.PorcentajeImpuesto;

            await _context.SaveChangesAsync();
            TempData["MensajeConfiguracion"] = "La configuración se guardó correctamente.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<ConfiguracionNegocio> ObtenerConfiguracionAsync()
        {
            return await _context.ConfiguracionNegocio
                .SingleAsync(c => c.Id == 1);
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
    }
}
