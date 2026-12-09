using LabLend2.BLL.Contracts;
using LabLend2.BLL.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
namespace LabLend2.Api.Controllers;
[ApiController, Route("api/devices")]
public sealed class DevicesController(ILabLendService service) : ControllerBase
{
    /// <summary>Geräte aus der Verfügbarkeits-View abrufen und optional filtern.</summary>
    [HttpGet, ProducesResponseType(typeof(List<DeviceResponse>), 200), ProducesResponseType(typeof(ProblemDetails), 400)]
    public Task<List<DeviceResponse>> List([FromQuery, Range(1, int.MaxValue)] int? categoryId, [FromQuery] bool? available, CancellationToken ct) => service.ListDevices(categoryId, available, ct);
    /// <summary>Ein einzelnes Gerät abrufen.</summary>
    [HttpGet("{id:int}"), ProducesResponseType(typeof(DeviceResponse), 200), ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<DeviceResponse> Get(int id, CancellationToken ct) => service.GetDevice(id, ct);
    /// <summary>Ein neues Gerät inventarisieren.</summary>
    [HttpPost, ProducesResponseType(typeof(DeviceResponse), 201), ProducesResponseType(typeof(ProblemDetails), 400), ProducesResponseType(typeof(ProblemDetails), 404), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<ActionResult<DeviceResponse>> Create([FromBody] DeviceRequest request, CancellationToken ct)
    {
        var d = await service.CreateDevice(request, ct);
        return CreatedAtAction(nameof(Get), new { id = d.Id }, d);
    }
    /// <summary>Gerätestammdaten aktualisieren.</summary>
    [HttpPut("{id:int}"), ProducesResponseType(204), ProducesResponseType(typeof(ProblemDetails), 400), ProducesResponseType(typeof(ProblemDetails), 404), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Update(int id,[FromBody] DeviceRequest request, CancellationToken ct)
    {
        await service.UpdateDevice(id, request, ct);
        return NoContent();
    }
    /// <summary>Ein Gerät ohne Ausleih- oder Reservierungshistorie löschen.</summary>
    [HttpDelete("{id:int}"), ProducesResponseType(204), ProducesResponseType(typeof(ProblemDetails), 404), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteDevice(id, ct);
        return NoContent();
    }
    /// <summary>Ein defektes Gerät als repariert melden.</summary>
    [HttpPost("{id:int}/repair"), ProducesResponseType(204), ProducesResponseType(typeof(ProblemDetails), 404), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Repair(int id, CancellationToken ct)
    {
        await service.Repair(id, ct);
        return NoContent();
    }
}
