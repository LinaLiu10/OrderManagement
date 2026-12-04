using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application;
using OrderManagement.Web.Models;

namespace OrderManagement.Web.Controllers;

[AutoValidateAntiforgeryToken]
[TypeFilter<ProductNotFoundFilter>]
public class ProductsController : Controller
{
    private readonly ProductService _service;

    public ProductsController(ProductService service)
    {
        _service = service;
    }

    public async Task<IActionResult> Index(string? term, CancellationToken token)
    {
        ViewData["Term"] = term;
        var products = await _service.SearchAsync(term, token);
        return View(products);
    }

    public async Task<IActionResult> Details(int id, CancellationToken token)
    {
        var product = await _service.GetAsync(id, token);
        return View(product);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ProductForm());
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductForm form, CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        try
        {
            var id = await _service.CreateAsync(form.ToInput(), token);
            TempData["Success"] = "商品已新增。";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(ex.Field ?? "", ex.Message);
            return View(form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken token)
    {
        var product = await _service.GetAsync(id, token);
        return View(new ProductForm
        {
            Code = product.Code,
            Name = product.Name,
            Price = product.Price,
            Stock = product.Stock,
            IsActive = product.IsActive,
            OriginalUpdatedAt = product.UpdatedAt?.ToString("O", CultureInfo.InvariantCulture) ?? "null"
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id, ProductForm form, CancellationToken token)
    {
        if (!form.TryGetOriginalVersion(out var version))
        {
            ModelState.AddModelError("", "商品版本無效，請重新載入商品資料後再修改。");
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        try
        {
            await _service.UpdateAsync(id, form.ToInput(), version, token);
            TempData["Success"] = "商品已更新。";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (BusinessRuleException ex)
        {
            ModelState.AddModelError(ex.Field ?? "", ex.Message);
            return View(form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken token)
    {
        var product = await _service.GetAsync(id, token);
        return View(product);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> ConfirmDelete([FromRoute] int id, CancellationToken token)
    {
        try
        {
            await _service.DeleteAsync(id, token);
            TempData["Success"] = "商品已刪除。";
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
