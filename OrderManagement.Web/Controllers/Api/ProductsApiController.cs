using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application;
using OrderManagement.Web.Models.Api;

namespace OrderManagement.Web.Controllers.Api;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/products")]
[Tags("Products")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
public class ProductsApiController : ControllerBase
{
    private readonly ProductService _service;

    public ProductsApiController(ProductService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ProductDto>>(StatusCodes.Status200OK, "application/json")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> List([FromQuery] string? term, CancellationToken token)
    {
        return Ok(await _service.SearchAsync(term, token));
    }

    [HttpGet("{id}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ProductDto>> Get(int id, CancellationToken token)
    {
        return await _service.GetAsync(id, token);
    }

    [HttpPost]
    [ProducesResponseType<ProductDto>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ProductDto>> Create(ProductInput input, CancellationToken token)
    {
        var id = await _service.CreateAsync(input, token);
        var product = await _service.GetAsync(id, token);
        return CreatedAtAction(nameof(Get), new { id }, product);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Update(int id, UpdateProductRequest input, CancellationToken token)
    {
        await _service.UpdateAsync(id, input, input.OriginalUpdatedAt, token);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken token)
    {
        await _service.DeleteAsync(id, token);
        return NoContent();
    }
}
