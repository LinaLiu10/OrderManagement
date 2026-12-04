using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application;
using OrderManagement.Web.Models;

namespace OrderManagement.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class OrdersController : Controller
{
    private readonly OrderService _service;

    public OrdersController(OrderService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] OrderList filter, CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        filter.Orders = await _service.SearchAsync(filter.OrderNo, filter.Status, token);
        return View(filter);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken token)
    {
        var order = await _service.FindAsync(id, token);
        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken token)
    {
        var form = new OrderForm();
        return await ShowFormAsync(form, token);
    }

    [HttpPost]
    public async Task<IActionResult> Create(OrderForm form, CancellationToken token)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await _service.CreateAsync(form.Items, token);
                TempData["Success"] = "訂單已成立。";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
        }

        return await ShowFormAsync(form, token);
    }

    private async Task<IActionResult> ShowFormAsync(OrderForm form, CancellationToken token)
    {
        if (form.Items.Count == 0)
        {
            form.Items.Add(new OrderLineInput(0, 1));
        }

        form.Products = await _service.ListActiveProductsAsync(token);
        return View("Create", form);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel([FromRoute] int id, CancellationToken token)
    {
        try
        {
            await _service.CancelAsync(id, token);
            TempData["Success"] = "訂單已取消，庫存已回補。";
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Ship([FromRoute] int id, CancellationToken token)
    {
        try
        {
            await _service.ShipAsync(id, token);
            TempData["Success"] = "訂單已出貨。";
        }
        catch (BusinessRuleException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
