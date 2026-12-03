namespace OrderManagement.Application;

public sealed record ProductInput(
    string Code,
    string Name,
    decimal Price,
    int Stock,
    bool IsActive);
