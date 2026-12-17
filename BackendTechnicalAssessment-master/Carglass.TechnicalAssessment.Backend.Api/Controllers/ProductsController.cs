using Carglass.TechnicalAssessment.Backend.BL;
using Carglass.TechnicalAssessment.Backend.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Carglass.TechnicalAssessment.Backend.Api.Controllers;

[ApiController]
[Route("products")]
public class ProductsController : ControllerBase
{
    private readonly IProductAppService _productAppService;

    public ProductsController(IProductAppService productAppService)
    {
        _productAppService = productAppService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return Ok(await _productAppService.GetAllAsync(ct));
    }

    [HttpGet]
    [Route("{id}")]
    public async Task<IActionResult> GetById(long id, CancellationToken ct)
    {
        var product = await _productAppService.GetByIdAsync(id, ct);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProductDto dto, CancellationToken ct)
    {
        await _productAppService.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] ProductDto dto, CancellationToken ct)
    {
        await _productAppService.UpdateAsync(dto, ct);
        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await _productAppService.DeleteAsync(new ProductDto { Id = id }, ct);
        return NoContent();
    }
}
