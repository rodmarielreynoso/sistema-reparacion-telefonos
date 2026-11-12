using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Services;

namespace sistema_reparacion_telefonos.Controllers
{
    [Authorize]
    public class RecibosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly DocumentoPdfService _pdfService;

        public RecibosController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            DocumentoPdfService pdfService)
        {
            _context = context;
            _userManager = userManager;
            _pdfService = pdfService;
        }

        [Authorize(Roles = "Administrador,Tecnico")]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Administrador") &&
                string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var recibos = _context.RecibosPago.AsQueryable();
            if (!User.IsInRole("Administrador"))
            {
                recibos = recibos.Where(r =>
                    r.Pago != null &&
                    r.Pago.Reparacion != null &&
                    r.Pago.Reparacion.TecnicoResponsableId == userId &&
                    r.Pago.Reparacion.Dispositivo != null &&
                    r.Pago.Reparacion.Dispositivo.Cliente != null &&
                    r.Pago.Reparacion.Dispositivo.Cliente.TecnicoResponsableId == userId);
            }

            var resultados = await recibos
                .AsNoTracking()
                .OrderByDescending(r => r.FechaEmision)
                .ToListAsync();
            return View(resultados);
        }

        public async Task<IActionResult> Detalles(int id)
        {
            var recibo = await ObtenerReciboAsync(id);
            if (recibo == null)
            {
                return NotFound();
            }

            if (!await PuedeVerAsync(recibo.Pago?.Reparacion))
            {
                return Forbid();
            }

            return View(recibo);
        }

        public async Task<IActionResult> Pdf(int id)
        {
            var recibo = await ObtenerReciboAsync(id);
            if (recibo == null)
            {
                return NotFound();
            }

            if (!await PuedeVerAsync(recibo.Pago?.Reparacion))
            {
                return Forbid();
            }

            var pdf = _pdfService.CrearRecibo(recibo);
            return File(pdf, "application/pdf", $"Recibo-{recibo.NumeroRecibo}.pdf");
        }

        private Task<Models.ReciboPago?> ObtenerReciboAsync(int id) =>
            _context.RecibosPago
                .AsNoTracking()
                .Include(r => r.Pago)
                    .ThenInclude(p => p!.Reparacion)
                        .ThenInclude(r => r!.Dispositivo)
                            .ThenInclude(d => d!.Cliente)
                .FirstOrDefaultAsync(r => r.Id == id);

        private async Task<bool> PuedeVerAsync(Models.Reparacion? reparacion)
        {
            if (reparacion == null)
            {
                return false;
            }

            if (User.IsInRole("Administrador"))
            {
                return true;
            }

            var userId = _userManager.GetUserId(User);
            if (User.IsInRole("Tecnico"))
            {
                return userId != null &&
                    reparacion.TecnicoResponsableId == userId &&
                    reparacion.Dispositivo?.Cliente?.TecnicoResponsableId == userId;
            }

            return userId != null &&
                reparacion.Dispositivo?.Cliente?.IdentityUserId == userId;
        }
    }
}
