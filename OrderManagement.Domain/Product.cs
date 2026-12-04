namespace OrderManagement.Domain;

public class Product
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public void MarkUpdated(DateTime utcNow)
    {
        // PostgreSQL 以微秒保存時間；即使時鐘未向前，商品版本仍需遞增。
        var ticks = utcNow.Ticks - utcNow.Ticks % TimeSpan.TicksPerMicrosecond;
        var version = new DateTime(ticks, DateTimeKind.Utc);
        if (UpdatedAt.HasValue && version <= UpdatedAt.Value)
        {
            version = UpdatedAt.Value.AddMicroseconds(1);
        }

        UpdatedAt = version;
    }
}
