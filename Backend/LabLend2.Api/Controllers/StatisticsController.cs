using System.ComponentModel.DataAnnotations;
using LabLend2.BLL.Contracts;
using LabLend2.BLL.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LabLend2.Api.Controllers;

[ApiController, Route("api/statistics")]
public sealed class StatisticsController(ILabLendService service) : ControllerBase
{
    /// <summary>Geräte und Kategorien nach Anzahl der Ausleihen im angegebenen Zeitraum sortieren.</summary>
    /// <param name="from">Erster Kalendertag (inklusive, Europe/Vienna).</param>
    /// <param name="to">Letzter Kalendertag (inklusive, Europe/Vienna).</param>
    /// <param name="ct">Abbruchsignal.</param>
    [HttpGet("loans"), ProducesResponseType(typeof(LoanStatisticsResponse), 200), ProducesResponseType(typeof(ProblemDetails), 400)]
    public Task<LoanStatisticsResponse> Loans([FromQuery, Required] DateOnly? from, [FromQuery, Required] DateOnly? to, CancellationToken ct) =>
        service.LoanStatistics(from!.Value, to!.Value, ct);
}
