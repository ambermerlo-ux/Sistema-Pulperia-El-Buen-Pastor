using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var clientes = await _context.Clientes
                .OrderByDescending(c => c.ClienteId)
                .ToListAsync();

            var categorias = await _context.Categorias
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            var productos = await _context.Productos
                .Include(p => p.Categoria)
                .Where(p => p.Estado)
                .OrderBy(p => p.Codigo)
                .ThenBy(p => p.Nombre)
                .ToListAsync();

            var movimientos = await _context.MovimientosInventarios
                .Include(m => m.Producto)
                .OrderByDescending(m => m.Fecha)
                .ThenByDescending(m => m.MovimientoId)
                .Take(20)
                .ToListAsync();

            var ventasConSaldo = await _context.Ventas
                .Include(v => v.Cliente)
                .Where(v => v.SaldoPendiente > 0 && v.ClienteId != null)
                .OrderByDescending(v => v.Fecha)
                .ToListAsync();

            var resumenDeudores = ventasConSaldo
                .GroupBy(v => v.ClienteId!.Value)
                .Select(g => new DeudorResumenItem
                {
                    ClienteId = g.Key,
                    Nombre = g.First().Cliente?.Nombre ?? "Cliente",
                    Telefono = g.First().Cliente?.Telefono ?? "",
                    SaldoPendiente = g.Sum(x => x.SaldoPendiente)
                })
                .OrderByDescending(x => x.SaldoPendiente)
                .ToList();

            decimal totalEntradas = await _context.MovimientosInventarios
                .Where(m => m.TipoMovimiento == "Entrada")
                .SumAsync(m => (decimal?)m.Cantidad) ?? 0m;

            decimal totalSalidas = await _context.MovimientosInventarios
                .Where(m => m.TipoMovimiento == "Salida")
                .SumAsync(m => (decimal?)m.Cantidad) ?? 0m;

            int stockBajoCount = productos.Count(p => p.Existencia <= p.StockMinimo);
            decimal valorInventario = productos.Sum(p => p.Existencia * p.Precio);
            decimal totalFiadosPendientes = resumenDeudores.Sum(d => d.SaldoPendiente);

            var vm = new PanelDashboardViewModel
            {
                TotalClientes = clientes.Count,
                TotalCategorias = categorias.Count,
                TotalProductos = productos.Count,
                ValorEstimadoInventario = valorInventario,
                StockBajoCount = stockBajoCount,
                TotalFiadosPendientes = totalFiadosPendientes,
                TotalUnidadesEntradas = totalEntradas,
                TotalUnidadesSalidas = totalSalidas,
                Clientes = clientes,
                Categorias = categorias,
                Productos = productos,
                UltimosMovimientos = movimientos,
                ClientesConSaldo = resumenDeudores
            };

            return View(vm);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

    public class PanelDashboardViewModel
    {
        public int TotalClientes { get; set; }
        public int TotalCategorias { get; set; }
        public int TotalProductos { get; set; }
        public decimal ValorEstimadoInventario { get; set; }
        public int StockBajoCount { get; set; }
        public decimal TotalFiadosPendientes { get; set; }
        public decimal TotalUnidadesEntradas { get; set; }
        public decimal TotalUnidadesSalidas { get; set; }
        public List<Cliente> Clientes { get; set; } = new();
        public List<Categoria> Categorias { get; set; } = new();
        public List<Producto> Productos { get; set; } = new();
        public List<MovimientosInventario> UltimosMovimientos { get; set; } = new();
        public List<DeudorResumenItem> ClientesConSaldo { get; set; } = new();
    }

    public class DeudorResumenItem
    {
        public int ClienteId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public decimal SaldoPendiente { get; set; }
    }
}