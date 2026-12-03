using Microsoft.AspNetCore.Mvc.ModelBinding;
using OrderManagement.Application;
using OrderManagement.Domain;

namespace OrderManagement.Web.Models;

public class OrderForm
{
    public List<OrderLineInput> Items { get; set; } = new();

    [BindNever]
    public List<OrderProduct> Products { get; set; } = new();
}

public class OrderList
{
    public string? OrderNo { get; set; }
    public OrderStatus? Status { get; set; }

    [BindNever]
    public List<Order> Orders { get; set; } = new();
}
