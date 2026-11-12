using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using sistema_reparacion_telefonos.Services;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize(Roles = "Administrador,Tecnico")]
    public class RespaldosController : Controller
    {
        private readonly BackupService _backupService;
        private readonly ILogger<RespaldosController> _logger;

        public RespaldosController(
            BackupService backupService,
            ILogger<RespaldosController> logger)
        {
            _backupService = backupService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _backupService.ListarAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(CancellationToken cancellationToken)
        {
            try
            {
                var nombre = await _backupService.CrearAsync(cancellationToken);
                TempData["MensajeRespaldo"] =
                    $"Respaldo creado y verificado: {nombre}. Descárgalo y guárdalo también fuera del servidor.";
            }
            catch (SqlException exception)
            {
                _logger.LogError(exception, "No se pudo crear/verificar el respaldo de SQL Server.");
                TempData["ErrorRespaldo"] =
                    "No se pudo crear o verificar el respaldo. Comprueba los permisos de SQL Server y del directorio de respaldos.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Verificar(
            string nombre,
            CancellationToken cancellationToken)
        {
            try
            {
                await _backupService.VerificarAsync(nombre, cancellationToken);
                TempData["MensajeRespaldo"] = $"El respaldo {nombre} pasó la verificación de SQL Server.";
            }
            catch (SqlException exception)
            {
                _logger.LogError(exception, "No se pudo verificar el respaldo {BackupName}.", nombre);
                TempData["ErrorRespaldo"] = "SQL Server no pudo verificar el archivo de respaldo.";
            }
            catch (FileNotFoundException)
            {
                TempData["ErrorRespaldo"] = "No se encontró el archivo de respaldo.";
            }
            catch (ArgumentException)
            {
                return BadRequest();
            }

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Descargar(string nombre)
        {
            try
            {
                var ruta = _backupService.ObtenerRutaDescargable(nombre);
                if (!System.IO.File.Exists(ruta))
                {
                    return NotFound();
                }

                return PhysicalFile(
                    ruta,
                    "application/octet-stream",
                    nombre,
                    enableRangeProcessing: true);
            }
            catch (ArgumentException)
            {
                return BadRequest();
            }
        }
    }
}
