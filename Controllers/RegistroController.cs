using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Services;

namespace sistema_reparacion_telefonos.Controllers
{
    [AllowAnonymous]
    public class RegistroController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IAuthenticationSchemeProvider _schemeProvider;
        private readonly ISmtpEmailSender _emailSender;
        private readonly ILogger<RegistroController> _logger;

        public RegistroController(
            UserManager<IdentityUser> userManager,
            ApplicationDbContext context,
            IAuthenticationSchemeProvider schemeProvider,
            ISmtpEmailSender emailSender,
            ILogger<RegistroController> logger)
        {
            _userManager = userManager;
            _context = context;
            _schemeProvider = schemeProvider;
            _emailSender = emailSender;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            await SetExternalProvidersAsync();
            return View(new RegistroViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(RegistroViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await SetExternalProvidersAsync();
                return View(model);
            }

            var correo = model.Correo.Trim();
            var correoNormalizado = correo.ToUpperInvariant();
            var clienteExistente = await _context.Clientes
                .FirstOrDefaultAsync(cliente =>
                    cliente.IdentityUserId == null &&
                    cliente.Correo.ToUpper() == correoNormalizado);

            var usuarioExistente =
                await _userManager.FindByEmailAsync(correo);

            if (usuarioExistente != null)
            {
                if (!usuarioExistente.EmailConfirmed &&
                    clienteExistente != null &&
                    await _userManager.CheckPasswordAsync(
                        usuarioExistente,
                        model.Contrasena))
                {
                    if (await EnviarConfirmacionCorreoAsync(
                        usuarioExistente,
                        correo))
                    {
                        TempData["MensajeRegistro"] =
                            "Te enviamos un nuevo enlace para confirmar tu correo y vincular tu historial.";
                        return RedirectToAction("Login", "Account");
                    }

                    ModelState.AddModelError(
                        string.Empty,
                        "No se pudo enviar el correo de confirmación. Inténtalo nuevamente más tarde.");
                    await SetExternalProvidersAsync();
                    return View(model);
                }

                ModelState.AddModelError(
                    nameof(model.Correo),
                    "Este correo ya está registrado.");

                await SetExternalProvidersAsync();
                return View(model);
            }

            // Crear la cuenta de Identity
            var usuario = new IdentityUser
            {
                UserName = correo,
                Email = correo,
                EmailConfirmed = false
            };

            var resultado = await _userManager.CreateAsync(
                usuario,
                model.Contrasena);

            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                await SetExternalProvidersAsync();
                return View(model);
            }

            // Asignar el rol Cliente automáticamente
            var resultadoRol = await _userManager.AddToRoleAsync(
                usuario,
                "Cliente");

            if (!resultadoRol.Succeeded)
            {
                await _userManager.DeleteAsync(usuario);

                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo completar el registro. Inténtalo nuevamente.");

                await SetExternalProvidersAsync();
                return View(model);
            }

            if (clienteExistente != null)
            {
                if (!await EnviarConfirmacionCorreoAsync(usuario, correo))
                {
                    await EliminarUsuarioSiEsPosibleAsync(usuario);
                    ModelState.AddModelError(
                        string.Empty,
                        "No se pudo enviar el correo de confirmación. Inténtalo nuevamente más tarde.");
                    await SetExternalProvidersAsync();
                    return View(model);
                }

                TempData["MensajeRegistro"] =
                    "Te enviamos un enlace para confirmar tu correo y vincular tu historial de reparaciones.";
                return RedirectToAction("Login", "Account");
            }

            var cliente = new Cliente
            {
                Nombre = model.Nombre.Trim(),
                Correo = correo,
                Telefono = model.Telefono.Trim(),
                Direccion = model.Direccion.Trim(),
                IdentityUserId = usuario.Id
            };

            try
            {
                _context.Clientes.Add(cliente);
                await _context.SaveChangesAsync();
            }
            catch
            {
                await EliminarUsuarioSiEsPosibleAsync(usuario);

                ModelState.AddModelError(
                    string.Empty,
                    "No se pudo guardar el cliente. Verifica los datos e inténtalo nuevamente.");
                await SetExternalProvidersAsync();
                return View(model);
            }

            TempData["MensajeRegistro"] =
                "Tu cuenta fue creada correctamente. Ya puedes iniciar sesión.";

            return RedirectToAction("Login", "Account");
        }

