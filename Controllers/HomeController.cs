using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public HomeController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Página principal con estadísticas
    public async Task<IActionResult> Index()
    {
        if (!User.IsInRole("Administrador") && !User.IsInRole("Tecnico"))
        {
            var userId = _userManager.GetUserId(User);
            if (!string.IsNullOrWhiteSpace(userId))
            {
                var cliente = await _context.Clientes
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.IdentityUserId == userId);

                ViewBag.NombreCliente = cliente?.Nombre?.Trim();
            }

            return View();
        }

        var reparaciones = _context.Reparaciones.AsQueryable();
        var clientes = _context.Clientes.AsQueryable();
        var dispositivos = _context.Dispositivos.AsQueryable();
        if (!User.IsInRole("Administrador"))
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            reparaciones = reparaciones.Where(r =>
                r.TecnicoResponsableId == userId &&
                r.Dispositivo != null &&
                r.Dispositivo.Cliente != null &&
                r.Dispositivo.Cliente.TecnicoResponsableId == userId);
            clientes = clientes.Where(c =>
                c.TecnicoResponsableId == userId);
            dispositivos = dispositivos.Where(d =>
                d.Cliente != null &&
                d.Cliente.TecnicoResponsableId == userId);
        }

        ViewBag.TotalClientes = await clientes.CountAsync();

        ViewBag.TotalDispositivos = await dispositivos.CountAsync();

        ViewBag.TotalReparaciones = await reparaciones.CountAsync();

        ViewBag.ReparacionesPendientes = await reparaciones
            .CountAsync(r => r.Estado != "Reparado");

        ViewBag.ReparacionesRecientes = await reparaciones
            .Include(r => r.Dispositivo)
            .ThenInclude(d => d!.Cliente)
            .OrderByDescending(r => r.FechaIngreso)
            .Take(5)
            .ToListAsync();

        if (User.IsInRole("Administrador"))
        {
            var reportesInventario = await _context.MovimientosInventario
                .AsNoTracking()
                .Where(m => m.Tipo == "Uso reparación")
                .Include(m => m.Repuesto)
                .Include(m => m.Reparacion)
                    .ThenInclude(r => r!.Dispositivo)
                        .ThenInclude(d => d!.Cliente)
                .OrderByDescending(m => m.Fecha)
                .Take(5)
                .ToListAsync();

            var tecnicoIds = reportesInventario
                .Where(m => m.TecnicoUserId != null)
                .Select(m => m.TecnicoUserId!)
                .Distinct()
                .ToList();
            ViewBag.ReportesInventario = reportesInventario;
            ViewBag.TecnicosReportesInventario = tecnicoIds.Count == 0
                ? new Dictionary<string, string>()
                : await _userManager.Users
                    .Where(u => tecnicoIds.Contains(u.Id))
                    .ToDictionaryAsync(
                        u => u.Id,
                        u => u.Email ?? u.UserName ?? "Usuario");
        }

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id
                ?? HttpContext.TraceIdentifier
        });
    }
}