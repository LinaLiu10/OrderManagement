namespace OrderManagement.Application;

public enum BusinessRuleKind
{
    InvalidInput,
    NotFound,
    Conflict
}

public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message, string? field = null, Exception? inner = null,
        BusinessRuleKind kind = BusinessRuleKind.InvalidInput)
        : base(message, inner)
    {
        Field = field;
        Kind = kind;
    }

    public string? Field { get; }
    public BusinessRuleKind Kind { get; }
}

public class DuplicateCodeException : BusinessRuleException
{
    public DuplicateCodeException(Exception? inner = null)
        : base("商品編號已有人使用。", nameof(ProductInput.Code), inner, BusinessRuleKind.Conflict)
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
