using System.ComponentModel.DataAnnotations;
using OrderManagement.Application;

namespace OrderManagement.Web.Models;

public class ProductForm
{
    [Display(Name = "商品編號"), Required(ErrorMessage = "請輸入商品編號。")]
    public string Code { get; set; } = "";

    [Display(Name = "商品名稱"), Required(ErrorMessage = "請輸入商品名稱。")]
    public string Name { get; set; } = "";

    [Display(Name = "價格"), Required(ErrorMessage = "請輸入價格。")]
    public decimal? Price { get; set; }

    [Display(Name = "庫存"), Required(ErrorMessage = "請輸入庫存。")]
    public int? Stock { get; set; }

    [Display(Name = "啟用商品")]
    public bool IsActive { get; set; } = true;

    public ProductInput ToInput()
    {
        return new ProductInput(Code, Name, Price!.Value, Stock!.Value, IsActive);
    }
}
