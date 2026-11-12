using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;

namespace sistema_reparacion_telefonos.Services
{
    public static class InventarioInitializer
    {
        private static readonly Repuesto[] CatalogoInicial =
        {
            new() { Codigo = "PANTALLA", Nombre = "Pantalla", Descripcion = "Módulo de pantalla para teléfono celular.", StockMinimo = 2 },
            new() { Codigo = "BATERIA", Nombre = "Batería", Descripcion = "Batería de reemplazo para teléfono celular.", StockMinimo = 2 },
            new() { Codigo = "CARGA", Nombre = "Conector de carga", Descripcion = "Puerto o módulo de carga para teléfono celular.", StockMinimo = 2 },
            new() { Codigo = "FLEX-CARGA", Nombre = "Flex de carga", Descripcion = "Cable flex de puerto de carga.", StockMinimo = 2 },
            new() { Codigo = "CAM-FRONTAL", Nombre = "Cámara frontal", Descripcion = "Módulo de cámara frontal.", StockMinimo = 1 },
            new() { Codigo = "CAM-TRASERA", Nombre = "Cámara trasera", Descripcion = "Módulo de cámara trasera.", StockMinimo = 1 },
            new() { Codigo = "ALTAVOZ", Nombre = "Altavoz", Descripcion = "Altavoz principal para teléfono celular.", StockMinimo = 1 },
            new() { Codigo = "AURICULAR", Nombre = "Auricular", Descripcion = "Auricular interno para llamadas.", StockMinimo = 1 },
            new() { Codigo = "MICROFONO", Nombre = "Micrófono", Descripcion = "Micrófono de reemplazo para teléfono celular.", StockMinimo = 1 },
            new() { Codigo = "FLEX-ENCENDIDO", Nombre = "Flex de encendido", Descripcion = "Botón y cable flex de encendido.", StockMinimo = 1 },
            new() { Codigo = "TAPA-TRASERA", Nombre = "Tapa trasera", Descripcion = "Cubierta posterior de teléfono celular.", StockMinimo = 1 },
            new() { Codigo = "BANDEJA-SIM", Nombre = "Bandeja SIM", Descripcion = "Bandeja para tarjeta SIM.", StockMinimo = 1 },
            new() { Codigo = "VIDRIO-CAM", Nombre = "Vidrio de cámara", Descripcion = "Cristal protector de cámara trasera.", StockMinimo = 1 },
            new() { Codigo = "ADHESIVO", Nombre = "Adhesivo de montaje", Descripcion = "Adhesivo para ensamblaje de pantalla y tapa.", StockMinimo = 5 },
            new() { Codigo = "TORNILLOS", Nombre = "Juego de tornillos", Descripcion = "Tornillos de reemplazo para reparaciones.", StockMinimo = 5 }
        };

        public static async Task InicializarAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var codigosExistentes = await context.Repuestos
                .Select(r => r.Codigo)
                .ToListAsync();
            var conjuntoCodigos = codigosExistentes.ToHashSet(
                StringComparer.OrdinalIgnoreCase);

            var nuevos = CatalogoInicial
                .Where(r => !conjuntoCodigos.Contains(r.Codigo))
                .ToList();

            if (nuevos.Count == 0)
            {
                return;
            }

            context.Repuestos.AddRange(nuevos);
            await context.SaveChangesAsync();
        }
    }
}
