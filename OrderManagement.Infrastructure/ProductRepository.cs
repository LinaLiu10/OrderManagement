using Npgsql;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderManagement.Application;
using OrderManagement.Domain;

namespace OrderManagement.Infrastructure;

public class ProductRepository : IProductRepository
{
    private readonly ProductDbContext _dbContext;
    private readonly ILogger<ProductRepository> _logger;

    public ProductRepository(ProductDbContext dbContext, ILogger<ProductRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public Task<List<Product>> SearchAsync(string? term, CancellationToken token)
    {
        var query = _dbContext.Products.AsNoTracking();
        if (!string.IsNullOrEmpty(term))
        {
            var code = term.ToUpperInvariant();
            query = query.Where(p => p.Code.Contains(code) || p.Name.Contains(term));
        }

        return query
            .OrderBy(p => p.Code)
            .ToListAsync(token);
    }

    public Task<Product?> FindAsync(int id, CancellationToken token)
    {
        return _dbContext.Products.SingleOrDefaultAsync(p => p.Id == id, token);
    }

    public Task<bool> HasOrderItemsAsync(int productId, CancellationToken token)
    {
        return _dbContext.OrderItems.AnyAsync(i => i.ProductId == productId, token);
    }

    public Task<bool> CodeExistsAsync(string code, int? exceptId, CancellationToken token)
    {
        return _dbContext.Products.AnyAsync(
            p => p.Code == code && (!exceptId.HasValue || p.Id != exceptId),
            token);
    }

    public Task AddAsync(Product product, CancellationToken token)
    {
        _dbContext.Products.Add(product);
        return SaveAsync(product, token);
    }

    public Task UpdateAsync(Product product, CancellationToken token)
    {
        return SaveAsync(product, token);
    }

    public Task DeleteAsync(Product product, CancellationToken token)
    {
        _dbContext.Products.Remove(product);
        return SaveAsync(product, token);
    }

    private async Task SaveAsync(Product product, CancellationToken token)
    {
        try
        {
            await _dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "儲存時商品 {ProductId} 已被修改或刪除", product.Id);
            throw new BusinessRuleException("商品已異動，請重新載入後再試。", inner: ex, kind: BusinessRuleKind.Conflict);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.ForeignKeyViolation &&
            postgres.ConstraintName == "FK_OrderItems_Products_ProductId")
        {
            throw new BusinessRuleException("已被訂單引用的商品不可刪除。", inner: ex, kind: BusinessRuleKind.Conflict);
        }
        // 兩筆請求可能同時通過編號檢查。只轉換商品編號索引的衝突。
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
            postgres.ConstraintName == "IX_Products_Code")
        {
            _logger.LogWarning(ex, "寫入商品編號 {ProductCode} 時發生唯一索引衝突", product.Code);
            throw new DuplicateCodeException(ex);
        }
    }
}
