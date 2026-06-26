using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models.Entities;
using WebApplication1.Services.Caching;
using WebApplication1.ViewModels;

namespace WebApplication1.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CheckoutController> _logger;
        private readonly ICacheService _cache;

        public CheckoutController(ApplicationDbContext context, ILogger<CheckoutController> logger, ICacheService cache)
        {
            _context = context;
            _logger = logger;
            _cache = cache;
        }

        // GET: Customer/Checkout
        public async Task<IActionResult> Index()
        {
            // check xem người dùng đăng nhập chưa?
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            // Get cart items
            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                .ThenInclude(p => p.Images.Where(i => !i.IsDeleted))
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống";
                return RedirectToAction("Index", "CartItems");
            }

            // Get user information
            var user = await _context.Users.FindAsync(userId);

            // Prepare checkout view model
            var viewModel = new CheckoutViewModel
            {
                CustomerName = user?.FullName ?? string.Empty,
                CustomerEmail = user?.Email ?? string.Empty,
                CustomerPhone = user?.PhoneNumber ?? string.Empty,
                CartItems = cartItems.Select(c => new CartItemViewModel
                {
                    CartItemId = c.Id,
                    ProductId = c.ProductId,
                    ProductName = c.Product.Name,
                    ProductSlug = c.Product.Slug,
                    ProductImageUrl = c.Product.Images != null && c.Product.Images.Any()
                        ? c.Product.Images
                            .OrderBy(i => i.DisplayOrder)
                            .Select(i => i.ImageUrl)
                            .FirstOrDefault() ?? "/img/product/default.jpg"
                        : "/img/product/default.jpg",
                    UnitPrice = c.UnitPrice,
                    Quantity = c.Quantity,
                    MaxStock = c.Product.Stock
                }).ToList()
            };

            viewModel.SubTotal = viewModel.CartItems.Sum(i => i.SubTotal);
            viewModel.Total = viewModel.SubTotal + viewModel.ShippingFee - viewModel.Discount;

            return View(viewModel);
        }

        // POST: Customer/Checkout/PlaceOrder
        [HttpPost]
        //[ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
        {
            Console.WriteLine("=== PlaceOrder action called ===");
            Console.WriteLine($"CustomerName: {model.CustomerName}");
            Console.WriteLine($"CustomerEmail: {model.CustomerEmail}");
            Console.WriteLine($"CustomerPhone: {model.CustomerPhone}");
            Console.WriteLine($"AddressDetail: {model.AddressDetail}");
            Console.WriteLine($"PaymentMethod: {model.PaymentMethod}");

            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("User not authenticated");
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn";
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            // Validate model
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Model validation failed");
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    _logger.LogWarning($"Validation error: {error.ErrorMessage}");
                }
                // Return back to checkout page with validation errors
                var userCartItems = await _context.CartItems
                    .Include(c => c.Product)
                    .ThenInclude(p => p.Images.Where(i => !i.IsDeleted))
                    .Where(c => c.UserId == userId && !c.IsDeleted)
                    .ToListAsync();

                model.CartItems = userCartItems.Select(c => new CartItemViewModel
                {
                    CartItemId = c.Id,
                    ProductId = c.ProductId,
                    ProductName = c.Product.Name,
                    ProductSlug = c.Product.Slug,
                    ProductImageUrl = c.Product.Images != null && c.Product.Images.Any()
                        ? c.Product.Images
                            .OrderBy(i => i.DisplayOrder)
                            .Select(i => i.ImageUrl)
                            .FirstOrDefault() ?? "/img/product/default.jpg"
                        : "/img/product/default.jpg",
                    UnitPrice = c.UnitPrice,
                    Quantity = c.Quantity,
                    MaxStock = c.Product.Stock
                }).ToList();

                model.SubTotal = model.CartItems.Sum(i => i.SubTotal);
                model.Total = model.SubTotal + model.ShippingFee - model.Discount;

                return View("Index", model);
            }

            // Get cart items
            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                .ThenInclude(p => p.Images.Where(i => !i.IsDeleted))
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .ToListAsync();

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống";
                return RedirectToAction("Index", "CartItems");
            }

            // check xem hàng còn trong kho ko
            foreach (var item in cartItems)
            {
                if (item.Quantity > item.Product.Stock)
                {
                    TempData["ErrorMessage"] = $"Sản phẩm '{item.Product.Name}' chỉ còn {item.Product.Stock} sản phẩm trong kho";
                    return RedirectToAction("Index");
                }
            }

            // Use execution strategy to handle retry logic with transactions
            var strategy = _context.Database.CreateExecutionStrategy();

            var result = await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var subTotal = cartItems.Sum(c => c.UnitPrice * c.Quantity);
                    var shippingFee = 0m;
                    var discount = model.Discount;
                    var total = subTotal + shippingFee - discount;

                    // Generate order number
                    var orderNumber = $"ORD{DateTime.Now:yyyyMMddHHmmss}";

                    // Create order
                    var order = new Order
                    {
                        OrderNumber = orderNumber,
                        UserId = userId,
                        SubTotal = subTotal,
                        ShippingFee = shippingFee,
                        Total = total,
                        Status = "Pending", // Will be updated based on payment method
                        CustomerName = model.CustomerName,
                        CustomerEmail = model.CustomerEmail,
                        CustomerPhone = model.CustomerPhone,
                        ShippingAddress = model.AddressDetail, // Only save detailed address
                        Note = model.Note ?? string.Empty,
                        OrderDate = DateTime.Now,
                        CreatedAt = DateTime.Now
                    };

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync(); // Save to get OrderId

                    // Create order details
                    foreach (var cartItem in cartItems)
                    {
                        var orderDetail = new OrderDetail
                        {
                            OrderId = order.Id,
                            ProductId = cartItem.ProductId,
                            ProductName = cartItem.Product.Name,
                            ProductImage = cartItem.Product.Images != null && cartItem.Product.Images.Any()
                                ? cartItem.Product.Images
                                    .OrderBy(i => i.DisplayOrder)
                                    .Select(i => i.ImageUrl)
                                    .FirstOrDefault() ?? "/img/product/default.jpg"
                                : "/img/product/default.jpg",
                            UnitPrice = cartItem.UnitPrice,
                            Quantity = cartItem.Quantity,
                            Discount = 0,
                            Total = cartItem.UnitPrice * cartItem.Quantity
                        };

                        _context.OrderDetails.Add(orderDetail);

                        // CHỈ trừ stock cho COD, VNPAY sẽ trừ khi thanh toán thành công
                        if (model.PaymentMethod == "COD")
                        {
                            cartItem.Product.Stock -= cartItem.Quantity;
                            _context.Products.Update(cartItem.Product);
                        }
                    }

                    var payment = new Payment
                    {
                        OrderId = order.Id,
                        PaymentMethod = model.PaymentMethod,
                        Amount = total,
                        Status = "Pending",
                        TransactionId = string.Empty,
                        FailureReason = string.Empty,
                        GatewayResponse = string.Empty,
                        PaymentDate = null,
                        CreatedAt = DateTime.Now
                    };

                    _context.Payments.Add(payment);

                    // CHỈ xóa giỏ hàng cho COD, VNPAY sẽ xóa khi thanh toán thành công
                    if (model.PaymentMethod == "COD")
                    {
                        _context.CartItems.RemoveRange(cartItems);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    _cache.RemoveByPrefix("Dashboard_");

                    _logger.LogInformation($"Order {orderNumber} created successfully for user {userId}");

                    if (model.PaymentMethod == "COD")
                    {
                        // COD - Order status remains "Pending" (Chờ duyệt)
                        TempData["SuccessMessage"] = "Đặt hàng thành công!";
                        return RedirectToAction("OrderSuccess", new { orderId = order.Id });
                    }
                    else if (model.PaymentMethod == "VNPAY")
                    {
                        return RedirectToAction("CreatePaymentUrl", "Vnpay", new { area = "Customer", orderId = order.Id });
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Phương thức thanh toán không hợp lệ";
                        return RedirectToAction("Index");
                    }
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Error creating order");
                    TempData["ErrorMessage"] = "Có lỗi xảy ra khi đặt hàng. Vui lòng thử lại." + ex.ToString();
                    return RedirectToAction("Index");
                }
            });

            return result;
        }

        // GET: Customer/Checkout/OrderSuccess
        public async Task<IActionResult> OrderSuccess(int orderId)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId && !o.IsDeleted);



            var payment = order.Payments.FirstOrDefault(p =>
                p.PaymentMethod == "COD" &&
                (p.Status == "Pending" || string.IsNullOrEmpty(p.TransactionId)));



            if (order == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đơn hàng";
                return RedirectToAction("Index", "OrderHistory");
            }

            if (payment == null)
            {
                payment = new Payment
                {
                    OrderId = orderId,
                    PaymentMethod = "COD",
                    Amount = order.Total,
                    Status = "Pending",
                    CreatedAt = DateTime.Now
                };
                _context.Payments.Add(payment);
            }

            // để thành công luôn (tạm, để test cho tiện)
            order.Status = "Success";
            payment.Status = "Success";


            await _context.SaveChangesAsync();
            ViewBag.Order = order;
            return View();
        }
    }
}
