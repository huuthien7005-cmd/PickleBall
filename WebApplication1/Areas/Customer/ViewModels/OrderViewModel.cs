namespace WebApplication1.Areas.Customer.ViewModels
{
    public class OrderViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public decimal SubTotal { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }

        // Computed properties
        public string StatusBadgeClass => GetStatusBadgeClass();
        public string StatusDisplay => GetStatusDisplay();

        private string GetStatusBadgeClass()
        {
            return Status switch
            {
                "Chờ Xác Nhận" => "text-bg-warning",
                "Đã Xác Nhận" => "text-bg-primary",
                "Hoàn Thành" => "text-bg-success",
                "Đã Hủy" => "text-bg-danger",
                _ => "text-bg-secondary"
            };
        }

        private string GetStatusDisplay()
        {
            return Status switch
            {
                "Chờ Xác Nhận" => "🟡 Chờ Xác Nhận",
                "Đã Xác Nhận" => "🔵 Đã Xác Nhận",
                "Hoàn Thành" => "🟢 Hoàn Thành",
                "Đã Hủy" => "🔴 Đã Hủy",
                _ => Status
            };
        }
    }

    public class OrderDetailViewModel
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal TotalPrice { get; set; }
    }
}