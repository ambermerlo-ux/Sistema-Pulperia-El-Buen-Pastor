using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Controllers
{
    [Authorize]
    public class FiadosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FiadosController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Fiados?clienteId=2&estado=Pendiente
        public async Task<IActionResult> Index(int? clienteId = null, string? estado = null)
        {
            var clientes = await _context.Clientes
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            var query = _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Where(v => v.ClienteId != null && v.ModalidadPago == "Fiado")
                .AsQueryable();

            if (clienteId.HasValue && clienteId.Value > 0)
            {
                query = query.Where(v => v.ClienteId == clienteId.Value);
            }

            var ventasFiadas = await query
                .OrderByDescending(v => v.Fecha)
                .ThenByDescending(v => v.VentaId)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(estado))
            {
                var est = estado.Trim();
                ventasFiadas = ventasFiadas.Where(v =>
                {
                    if (v.SaldoPendiente <= 0)
                        return est.Equals("Pagada", StringComparison.OrdinalIgnoreCase);
                    if (v.SaldoPendiente < v.Total)
                        return est.Equals("Parcial", StringComparison.OrdinalIgnoreCase);
                    return est.Equals("Pendiente", StringComparison.OrdinalIgnoreCase);
                }).ToList();
            }

            ViewBag.Clientes = clientes;
            ViewBag.ClienteIdSeleccionado = clienteId;
            ViewBag.EstadoSeleccionado = estado ?? string.Empty;
            ViewBag.TotalAdeudado = ventasFiadas.Sum(v => v.SaldoPendiente);

            return View(ventasFiadas);
        }

        // POST: /Fiados/RegistrarAbono
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegistrarAbono(int ventaId, decimal monto, string? referencia)
        {
            if (monto <= 0)
            {
                TempData["Error"] = "El monto del abono debe ser mayor que cero.";
                return RedirectToAction(nameof(Index));
            }

            var venta = await _context.Ventas
                .Include(v => v.Cliente)
                .FirstOrDefaultAsync(v => v.VentaId == ventaId);

            if (venta == null)
            {
                TempData["Error"] = "La venta seleccionada no existe.";
                return RedirectToAction(nameof(Index));
            }

            decimal montoRedondeado = Math.Round(monto, 2);
            decimal saldoActual = Math.Round(venta.SaldoPendiente, 2);

            if (saldoActual <= 0)
            {
                TempData["Error"] = $"La venta #{venta.VentaId} ya está pagada en su totalidad.";
                return RedirectToAction(nameof(Index), new { clienteId = venta.ClienteId });
            }

            if (montoRedondeado > saldoActual)
            {
                TempData["Error"] = $"El abono (L {montoRedondeado:N2}) no puede ser mayor que el saldo pendiente (L {saldoActual:N2}).";
                return RedirectToAction(nameof(Index), new { clienteId = venta.ClienteId });
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                venta.SaldoPendiente = Math.Round(saldoActual - montoRedondeado, 2);
                if (venta.SaldoPendiente < 0)
                    venta.SaldoPendiente = 0m;

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                string nuevoEstado = venta.SaldoPendiente == 0 ? "Pagada" : "Parcial";
                TempData["Ok"] = $"Abono de L {montoRedondeado:N2} registrado en Venta #{venta.VentaId}. Saldo restante: L {venta.SaldoPendiente:N2} (Estado: {nuevoEstado}).";
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["Error"] = $"No se pudo registrar el abono: {ex.Message}";
            }

            return RedirectToAction(nameof(Index), new { clienteId = venta.ClienteId });
        }
    }
}