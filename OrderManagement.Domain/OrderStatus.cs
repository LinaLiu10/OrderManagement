using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Domain;

public enum OrderStatus
{
    [Display(Name = "已成立")]
    Confirmed,
    [Display(Name = "已出貨")]
    Shipped,
    [Display(Name = "已取消")]
    Cancelled
}
