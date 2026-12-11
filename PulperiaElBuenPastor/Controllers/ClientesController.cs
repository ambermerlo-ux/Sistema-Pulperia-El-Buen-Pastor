using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Controllers
{
    [Authorize]
    public class ClientesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClientesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Clientes
        public async Task<IActionResult> Index()
        {
            var clientes = await _context.Clientes
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            return View(clientes);
        }

        // GET: /Clientes/Create
        public IActionResult Create()
        {
            return View(new Cliente());
        }

        // POST: /Clientes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,Telefono")] Cliente cliente)
        {
            cliente.Estado = true;

            if (ModelState.IsValid)
            {
                _context.Add(cliente);
                await _context.SaveChangesAsync();
                TempData["Ok"] = "Cliente registrado correctamente.";
                return RedirectToAction(nameof(Index));
            }

            return View(cliente);
        }

        // GET: /Clientes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound();

            return View(cliente);
        }

        // POST: /Clientes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ClienteId,Nombre,Telefono,Estado")] Cliente cliente)
        {
            if (id != cliente.ClienteId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(cliente);
                    await _context.SaveChangesAsync();
                    TempData["Ok"] = "Cliente actualizado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Clientes.AnyAsync(e => e.ClienteId == cliente.ClienteId))
                        return NotFound();
                    throw;
                }
            }

            return View(cliente);
        }

        // POST: /Clientes/ToggleEstado/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEstado(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null)
            {
                TempData["Error"] = "El cliente no existe.";
                return RedirectToAction(nameof(Index));
            }

            cliente.Estado = !cliente.Estado;
            await _context.SaveChangesAsync();

            TempData["Ok"] = cliente.Estado
                ? $"Cliente '{cliente.Nombre}' activado."
                : $"Cliente '{cliente.Nombre}' desactivado.";

            return RedirectToAction(nameof(Index));
        }

        // POST: /Clientes/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null)
            {
                TempData["Error"] = "El cliente no existe.";
                return RedirectToAction(nameof(Index));
            }

            bool tieneVentas = await _context.Ventas.AnyAsync(v => v.ClienteId == id);
            if (tieneVentas)
            {
                TempData["Error"] = "No se puede eliminar el cliente porque tiene ventas o fiados registrados.";
                return RedirectToAction(nameof(Index));
            }

            _context.Clientes.Remove(cliente);
            await _context.SaveChangesAsync();
            TempData["Ok"] = "Cliente eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }
    }
}