        private async Task<bool> EnviarConfirmacionCorreoAsync(
            IdentityUser usuario,
            string correo)
        {
            var codigo = await _userManager
                .GenerateEmailConfirmationTokenAsync(usuario);
            var codigoSeguro = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(codigo));
            var enlace = Url.Action(
                nameof(ConfirmarCorreo),
                "Registro",
                new { userId = usuario.Id, code = codigoSeguro },
                Request.Scheme);

            if (enlace == null)
            {
                _logger.LogError(
                    "No se pudo generar el enlace de confirmación para {Email}.",
                    correo);
                return false;
            }

            try
            {
                await _emailSender.SendAsync(
                    correo,
                    "Confirma tu correo para acceder a tu historial",
                    "<p>Confirma que este correo te pertenece para vincular " +
                    "tu cuenta con tu historial de reparaciones.</p>" +
                    $"<p><a href=\"{HtmlEncoder.Default.Encode(enlace)}\">" +
                    "Confirmar correo</a></p>");
                return true;
            }
            catch (Exception exception) when (
                exception is SmtpException or InvalidOperationException)
            {
                _logger.LogError(
                    exception,
                    "No se pudo enviar el enlace de confirmación a {Email}.",
                    correo);
                return false;
            }
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmarCorreo(
            string userId,
            string code)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(code))
            {
                TempData["MensajeErrorLogin"] =
                    "El enlace de confirmación no es válido.";
                return RedirectToAction("Login", "Account");
            }

            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                TempData["MensajeErrorLogin"] =
                    "No se encontró la cuenta que deseas confirmar.";
                return RedirectToAction("Login", "Account");
            }

            string codigoDecodificado;
            try
            {
                codigoDecodificado = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(code));
            }
            catch (FormatException)
            {
                TempData["MensajeErrorLogin"] =
                    "El enlace de confirmación no es válido.";
                return RedirectToAction("Login", "Account");
            }

            await using var transaction = await _context.Database
                .BeginTransactionAsync();
            var resultado = await _userManager.ConfirmEmailAsync(
                usuario,
                codigoDecodificado);
            if (!resultado.Succeeded)
            {
                await transaction.RollbackAsync();
                TempData["MensajeErrorLogin"] =
                    "El enlace venció o ya no es válido. Vuelve a registrarte con los mismos datos para recibir otro enlace.";
                return RedirectToAction("Login", "Account");
            }

            var correoNormalizado = usuario.Email!.ToUpperInvariant();
            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(c =>
                    c.IdentityUserId == null &&
                    c.Correo.ToUpper() == correoNormalizado);
            if (cliente == null)
            {
                await transaction.RollbackAsync();
                TempData["MensajeErrorLogin"] =
                    "No encontramos un perfil de cliente pendiente de vinculación.";
                return RedirectToAction("Login", "Account");
            }

            cliente.IdentityUserId = usuario.Id;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["MensajeRegistro"] =
                "Correo confirmado. Ya puedes iniciar sesión y consultar tus reparaciones.";
            return RedirectToAction("Login", "Account");
        }

        private async Task SetExternalProvidersAsync()
        {
            var schemes = await _schemeProvider.GetAllSchemesAsync();
            ViewBag.ExternalProviders = schemes
                .Where(scheme => scheme.Name is "Google" or "Apple")
                .Select(scheme => scheme.Name)
                .ToArray();
        }

        private async Task EliminarUsuarioSiEsPosibleAsync(IdentityUser usuario)
        {
            var resultado = await _userManager.DeleteAsync(usuario);
            if (!resultado.Succeeded)
            {
                _logger.LogError(
                    "No se pudo eliminar la cuenta incompleta {UserId}: {Errors}",
                    usuario.Id,
                    string.Join("; ", resultado.Errors.Select(error => error.Description)));
            }
        }
    }

    public class RegistroViewModel
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [StringLength(20)]
        public string Telefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "La dirección es obligatoria.")]
        [StringLength(200)]
        public string Direccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(
            100,
            MinimumLength = 8,
            ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        [DataType(DataType.Password)]
        public string Contrasena { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debes confirmar la contraseña.")]
        [DataType(DataType.Password)]
        [Compare(
            nameof(Contrasena),
            ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmarContrasena { get; set; } = string.Empty;
    }
}