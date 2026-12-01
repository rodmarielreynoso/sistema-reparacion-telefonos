using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using sistema_reparacion_telefonos.Data;
using sistema_reparacion_telefonos.Models;
using sistema_reparacion_telefonos.Services;

namespace sistema_reparacion_telefonos.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IAuthenticationSchemeProvider _schemeProvider;
        private readonly ISmtpEmailSender _emailSender;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            IAuthenticationSchemeProvider schemeProvider,
            ISmtpEmailSender emailSender,
            ApplicationDbContext context,
            ILogger<AccountController> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _schemeProvider = schemeProvider;
            _emailSender = emailSender;
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return await RedirigirSegunRolAsync(User);
            }

            ViewData["ReturnUrl"] = returnUrl;
            await SetExternalProvidersAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                await SetExternalProvidersAsync();
                return View(model);
            }

            var resultado = await _signInManager.PasswordSignInAsync(
                model.Correo,
                model.Contrasena,
                model.Recordarme,
                lockoutOnFailure: true);

            if (resultado.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                var usuario = await _userManager.FindByEmailAsync(model.Correo);
                if (usuario != null)
                {
                    return await RedirigirSegunRolAsync(usuario);
                }

                return RedirectToAction("Index", "Home");
            }

            if (resultado.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La cuenta está bloqueada temporalmente. Intenta más tarde.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Correo o contraseña incorrectos.");
            }

            await SetExternalProvidersAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExternalLogin(
            string provider,
            string? returnUrl = null)
        {
            if (provider is not ("Google" or "Apple") ||
                await _schemeProvider.GetSchemeAsync(provider) is null)
            {
                TempData["MensajeErrorLogin"] =
                    "Ese método de inicio de sesión no está configurado.";
                return RedirectToAction(nameof(Login));
            }

            var safeReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            var callbackUrl = Url.Action(
                nameof(ExternalLoginCallback),
                values: new { returnUrl = safeReturnUrl });
            var properties = new AuthenticationProperties
            {
                RedirectUri = callbackUrl
            };

            return Challenge(properties, provider);
        }

        [HttpGet]
        public async Task<IActionResult> ExternalLoginCallback(
            string? returnUrl = null,
            string? remoteError = null)
        {
            if (!string.IsNullOrEmpty(remoteError))
            {
                TempData["MensajeErrorLogin"] =
                    "No se pudo completar el inicio de sesión externo. Inténtalo nuevamente.";
                return RedirectToAction(nameof(Login));
            }

            var externalInfo = await _signInManager.GetExternalLoginInfoAsync();
            if (externalInfo is null)
            {
                TempData["MensajeErrorLogin"] =
                    "No se pudo verificar la cuenta externa. Inténtalo nuevamente.";
                return RedirectToAction(nameof(Login));
            }

            var signInResult = await _signInManager.ExternalLoginSignInAsync(
                externalInfo.LoginProvider,
                externalInfo.ProviderKey,
                isPersistent: false,
                bypassTwoFactor: true);

            if (signInResult.Succeeded)
            {
                if (Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl!);
                }

                var signedInUser = await _userManager.FindByLoginAsync(
                    externalInfo.LoginProvider,
                    externalInfo.ProviderKey);
                if (signedInUser is not null)
                {
                    return await RedirigirSegunRolAsync(signedInUser);
                }

                _logger.LogError(
                    "El inicio externo {Provider} tuvo éxito sin encontrar la cuenta asociada.",
                    externalInfo.LoginProvider);
                await _signInManager.SignOutAsync();
                TempData["MensajeErrorLogin"] =
                    "No se pudo encontrar la cuenta vinculada. Inténtalo nuevamente.";
                return RedirectToAction(nameof(Login));
            }

            if (signInResult.IsLockedOut)
            {
                TempData["MensajeErrorLogin"] =
                    "La cuenta está bloqueada temporalmente. Intenta más tarde.";
                return RedirectToAction(nameof(Login));
            }

            var email = externalInfo.Principal.FindFirstValue(ClaimTypes.Email)
                ?? externalInfo.Principal.FindFirstValue("email");
            if (string.IsNullOrWhiteSpace(email) ||
                !EmailVerificado(externalInfo.Principal))
            {
                TempData["MensajeErrorLogin"] =
                    "El proveedor no confirmó un correo válido. No se creó ninguna cuenta.";
                return RedirectToAction(nameof(Login));
            }

            email = email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser is not null)
            {
                TempData["MensajeErrorLogin"] =
                    "Ese correo ya tiene una cuenta. Inicia sesión con tu método habitual.";
                return RedirectToAction(nameof(Login));
            }

            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                TempData["MensajeErrorLogin"] =
                    "No se pudo crear la cuenta. Verifica los datos e inténtalo nuevamente.";
                return RedirectToAction(nameof(Login));
            }

            var loginResult = await _userManager.AddLoginAsync(user, externalInfo);
            if (!loginResult.Succeeded)
            {
                await DeleteExternalUserAsync(user);
                TempData["MensajeErrorLogin"] =
                    "No se pudo asociar la cuenta externa. Inténtalo nuevamente.";
                return RedirectToAction(nameof(Login));
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "Cliente");
            if (!roleResult.Succeeded)
            {
                await DeleteExternalUserAsync(user);
                TempData["MensajeErrorLogin"] =
                    "No se pudo completar el registro de cliente.";
                return RedirectToAction(nameof(Login));
            }

            var normalizedEmail = email.ToUpperInvariant();
            var existingClient = await _context.Clientes
                .FirstOrDefaultAsync(cliente =>
                    cliente.Correo.ToUpper() == normalizedEmail &&
                    cliente.IdentityUserId == null);

            try
            {
                if (existingClient is not null)
                {
                    existingClient.IdentityUserId = user.Id;
                }
                else
                {
                    _context.Clientes.Add(new Cliente
                    {
                        Nombre = ExternalDisplayName(externalInfo.Principal, email),
                        Correo = email,
                        IdentityUserId = user.Id
                    });
                }

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(
                    exception,
                    "No se pudo crear el perfil del cliente para la cuenta externa {Email}.",
                    email);
                await DeleteExternalUserAsync(user);
                TempData["MensajeErrorLogin"] =
                    "No se pudo guardar el perfil de cliente. Inténtalo nuevamente.";
                return RedirectToAction(nameof(Login));
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl!)
                : RedirectToAction("Index", "MiPanel");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            var user = await _userManager.FindByEmailAsync(email);
            if (user is not null)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(
                    Encoding.UTF8.GetBytes(token));
                var resetUrl = Url.Action(
                    nameof(ResetPassword),
                    "Account",
                    new { email, token = encodedToken },
                    Request.Scheme);

                try
                {
                    var safeUrl = HtmlEncoder.Default.Encode(resetUrl ?? string.Empty);
                    await _emailSender.SendAsync(
                        email,
                        "Restablecer contraseña",
                        $"<p>Recibimos una solicitud para restablecer tu contraseña.</p>" +
                        $"<p><a href=\"{safeUrl}\">Crear una contraseña nueva</a></p>" +
                        "<p>Si no solicitaste este cambio, puedes ignorar este mensaje.</p>");
                }
                catch (Exception exception) when (
                    exception is SmtpException or InvalidOperationException)
                {
                    _logger.LogError(
                        exception,
                        "No se pudo enviar el correo de restablecimiento a {Email}.",
                        email);
                }
            }

            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ResetPassword(string? email = null, string? token = null)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction(nameof(ForgotPasswordConfirmation));
            }

            return View(new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user is null)
            {
                return RedirectToAction(nameof(ForgotPasswordConfirmation));
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(model.Token));
            }
            catch (FormatException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El enlace de recuperación no es válido o ha expirado.");
                return View(model);
            }

            var result = await _userManager.ResetPasswordAsync(
                user,
                decodedToken,
                model.Password);

            if (result.Succeeded)
            {
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return RedirectToAction("Index", "Home");
        }

        private Task<IActionResult> RedirigirSegunRolAsync(ClaimsPrincipal usuario)
        {
            if (usuario.IsInRole("Administrador") ||
                usuario.IsInRole("Tecnico"))
            {
                return Task.FromResult<IActionResult>(
                    RedirectToAction("Index", "Home"));
            }

            if (usuario.IsInRole("Cliente"))
            {
                return Task.FromResult<IActionResult>(
                    RedirectToAction("Index", "MiPanel"));
            }

            return Task.FromResult<IActionResult>(
                RedirectToAction("Index", "Home"));
        }

        private async Task SetExternalProvidersAsync()
        {
            var schemes = await _schemeProvider.GetAllSchemesAsync();
            ViewBag.ExternalProviders = schemes
                .Where(scheme => scheme.Name is "Google" or "Apple")
                .Select(scheme => scheme.Name)
                .ToArray();
        }

        private static bool EmailVerificado(ClaimsPrincipal principal)
        {
            return principal.Claims.Any(claim =>
                claim.Type.EndsWith(
                    "email_verified",
                    StringComparison.OrdinalIgnoreCase) &&
                claim.Value is "true" or "1");
        }

        private static string ExternalDisplayName(
            ClaimsPrincipal principal,
            string email)
        {
            var name = principal.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrWhiteSpace(name))
            {
                var givenName = principal.FindFirstValue(ClaimTypes.GivenName)
                    ?? principal.FindFirstValue("given_name");
                var familyName = principal.FindFirstValue(ClaimTypes.Surname)
                    ?? principal.FindFirstValue("family_name");
                name = $"{givenName} {familyName}".Trim();
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                name = email.Split('@')[0];
            }

            return name.Length <= 100 ? name : name[..100];
        }

        private async Task DeleteExternalUserAsync(IdentityUser user)
        {
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                _logger.LogError(
                    "No se pudo eliminar la cuenta externa incompleta {UserId}: {Errors}",
                    user.Id,
                    string.Join("; ", result.Errors.Select(error => error.Description)));
            }
        }

        private async Task<IActionResult> RedirigirSegunRolAsync(IdentityUser usuario)
        {
            if (await _userManager.IsInRoleAsync(usuario, "Administrador") ||
                await _userManager.IsInRoleAsync(usuario, "Tecnico"))
            {
                return RedirectToAction("Index", "Home");
            }

            if (await _userManager.IsInRoleAsync(usuario, "Cliente"))
            {
                return RedirectToAction("Index", "MiPanel");
            }

            return RedirectToAction("Index", "Home");
        }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [DataType(DataType.Password)]
        public string Contrasena { get; set; } = string.Empty;

        public bool Recordarme { get; set; }
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Introduce un correo válido.")]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(
            100,
            MinimumLength = 8,
            ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Debes confirmar la contraseña.")]
        [DataType(DataType.Password)]
        [Compare(
            nameof(Password),
            ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}