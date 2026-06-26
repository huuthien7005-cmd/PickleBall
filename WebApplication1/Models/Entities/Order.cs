using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models.Entities
{
    public class Order : BaseEntity
    {
        [Required, MaxLength(50)]
        public string OrderNumber { get; set; } // Format: ORD20241028001

        public string UserId { get; set; }
        public virtual User User { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingFee { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Total { get; set; }

        [Required, MaxLength(50)]
        public string Status { get; set; } // 3 trgn thái: Pending, Success, Cancelled

        [Required, MaxLength(200)]
        public string CustomerName { get; set; }

        [Required, MaxLength(200)]
        public string CustomerEmail { get; set; }

        [Required, MaxLength(20)]
        public string CustomerPhone { get; set; }

        [Required, MaxLength(500)]
        public string ShippingAddress { get; set; }

        [MaxLength(500)]
        public string Note { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<OrderDetail> OrderDetails { get; set; }
        public virtual ICollection<Payment> Payments { get; set; }
    }
}