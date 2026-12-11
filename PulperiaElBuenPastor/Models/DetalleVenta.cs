namespace PulperiaElBuenPastor.Models
{
    public class DetalleVentas
    {
        public int DetalleId { get; set; }
        public int VentaId { get; set; }
        public int ProductoId { get; set; }
        public decimal Cantidad { get; set; }
        public decimal PrecioAplicado { get; set; }
        public decimal Descuento { get; set; }
        public decimal Subtotal { get; set; }

        public Venta Venta { get; set; } = null!;
        public Producto Producto { get; set; } = null!;
    }
}