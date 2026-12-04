using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application;
using OrderManagement.Domain;
using OrderManagement.Web.Models.Api;

namespace OrderManagement.Web.Controllers.Api;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/orders")]
[Tags("Orders")]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
public class OrdersApiController : ControllerBase
{
    private readonly OrderService _service;

    public OrdersApiController(OrderService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<List<OrderSummary>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<List<OrderSummary>>> List(
        [FromQuery] string? orderNo, [FromQuery] OrderStatus? status, CancellationToken token)
    {
        var orders = await _service.SearchAsync(orderNo, status, token);
        return orders.Select(order => new OrderSummary(order)).ToList();
    }

    [HttpGet("{id}")]
    [ProducesResponseType<OrderDetails>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<OrderDetails>> Get(int id, CancellationToken token)
    {
        var order = await _service.FindAsync(id, token);
        if (order is null)
        {
            return NotFound();
        }

        return new OrderDetails(order);
    }

    [HttpPost]
    [ProducesResponseType<OrderDetails>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<OrderDetails>> Create(CreateOrderRequest request, CancellationToken token)
    {
        var id = await _service.CreateAsync(request.Items, token);
        var order = await _service.FindAsync(id, token);
        if (order is null)
        {
            return NotFound();
        }

        return CreatedAtAction(nameof(Get), new { id }, new OrderDetails(order));
    }

    [HttpPost("{id}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Cancel(int id, CancellationToken token)
    {
        await _service.CancelAsync(id, token);
        return NoContent();
    }

    [HttpPost("{id}/ship")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Ship(int id, CancellationToken token)
    {
        await _service.ShipAsync(id, token);
        return NoContent();
    }
}
