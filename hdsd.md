# HƯỚNG DẪN CẤU TRÚC DỰ ÁN BÁN VỢT PICKLEBALL

## Cấu Trúc Tổng Quan

### WebApplication1 (Thư mục chính của dự án)

#### **Areas** - Phân chia theo module chức năng
- **Admin**: Module quản trị hệ thống
  - **Controllers**: Xử lý logic nghiệp vụ phía Admin (quản lý danh mục, sản phẩm, đơn hàng, người dùng, banner, cài đặt)
  - **ViewModels**: Định nghĩa các model dữ liệu cho Views Admin
  - **Views**: Giao diện trang quản trị (Dashboard, Categories, Products, Orders, Users, Banners, Settings)
  - **Assets**: Tài nguyên tĩnh cho Admin (CSS, hình ảnh)

- **Customer**: Module dành cho khách hàng
  - **Controllers**: Xử lý logic phía khách hàng (trang chủ, sản phẩm, giỏ hàng, thanh toán, lịch sử đơn hàng, VNPay)
  - **ViewModels**: Định nghĩa các model dữ liệu cho Views Customer
  - **Views**: Giao diện trang khách hàng (Home, Products, Cart, Checkout, Order History)
  - **Assets**: Tài nguyên tĩnh cho Customer (CSS, JS, hình ảnh)

- **Identity**: Module xác thực và phân quyền
  - **Pages/Account**: Các trang liên quan đến tài khoản (đăng nhập, đăng ký, quên mật khẩu, xác nhận email, 2FA)
  - **Pages/Account/Manage**: Quản lý tài khoản cá nhân (đổi mật khẩu, email, thiết lập 2FA)

#### **Models** - Định nghĩa dữ liệu
- **Entities**: Các entity cho database (User, Product, Category, Order, OrderDetail, Payment, CartItem, Banner, LoginAttempt, UserTwoFactor <- bảng này hiện ko cần, có thể xóa nhé.)
- **Enums**: Các enum (OrderStatus, PaymentStatus, PaymentMethod, UserRole)

#### **Data** - Kết nối Database
- **ApplicationDbContext.cs**: Context quản lý kết nối và ánh xạ database

#### **Migrations** - Lịch sử thay đổi Database
- Chứa các file migration để cập nhật cấu trúc database

#### **Repositories** - Tầng truy cập dữ liệu (Data Access Layer)
- **Interfaces**: Định nghĩa các interface cho Repository pattern
- **Implementations**: Triển khai các interface (GenericRepository, ProductRepository, OrderRepository)

#### **Services** - Tầng nghiệp vụ (Business Logic Layer)
- **Interfaces**: Định nghĩa các interface cho services
- **Implementations**: Triển khai các service (EmailService, CloudinaryService)
- **Caching**: Quản lý cache (MemoryCacheService, CacheInvalidationService, CacheKeys)

#### **Configurations** - Cấu hình ứng dụng
- **EmailSettings.cs**: Cấu hình email
- **PaymentSettings.cs**: Cấu hình thanh toán
- **SecuritySettings.cs**: Cấu hình bảo mật
- **SmsSettings.cs**: Cấu hình SMS

#### **ViewModels** - Models cho Views chung
- Các ViewModel dùng chung (LoginViewModel, RegisterViewModel, ProductDetailViewModel, CartViewModel, CheckoutViewModel, OrderHistoryViewModel)

#### **ViewComponents** - Component tái sử dụng
- **CategoryMenuViewComponent**: Component menu danh mục
- **CategorySidebarViewComponent**: Component sidebar danh mục

#### **Helpers** - Các hàm hỗ trợ
- **FileUploadHelper**: Hỗ trợ upload file
- **PaginationHelper**: Hỗ trợ phân trang
- **SlugGenerator**: Tạo slug từ tiêu đề
- **Filters**: Các filter attribute (AdminAuthorizationAttribute)

#### **Extensions** - Mở rộng chức năng
- **MemoryCacheExtensions**: Mở rộng MemoryCache
- **MiddlewareExtensions**: Đăng ký middleware

#### **Middleware** - Xử lý request/response
- **RateLimitMiddleware**: Giới hạn số lượng request

#### **Views** - Giao diện chung
- **Shared**: Các view dùng chung (_Layout, _Header, _Footer, Error, _ProductCard)
- **Shared/Components**: View cho các ViewComponent

#### **wwwroot** - Tài nguyên tĩnh public
- **css**: File CSS
- **js**: File JavaScript
- **img**: Hình ảnh
- **lib**: Thư viện bên thứ 3 (Bootstrap, jQuery, jQuery Validation)

#### **Files cấu hình gốc**
- **Program.cs**: File khởi tạo và cấu hình ứng dụng
- **appsettings.json**: Cấu hình ứng dụng (connection string, email, payment, SMS)
---

## Ghi Chú
- Dự án sử dụng kiến trúc **ASP.NET Core MVC** với **Areas** để phân chia module
- Sử dụng **ASP.NET Core Identity** cho xác thực và phân quyền
- Tích hợp **VNPay** cho thanh toán online
- Sử dụng **Cloudinary** cho quản lý hình ảnh
- Áp dụng **Caching** để tối ưu hiệu năng (để tránh query db nhiều mỗi khi người dùng vào trang chủ nhé)


## CHÚ Ý
-  ở trong file appsettings.json có 1 đoạn như sau:
```json
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": 587,
    "SenderEmail": "fomeg04@gmail.com",
    "SenderName": "Pickleball Store",
    "Username": "fomeg04@gmail.com",
    "Password": "dlcfsvamzbkxvaho"
  },
```
- e có thể dùng email phụ của e để làm cái gửi mail nhé. phần Password là App Password, không phải mật khẩu email. App Password có thể lấy ở đây: https://myaccount.google.com/apppasswords