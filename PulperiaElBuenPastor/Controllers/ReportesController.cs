using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Controllers
{
    [Authorize]
    public class ReportesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Reportes
        public async Task<IActionResult> Index(
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null,
            int? usuarioId = null,
            string? modalidad = null,
            int? categoriaId = null,
            bool soloStockBajo = false)
        {
            var inicio = (fechaInicio ?? DateTime.Today.AddDays(-30)).Date;
            var fin = (fechaFin ?? DateTime.Today).Date;
            if (fin < inicio)
            {
                fin = inicio;
            }
            var finInclusive = fin.AddDays(1);

            // ----- Reporte de Ventas -----
            var ventasQuery = _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Where(v => v.Fecha >= inicio && v.Fecha < finInclusive)
                .AsQueryable();

            if (usuarioId.HasValue && usuarioId.Value > 0)
            {
                ventasQuery = ventasQuery.Where(v => v.UsuarioId == usuarioId.Value);
            }

            if (!string.IsNullOrWhiteSpace(modalidad) &&
                !modalidad.Equals("Todas", StringComparison.OrdinalIgnoreCase))
            {
                var mod = modalidad.Trim();
                ventasQuery = ventasQuery.Where(v => v.ModalidadPago == mod);
            }

            var ventasFiltradas = await ventasQuery
                .OrderByDescending(v => v.Fecha)
                .ThenByDescending(v => v.VentaId)
                .ToListAsync();

            // ----- Reporte de Inventario -----
            var productosQuery = _context.Productos
                .Include(p => p.Categoria)
                .Where(p => p.Estado)
                .AsQueryable();

            if (categoriaId.HasValue && categoriaId.Value > 0)
            {
                productosQuery = productosQuery.Where(p => p.CategoriaId == categoriaId.Value);
            }

            if (soloStockBajo)
            {
                productosQuery = productosQuery.Where(p => p.Existencia <= p.StockMinimo);
            }

            var productosFiltrados = await productosQuery
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            var movimientosRecientes = await _context.MovimientosInventarios
                .Include(m => m.Producto)
                .Include(m => m.Usuario)
                .Where(m => m.Fecha >= inicio && m.Fecha < finInclusive)
                .OrderByDescending(m => m.Fecha)
                .ThenByDescending(m => m.MovimientoId)
                .Take(100)
                .ToListAsync();

            // Catálogos para filtros
            var usuarios = await _context.Usuarios
                .OrderBy(u => u.Nombre)
                .ToListAsync();

            var categorias = await _context.Categorias
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            ViewBag.UsuariosList = new SelectList(usuarios, "UsuarioId", "Nombre", usuarioId);
            ViewBag.CategoriasList = new SelectList(categorias, "CategoriaId", "Nombre", categoriaId);

            var vm = new ReportesViewModel
            {
                FechaInicio = inicio,
                FechaFin = fin,
                UsuarioId = usuarioId,
                Modalidad = modalidad ?? "Todas",
                CategoriaId = categoriaId,
                SoloStockBajo = soloStockBajo,

                TotalVentasMonto = ventasFiltradas.Sum(v => v.Total),
                TotalVentasContado = ventasFiltradas.Where(v => v.ModalidadPago == "Contado").Sum(v => v.Total),
                TotalVentasFiado = ventasFiltradas.Where(v => v.ModalidadPago == "Fiado").Sum(v => v.Total),
                CantidadVentas = ventasFiltradas.Count,
                Ventas = ventasFiltradas,

                TotalUnidadesInventario = productosFiltrados.Sum(p => p.Existencia),
                ValorTotalInventario = productosFiltrados.Sum(p => p.Existencia * p.Precio),
                ProductosStockBajo = productosFiltrados.Count(p => p.Existencia <= p.StockMinimo),
                Productos = productosFiltrados,
                Movimientos = movimientosRecientes
            };

            return View(vm);
        }

        public class ReportesViewModel
        {
            public DateTime FechaInicio { get; set; }
            public DateTime FechaFin { get; set; }
            public int? UsuarioId { get; set; }
            public string Modalidad { get; set; } = "Todas";
            public int? CategoriaId { get; set; }
            public bool SoloStockBajo { get; set; }

            public decimal TotalVentasMonto { get; set; }
            public decimal TotalVentasContado { get; set; }
            public decimal TotalVentasFiado { get; set; }
            public int CantidadVentas { get; set; }
            public List<Venta> Ventas { get; set; } = new();

            public decimal TotalUnidadesInventario { get; set; }
            public decimal ValorTotalInventario { get; set; }
            public int ProductosStockBajo { get; set; }
            public List<Producto> Productos { get; set; } = new();
            public List<MovimientosInventario> Movimientos { get; set; } = new();
        }
    }
}