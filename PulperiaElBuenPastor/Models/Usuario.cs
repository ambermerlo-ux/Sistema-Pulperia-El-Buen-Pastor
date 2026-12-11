using System.ComponentModel.DataAnnotations;

namespace PulperiaElBuenPastor.Models
{
    public class Usuario
    {
        public int UsuarioId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El usuario es obligatorio")]
        [StringLength(50)]
        public string Usuario1 { get; set; } = string.Empty;

        [StringLength(255)]
        public string ClaveHash { get; set; } = string.Empty;

        public int RolId { get; set; }

        public bool Estado { get; set; } = true;

        public Role? Rol { get; set; }
    }
}