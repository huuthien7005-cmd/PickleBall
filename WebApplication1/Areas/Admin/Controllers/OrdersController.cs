using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Areas.Admin.ViewModels;
using WebApplication1.Data;

namespace WebApplication1.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Staff")]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Admin/Orders
        public async Task<IActionResult> Index(int page = 1, string status = "", string dateFrom = "", string dateTo = "")
        {
            const int pageSize = 10;

            var query = _context.Orders.AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.Status == status);
            }

            if (!string.IsNullOrEmpty(dateFrom))
            {
                var fromDate = DateTime.Parse(dateFrom);
                query = query.Where(o => o.OrderDate >= fromDate);
            }

            if (!string.IsNullOrEmpty(dateTo))
            {
                var toDate = DateTime.Parse(dateTo).AddDays(1);
                query = query.Where(o => o.OrderDate < toDate);
            }

            var totalOrders = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalOrders / pageSize);

            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var orderViewModels = orders.Select(o => new OrderViewModel
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                UserId = o.UserId,
                SubTotal = o.SubTotal,
                ShippingFee = o.ShippingFee,
                Total = o.Total,
                Status = o.Status,
                CustomerName = o.CustomerName,
                CustomerEmail = o.CustomerEmail,
                CustomerPhone = o.CustomerPhone,
                ShippingAddress = o.ShippingAddress,
                Note = o.Note,
                OrderDate = o.OrderDate
            }).ToList();

            var viewModel = new OrderListViewModel
            {
                Orders = orderViewModels,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalOrders,
                PageSize = pageSize
            };

            return View(viewModel);
        }

        // GET: Admin/Orders/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: Admin/Orders/Confirm/5
        [HttpPost]
        public async Task<IActionResult> Confirm(int id)
        {
            try
            {
                var order = await _context.Orders
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
                }

                // Update Order status
                order.Status = "Success";
                order.UpdatedAt = DateTime.Now;

                // Update Payment status
                var payment = order.Payments.FirstOrDefault();
                if (payment != null)
                {
                    payment.Status = "Success";
                    payment.PaymentDate = DateTime.Now;
                    payment.UpdatedAt = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Xác nhận đơn hàng thành công" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        // POST: Admin/Orders/Complete/5
        [HttpPost]
        public async Task<IActionResult> Complete(int id)
        {
            try
            {
                var order = await _context.Orders.FindAsync(id);
                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
                }

                order.Status = "Success";
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Cập nhật trạng thái đơn hàng thành công" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        // POST: Admin/Orders/Cancel/5
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            try
            {
                var order = await _context.Orders
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
                }

                // Update Order status
                order.Status = "Cancelled";
                order.UpdatedAt = DateTime.Now;

                // Update Payment status về Pending
                var payment = order.Payments.FirstOrDefault();
                if (payment != null)
                {
                    payment.Status = "Pending";
                    payment.UpdatedAt = DateTime.Now;
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Hủy đơn hàng thành công" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        // POST: Admin/Orders/Delete/5 (Soft delete)
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var order = await _context.Orders.FindAsync(id);
                if (order == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng" });
                }

                order.IsDeleted = true;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Xóa đơn hàng thành công" });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }

        private bool OrderExists(int id)
        {
            return _context.Orders.Any(e => e.Id == id);
        }
    }
}
