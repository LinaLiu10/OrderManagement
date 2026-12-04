namespace OrderManagement.Application;

public record ProductInput(
    string Code,
    string Name,
    decimal Price,
    int Stock,
    bool IsActive);
