using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models.Entities
{
    public class Banner : BaseEntity
    {
        [Required, MaxLength(500)]
        public string ImageUrl { get; set; }

        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;
    }
}
