using Moq;
using OrderManagement.Application;
using OrderManagement.Domain;
using Xunit;

namespace OrderManagement.UnitTests;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly OrderService _service;
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly Product _keyboard = new() { Id = 1, Code = "KB", Price = 11.2345m, Stock = 4, IsActive = true };
    private readonly Product _mouse = new() { Id = 2, Code = "MS", Price = 7.01m, Stock = 1, IsActive = true };

    public OrderServiceTests()
    {
        _service = new OrderService(_repository.Object);
        _repository.Setup(r => r.LoadProductsAsync(It.IsAny<int[]>(), _token))
            .ReturnsAsync(new List<Product> { _keyboard, _mouse });
    }

    [Fact]
    public async Task Create_snapshots_product_price_and_confirms_order_with_reduced_stock()
    {
        Order? saved = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<Order>(), _token))
            .Callback<Order, CancellationToken>((order, _) => { saved = order; order.Id = 9; })
            .Returns(Task.CompletedTask);

        var id = await _service.CreateAsync(new[] { new OrderLineInput(1, 3) }, _token);

        Assert.Equal(9, id);
        Assert.NotNull(saved);
        Assert.False(string.IsNullOrWhiteSpace(saved.OrderNo));
        Assert.Equal(OrderStatus.Confirmed, saved.Status);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAt.Kind);
        var item = Assert.Single(saved.Items);
        Assert.Equal(_keyboard.Id, item.ProductId);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(11.2345m, item.UnitPrice);
        Assert.Equal(33.7035m, item.Subtotal);
        Assert.Equal(item.Subtotal, saved.TotalAmount);
        Assert.Equal(1, _keyboard.Stock);
    }

    [Fact]
    public async Task Create_totals_multiple_products_and_deducts_each_quantity()
    {
        await _service.CreateAsync(new[] { new OrderLineInput(1, 2), new OrderLineInput(2, 1) }, _token);

        _repository.Verify(r => r.AddAsync(It.Is<Order>(o =>
            o.Items.Count == 2 && o.Items[0].Subtotal == 22.469m && o.Items[1].Subtotal == 7.01m &&
            o.TotalAmount == 29.479m), _token), Times.Once);
        Assert.Equal(2, _keyboard.Stock);
        Assert.Equal(0, _mouse.Stock);
    }

    [Fact]
    public async Task Create_rejects_empty_order_without_saving()
    {
        await AssertRejectedAsync();
    }

    [Fact]
    public async Task Create_rejects_duplicate_products_without_saving()
    {
        await AssertRejectedAsync(new OrderLineInput(1, 1), new OrderLineInput(1, 2));
    }

    [Fact]
    public async Task Create_rejects_missing_product_without_saving()
    {
        await AssertRejectedAsync(new OrderLineInput(99, 1));
    }

    [Fact]
    public async Task Create_rejects_inactive_product_without_saving()
    {
        _keyboard.IsActive = false;
        await AssertRejectedAsync(new OrderLineInput(1, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_rejects_nonpositive_quantity_without_saving(int quantity)
    {
        await AssertRejectedAsync(new OrderLineInput(1, quantity));
    }

    [Fact]
    public async Task Create_rejects_insufficient_stock_on_later_line_without_changing_first_product()
    {
        await AssertRejectedAsync(new OrderLineInput(1, 2), new OrderLineInput(2, 2));
    }

    [Fact]
    public async Task Cancel_restores_each_quantity_and_marks_order_cancelled()
    {
        var order = ExistingOrder(OrderStatus.Confirmed);

        await _service.CancelAsync(order.Id, _token);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(6, _keyboard.Stock);
        Assert.Equal(2, _mouse.Stock);
        Assert.Equal(DateTimeKind.Utc, order.UpdatedAt!.Value.Kind);
        _repository.Verify(r => r.SaveAsync(_token), Times.Once);
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped)]
    public async Task Cancel_rejects_terminal_order_without_restoring_stock(OrderStatus status)
    {
        var order = ExistingOrder(status);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CancelAsync(order.Id, _token));

        Assert.Equal(status, order.Status);
        Assert.Equal(4, _keyboard.Stock);
        Assert.Equal(1, _mouse.Stock);
        _repository.Verify(r => r.SaveAsync(_token), Times.Never);
    }

    [Fact]
    public async Task Ship_marks_order_shipped_without_deducting_stock_again()
    {
        var order = ExistingOrder(OrderStatus.Confirmed);

        await _service.ShipAsync(order.Id, _token);

        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.Equal(DateTimeKind.Utc, order.UpdatedAt!.Value.Kind);
        Assert.Equal(4, _keyboard.Stock);
        Assert.Equal(1, _mouse.Stock);
        _repository.Verify(r => r.SaveAsync(_token), Times.Once);
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped)]
    public async Task Ship_rejects_terminal_order_without_saving(OrderStatus status)
    {
        var order = ExistingOrder(status);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ShipAsync(order.Id, _token));

        Assert.Equal(status, order.Status);
        Assert.Equal(4, _keyboard.Stock);
        _repository.Verify(r => r.SaveAsync(_token), Times.Never);
    }

    private async Task AssertRejectedAsync(params OrderLineInput[] lines)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(lines, _token));

        Assert.Equal(4, _keyboard.Stock);
        Assert.Equal(1, _mouse.Stock);
        _repository.Verify(r => r.AddAsync(It.IsAny<Order>(), _token), Times.Never);
        _repository.Verify(r => r.SaveAsync(_token), Times.Never);
    }

    private Order ExistingOrder(OrderStatus status)
    {
        var order = new Order { Id = 8, Status = status };
        order.Items.Add(new OrderItem { Product = _keyboard, ProductId = 1, Quantity = 2 });
        order.Items.Add(new OrderItem { Product = _mouse, ProductId = 2, Quantity = 1 });
        _repository.Setup(r => r.FindAsync(order.Id, _token)).ReturnsAsync(order);
        return order;
    }
}
