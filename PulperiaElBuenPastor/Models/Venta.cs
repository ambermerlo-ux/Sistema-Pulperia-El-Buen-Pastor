namespace PulperiaElBuenPastor.Models
{
    public class Venta
    {
        public int VentaId { get; set; }
        public DateTime Fecha { get; set; }
        public int UsuarioId { get; set; }
        public int? ClienteId { get; set; }
        public string ModalidadPago { get; set; } = "Contado";
        public decimal Total { get; set; }
        public decimal SaldoPendiente { get; set; }
        public string Estado { get; set; } = "Activa";
        public string? MotivoAnulacion { get; set; }
        public int? UsuarioAnulacionId { get; set; }

        public Usuario Usuario { get; set; } = null!;
        public Cliente? Cliente { get; set; }
        public Usuario? UsuarioAnulacion { get; set; }
        public ICollection<DetalleVentas> Detalles { get; set; } = new List<DetalleVentas>();
        public ICollection<PagosFiado> Pagos { get; set; } = new List<PagosFiado>();
    }
}