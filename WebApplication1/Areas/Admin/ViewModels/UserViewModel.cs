using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Areas.Admin.ViewModels
{
    public class UserViewModel
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn vai trò")]
        public string Role { get; set; } = "Customer";

        public bool IsBlocked { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public string CreatedAtFormatted => CreatedAt.ToString("dd/MM/yyyy");
        public string LastLoginFormatted => LastLoginAt?.ToString("dd/MM/yyyy HH:mm") ?? "Chưa đăng nhập";
        public string Status => IsBlocked ? "Bị khóa" : "Hoạt động";
        public string RoleDisplay => Role switch
        {
            "Admin" => "Quản Trị Viên",
            "Staff" => "Nhân Viên",
            "Customer" => "Khách Hàng",
            _ => "Khách Hàng"
        };
        public string RoleBadgeClass => Role switch
        {
            "Admin" => "text-bg-danger",
            "Staff" => "text-bg-warning",
            "Customer" => "text-bg-secondary",
            _ => "text-bg-secondary"
        };
    }

    public class UserListViewModel
    {
        public List<UserViewModel> Users { get; set; } = new();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public int PageSize { get; set; } = 10;
        public string? SearchTerm { get; set; }
    }
}