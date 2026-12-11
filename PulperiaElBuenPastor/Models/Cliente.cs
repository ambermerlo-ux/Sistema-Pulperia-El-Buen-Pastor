using System.ComponentModel.DataAnnotations;
namespace PulperiaElBuenPastor.Models
{
    public class Cliente
    {
        public int ClienteId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Telefono { get; set; }

        public bool Estado { get; set; } = true;
    }
}