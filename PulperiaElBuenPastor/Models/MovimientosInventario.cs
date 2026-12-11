namespace PulperiaElBuenPastor.Models
{
    public class MovimientosInventario
    {
        public int MovimientoId { get; set; }
        public int ProductoId { get; set; }
        public int UsuarioId { get; set; }
        public string TipoMovimiento { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }

        public Producto? Producto { get; set; }
        public Usuario? Usuario { get; set; }
    }
}