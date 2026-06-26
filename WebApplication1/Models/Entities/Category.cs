using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models.Entities
{
    public class Category : BaseEntity
    {
        [Required, MaxLength(200)]
        public string Name { get; set; }

        [Required, MaxLength(250)]
        public string Slug { get; set; }

        [MaxLength(1000)]
        public string Description { get; set; }

        //[MaxLength(500)]
        //public string ImageUrl { get; set; }

        public bool IsActive { get; set; } = true;

        public int DisplayOrder { get; set; } = 0;

        // Navigation properties
        public virtual ICollection<Product> Products { get; set; }
    }
}