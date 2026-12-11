using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using PulperiaElBuenPastor.Models;

namespace PulperiaElBuenPastor.Services
{
    public class ItemVentaInput
    {
        public int ProductoId { get; set; }
        public decimal Cantidad { get; set; }
    }

    public class RegistrarVentaRequest
    {
        public int UsuarioId { get; set; }
        public int? ClienteId { get; set; }
        public string ModalidadPago { get; set; } = "Contado";
        public decimal? MontoRecibido { get; set; }
        public decimal Descuento { get; set; } = 0m;
        public string? Motivo { get; set; }
        public List<ItemVentaInput> Items { get; set; } = new List<ItemVentaInput>();
    }

    public class RegistrarVentaResult
    {
        public bool Exito { get; set; }
        public string Mensaje { get; set; } = string.Empty;
        public int? VentaId { get; set; }
        public decimal Total { get; set; }
        public decimal Cambio { get; set; }
    }

    public class VentaService
    {
        private readonly ApplicationDbContext _context;

        public VentaService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<RegistrarVentaResult> RegistrarVentaAsync(RegistrarVentaRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
            {
                return new RegistrarVentaResult
                {
                    Exito = false,
                    Mensaje = "Debe agregar al menos un producto a la venta."
                };
            }

            if (request.Items.Any(i => i.Cantidad <= 0))
            {
                return new RegistrarVentaResult
                {
                    Exito = false,
                    Mensaje = "Todas las cantidades deben ser mayores que cero."
                };
            }

            var modalidad = (request.ModalidadPago ?? "Contado").Trim();
            bool esFiado = modalidad.Equals("Fiado", StringComparison.OrdinalIgnoreCase);

            if (esFiado && (!request.ClienteId.HasValue || request.ClienteId.Value <= 0))
            {
                return new RegistrarVentaResult
                {
                    Exito = false,
                    Mensaje = "Debe seleccionar un cliente para registrar una venta al fiado."
                };
            }

            await using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                var itemsAgrupados = request.Items
                    .GroupBy(i => i.ProductoId)
                    .Select(g => new
                    {
                        ProductoId = g.Key,
                        Cantidad = Math.Round(g.Sum(x => x.Cantidad), 0)
                    })
                    .ToList();

                decimal subtotalBruto = 0m;
                var detallesPreparados = new List<(Producto Producto, decimal Cantidad, decimal PrecioAplicado, decimal Subtotal)>();

                foreach (var item in itemsAgrupados)
                {
                    var producto = await _context.Productos.FindAsync(item.ProductoId);
                    if (producto == null)
                    {
                        await tx.RollbackAsync();
                        return new RegistrarVentaResult
                        {
                            Exito = false,
                            Mensaje = $"El producto con ID {item.ProductoId} no existe."
                        };
                    }

                    decimal existenciaActual = Math.Round(producto.Existencia, 0);
                    if (existenciaActual < item.Cantidad)
                    {
                        await tx.RollbackAsync();
                        return new RegistrarVentaResult
                        {
                            Exito = false,
                            Mensaje = $"Stock insuficiente para '{producto.Nombre}'. Disponible: {(int)existenciaActual}, solicitado: {(int)item.Cantidad}."
                        };
                    }

                    decimal precioAplicado = Math.Round(producto.Precio, 0);
                    decimal subtotalLinea = Math.Round(precioAplicado * item.Cantidad, 0);

                    subtotalBruto += subtotalLinea;
                    detallesPreparados.Add((producto, item.Cantidad, precioAplicado, subtotalLinea));
                }

                decimal descuentoTotal = request.Descuento > 0 ? Math.Round(request.Descuento, 0) : 0m;
                if (descuentoTotal > subtotalBruto)
                {
                    await tx.RollbackAsync();
                    return new RegistrarVentaResult
                    {
                        Exito = false,
                        Mensaje = "El descuento no puede ser mayor que el subtotal de la venta."
                    };
                }

                decimal totalVenta = Math.Round(subtotalBruto - descuentoTotal, 0);

                decimal cambio = 0m;
                if (!esFiado && request.MontoRecibido.HasValue)
                {
                    decimal recibido = Math.Round(request.MontoRecibido.Value, 0);
                    if (recibido < totalVenta)
                    {
                        await tx.RollbackAsync();
                        return new RegistrarVentaResult
                        {
                            Exito = false,
                            Mensaje = $"El monto recibido (L {(int)recibido}) es menor que el total (L {(int)totalVenta})."
                        };
                    }
                    cambio = recibido - totalVenta;
                }

                var venta = new Venta
                {
                    Fecha = DateTime.Now,
                    UsuarioId = request.UsuarioId > 0 ? request.UsuarioId : 1,
                    ClienteId = request.ClienteId is > 0 ? request.ClienteId.Value : null,
                    Total = totalVenta,
                    ModalidadPago = esFiado ? "Fiado" : "Contado",
                    SaldoPendiente = esFiado ? totalVenta : 0m
                };

                _context.Ventas.Add(venta);
                await _context.SaveChangesAsync();

                decimal descuentoRestante = descuentoTotal;

                foreach (var d in detallesPreparados)
                {
                    decimal descuentoLinea = 0m;
                    if (descuentoRestante > 0 && subtotalBruto > 0)
                    {
                        descuentoLinea = Math.Round((d.Subtotal / subtotalBruto) * descuentoTotal, 0);
                        if (descuentoLinea > descuentoRestante)
                        {
                            descuentoLinea = descuentoRestante;
                        }
                        if (descuentoLinea > d.Subtotal)
                        {
                            descuentoLinea = d.Subtotal;
                        }
                        descuentoRestante -= descuentoLinea;
                    }

                    var detalle = new DetalleVentas
                    {
                        VentaId = venta.VentaId,
                        ProductoId = d.Producto.ProductoId,
                        Cantidad = d.Cantidad,
                        PrecioAplicado = d.PrecioAplicado,
                        Descuento = descuentoLinea,
                        Subtotal = Math.Round(d.Subtotal - descuentoLinea, 0)
                    };
                    _context.DetalleVentas.Add(detalle);

                    d.Producto.Existencia = Math.Round(d.Producto.Existencia - d.Cantidad, 0);

                    var movimiento = new MovimientosInventario
                    {
                        ProductoId = d.Producto.ProductoId,
                        UsuarioId = venta.UsuarioId,
                        TipoMovimiento = "Salida",
                        Cantidad = d.Cantidad,
                        Motivo = string.IsNullOrWhiteSpace(request.Motivo)
                            ? $"Venta #{venta.VentaId} ({venta.ModalidadPago})"
                            : request.Motivo.Trim(),
                        Fecha = DateTime.Now
                    };
                    _context.MovimientosInventarios.Add(movimiento);
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                return new RegistrarVentaResult
                {
                    Exito = true,
                    Mensaje = "Venta registrada y stock actualizado correctamente.",
                    VentaId = venta.VentaId,
                    Total = totalVenta,
                    Cambio = cambio
                };
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return new RegistrarVentaResult
                {
                    Exito = false,
                    Mensaje = $"No se pudo completar la venta. Se revirtieron los cambios. Detalle: {ex.Message}"
                };
            }
        }
    }
}