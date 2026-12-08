using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MomRecipes.Application.Catalog;

namespace MomRecipes.WebApi.Controllers;

[ApiController]
[Route("api/ingredients")]
[Authorize(Roles = "Admin")]
public sealed class IngredientManagementController(IngredientService service) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<IngredientDto>> Get(int id, CancellationToken cancellationToken)
    {
        var ingredient = await service.GetByIdAsync(id, cancellationToken);
        return ingredient is null ? NotFound() : Ok(ingredient);
    }

    [HttpPost]
    public async Task<ActionResult<IngredientDto>> Create(SaveIngredientRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ingredient = await service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = ingredient.Id }, ingredient);
        }
        catch (ArgumentException exception)
        {
            return Problem(statusCode: 400, title: "Invalid ingredient", detail: exception.Message);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IngredientDto>> Update(
        int id, SaveIngredientRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var ingredient = await service.UpdateAsync(id, request, cancellationToken);
            return ingredient is null ? NotFound() : Ok(ingredient);
        }
        catch (ArgumentException exception)
        {
            return Problem(statusCode: 400, title: "Invalid ingredient", detail: exception.Message);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        return await service.DeleteAsync(id, cancellationToken) switch
        {
            DeleteIngredientResult.Deleted => NoContent(),
            DeleteIngredientResult.NotFound => NotFound(),
            _ => Problem(statusCode: 409, title: "Ingredient in use",
                detail: "O ingrediente está associado a uma receita.")
        };
    }
}
