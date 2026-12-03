using OrderManagement.Domain;

namespace OrderManagement.Application;

public sealed record ProductDto(
    int Id,
    string Code,
    string Name,
    decimal Price,
    int Stock,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    internal static ProductDto From(Product product)
    {
        return new ProductDto(
            product.Id,
            product.Code,
            product.Name,
            product.Price,
            product.Stock,
            product.IsActive,
            product.CreatedAt,
            product.UpdatedAt);
    }
}
