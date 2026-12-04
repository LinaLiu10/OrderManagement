using System.ComponentModel.DataAnnotations;
using OrderManagement.Application;
using OrderManagement.Domain;

namespace OrderManagement.Web.Models.Api;

public sealed record CreateOrderRequest(List<OrderLineInput> Items) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Items.Any(item => item is null))
        {
            yield return new ValidationResult("訂單明細不可為 null。", new[] { nameof(Items) });
        }
    }
}

public class OrderSummary
{
    public OrderSummary(Order order)
    {
        Id = order.Id;
        OrderNo = order.OrderNo;
        Status = order.Status;
        TotalAmount = order.TotalAmount;
        CreatedAt = order.CreatedAt;
        UpdatedAt = order.UpdatedAt;
    }

    public int Id { get; }
    public string OrderNo { get; }
    public OrderStatus Status { get; }
    public decimal TotalAmount { get; }
    public DateTime CreatedAt { get; }
    public DateTime? UpdatedAt { get; }
}

public sealed class OrderDetails : OrderSummary
{
    public OrderDetails(Order order)
        : base(order)
    {
        Items = order.Items.Select(item => new OrderItemResponse(
            item.ProductId, item.Product.Code, item.Product.Name,
            item.UnitPrice, item.Quantity, item.Subtotal)).ToList();
    }

    public IReadOnlyList<OrderItemResponse> Items { get; }
}

public sealed record OrderItemResponse(
    int ProductId, string ProductCode, string ProductName, decimal UnitPrice, int Quantity, decimal Subtotal);
