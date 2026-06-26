using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models.Entities;

namespace WebApplication1.Data
{
    public class ApplicationDbContext : IdentityDbContext<User>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<UserTwoFactor> UserTwoFactors { get; set; }
        public DbSet<LoginAttempt> LoginAttempts { get; set; }
        public DbSet<Banner> Banners { get; set; }


        public override int SaveChanges()
        {
            // Lấy múi giờ Việt Nam (UTC+7)
            var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            var vietnamTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vietnamTimeZone);

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedAt = vietnamTime;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedAt = vietnamTime;
                }
            }

            return base.SaveChanges();
        }




        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Product indexes
            builder.Entity<Product>()
                .HasIndex(p => p.Slug)
                .IsUnique();

            builder.Entity<Product>()
                .HasIndex(p => p.CategoryId);

            builder.Entity<Product>()
                .HasIndex(p => p.IsActive);

            builder.Entity<Product>()
                .HasIndex(p => p.IsFeatured);

            // Category indexes
            builder.Entity<Category>()
                .HasIndex(c => c.Slug)
                .IsUnique();

            builder.Entity<Category>()
                .HasIndex(c => c.IsActive);

            // Order indexes
            builder.Entity<Order>()
                .HasIndex(o => o.OrderNumber)
                .IsUnique();

            builder.Entity<Order>()
                .HasIndex(o => o.UserId);

            builder.Entity<Order>()
                .HasIndex(o => o.Status);

            builder.Entity<Order>()
                .HasIndex(o => o.OrderDate);

            // Payment indexes
            builder.Entity<Payment>()
                .HasIndex(p => p.TransactionId);

            builder.Entity<Payment>()
                .HasIndex(p => p.Status);

            // CartItem indexes
            builder.Entity<CartItem>()
                .HasIndex(c => c.UserId);

            builder.Entity<CartItem>()
                .HasIndex(c => c.ProductId);

            // LoginAttempt indexes
            builder.Entity<LoginAttempt>()
                .HasIndex(la => la.UserId);

            builder.Entity<LoginAttempt>()
                .HasIndex(la => la.IpAddress);

            builder.Entity<LoginAttempt>()
                .HasIndex(la => la.AttemptAt);

            // UserTwoFactor indexes
            builder.Entity<UserTwoFactor>()
                .HasIndex(utf => utf.UserId)
                .IsUnique();

            // Banner indexes
            builder.Entity<Banner>()
                .HasIndex(b => b.DisplayOrder);

            builder.Entity<Banner>()
                .HasIndex(b => b.IsActive);


            // CONFIGURE RELATIONSHIPS

            // Product -> Category (Many-to-One)
            builder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // ProductImage -> Product (Many-to-One)
            builder.Entity<ProductImage>()
                .HasOne(pi => pi.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(pi => pi.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // Order -> User (Many-to-One)
            builder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // OrderDetail -> Order (Many-to-One)
            builder.Entity<OrderDetail>()
                .HasOne(od => od.Order)
                .WithMany(o => o.OrderDetails)
                .HasForeignKey(od => od.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // OrderDetail -> Product (Many-to-One)
            builder.Entity<OrderDetail>()
                .HasOne(od => od.Product)
                .WithMany(p => p.OrderDetails)
                .HasForeignKey(od => od.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Payment -> Order (Many-to-One)
            builder.Entity<Payment>()
                .HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            // CartItem -> User (Many-to-One)
            builder.Entity<CartItem>()
                .HasOne(ci => ci.User)
                .WithMany(u => u.CartItems)
                .HasForeignKey(ci => ci.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // CartItem -> Product (Many-to-One)
            builder.Entity<CartItem>()
                .HasOne(ci => ci.Product)
                .WithMany(p => p.CartItems)
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            // UserTwoFactor -> User (One-to-One)
            builder.Entity<UserTwoFactor>()
                .HasOne(utf => utf.User)
                .WithOne(u => u.TwoFactor)
                .HasForeignKey<UserTwoFactor>(utf => utf.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // LoginAttempt -> User (Many-to-One)
            builder.Entity<LoginAttempt>()
                .HasOne(la => la.User)
                .WithMany(u => u.LoginAttempts)
                .HasForeignKey(la => la.UserId)
                .OnDelete(DeleteBehavior.SetNull);


            // CONFIGURE DEFAULT VALUES

            builder.Entity<Product>()
                .Property(p => p.IsActive)
                .HasDefaultValue(true);

            builder.Entity<Product>()
                .Property(p => p.IsFeatured)
                .HasDefaultValue(false);

            builder.Entity<Product>()
                .Property(p => p.ViewCount)
                .HasDefaultValue(0);

            builder.Entity<Category>()
                .Property(c => c.IsActive)
                .HasDefaultValue(true);

            builder.Entity<Category>()
                .Property(c => c.DisplayOrder)
                .HasDefaultValue(0);

            builder.Entity<Banner>()
                .Property(b => b.IsActive)
                .HasDefaultValue(true);

            builder.Entity<Banner>()
                .Property(b => b.DisplayOrder)
                .HasDefaultValue(0);

            // CONFIGURE QUERY FILTERS FOR SOFT DELETE

            // Entities that inherit from BaseEntity
            builder.Entity<Product>().HasQueryFilter(e => !e.IsDeleted);
            builder.Entity<Category>().HasQueryFilter(e => !e.IsDeleted);
            builder.Entity<CartItem>().HasQueryFilter(e => !e.IsDeleted);
            builder.Entity<ProductImage>().HasQueryFilter(e => !e.IsDeleted);
            builder.Entity<Order>().HasQueryFilter(e => !e.IsDeleted);
            builder.Entity<Payment>().HasQueryFilter(e => !e.IsDeleted);
            builder.Entity<Banner>().HasQueryFilter(e => !e.IsDeleted);

            // User entity implements IBaseEntity
            builder.Entity<User>().HasQueryFilter(e => !e.IsDeleted);
            // SEED DATA
            SeedData(builder);
        }

        private void SeedData(ModelBuilder builder)
        {
            // 1. SEED CÁC VAI TRÒ
            var adminRoleId = "1a2b3c4d-5e6f-7g8h-9i0j-1k2l3m4n5o6p";
            var staffRoleId = "2b3c4d5e-6f7g-8h9i-0j1k-2l3m4n5o6p7q";
            var customerRoleId = "3c4d5e6f-7g8h-9i0j-1k2l-3m4n5o6p7q8r";

            builder.Entity<IdentityRole>().HasData(
                new IdentityRole
                {
                    Id = adminRoleId,
                    Name = "Admin",
                    NormalizedName = "ADMIN",
                    ConcurrencyStamp = "00000000-0000-0000-0000-000000000000"
                },
                new IdentityRole
                {
                    Id = staffRoleId,
                    Name = "Staff",
                    NormalizedName = "STAFF",
                    ConcurrencyStamp = "00000000-0000-0000-0000-000000000000"
                },
                new IdentityRole
                {
                    Id = customerRoleId,
                    Name = "Customer",
                    NormalizedName = "CUSTOMER",
                    ConcurrencyStamp = "00000000-0000-0000-0000-000000000000"
                }
            );

            // 2. THÊM ADMIN
            var adminUserId = "4d5e6f7g-8h9i-0j1k-2l3m-4n5o6p7q8r9s";
            var hasher = new PasswordHasher<User>();

            var adminUser = new User
            {
                Id = adminUserId,
                UserName = "admin@gmail.com",
                NormalizedUserName = "ADMIN@GMAIL.COM",
                Email = "admin@gmail.com",
                NormalizedEmail = "ADMIN@GMAIL.COM",
                Address = "diachi123",
                EmailConfirmed = true,
                FullName = "Quản trị viên",
                SecurityStamp = "00000000-0000-0000-0000-000000000001",
                ConcurrencyStamp = "00000000-0000-0000-0000-000000000000",
                PhoneNumber = "0123456789",
                PhoneNumberConfirmed = true,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0)
            };
            //adminUser.PasswordHash = hasher.HashPassword(adminUser, "123123");
            adminUser.PasswordHash = "AQAAAAIAAYagAAAAEJss3+YOJyRu5ROjazp2xt6H/Cig96w2vzDh4hSp5ZJhumfp6hADTHjX1eZAe1QKlQ==";

            builder.Entity<User>().HasData(adminUser);

            // Assign Admin role to admin user
            builder.Entity<IdentityUserRole<string>>().HasData(
                new IdentityUserRole<string>
                {
                    RoleId = adminRoleId,
                    UserId = adminUserId
                }
            );

            // 3. SEED CÁC DANH MỤC VỢT
            // Phân loại vợt theo trình độ chơi
            builder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Vợt cho người mới bắt đầu", Slug = "vot-cho-nguoi-moi-bat-dau", Description = "Vợt pickleball phù hợp cho người mới tập chơi, dễ sử dụng, nhẹ tay", IsActive = true, DisplayOrder = 1, CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0) },
                new Category { Id = 2, Name = "Vợt cho người chơi trung cấp", Slug = "vot-cho-nguoi-choi-trung-cap", Description = "Vợt pickleball cho người đã có kinh nghiệm, cân bằng giữa sức mạnh và kiểm soát", IsActive = true, DisplayOrder = 2, CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0) },
                new Category { Id = 3, Name = "Vợt cho người chơi chuyên nghiệp", Slug = "vot-cho-nguoi-choi-chuyen-nghiep", Description = "Vợt pickleball cao cấp cho người chơi chuyên nghiệp, tối ưu hiệu suất thi đấu", IsActive = true, DisplayOrder = 3, CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0) }
            );

            // 4. SEED CÁC SẢN PHẨM VỢT MẪU
            builder.Entity<Product>().HasData(
                new Product
                {
                    Id = 1,
                    Name = "Vợt Carbon Fiber Chuyên Nghiệp",
                    Slug = "vot-carbon-fiber-chuyen-nghiep",
                    Description = "Vợt carbon fiber cao cấp với lõi polymer cho sức mạnh và kiểm soát tối đa",
                    Price = 129.99m,
                    DiscountPrice = 99.99m,
                    Stock = 50,
                    Brand = "ProSpin",
                    Weight = "7.8 oz",
                    GripSize = "4.25 inches",
                    Material = "Carbon Fiber",
                    CategoryId = 1,
                    IsActive = true,
                    IsFeatured = true,
                    ViewCount = 0,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0)
                },
                new Product
                {
                    Id = 2,
                    Name = "Vợt Fiberglass Nhẹ",
                    Slug = "vot-fiberglass-nhe",
                    Description = "Vợt fiberglass siêu nhẹ, hoàn hảo cho người mới bắt đầu và trung cấp",
                    Price = 79.99m,
                    DiscountPrice = 59.99m,
                    Stock = 100,
                    Brand = "PickleMaster",
                    Weight = "7.5 oz",
                    GripSize = "4 inches",
                    Material = "Fiberglass",
                    CategoryId = 1,
                    IsActive = true,
                    IsFeatured = true,
                    ViewCount = 0,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0)
                },
                new Product
                {
                    Id = 3,
                    Name = "Vợt Thi Đấu Chuyên Nghiệp",
                    Slug = "vot-thi-dau-chuyen-nghiep",
                    Description = "Vợt được chứng nhận USAPA cho các giải đấu chuyên nghiệp",
                    Price = 159.99m,
                    Stock = 30,
                    Brand = "TournamentPro",
                    Weight = "8.0 oz",
                    GripSize = "4.5 inches",
                    Material = "Carbon Fiber T700",
                    CategoryId = 3,
                    IsActive = true,
                    IsFeatured = true,
                    ViewCount = 0,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0)
                },
                new Product
                {
                    Id = 4,
                    Name = "Vợt Carbon T700 Siêu Nhẹ",
                    Slug = "vot-carbon-t700-sieu-nhe",
                    Description = "Vợt carbon T700 thế hệ mới siêu nhẹ, tăng tốc độ swing và kiểm soát chính xác",
                    Price = 189.99m,
                    DiscountPrice = 159.99m,
                    Stock = 25,
                    Brand = "ProSpin",
                    Weight = "7.2 oz",
                    GripSize = "4.25 inches",
                    Material = "Carbon Fiber T700",
                    CategoryId = 3,
                    IsActive = true,
                    IsFeatured = true,
                    ViewCount = 0,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0)
                },
                new Product
                {
                    Id = 5,
                    Name = "Vợt Graphene Đa Năng",
                    Slug = "vot-graphene-da-nang",
                    Description = "Vợt công nghệ Graphene mới nhất, kết hợp hoàn hảo giữa sức mạnh và sự linh hoạt",
                    Price = 219.99m,
                    DiscountPrice = 179.99m,
                    Stock = 15,
                    Brand = "TechPro",
                    Weight = "7.6 oz",
                    GripSize = "4.5 inches",
                    Material = "Graphene Composite",
                    CategoryId = 3,
                    IsActive = true,
                    IsFeatured = true,
                    ViewCount = 0,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0)
                },
                new Product
                {
                    Id = 6,
                    Name = "Vợt Hybrid Cân Bằng",
                    Slug = "vot-hybrid-can-bang",
                    Description = "Vợt hybrid cân bằng hoàn hảo, phù hợp cho mọi phong cách chơi",
                    Price = 139.99m,
                    DiscountPrice = 119.99m,
                    Stock = 40,
                    Brand = "BalanceMaster",
                    Weight = "7.9 oz",
                    GripSize = "4.0 inches",
                    Material = "Hybrid Composite",
                    CategoryId = 2,
                    IsActive = true,
                    IsFeatured = false,
                    ViewCount = 0,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0)
                }
            );

        }
    }
}
