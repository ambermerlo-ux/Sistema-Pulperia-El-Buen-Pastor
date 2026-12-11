using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;
using PulperiaElBuenPastor.ViewModels;

namespace PulperiaElBuenPastor.Controllers
{
    public class ProductosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductosController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- Catálogo ----------

        public async Task<IActionResult> Index(string? buscar, int? categoriaId, bool soloBajos = false)
        {
            var consulta = _context.Productos.Include(p => p.Categoria).AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
                consulta = consulta.Where(p => p.Codigo.Contains(buscar) || p.Nombre.Contains(buscar));

            if (categoriaId.HasValue)
                consulta = consulta.Where(p => p.CategoriaId == categoriaId);

            if (soloBajos)
                consulta = consulta.Where(p => p.Existencia <= p.StockMinimo);

            ViewData["Buscar"] = buscar;
            ViewData["SoloBajos"] = soloBajos;
            ViewBag.Categorias = new SelectList(
                await _context.Categorias.OrderBy(c => c.Nombre).ToListAsync(),
                "CategoriaId", "Nombre", categoriaId);

            return View(await consulta.OrderBy(p => p.Nombre).ToListAsync());
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Create()
        {
            await CargarCategorias();
            return View(new Producto());
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Codigo,Nombre,Unidad,Costo,Precio,StockMinimo,CategoriaId")] Producto producto)
        {
            if (await _context.Productos.AnyAsync(p => p.Codigo == producto.Codigo))
                ModelState.AddModelError("Codigo", "Ya existe un producto con ese código.");

            if (ModelState.IsValid)
            {
                producto.Estado = true;
                producto.Existencia = 0; // el stock solo cambia con movimientos
                _context.Add(producto);
                await _context.SaveChangesAsync();
                TempData["Ok"] = "Producto creado. Registra una entrada para cargar su existencia.";
                return RedirectToAction(nameof(Index));
            }

            await CargarCategorias(producto.CategoriaId);
            return View(producto);
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var producto = await _context.Productos.FindAsync(id);
            if (producto == null) return NotFound();

            await CargarCategorias(producto.CategoriaId);
            return View(producto);
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProductoId,Codigo,Nombre,Unidad,Costo,Precio,StockMinimo,Estado,CategoriaId")] Producto datos)
        {
            if (id != datos.ProductoId) return NotFound();

            if (await _context.Productos.AnyAsync(p => p.Codigo == datos.Codigo && p.ProductoId != datos.ProductoId))
                ModelState.AddModelError("Codigo", "Ya existe un producto con ese código.");

            if (ModelState.IsValid)
            {
                var producto = await _context.Productos.FindAsync(id);
                if (producto == null) return NotFound();

                // Se copian solo estos campos: la existencia NO se toca aquí
                producto.Codigo = datos.Codigo;
                producto.Nombre = datos.Nombre;
                producto.Unidad = datos.Unidad;
                producto.Costo = datos.Costo;
                producto.Precio = datos.Precio;
                producto.StockMinimo = datos.StockMinimo;
                producto.Estado = datos.Estado;
                producto.CategoriaId = datos.CategoriaId;

                await _context.SaveChangesAsync();
                TempData["Ok"] = "Producto actualizado.";
                return RedirectToAction(nameof(Index));
            }

            await CargarCategorias(datos.CategoriaId);
            return View(datos);
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto != null)
            {
                producto.Estado = !producto.Estado;
                await _context.SaveChangesAsync();
                TempData["Ok"] = producto.Estado ? "Producto activado." : "Producto desactivado.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ---------- Entradas y salidas ----------

        [Authorize(Roles = "Administrador,Cajero")]
        public async Task<IActionResult> Movimiento(int? productoId)
        {
            await CargarProductos(productoId);
            return View(new MovimientoViewModel { ProductoId = productoId ?? 0 });
        }

        [Authorize(Roles = "Administrador,Cajero")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Movimiento(MovimientoViewModel m)
        {
            if (m.Tipo != "Entrada" && m.Tipo != "Salida")
                ModelState.AddModelError("Tipo", "Tipo de movimiento no válido.");

            if (m.ProductoId == 0)
                ModelState.AddModelError("ProductoId", "Selecciona un producto.");

            if (m.Cantidad <= 0)
                ModelState.AddModelError("Cantidad", "La cantidad debe ser mayor que cero.");

            Producto? producto = null;
            if (m.ProductoId != 0)
            {
                producto = await _context.Productos.FindAsync(m.ProductoId);
                if (producto == null || !producto.Estado)
                    ModelState.AddModelError("ProductoId", "El producto no existe o está inactivo.");
                else if (m.Tipo == "Salida" && m.Cantidad > producto.Existencia)
                    ModelState.AddModelError("Cantidad", $"No hay suficiente existencia (actual: {producto.Existencia:0.##}).");
            }

            if (!ModelState.IsValid || producto == null)
            {
                await CargarProductos(m.ProductoId);
                return View(m);
            }

            var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var cambio = m.Tipo == "Entrada" ? m.Cantidad : -m.Cantidad;

            using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                producto.Existencia += cambio;

                _context.MovimientosInventarios.Add(new MovimientosInventario
                {
                    ProductoId = producto.ProductoId,
                    UsuarioId = usuarioId,
                    TipoMovimiento = m.Tipo,
                    Cantidad = m.Cantidad,
                    Motivo = m.Motivo,
                    Fecha = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            TempData["Ok"] = $"{m.Tipo} registrada. Existencia actual de {producto.Nombre}: {producto.Existencia:0.##}.";
            return RedirectToAction(nameof(Historial), new { productoId = producto.ProductoId });
        }

        // ---------- Historial ----------

        public async Task<IActionResult> Historial(int? productoId)
        {
            var consulta = _context.MovimientosInventarios
                .Include(x => x.Producto)
                .Include(x => x.Usuario)
                .AsQueryable();

            if (productoId.HasValue)
                consulta = consulta.Where(x => x.ProductoId == productoId);

            ViewData["Producto"] = productoId.HasValue
                ? (await _context.Productos.FindAsync(productoId))?.Nombre
                : null;

            return View(await consulta.OrderByDescending(x => x.Fecha).Take(200).ToListAsync());
        }

        // ---------- Auxiliares ----------

        private async Task CargarCategorias(int? seleccionada = null)
        {
            var categorias = await _context.Categorias.Where(c => c.Estado).OrderBy(c => c.Nombre).ToListAsync();
            ViewBag.CategoriaId = new SelectList(categorias, "CategoriaId", "Nombre", seleccionada);
        }

        private async Task CargarProductos(int? seleccionado = null)
        {
            var productos = await _context.Productos.Where(p => p.Estado).OrderBy(p => p.Nombre).ToListAsync();
            ViewBag.Productos = new SelectList(
                productos.Select(p => new { p.ProductoId, Texto = $"{p.Codigo} - {p.Nombre} (existencia: {p.Existencia:0.##})" }),
                "ProductoId", "Texto", seleccionado);
        }
    }
}