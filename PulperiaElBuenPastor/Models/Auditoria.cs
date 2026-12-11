namespace PulperiaElBuenPastor.Models
{
    public class Auditoria
    {
        public int AuditoriaId { get; set; }
        public int UsuarioId { get; set; }
        public DateTime Fecha { get; set; }
        public string Accion { get; set; } = string.Empty;
        public string Entidad { get; set; } = string.Empty;
        public string Detalle { get; set; } = string.Empty;

        public Usuario Usuario { get; set; } = null!;
    }
}