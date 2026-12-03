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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();
        product.HasIndex(p => p.Code).IsUnique();

        // 刪除前讀到的庫存若已變動，請使用者重新確認。
        product.Property(p => p.Stock).IsConcurrencyToken();

        product.Property(p => p.UpdatedAt).IsConcurrencyToken();
    }
}
