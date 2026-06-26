using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using VNPAY.NET;
using VNPAY.NET.Enums;
using VNPAY.NET.Models;
using WebApplication1.Data;
using WebApplication1.Models.Entities;

namespace WebApplication1.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class VnpayController : Controller
    {
        private readonly IVnpay _vnpay;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<VnpayController> _logger;

        public VnpayController(
            IVnpay vnpay,
            IConfiguration configuration,
            ApplicationDbContext context,
            ILogger<VnpayController> logger)
        {
            _vnpay = vnpay;
            _configuration = configuration;
            _context = context;
            _logger = logger;

            // Initialize VNPAY with configuration from appsettings.json
            var tmnCode = _configuration["PaymentSettings:Vnpay:vnp_TmnCode"];
            var hashSecret = _configuration["PaymentSettings:Vnpay:vnp_HashSecret"];
            var baseUrl = _configuration["PaymentSettings:Vnpay:vnp_Url"];
            var returnUrl = _configuration["PaymentSettings:Vnpay:ReturnUrl"];

            _vnpay.Initialize(tmnCode, hashSecret, baseUrl, returnUrl);
        }

        /// <summary>
        /// Tạo URL thanh toán VNPAY
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> CreatePaymentUrl(int orderId)
        {
            try
            {
                // Get order information
                var order = await _context.Orders
                    .Include(o => o.User)
                    .FirstOrDefaultAsync(o => o.Id == orderId && !o.IsDeleted);

                if (order == null)
                {
                    return NotFound("Không tìm thấy đơn hàng");
                }

                // Verify user owns this order
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (order.UserId != userId)
                {
                    return Forbid();
                }

                // Get IP address
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

                // Create payment request
                var request = new PaymentRequest
                {
                    PaymentId = orderId, // Use OrderId as PaymentId
                    Money = (double)order.Total,
                    Description = $"Thanh toan don hang {order.OrderNumber}",
                    IpAddress = ipAddress,
                    BankCode = BankCode.ANY, // Let user choose payment method on VNPAY
                    CreatedDate = DateTime.Now,
                    Currency = Currency.VND,
                    Language = DisplayLanguage.Vietnamese
                };

                var paymentUrl = _vnpay.GetPaymentUrl(request);

                _logger.LogInformation($"Created VNPAY payment URL for Order {order.OrderNumber}");

                return Redirect(paymentUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating VNPAY payment URL");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tạo liên kết thanh toán. Vui lòng thử lại.";
                return RedirectToAction("Index", "OrderHistory");
            }
        }





        /// <summary>
        /// IPN (Instant Payment Notification) - VNPAY gọi URL này để thông báo kết quả thanh toán
        /// Backup cho production khi deploy lên server có public URL
        /// Note: Không hoạt động với localhost vì VNPAY server không gọi được vào localhost
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> IpnAction()
        {
            if (!Request.QueryString.HasValue)
            {
                return BadRequest("Không có thông tin thanh toán");
            }

            try
            {
                var paymentResult = _vnpay.GetPaymentResult(Request.Query);
                var orderId = (int)paymentResult.PaymentId;

                _logger.LogInformation($"[IPN] Received notification for Order ID: {orderId}, IsSuccess: {paymentResult.IsSuccess}");

                // Get order with products
                var order = await _context.Orders
                    .Include(o => o.OrderDetails)
                        .ThenInclude(od => od.Product)
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.Id == orderId && !o.IsDeleted);

                if (order == null)
                {
                    _logger.LogWarning($"[IPN] Order {orderId} not found");
                    return NotFound("Không tìm thấy đơn hàng");
                }

                // Tìm payment record
                var payment = order.Payments.FirstOrDefault(p =>
                    p.PaymentMethod == "VNPAY" &&
                    (p.Status == "Pending" || string.IsNullOrEmpty(p.TransactionId)));

                if (payment == null)
                {
                    payment = new Payment
                    {
                        OrderId = orderId,
                        PaymentMethod = "VNPAY",
                        Amount = order.Total,
                        Status = "Pending",
                        CreatedAt = DateTime.Now
                    };
                    _context.Payments.Add(payment);
                }

                // Chỉ update nếu chưa được xử lý (tránh duplicate từ Callback)
                if (string.IsNullOrEmpty(payment.TransactionId))
                {
                    payment.TransactionId = paymentResult.VnpayTransactionId.ToString();
                    payment.GatewayResponse = JsonSerializer.Serialize(paymentResult);
                    payment.UpdatedAt = DateTime.Now;

                    if (paymentResult.IsSuccess)
                    {
                        payment.Status = "Success";
                        payment.PaymentDate = DateTime.Now;
                        order.Status = "Success";
                        order.UpdatedAt = DateTime.Now;

                        // Trừ stock và xóa giỏ hàng khi thanh toán thành công
                        foreach (var orderDetail in order.OrderDetails)
                        {
                            if (orderDetail.Product != null)
                            {
                                orderDetail.Product.Stock -= orderDetail.Quantity;
                                _context.Products.Update(orderDetail.Product);
                            }
                        }

                        // Xóa giỏ hàng của user
                        var cartItems = await _context.CartItems
                            .Where(c => c.UserId == order.UserId && !c.IsDeleted)
                            .ToListAsync();

                        if (cartItems.Count > 0)
                        {
                            _context.CartItems.RemoveRange(cartItems);
                            _logger.LogInformation("[IPN] Removed {CartItemCount} cart items for user {UserId}", cartItems.Count, order.UserId);
                        }

                        _logger.LogInformation($"[IPN] Order {order.OrderNumber} payment successful. Status updated to Success.");
                    }
                    else
                    {
                        payment.Status = "Failed";
                        payment.FailureReason = $"{paymentResult.PaymentResponse.Description}. {paymentResult.TransactionStatus.Description}";
                        order.Status = "Cancelled";
                        order.UpdatedAt = DateTime.Now;

                        _logger.LogWarning($"[IPN] Order {order.OrderNumber} payment failed: {payment.FailureReason}");
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"[IPN] Database updated for Order {order.OrderNumber}");
                }
                else
                {
                    _logger.LogInformation($"[IPN] Payment already processed (by Callback), skipping update for Order {order.OrderNumber}");
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[IPN] Error processing VNPAY IPN");
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Callback URL - VNPAY redirect người dùng về URL này sau khi thanh toán
        /// Cập nhật DB và hiển thị kết quả cho người dùng
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Callback()
        {
            if (!Request.QueryString.HasValue)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin thanh toán";
                return RedirectToAction("Index", "OrderHistory");
            }

            try
            {
                var paymentResult = _vnpay.GetPaymentResult(Request.Query);
                var orderId = (int)paymentResult.PaymentId;

                _logger.LogInformation($"User returned from VNPAY for Order ID: {orderId}, IsSuccess: {paymentResult.IsSuccess}");

                // Get order information with payments and products
                var order = await _context.Orders
                    .Include(o => o.OrderDetails)
                        .ThenInclude(od => od.Product)
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.Id == orderId && !o.IsDeleted);

                if (order == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đơn hàng";
                    return RedirectToAction("Index", "OrderHistory");
                }

                // ===== CẬP NHẬT DATABASE =====
                // Tìm payment record (ưu tiên pending, hoặc chưa có TransactionId)
                var payment = order.Payments.FirstOrDefault(p =>
                    p.PaymentMethod == "VNPAY" &&
                    (p.Status == "Pending" || string.IsNullOrEmpty(p.TransactionId)));

                if (payment == null)
                {
                    // Tạo mới payment record nếu chưa có
                    payment = new Payment
                    {
                        OrderId = orderId,
                        PaymentMethod = "VNPAY",
                        Amount = order.Total,
                        Status = "Pending",
                        CreatedAt = DateTime.Now
                    };
                    _context.Payments.Add(payment);
                }

                // Chỉ update nếu chưa được xử lý (tránh duplicate từ IPN)
                if (string.IsNullOrEmpty(payment.TransactionId))
                {
                    payment.TransactionId = paymentResult.VnpayTransactionId.ToString();
                    payment.GatewayResponse = JsonSerializer.Serialize(paymentResult);
                    payment.UpdatedAt = DateTime.Now;

                    if (paymentResult.IsSuccess)
                    {
                        payment.Status = "Success";
                        payment.PaymentDate = DateTime.Now;
                        order.Status = "Success";
                        order.UpdatedAt = DateTime.Now;

                        // Trừ stock và xóa giỏ hàng khi thanh toán thành công
                        foreach (var orderDetail in order.OrderDetails)
                        {
                            if (orderDetail.Product != null)
                            {
                                orderDetail.Product.Stock -= orderDetail.Quantity;
                                _context.Products.Update(orderDetail.Product);
                            }
                        }

                        // Xóa giỏ hàng của user
                        var cartItems = await _context.CartItems
                            .Where(c => c.UserId == order.UserId && !c.IsDeleted)
                            .ToListAsync();

                        if (cartItems.Count > 0)
                        {
                            _context.CartItems.RemoveRange(cartItems);
                            _logger.LogInformation("[Callback] Removed {CartItemCount} cart items for user {UserId}", cartItems.Count, order.UserId);
                        }

                        _logger.LogInformation($"[Callback] Order {order.OrderNumber} payment successful. Status updated to Success.");
                    }
                    else
                    {
                        payment.Status = "Failed";
                        payment.FailureReason = $"{paymentResult.PaymentResponse.Description}. {paymentResult.TransactionStatus.Description}";
                        order.Status = "Cancelled";
                        order.UpdatedAt = DateTime.Now;

                        _logger.LogWarning($"[Callback] Order {order.OrderNumber} payment failed: {payment.FailureReason}");
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"[Callback] Database updated for Order {order.OrderNumber}");
                }
                else
                {
                    _logger.LogInformation($"[Callback] Payment already processed (by IPN), skipping update for Order {order.OrderNumber}");
                }

                // ===== HIỂN THỊ KẾT QUẢ CHO USER =====
                ViewBag.OrderNumber = order.OrderNumber;
                ViewBag.OrderId = order.Id;
                ViewBag.TotalAmount = order.Total;
                ViewBag.PaymentResult = paymentResult;

                if (paymentResult.IsSuccess)
                {
                    ViewBag.Message = "Thanh toán thành công! Đơn hàng của bạn đã được thanh toán.";
                    ViewBag.Status = "success";
                    return View("PaymentSuccess");
                }
                else
                {
                    ViewBag.Message = $"Thanh toán thất bại. {paymentResult.PaymentResponse.Description}";
                    ViewBag.Status = "failed";
                    ViewBag.FailureReason = paymentResult.TransactionStatus.Description;
                    return View("PaymentFailed");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing VNPAY callback");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi xử lý kết quả thanh toán";
                return RedirectToAction("Index", "OrderHistory");
            }
        }
    }
}
