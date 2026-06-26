namespace WebApplication1.ViewModels
{
    public class ProductDetailViewModel
    {
        // Product Information
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public int Stock { get; set; }
        public string Brand { get; set; } = string.Empty;
        public string Weight { get; set; } = string.Empty;
        public string GripSize { get; set; } = string.Empty;
        public string Material { get; set; } = string.Empty;

        // Category Information
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string CategorySlug { get; set; } = string.Empty;

        // Status
        public bool IsActive { get; set; }
        public bool IsFeatured { get; set; }
        public int ViewCount { get; set; }

        // Images
        public List<ProductImageViewModel> ProductImages { get; set; } = new();

        // Related Products
        public List<RelatedProductViewModel> RelatedProducts { get; set; } = new();

        // Computed Properties
        public decimal FinalPrice => DiscountPrice ?? Price;
        public int DiscountPercent => DiscountPrice.HasValue ?
            (int)Math.Round((Price - DiscountPrice.Value) / Price * 100) : 0;
        public bool HasDiscount => DiscountPrice.HasValue && DiscountPrice.Value < Price;
        public bool InStock => Stock > 0;
        public string StockStatus => Stock > 0 ? "Còn Hàng" : "Hết Hàng";
    }

    public class ProductImageViewModel
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public bool IsPrimary { get; set; }
        public string AltText { get; set; } = string.Empty;
    }

    public class RelatedProductViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public string? MainImageUrl { get; set; }
        public bool IsFeatured { get; set; }

        public decimal FinalPrice => DiscountPrice ?? Price;
        public int DiscountPercent => DiscountPrice.HasValue ?
            (int)Math.Round((Price - DiscountPrice.Value) / Price * 100) : 0;
        public bool HasDiscount => DiscountPrice.HasValue && DiscountPrice.Value < Price;
    }
}