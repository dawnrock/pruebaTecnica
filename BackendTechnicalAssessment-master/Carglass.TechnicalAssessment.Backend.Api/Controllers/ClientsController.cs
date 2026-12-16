using Carglass.TechnicalAssessment.Backend.BL;
using Carglass.TechnicalAssessment.Backend.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Carglass.TechnicalAssessment.Backend.Api.Controllers;

// Las acciones no llevan sufijo "Async": ASP.NET lo elimina del nombre de la acción
// y CreatedAtAction(nameof(GetByIdAsync)) no encontraría la ruta.
// El CancellationToken lo rellena ASP.NET con el de la petición HTTP.
[ApiController]
[Route("clients")]
public class ClientsController : ControllerBase
{
    private readonly IClientAppService _clientAppService;

    public ClientsController(IClientAppService clientAppService)
    {
        this._clientAppService = clientAppService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        return Ok(await _clientAppService.GetAllAsync(ct));
    }

    [HttpGet]
    [Route("{id}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var client = await _clientAppService.GetByIdAsync(id, ct);
        return client is null ? NotFound() : Ok(client);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ClientDto dto, CancellationToken ct)
    {
        await _clientAppService.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] ClientDto dto, CancellationToken ct)
    {
        await _clientAppService.UpdateAsync(dto, ct);
        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _clientAppService.DeleteAsync(new ClientDto { Id = id }, ct);
        return NoContent();
    }
}
