using OrderManagement.Domain;

namespace OrderManagement.Application;

public record OrderLineInput(int ProductId, int Quantity);

public record OrderProduct(int Id, string Code, string Name, decimal Price, int Stock);

public interface IOrderRepository
{
    Task<List<Order>> SearchAsync(string? orderNo, OrderStatus? status, CancellationToken token);
    Task<List<OrderProduct>> ListActiveProductsAsync(CancellationToken token);
    Task<List<Product>> LoadProductsAsync(int[] ids, CancellationToken token);
    Task<Order?> FindAsync(int id, CancellationToken token);
    Task AddAsync(Order order, CancellationToken token);
    Task SaveAsync(CancellationToken token);
}
