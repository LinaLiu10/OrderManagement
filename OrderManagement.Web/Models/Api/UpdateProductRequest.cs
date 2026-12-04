using OrderManagement.Application;

namespace OrderManagement.Web.Models.Api;

public sealed record UpdateProductRequest(string Code, string Name, decimal Price, int Stock, bool IsActive)
    : ProductInput(Code, Name, Price, Stock, IsActive)
{
    public required DateTime? OriginalUpdatedAt { get; init; }
}
