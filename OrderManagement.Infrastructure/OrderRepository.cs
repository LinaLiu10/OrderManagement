using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrderManagement.Application;
using OrderManagement.Domain;

namespace OrderManagement.Infrastructure;

public class OrderRepository : IOrderRepository
{
    private readonly ProductDbContext _dbContext;

    public OrderRepository(ProductDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Order>> SearchAsync(string? orderNo, OrderStatus? status, CancellationToken token)
    {
        var query = _dbContext.Orders.AsNoTracking();
        if (!string.IsNullOrEmpty(orderNo))
        {
            query = query.Where(o => o.OrderNo.Contains(orderNo));
        }

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        return query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).ToListAsync(token);
    }

    public Task<List<OrderProduct>> ListActiveProductsAsync(CancellationToken token)
    {
        return _dbContext.Products.Where(p => p.IsActive)
            .OrderBy(p => p.Code)
            .Select(p => new OrderProduct(p.Id, p.Code, p.Name, p.Price, p.Stock))
            .ToListAsync(token);
    }

    public Task<List<Product>> LoadProductsAsync(int[] ids, CancellationToken token)
    {
        return _dbContext.Products.Where(p => ids.Contains(p.Id)).ToListAsync(token);
    }

    public Task<Order?> FindAsync(int id, CancellationToken token)
    {
        return _dbContext.Orders.Include(o => o.Items.OrderBy(i => i.Id))
            .ThenInclude(i => i.Product)
            .SingleOrDefaultAsync(o => o.Id == id, token);
    }

    public Task AddAsync(Order order, CancellationToken token)
    {
        _dbContext.Orders.Add(order);
        return SaveAsync(token);
    }

    public async Task SaveAsync(CancellationToken token)
    {
        try
        {
            await _dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new BusinessRuleException("訂單或商品已異動，本次操作未儲存。請重新確認。", inner: ex, kind: BusinessRuleKind.Conflict);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException postgres)
        {
            if (postgres.SqlState == PostgresErrorCodes.UniqueViolation && postgres.ConstraintName == "IX_Orders_OrderNo")
            {
                throw new BusinessRuleException("訂單編號重複，請重新送出。", inner: ex, kind: BusinessRuleKind.Conflict);
            }

            if (postgres.SqlState == PostgresErrorCodes.ForeignKeyViolation && postgres.ConstraintName == "FK_OrderItems_Products_ProductId")
            {
                throw new BusinessRuleException("商品已被刪除，請重新選擇。", inner: ex, kind: BusinessRuleKind.Conflict);
            }

            if (postgres.SqlState == PostgresErrorCodes.DeadlockDetected)
            {
                throw new BusinessRuleException("其他請求正在異動相同資料，請重新確認後再試。", inner: ex, kind: BusinessRuleKind.Conflict);
            }

            throw;
        }
    }
}
