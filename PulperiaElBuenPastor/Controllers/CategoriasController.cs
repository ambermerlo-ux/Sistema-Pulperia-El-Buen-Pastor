using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class CategoriasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CategoriasController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var categorias = await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync();
            return View(categorias);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var categoria = await _context.Categorias.FirstOrDefaultAsync(c => c.CategoriaId == id);
            if (categoria == null) return NotFound();

            return View(categoria);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Nombre,Descripcion")] Categoria categoria)
        {
            if (await _context.Categorias.AnyAsync(c => c.Nombre == categoria.Nombre))
                ModelState.AddModelError("Nombre", "Ya existe una categoría con ese nombre.");

            if (ModelState.IsValid)
            {
                categoria.Estado = true;
                _context.Add(categoria);
                await _context.SaveChangesAsync();
                TempData["Ok"] = "Categoría creada.";
                return RedirectToAction(nameof(Index));
            }
            return View(categoria);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria == null) return NotFound();

            return View(categoria);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("CategoriaId,Nombre,Descripcion,Estado")] Categoria categoria)
        {
            if (id != categoria.CategoriaId) return NotFound();

            if (await _context.Categorias.AnyAsync(c => c.Nombre == categoria.Nombre && c.CategoriaId != categoria.CategoriaId))
                ModelState.AddModelError("Nombre", "Ya existe una categoría con ese nombre.");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(categoria);
                    await _context.SaveChangesAsync();
                    TempData["Ok"] = "Categoría actualizada.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Categorias.AnyAsync(c => c.CategoriaId == categoria.CategoriaId))
                        return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(categoria);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var categoria = await _context.Categorias.FirstOrDefaultAsync(c => c.CategoriaId == id);
            if (categoria == null) return NotFound();

            return View(categoria);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var categoria = await _context.Categorias.FindAsync(id);
            if (categoria != null)
            {
                categoria.Estado = false;
                await _context.SaveChangesAsync();
                TempData["Ok"] = "Categoría desactivada.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}