using OrderManagement.Domain;

namespace OrderManagement.Application;

public class OrderService
{
    private readonly IOrderRepository _repository;

    public OrderService(IOrderRepository repository)
    {
        _repository = repository;
    }

    public Task<List<Order>> SearchAsync(string? orderNo, OrderStatus? status, CancellationToken token)
    {
        return _repository.SearchAsync(orderNo?.Trim().ToUpperInvariant(), status, token);
    }

    public Task<List<OrderProduct>> ListActiveProductsAsync(CancellationToken token)
    {
        return _repository.ListActiveProductsAsync(token);
    }

    public Task<Order?> FindAsync(int id, CancellationToken token)
    {
        return _repository.FindAsync(id, token);
    }

    public async Task<int> CreateAsync(IReadOnlyList<OrderLineInput> lines, CancellationToken token)
    {
        if (lines.Count == 0)
        {
            throw new BusinessRuleException("訂單至少需要一項商品。");
        }

        var ids = lines.Select(line => line.ProductId).Distinct().ToArray();
        if (ids.Length != lines.Count)
        {
            throw new BusinessRuleException("訂單內的商品不可重複。");
        }

        var products = (await _repository.LoadProductsAsync(ids, token)).ToDictionary(p => p.Id);
        var order = new Order
        {
            OrderNo = Guid.NewGuid().ToString("N").ToUpperInvariant(),
            Status = OrderStatus.Confirmed,
            CreatedAt = DateTime.UtcNow
        };

        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product) || !product.IsActive)
            {
                throw new BusinessRuleException("所選商品不存在或已停用，請重新選擇。",
                    kind: product is null ? BusinessRuleKind.NotFound : BusinessRuleKind.Conflict);
            }

            if (line.Quantity <= 0)
            {
                throw new BusinessRuleException("購買數量必須大於零。");
            }

            if (line.Quantity > product.Stock)
            {
                throw new BusinessRuleException($"商品 {product.Code} 庫存不足。", kind: BusinessRuleKind.Conflict);
            }

            try
            {
                var subtotal = product.Price * line.Quantity;
                order.TotalAmount += subtotal;
                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Product = product,
                    UnitPrice = product.Price,
                    Quantity = line.Quantity,
                    Subtotal = subtotal
                });
            }
            catch (OverflowException)
            {
                throw new BusinessRuleException("訂單金額超出可處理範圍。");
            }
        }

        // 全部明細驗證完成後才異動庫存，與訂單一併儲存。
        foreach (var item in order.Items)
        {
            item.Product.Stock -= item.Quantity;
            item.Product.MarkUpdated(order.CreatedAt);
        }

        await _repository.AddAsync(order, token);
        return order.Id;
    }

    public async Task CancelAsync(int id, CancellationToken token)
    {
        var order = await GetConfirmedAsync(id, token);
        if (order.Items.Any(item => item.Product.Stock > int.MaxValue - item.Quantity))
        {
            throw new BusinessRuleException("回補後的庫存超出可處理範圍。", kind: BusinessRuleKind.Conflict);
        }

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        foreach (var item in order.Items)
        {
            item.Product.Stock += item.Quantity;
            item.Product.MarkUpdated(order.UpdatedAt.Value);
        }

        await _repository.SaveAsync(token);
    }

    public async Task ShipAsync(int id, CancellationToken token)
    {
        var order = await GetConfirmedAsync(id, token);
        order.Status = OrderStatus.Shipped;
        order.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveAsync(token);
    }

    private async Task<Order> GetConfirmedAsync(int id, CancellationToken token)
    {
        var order = await _repository.FindAsync(id, token);
        if (order is null)
        {
            throw new BusinessRuleException("找不到這筆訂單。", kind: BusinessRuleKind.NotFound);
        }

        if (order.Status != OrderStatus.Confirmed)
        {
            throw new BusinessRuleException("只有已成立的訂單可以取消或出貨。", kind: BusinessRuleKind.Conflict);
        }

        return order;
    }
}
