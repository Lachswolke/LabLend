using System.ComponentModel.DataAnnotations;
using LabLend2.BLL.Contracts;
using LabLend2.BLL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LabLend2.Api.Controllers;

[ApiController, Route("api/reservations")]
public sealed class ReservationsController(ILabLendService service) : ControllerBase
{
    /// <summary>Reservierungen auflisten, optional nach Gerät filtern.</summary>
    [HttpGet, ProducesResponseType(typeof(List<ReservationResponse>), 200), ProducesResponseType(typeof(ProblemDetails), 400)]
    public Task<List<ReservationResponse>> List([FromQuery, Range(1, int.MaxValue)] int? deviceId, CancellationToken ct) => service.ListReservations(deviceId, ct);

    /// <summary>Eine Reservierung abrufen.</summary>
    [HttpGet("{id:int}"), ProducesResponseType(typeof(ReservationResponse), 200), ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ReservationResponse> Get(int id, CancellationToken ct) => service.GetReservation(id, ct);

    /// <summary>Ein Gerät für einen künftigen, überschneidungsfreien Zeitraum reservieren.</summary>
    [HttpPost, ProducesResponseType(typeof(ReservationResponse), 201), ProducesResponseType(typeof(ProblemDetails), 400), ProducesResponseType(typeof(ProblemDetails), 404), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<ActionResult<ReservationResponse>> Create([FromBody] ReservationRequest request, CancellationToken ct)
    {
        var reservation = await service.CreateReservation(request, ct);
        return CreatedAtAction(nameof(Get), new { id = reservation.Id }, reservation);
    }
}
