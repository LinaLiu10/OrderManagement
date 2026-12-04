using OrderManagement.Domain;

namespace OrderManagement.Application;

public class ProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<ProductDto>> SearchAsync(string? term, CancellationToken token)
    {
        var products = await _repository.SearchAsync(term?.Trim(), token);
        return products
            .Select(ProductDto.From)
            .ToList();
    }

    public async Task<ProductDto> GetAsync(int id, CancellationToken token)
    {
        var product = await FindRequiredAsync(id, token);
        return ProductDto.From(product);
    }

    public async Task<int> CreateAsync(ProductInput input, CancellationToken token)
    {
        var product = new Product();
        await ApplyInputAsync(product, input, null, token);
        product.CreatedAt = DateTime.UtcNow;
        await _repository.AddAsync(product, token);
        return product.Id;
    }

    public async Task UpdateAsync(int id, ProductInput input, DateTime? originalUpdatedAt, CancellationToken token)
    {
        var product = await FindRequiredAsync(id, token);
        if (originalUpdatedAt.HasValue && originalUpdatedAt.Value.Kind != DateTimeKind.Utc)
        {
            throw new BusinessRuleException("原始商品版本必須使用 UTC 時間（Z）。", nameof(originalUpdatedAt));
        }

        if (product.UpdatedAt != originalUpdatedAt)
        {
            throw new BusinessRuleException("商品資料已異動，請重新載入商品資料後再修改。", kind: BusinessRuleKind.Conflict);
        }

        await ApplyInputAsync(product, input, id, token);
        product.MarkUpdated(DateTime.UtcNow);
        await _repository.UpdateAsync(product, token);
    }

    public async Task DeleteAsync(int id, CancellationToken token)
    {
        var product = await FindRequiredAsync(id, token);
        if (product.Stock > 0)
        {
            throw new BusinessRuleException("尚有庫存的商品不可刪除。", kind: BusinessRuleKind.Conflict);
        }

        if (await _repository.HasOrderItemsAsync(id, token))
        {
            throw new BusinessRuleException("已被訂單引用的商品不可刪除。", kind: BusinessRuleKind.Conflict);
        }

        await _repository.DeleteAsync(product, token);
    }

    private async Task<Product> FindRequiredAsync(int id, CancellationToken token)
    {
        var product = await _repository.FindAsync(id, token);
        if (product is null)
        {
            throw new ProductNotFoundException();
        }

        return product;
    }

    private async Task ApplyInputAsync(Product product, ProductInput input, int? exceptId, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(input.Code))
        {
            throw new BusinessRuleException("請輸入商品編號。", nameof(input.Code));
        }

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new BusinessRuleException("請輸入商品名稱。", nameof(input.Name));
        }

        if (input.Price <= 0)
        {
            throw new BusinessRuleException("商品價格必須大於零。", nameof(input.Price));
        }

        if (input.Stock < 0)
        {
            throw new BusinessRuleException("商品庫存不得小於零。", nameof(input.Stock));
        }

        var code = input.Code.Trim().ToUpperInvariant();
        if (await _repository.CodeExistsAsync(code, exceptId, token))
        {
            throw new DuplicateCodeException();
        }

        product.Code = code;
        product.Name = input.Name.Trim();
        product.Price = input.Price;
        product.Stock = input.Stock;
        product.IsActive = input.IsActive;
    }
}
