using Microsoft.AspNetCore.Identity;

namespace sistema_reparacion_telefonos.Services
{
    public static class AdministradorInitializer
    {
        private const string CorreoPredeterminado =
            "admin@reparaciontelefonos.local";

        public static async Task CrearAdministradorAsync(
            IServiceProvider serviceProvider,
            IConfiguration configuration)
        {
            var correo = configuration["AdministradorInicial:Correo"]
                ?? CorreoPredeterminado;
            var contrasena = configuration["AdministradorInicial:Contrasena"];
            var correoTecnico = configuration["TecnicoInicial:Correo"];

            if (!string.IsNullOrWhiteSpace(correoTecnico) &&
                string.Equals(
                    correo.Trim(),
                    correoTecnico.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "La cuenta inicial del administrador debe ser distinta de la cuenta inicial del técnico.");
            }

            if (string.IsNullOrWhiteSpace(contrasena))
            {
                return;
            }

            using var scope = serviceProvider.CreateScope();
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            correo = correo.Trim();
            var usuario = await userManager.FindByEmailAsync(correo);
            if (usuario == null)
            {
                usuario = new IdentityUser
                {
                    UserName = correo,
                    Email = correo,
                    EmailConfirmed = true
                };

                var resultado = await userManager.CreateAsync(
                    usuario,
                    contrasena);
                if (!resultado.Succeeded)
                {
                    var errores = string.Join(
                        "; ",
                        resultado.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"No se pudo crear el administrador: {errores}");
                }
            }

            if (await userManager.IsInRoleAsync(usuario, "Tecnico"))
            {
                var resultadoTecnico = await userManager.RemoveFromRoleAsync(
                    usuario,
                    "Tecnico");
                if (!resultadoTecnico.Succeeded)
                {
                    var errores = string.Join(
                        "; ",
                        resultadoTecnico.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"No se pudo separar la cuenta Administrador del rol Técnico: {errores}");
                }
            }

            if (!await userManager.IsInRoleAsync(usuario, "Administrador"))
            {
                var resultadoRol = await userManager.AddToRoleAsync(
                    usuario,
                    "Administrador");
                if (!resultadoRol.Succeeded)
                {
                    var errores = string.Join(
                        "; ",
                        resultadoRol.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"No se pudo asignar el rol Administrador: {errores}");
                }
            }

            var otrosAdministradores = await userManager.GetUsersInRoleAsync(
                "Administrador");
            foreach (var otroAdministrador in otrosAdministradores.Where(
                administrador => administrador.Id != usuario.Id))
            {
                var resultadoRol = await userManager.RemoveFromRoleAsync(
                    otroAdministrador,
                    "Administrador");

                if (!resultadoRol.Succeeded)
                {
                    var errores = string.Join(
                        "; ",
                        resultadoRol.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"No se pudo quitar el rol Administrador de {otroAdministrador.Email}: {errores}");
                }
            }
        }
    }
}
