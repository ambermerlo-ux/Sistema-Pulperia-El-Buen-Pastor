using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;
using PulperiaElBuenPastor.Services;

namespace PulperiaElBuenPastor.Controllers
{
    [Authorize]
    public class VentasController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly VentaService _ventaService;

        public VentasController(ApplicationDbContext context, VentaService ventaService)
        {
            _context = context;
            _ventaService = ventaService;
        }

        // GET: /Ventas
        public async Task<IActionResult> Index()
        {
            var ventas = await _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Include(v => v.Detalles)
                    .ThenInclude(d => d.Producto)
                .OrderByDescending(v => v.Fecha)
                .ThenByDescending(v => v.VentaId)
                .Take(100)
                .ToListAsync();

            return View(ventas);
        }

        // GET: /Ventas/Create
        public async Task<IActionResult> Create()
        {
            await CargarCatalogosAsync();
            return View(new RegistrarVentaRequest { ModalidadPago = "Contado", Descuento = 0m });
        }

        // POST: /Ventas/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RegistrarVentaRequest request)
        {
            var itemsValidos = (request.Items ?? new List<ItemVentaInput>())
                .Where(i => i.ProductoId > 0 && i.Cantidad > 0)
                .ToList();

            if (itemsValidos.Count == 0)
            {
                ModelState.AddModelError("", "Agrega al menos un producto con cantidad mayor que cero.");
                await CargarCatalogosAsync();
                return View(request);
            }

            int usuarioId = 1;
            var claimId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(claimId, out int parsedId) && parsedId > 0)
            {
                usuarioId = parsedId;
            }

            request.UsuarioId = usuarioId;
            request.Items = itemsValidos;

            var resultado = await _ventaService.RegistrarVentaAsync(request);
            if (!resultado.Exito)
            {
                ModelState.AddModelError("", resultado.Mensaje);
                await CargarCatalogosAsync();
                return View(request);
            }

            TempData["VentaExitosa"] = $"{resultado.Mensaje} Venta #{resultado.VentaId} | Total: L {resultado.Total:N0} | Cambio: L {resultado.Cambio:N0}";
            return RedirectToAction(nameof(Index));
        }

        private async Task CargarCatalogosAsync()
        {
            var productos = await _context.Productos
                .Include(p => p.Categoria)
                .Where(p => p.Estado)
                .OrderBy(p => p.Nombre)
                .Select(p => new
                {
                    p.ProductoId,
                    p.Codigo,
                    p.Nombre,
                    Categoria = p.Categoria != null ? p.Categoria.Nombre : "",
                    p.Unidad,
                    p.Precio,
                    p.Existencia
                })
                .ToListAsync();

            ViewBag.ProductosJson = JsonSerializer.Serialize(productos);

            var clientes = await _context.Clientes
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            ViewBag.ClientesList = new SelectList(clientes, "ClienteId", "Nombre");
        }
    }
}