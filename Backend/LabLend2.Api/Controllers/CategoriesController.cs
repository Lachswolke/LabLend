using LabLend2.BLL.Contracts;
using LabLend2.BLL.Interfaces;
using Microsoft.AspNetCore.Mvc;
namespace LabLend2.Api.Controllers;
[ApiController, Route("api/categories")]
public sealed class CategoriesController(ILabLendService service) : ControllerBase
{
    /// <summary>Kategorien auflisten.</summary>
    [HttpGet, ProducesResponseType(typeof(List<CategoryResponse>), 200)]
    public Task<List<CategoryResponse>> List(CancellationToken ct) => service.ListCategories(ct);
    /// <summary>Eine Kategorie abrufen.</summary>
    [HttpGet("{id:int}"), ProducesResponseType(typeof(CategoryResponse), 200), ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<CategoryResponse> Get(int id, CancellationToken ct) => service.GetCategory(id, ct);
    /// <summary>Kategorie mit maximaler Ausleihdauer erstellen.</summary>
    [HttpPost, ProducesResponseType(typeof(CategoryResponse), 201), ProducesResponseType(typeof(ProblemDetails), 400), ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<ActionResult<CategoryResponse>> Create([FromBody] CategoryRequest request, CancellationToken ct)
    {
        var c = await service.CreateCategory(request, ct);
        return CreatedAtAction(nameof(Get), new { id = c.Id }, c);
    }
}
