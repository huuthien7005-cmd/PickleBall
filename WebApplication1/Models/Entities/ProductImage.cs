using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models.Entities
{
    public class ProductImage : BaseEntity
    {
        public int ProductId { get; set; }
        public virtual Product Product { get; set; }

        [Required, MaxLength(500)]
        public string ImageUrl { get; set; }

        public bool IsPrimary { get; set; } = false;

        public int DisplayOrder { get; set; } = 0;

        [MaxLength(200)]
        public string AltText { get; set; }
    }
}