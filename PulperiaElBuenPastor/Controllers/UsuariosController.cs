using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Controllers
{
    public class UsuariosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UsuariosController(ApplicationDbContext context)
        {
            _context = context;
        }

        private bool EstaLogueado() => !string.IsNullOrEmpty(HttpContext.Session.GetString("Usuario"));

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password ?? string.Empty));
            return Convert.ToHexString(bytes);
        }

        private SelectList ObtenerRolesSelect(object? rolSeleccionado = null)
        {
            var roles = _context.Roles
                .OrderBy(r => r.Nombre)
                .ToList();
            return new SelectList(roles, "RolId", "Nombre", rolSeleccionado);
        }

        public IActionResult Index()
        {
            if (!EstaLogueado()) return RedirectToAction("Login", "Account");

            var usuarios = _context.Usuarios
                .Include(u => u.Rol)
                .OrderBy(u => u.Nombre)
                .ToList();

            return View(usuarios);
        }

        public IActionResult Create()
        {
            if (!EstaLogueado()) return RedirectToAction("Login", "Account");

            ViewBag.Roles = ObtenerRolesSelect();
            return View(new Usuario { Estado = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Usuario usuario, string? ClaveTexto, string? Clave)
        {
            if (!EstaLogueado()) return RedirectToAction("Login", "Account");

            usuario.Nombre = (usuario.Nombre ?? string.Empty).Trim();
            usuario.Usuario1 = (usuario.Usuario1 ?? string.Empty).Trim();

            var claveIngresada = !string.IsNullOrWhiteSpace(ClaveTexto)
                ? ClaveTexto
                : (!string.IsNullOrWhiteSpace(Clave) ? Clave : usuario.ClaveHash);

            if (string.IsNullOrWhiteSpace(usuario.Usuario1))
            {
                ModelState.AddModelError("Usuario1", "Debes escribir un nombre de usuario.");
            }

            if (string.IsNullOrWhiteSpace(claveIngresada))
            {
                ModelState.AddModelError("ClaveHash", "Debes escribir una contraseña.");
            }

            var duplicado = _context.Usuarios
                .Any(u => u.Usuario1 != null && u.Usuario1.ToLower() == usuario.Usuario1.ToLower());

            if (duplicado)
            {
                ModelState.AddModelError("Usuario1", $"El usuario '{usuario.Usuario1}' ya existe. Usa otro diferente (ej. cajero1, cajero2).");
            }

            ModelState.Remove("Rol");
            ModelState.Remove("ClaveHash");

            if (ModelState.IsValid)
            {
                usuario.ClaveHash = HashPassword(claveIngresada!);
                _context.Usuarios.Add(usuario);
                _context.SaveChanges();
                TempData["Mensaje"] = $"Usuario '{usuario.Usuario1}' creado correctamente.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Roles = ObtenerRolesSelect(usuario.RolId);
            return View(usuario);
        }

        public IActionResult Edit(int id)
        {
            if (!EstaLogueado()) return RedirectToAction("Login", "Account");

            var usuario = _context.Usuarios.Find(id);
            if (usuario == null) return NotFound();

            ViewBag.Roles = ObtenerRolesSelect(usuario.RolId);
            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, Usuario usuario, string? NuevaClave)
        {
            if (!EstaLogueado()) return RedirectToAction("Login", "Account");

            if (id != usuario.UsuarioId) return NotFound();

            var existente = _context.Usuarios.Find(id);
            if (existente == null) return NotFound();

            usuario.Nombre = (usuario.Nombre ?? string.Empty).Trim();
            usuario.Usuario1 = (usuario.Usuario1 ?? string.Empty).Trim();

            var duplicado = _context.Usuarios
                .Any(u => u.UsuarioId != id && u.Usuario1 != null && u.Usuario1.ToLower() == usuario.Usuario1.ToLower());

            if (duplicado)
            {
                ModelState.AddModelError("Usuario1", $"El usuario '{usuario.Usuario1}' ya está en uso por otra cuenta.");
            }

            ModelState.Remove("Rol");
            ModelState.Remove("ClaveHash");

            if (ModelState.IsValid)
            {
                existente.Nombre = usuario.Nombre;
                existente.Usuario1 = usuario.Usuario1;
                existente.RolId = usuario.RolId;
                existente.Estado = usuario.Estado;

                if (!string.IsNullOrWhiteSpace(NuevaClave))
                {
                    existente.ClaveHash = HashPassword(NuevaClave);
                }

                _context.Usuarios.Update(existente);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Roles = ObtenerRolesSelect(usuario.RolId);
            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (!EstaLogueado()) return RedirectToAction("Login", "Account");

            var usuario = _context.Usuarios.Find(id);
            if (usuario != null)
            {
                _context.Usuarios.Remove(usuario);
                _context.SaveChanges();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}

