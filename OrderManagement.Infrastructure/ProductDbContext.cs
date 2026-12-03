using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain;

namespace OrderManagement.Infrastructure;

public class ProductDbContext : DbContext
{
    public ProductDbContext(DbContextOptions<ProductDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products
    {
        get
        {
            return Set<Product>();
        }
    }

    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();
        product.HasIndex(p => p.Code).IsUnique();

        // 刪除前讀到的庫存若已變動，請使用者重新確認。
        product.Property(p => p.Stock).IsConcurrencyToken();

        product.Property(p => p.UpdatedAt).IsConcurrencyToken();

        var order = modelBuilder.Entity<Order>();
        order.HasIndex(o => o.OrderNo).IsUnique();
        // 終止狀態不可再變更；兩個請求只有第一個能更新原本的狀態。
        order.Property(o => o.Status).HasConversion<string>().IsConcurrencyToken();
        order.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId);

        var item = modelBuilder.Entity<OrderItem>();
        item.HasIndex(i => new { i.OrderId, i.ProductId }).IsUnique();
        item.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
