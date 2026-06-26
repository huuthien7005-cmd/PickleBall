namespace WebApplication1.Areas.Admin.ViewModels
{
    public class BannerViewModel
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        // For image upload
        public IFormFile? NewImage { get; set; }

        // Computed properties
        public string CreatedAtFormatted => CreatedAt.ToString("dd/MM/yyyy HH:mm");
        public string UpdatedAtFormatted => UpdatedAt?.ToString("dd/MM/yyyy HH:mm") ?? "Chưa cập nhật";
        public string StatusDisplay => IsActive ? "Hoạt động" : "Tạm dừng";
    }

    public class BannerListViewModel
    {
        public List<BannerViewModel> Banners { get; set; } = new();
    }
}
