using System.ComponentModel.DataAnnotations;

namespace PulperiaElBuenPastor.Models
{
    public class Producto
    {
        public int ProductoId { get; set; }

        [Required(ErrorMessage = "El código es obligatorio")]
        [StringLength(50)]
        public string Codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La unidad es obligatoria")]
        [StringLength(30)]
        public string Unidad { get; set; } = string.Empty;

        [Range(0, 9999999, ErrorMessage = "El costo no puede ser negativo")]
        public decimal Costo { get; set; }

        [Range(0.01, 9999999, ErrorMessage = "El precio debe ser mayor que cero")]
        public decimal Precio { get; set; }

        [Range(0, 9999999, ErrorMessage = "El stock mínimo no puede ser negativo")]
        [Display(Name = "Stock mínimo")]
        public decimal StockMinimo { get; set; }

        public decimal Existencia { get; set; }

        public bool Estado { get; set; } = true;

        [Display(Name = "Categoría")]
        public int CategoriaId { get; set; }

        public Categoria? Categoria { get; set; }
    }
}