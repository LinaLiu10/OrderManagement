using OrderManagement.Domain;

namespace OrderManagement.Application;

public interface IProductRepository
{
    Task<List<Product>> SearchAsync(string? term, CancellationToken token);
    Task<Product?> FindAsync(int id, CancellationToken token);
    Task<bool> HasOrderItemsAsync(int productId, CancellationToken token);
    Task<bool> CodeExistsAsync(string code, int? exceptId, CancellationToken token);
    Task AddAsync(Product product, CancellationToken token);
    Task UpdateAsync(Product product, CancellationToken token);
    Task DeleteAsync(Product product, CancellationToken token);
}
