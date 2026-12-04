using Moq;
using OrderManagement.Application;
using OrderManagement.Domain;
using Xunit;

namespace OrderManagement.UnitTests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _repository = new();
    private readonly ProductService _service;
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly ProductInput _input = new("KB-01", "無線鍵盤", 1299.50m, 3, true);

    public ProductServiceTests()
    {
        _service = new ProductService(_repository.Object);
    }

    [Fact]
    public async Task Search_passes_trimmed_term_and_returns_matching_products()
    {
        var products = new List<Product>
        {
            new Product { Id = 3, Code = "KB", Name = "鍵盤", Stock = 2 }
        };
        _repository.Setup(r => r.SearchAsync("鍵盤", _token)).ReturnsAsync(products);

        var result = await _service.SearchAsync(" 鍵盤 ", _token);

        Assert.Equal(new ProductDto(3, "KB", "鍵盤", 0, 2, false, default, null), Assert.Single(result));
    }

    [Fact]
    public async Task Get_returns_the_requested_product()
    {
        var product = ExistingProduct();

        var result = await _service.GetAsync(product.Id, _token);

        Assert.Equal(product.Id, result.Id);
        Assert.Equal(product.Code, result.Code);
        Assert.Equal(product.CreatedAt, result.CreatedAt);
    }

    [Fact]
    public async Task Get_throws_when_product_is_missing()
    {
        await Assert.ThrowsAsync<ProductNotFoundException>(() => _service.GetAsync(42, _token));
    }

    [Fact]
    public async Task Create_saves_normalized_product_with_utc_creation_time()
    {
        var before = DateTime.UtcNow;
        Product? saved = null;
        _repository.Setup(r => r.AddAsync(It.IsAny<Product>(), _token))
            .Callback<Product, CancellationToken>((product, _) =>
            {
                product.Id = 9;
                saved = product;
            })
            .Returns(Task.CompletedTask);

        var id = await _service.CreateAsync(_input with { Code = " kb-01 ", Name = " 無線鍵盤 " }, _token);

        Assert.Equal(9, id);
        Assert.NotNull(saved);
        Assert.Equal(_input.Code, saved.Code);
        Assert.Equal(_input.Name, saved.Name);
        Assert.Equal(_input.Price, saved.Price);
        Assert.Equal(_input.Stock, saved.Stock);
        Assert.True(saved.IsActive);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAt.Kind);
        Assert.InRange(saved.CreatedAt, before, DateTime.UtcNow);
        Assert.Null(saved.UpdatedAt);
        _repository.Verify(r => r.CodeExistsAsync("KB-01", null, _token), Times.Once);
        _repository.Verify(r => r.AddAsync(saved, _token), Times.Once);
    }

    [Theory]
    [InlineData("", "鍵盤", 1, 0, "Code")]
    [InlineData("  ", "鍵盤", 1, 0, "Code")]
    [InlineData("KB", " ", 1, 0, "Name")]
    [InlineData("KB", "鍵盤", 0, 0, "Price")]
    [InlineData("KB", "鍵盤", -1, 0, "Price")]
    [InlineData("KB", "鍵盤", 1, -1, "Stock")]
    public async Task Create_rejects_invalid_fields_without_writing(string code, string name, int price, int stock, string field)
    {
        var invalid = new ProductInput(code, name, price, stock, true);

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(invalid, _token));

        Assert.Equal(field, error.Field);
        VerifyNoWrites();
    }

    [Fact]
    public async Task Create_rejects_existing_code_without_writing()
    {
        _repository.Setup(r => r.CodeExistsAsync(_input.Code, null, _token)).ReturnsAsync(true);

        await Assert.ThrowsAsync<DuplicateCodeException>(() => _service.CreateAsync(_input with { Code = " kb-01 " }, _token));

        VerifyNoWrites();
    }

    [Theory]
    [InlineData(" kb-01 ", "KB-01")]
    [InlineData(" kb-02 ", "KB-02")]
    public async Task Update_accepts_own_or_unused_code_and_preserves_creation_time(string code, string expected)
    {
        var product = ExistingProduct();
        var createdAt = product.CreatedAt;
        var before = DateTime.UtcNow;
        _repository.Setup(r => r.CodeExistsAsync(expected, null, _token)).ReturnsAsync(true);

        await _service.UpdateAsync(product.Id, _input with { Code = code, Name = " 滑鼠 ", IsActive = false }, product.UpdatedAt, _token);

        Assert.Equal(expected, product.Code);
        Assert.Equal("滑鼠", product.Name);
        Assert.Equal(_input.Price, product.Price);
        Assert.Equal(_input.Stock, product.Stock);
        Assert.False(product.IsActive);
        Assert.Equal(createdAt, product.CreatedAt);
        Assert.NotNull(product.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, product.UpdatedAt.Value.Kind);
        Assert.InRange(product.UpdatedAt.Value, before, DateTime.UtcNow);
        _repository.Verify(r => r.CodeExistsAsync(expected, product.Id, _token), Times.Once);
        _repository.Verify(r => r.UpdateAsync(product, _token), Times.Once);
    }

    [Fact]
    public async Task Update_rejects_missing_product_without_writing()
    {
        await Assert.ThrowsAsync<ProductNotFoundException>(() => _service.UpdateAsync(42, _input, null, _token));

        VerifyNoWrites();
    }

    [Fact]
    public async Task Update_rejects_another_products_code_without_writing()
    {
        var product = ExistingProduct();
        _repository.Setup(r => r.CodeExistsAsync("OTHER", product.Id, _token)).ReturnsAsync(true);

        await Assert.ThrowsAsync<DuplicateCodeException>(() =>
            _service.UpdateAsync(product.Id, _input with { Code = "other" }, product.UpdatedAt, _token));

        Assert.Equal("KB-01", product.Code);
        VerifyNoWrites();
    }

    [Theory]
    [InlineData(0, 1, "Price")]
    [InlineData(-1, 1, "Price")]
    [InlineData(1, -1, "Stock")]
    public async Task Update_rejects_invalid_amounts_without_writing(int price, int stock, string field)
    {
        var product = ExistingProduct();
        var invalid = _input with { Price = price, Stock = stock };

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(product.Id, invalid, product.UpdatedAt, _token));

        Assert.Equal(field, error.Field);
        Assert.Null(product.UpdatedAt);
        VerifyNoWrites();
    }

    [Fact]
    public async Task Update_with_null_original_and_current_versions_saves_a_utc_microsecond_version()
    {
        var product = ExistingProduct();

        await _service.UpdateAsync(product.Id, _input, null, _token);

        Assert.NotNull(product.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, product.UpdatedAt.Value.Kind);
        Assert.Equal(0L, product.UpdatedAt.Value.Ticks % TimeSpan.TicksPerMicrosecond);
        _repository.Verify(r => r.UpdateAsync(product, _token), Times.Once);
    }

    [Fact]
    public async Task Update_with_matching_version_advances_it_even_when_clock_is_behind()
    {
        var product = ExistingProduct();
        var original = DateTime.UtcNow.Date.AddDays(1).AddMicroseconds(123456);
        product.UpdatedAt = original;

        await _service.UpdateAsync(product.Id, _input, original, _token);

        Assert.Equal(original.AddMicroseconds(1), product.UpdatedAt);
        Assert.Equal(_input.Name, product.Name);
        _repository.Verify(r => r.UpdateAsync(product, _token), Times.Once);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(1, 2)]
    [InlineData(1, null)]
    public async Task Update_with_mismatched_version_preserves_product_without_writing(int? originalMicros, int? currentMicros)
    {
        var product = ExistingProduct();
        DateTime? original = originalMicros.HasValue ? DateTime.UnixEpoch.AddMicroseconds(originalMicros.Value) : null;
        DateTime? current = currentMicros.HasValue ? DateTime.UnixEpoch.AddMicroseconds(currentMicros.Value) : null;
        product.UpdatedAt = current;
        product.Name = "原始名稱";
        product.Stock = 3;

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.UpdateAsync(product.Id, _input with { Stock = 5 }, original, _token));

        Assert.Equal(BusinessRuleKind.Conflict, error.Kind);
        Assert.Equal("原始名稱", product.Name);
        Assert.Equal(3, product.Stock);
        Assert.Equal(current, product.UpdatedAt);
        VerifyNoWrites();
    }

    [Fact]
    public async Task Delete_removes_product_with_zero_stock()
    {
        var product = ExistingProduct();

        await _service.DeleteAsync(product.Id, _token);

        _repository.Verify(r => r.DeleteAsync(product, _token), Times.Once);
    }

    [Fact]
    public async Task Delete_rejects_remaining_stock_without_writing()
    {
        var product = ExistingProduct();
        product.Stock = 1;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeleteAsync(product.Id, _token));

        VerifyNoWrites();
    }

    [Fact]
    public async Task Delete_rejects_missing_product_without_writing()
    {
        await Assert.ThrowsAsync<ProductNotFoundException>(() => _service.DeleteAsync(42, _token));

        VerifyNoWrites();
    }

    private Product ExistingProduct()
    {
        var product = new Product { Id = 7, Code = "KB-01", CreatedAt = DateTime.UnixEpoch };
        _repository.Setup(r => r.FindAsync(product.Id, _token)).ReturnsAsync(product);
        return product;
    }

    private void VerifyNoWrites()
    {
        _repository.Verify(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.UpdateAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
