using System.ComponentModel.DataAnnotations;

namespace PulperiaElBuenPastor.ViewModels
{
    public class MovimientoViewModel
    {
        [Display(Name = "Producto")]
        public int ProductoId { get; set; }

        [Required]
        public string Tipo { get; set; } = "Entrada";

        [Required(ErrorMessage = "La cantidad es obligatoria")]
        public decimal Cantidad { get; set; }

        [Required(ErrorMessage = "El motivo es obligatorio")]
        [StringLength(200)]
        public string Motivo { get; set; } = string.Empty;
    }
}