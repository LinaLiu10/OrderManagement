namespace OrderManagement.Application;

public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message, string? field = null, Exception? inner = null)
        : base(message, inner)
    {
        Field = field;
    }

    public string? Field { get; }
}

public class DuplicateCodeException : BusinessRuleException
{
    public DuplicateCodeException(Exception? inner = null)
        : base("商品編號已有人使用。", nameof(ProductInput.Code), inner)
    {
    }
}

public class ProductNotFoundException : Exception
{
    public ProductNotFoundException()
        : base("商品不存在，可能已被刪除。")
    {
    }
}
