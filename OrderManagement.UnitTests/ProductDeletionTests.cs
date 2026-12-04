using Moq;
using OrderManagement.Application;
using OrderManagement.Domain;
using Xunit;

namespace OrderManagement.UnitTests;

public class ProductDeletionTests
{
    [Fact]
    public async Task Delete_rejects_referenced_product_even_when_stock_is_zero()
    {
        var token = CancellationToken.None;
        var repository = new Mock<IProductRepository>();
        var product = new Product { Id = 7, Stock = 0 };
        repository.Setup(r => r.FindAsync(product.Id, token)).ReturnsAsync(product);
        repository.Setup(r => r.HasOrderItemsAsync(product.Id, token)).ReturnsAsync(true);
        var service = new ProductService(repository.Object);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(product.Id, token));

        Assert.Contains("訂單", error.Message);
        repository.Verify(r => r.DeleteAsync(It.IsAny<Product>(), token), Times.Never);
    }
}
