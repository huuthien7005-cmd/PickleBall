using WebApplication1.Models.Entities;

namespace WebApplication1.ViewModels
{
    public class ProductListViewModel
    {
        public List<Product> Products { get; set; } = new List<Product>();
        public string CategoryName { get; set; } = "Tất Cả Sản Phẩm";
        public string? CurrentCategorySlug { get; set; }
        public string CurrentSort { get; set; } = "newest";
        public bool IsFeaturedFilter { get; set; } = false;
        public string? SearchKeyword { get; set; }
    }
}