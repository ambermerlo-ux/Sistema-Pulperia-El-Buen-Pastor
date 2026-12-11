namespace PulperiaElBuenPastor.Models
{
    public class PagosFiado
    {
        public int PagoId { get; set; }
        public int VentaId { get; set; }
        public int UsuarioId { get; set; }
        public DateTime Fecha { get; set; }
        public decimal Monto { get; set; }
        public string? Nota { get; set; }

        public Venta Venta { get; set; } = null!;
        public Usuario Usuario { get; set; } = null!;
    }
}