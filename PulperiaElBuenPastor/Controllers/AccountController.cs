using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string usuario, string password, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Escribe tu usuario y contraseña.");
                return View();
            }

            var user = await _context.Usuarios
                .Include(u => u.Rol)
                .FirstOrDefaultAsync(u => u.Usuario1 == usuario);

            if (user == null || !user.Estado || !ClaveValida(password, user.ClaveHash))
            {
                ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
                return View();
            }

            var nombreRol = user.Rol?.Nombre ?? string.Empty;

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UsuarioId.ToString()),
                new(ClaimTypes.Name, user.Usuario1),
                new("NombreCompleto", user.Nombre),
                new(ClaimTypes.Role, nombreRol)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Register()
        {
            ViewBag.Roles = await _context.Roles
                .OrderBy(r => r.Nombre)
                .ToListAsync();

            return View();
        }

        [AllowAnonymous]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            string nombre,
            string usuario,
            string password,
            string confirmarPassword,
            int rolId)
        {
            ViewBag.Roles = await _context.Roles
                .OrderBy(r => r.Nombre)
                .ToListAsync();

            if (string.IsNullOrWhiteSpace(nombre))
                ModelState.AddModelError("", "Escribe tu nombre completo.");

            if (string.IsNullOrWhiteSpace(usuario))
                ModelState.AddModelError("", "Escribe un nombre de usuario.");

            if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
                ModelState.AddModelError("", "La contraseña debe tener al menos 4 caracteres.");

            if (password != confirmarPassword)
                ModelState.AddModelError("", "Las contraseñas no coinciden.");

            var rolExiste = await _context.Roles.AnyAsync(r => r.RoleId == rolId);
            if (!rolExiste)
                ModelState.AddModelError("", "Selecciona un rol válido.");

            var usuarioLimpio = (usuario ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(usuarioLimpio) &&
                await _context.Usuarios.AnyAsync(u => u.Usuario1 == usuarioLimpio))
            {
                ModelState.AddModelError("", "Ese nombre de usuario ya existe.");
            }

            if (!ModelState.IsValid)
                return View();

            var nuevoUsuario = new Usuario
            {
                Nombre = nombre.Trim(),
                Usuario1 = usuarioLimpio,
                ClaveHash = BCrypt.Net.BCrypt.HashPassword(password),
                RolId = rolId,
                Estado = true
            };

            _context.Usuarios.Add(nuevoUsuario);
            await _context.SaveChangesAsync();

            TempData["Ok"] = $"Usuario '{nuevoUsuario.Usuario1}' creado correctamente. Ya puedes iniciar sesión con tu contraseña.";
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private static bool ClaveValida(string password, string? claveHash)
        {
            if (string.IsNullOrWhiteSpace(claveHash))
                return false;

            // 1. Validar hash BCrypt ($2a$, $2b$, $2y$)
            if (claveHash.StartsWith("$2a$") || claveHash.StartsWith("$2b$") || claveHash.StartsWith("$2y$"))
            {
                try
                {
                    return BCrypt.Net.BCrypt.Verify(password, claveHash);
                }
                catch
                {
                    return false;
                }
            }

            // 2. Validar hash SHA-256 en hexadecimal (ej. usuario 'cajero')
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            var sha256Hex = Convert.ToHexString(bytes);

            return string.Equals(sha256Hex, claveHash.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}