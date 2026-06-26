using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models.Entities;
using WebApplication1.ViewModels;

namespace WebApplication1.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize] // Require login for all actions
    public class CartItemsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartItemsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Customer/CartItems
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            // Get user's cart items with product details
            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                    .ThenInclude(p => p.Images.Where(i => !i.IsDeleted))
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .OrderByDescending(c => c.AddedAt)
                .ToListAsync();

            // Map to ViewModel
            var viewModel = new CartViewModel
            {
                Items = cartItems.Select(c => new CartItemViewModel
                {
                    CartItemId = c.Id,
                    ProductId = c.ProductId,
                    ProductName = c.Product.Name,
                    ProductSlug = c.Product.Slug,
                    ProductImageUrl = c.Product.Images
                        .OrderBy(i => i.DisplayOrder)
                        .Select(i => i.ImageUrl)
                        .FirstOrDefault() ?? "/img/product/default.jpg",
                    UnitPrice = c.UnitPrice,
                    Quantity = c.Quantity,
                    MaxStock = c.Product.Stock
                }).ToList()
            };

            viewModel.TotalQuantity = viewModel.Items.Sum(i => i.Quantity);
            viewModel.TotalPrice = viewModel.Items.Sum(i => i.SubTotal);

            return View(viewModel);
        }

        // POST: Update quantity of cart item
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn" });
            }

            var cartItem = await _context.CartItems
                .Include(c => c.Product)
                .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId && !c.IsDeleted);

            if (cartItem == null)
            {
                return Json(new { success = false, message = "Không tìm thấy sản phẩm trong giỏ hàng" });
            }

            // Validate quantity
            if (quantity <= 0)
            {
                return Json(new { success = false, message = "Số lượng phải lớn hơn 0" });
            }

            if (quantity > cartItem.Product.Stock)
            {
                return Json(new { success = false, message = $"Số lượng tối đa là {cartItem.Product.Stock}" });
            }

            cartItem.Quantity = quantity;
            cartItem.UpdatedAt = DateTime.Now;
            _context.Update(cartItem);
            await _context.SaveChangesAsync();

            // Calculate new totals
            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .ToListAsync();

            var totalQuantity = cartItems.Sum(c => c.Quantity);
            var totalPrice = cartItems.Sum(c => c.UnitPrice * c.Quantity);
            var subTotal = cartItem.UnitPrice * cartItem.Quantity;

            return Json(new
            {
                success = true,
                message = "Đã cập nhật số lượng",
                subTotal = subTotal,
                totalQuantity = totalQuantity,
                totalPrice = totalPrice
            });
        }

        // POST: Remove item from cart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveItem(int cartItemId)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn" });
            }

            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId && !c.IsDeleted);

            if (cartItem == null)
            {
                return Json(new { success = false, message = "Không tìm thấy sản phẩm trong giỏ hàng" });
            }

            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();

            // Calculate new totals
            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .ToListAsync();

            var totalQuantity = cartItems.Sum(c => c.Quantity);
            var totalPrice = cartItems.Sum(c => c.UnitPrice * c.Quantity);

            return Json(new
            {
                success = true,
                message = "Đã xóa sản phẩm khỏi giỏ hàng",
                totalQuantity = totalQuantity,
                totalPrice = totalPrice
            });
        }

        // POST: Clear all items from cart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearCart()
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn" });
            }

            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .ToListAsync();

            _context.CartItems.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Đã xóa toàn bộ giỏ hàng"
            });
        }
        // POST: Customer/CartItems/AddToCart
        [HttpPost]
        [AllowAnonymous] // Allow anonymous to return proper JSON error
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            // Get current user
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { success = false, requireLogin = true, message = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng" });
            }

            // Validate product exists and is active
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive && !p.IsDeleted);

            if (product == null)
            {
                return Json(new { success = false, message = "Sản phẩm không tồn tại hoặc không khả dụng" });
            }

            // Validate stock
            if (quantity <= 0 || quantity > product.Stock)
            {
                return Json(new { success = false, message = $"Số lượng không hợp lệ. Tối đa {product.Stock} sản phẩm" });
            }

            // Check if item already exists in cart
            var existingCartItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId && !c.IsDeleted);

            if (existingCartItem != null)
            {
                // Update quantity
                existingCartItem.Quantity += quantity;
                existingCartItem.UpdatedAt = DateTime.Now;
                _context.Update(existingCartItem);
            }
            else
            {
                // Create new cart item
                var cartItem = new CartItem
                {
                    UserId = userId,
                    ProductId = productId,
                    Quantity = quantity,
                    UnitPrice = product.DiscountPrice ?? product.Price,
                    AddedAt = DateTime.Now
                };
                _context.Add(cartItem);
            }

            await _context.SaveChangesAsync();

            // Get total cart count
            var cartCount = await _context.CartItems
                .Where(c => c.UserId == userId && !c.IsDeleted)
                .SumAsync(c => c.Quantity);

            return Json(new
            {
                success = true,
                message = "Đã thêm sản phẩm vào giỏ hàng thành công!",
                cartCount = cartCount
            });
        }
    }
}
