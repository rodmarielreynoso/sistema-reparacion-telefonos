using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;

namespace sistema_reparacion_telefonos.Controllers
{
    public class ConsultaReparacionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ConsultaReparacionController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Mostrar el formulario de consulta
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // Buscar una reparación por código de seguimiento o teléfono.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            string criterioBusqueda)
        {
            if (string.IsNullOrWhiteSpace(criterioBusqueda))
            {
                ViewBag.Mensaje = "Introduce tu código de seguimiento o teléfono.";
                return View();
            }

            criterioBusqueda = criterioBusqueda.Trim();

            var consultaReparaciones = _context.Reparaciones
                .AsNoTracking()
                .Include(r => r.Dispositivo)
                    .ThenInclude(d => d!.Cliente);

            var reparacion = await consultaReparaciones.FirstOrDefaultAsync(r =>
                r.CodigoSeguimiento == criterioBusqueda);

            if (reparacion == null)
            {
                var telefono = string.Concat(
                    criterioBusqueda.Where(caracter =>
                        caracter >= '0' && caracter <= '9'));

                if (telefono.Length > 0)
                {
                    reparacion = await consultaReparaciones
                        .Where(r =>
                            r.Dispositivo != null &&
                            r.Dispositivo.Cliente != null &&
                            r.Dispositivo.Cliente.Telefono
                                .Replace(" ", "")
                                .Replace("-", "")
                                .Replace("(", "")
                                .Replace(")", "")
                                .Replace("+", "")
                                .Replace(".", "") == telefono)
                        .OrderByDescending(r => r.FechaIngreso)
                        .FirstOrDefaultAsync();
                }
            }

            if (reparacion == null)
            {
                ViewBag.Mensaje =
                    "No se encontró una reparación con ese código o teléfono. Verifica los datos e inténtalo de nuevo.";
                ViewBag.CriterioBusqueda = criterioBusqueda;
                return View();
            }

            return View("Resultado", reparacion);
        }
    }
}