using LabLend2.BLL.Contracts;
using LabLend2.BLL.Interfaces;
using Microsoft.AspNetCore.Mvc;
namespace LabLend2.Api.Controllers;
[ApiController, Route("api/loans")]
public sealed class LoansController(ILabLendService service) : ControllerBase
{
    /// <summary>Ausleihvorgang mit allen Positionen abrufen.</summary>
    [HttpGet("{id:int}"), ProducesResponseType(typeof(LoanResponse), 200), ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<LoanResponse> Get(int id, CancellationToken ct) => service.GetLoan(id, ct);
    /// <summary>Alle ausgewählten Geräte gemeinsam ausleihen.</summary>
    [HttpPost, ProducesResponseType(typeof(LoanResponse), 201), ProducesResponseType(typeof(ProblemDetails), 400), ProducesResponseType(typeof(ProblemDetails), 404), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<ActionResult<LoanResponse>> Create([FromBody] LoanRequest request, CancellationToken ct)
    {
        var l = await service.CreateLoan(request, ct);
        return CreatedAtAction(nameof(Get), new { id = l.Id }, l);
    }
    /// <summary>Genau eine Ausleihposition zurückgeben.</summary>
    [HttpPost("{loanId:int}/items/{deviceId:int}/return"), ProducesResponseType(204), ProducesResponseType(typeof(ProblemDetails), 400), ProducesResponseType(typeof(ProblemDetails), 404), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Return(int loanId, int deviceId,[FromBody] ReturnRequest request, CancellationToken ct)
    {
        await service.ReturnDevice(loanId, deviceId, request, ct);
        return NoContent();
    }
    /// <summary>Offene überfällige Geräte samt Schülerdaten abrufen.</summary>
    [HttpGet("overdue"), ProducesResponseType(typeof(List<OverdueResponse>), 200)]
    public Task<List<OverdueResponse>> Overdue(CancellationToken ct) => service.Overdue(ct);
}
