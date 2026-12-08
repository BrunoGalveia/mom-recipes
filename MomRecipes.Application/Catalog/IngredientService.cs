using MomRecipes.Domain.Entities;

namespace MomRecipes.Application.Catalog;

public sealed record SaveIngredientRequest(string Name, string? ImageUrl);

public enum DeleteIngredientResult { Deleted, NotFound, InUse }

public interface IIngredientRepository
{
    Task<Ingredient?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task AddAsync(Ingredient ingredient, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task<DeleteIngredientResult> DeleteAsync(int id, CancellationToken cancellationToken);
}

public sealed class IngredientService(IIngredientRepository repository)
{
    public async Task<IngredientDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var ingredient = await repository.GetByIdAsync(id, cancellationToken);
        return ingredient is null ? null : ToDto(ingredient);
    }

    public async Task<IngredientDto> CreateAsync(SaveIngredientRequest request, CancellationToken cancellationToken)
    {
        var ingredient = new Ingredient(request.Name, request.ImageUrl);
        await repository.AddAsync(ingredient, cancellationToken);
        return ToDto(ingredient);
    }

    public async Task<IngredientDto?> UpdateAsync(
        int id, SaveIngredientRequest request, CancellationToken cancellationToken)
    {
        var ingredient = await repository.GetByIdAsync(id, cancellationToken);
        if (ingredient is null)
        {
            return null;
        }

        ingredient.UpdateDetails(request.Name, request.ImageUrl);
        await repository.SaveChangesAsync(cancellationToken);
        return ToDto(ingredient);
    }

    public Task<DeleteIngredientResult> DeleteAsync(int id, CancellationToken cancellationToken)
        => repository.DeleteAsync(id, cancellationToken);

    private static IngredientDto ToDto(Ingredient ingredient) =>
        new(ingredient.Id, ingredient.Name, ingredient.ImageUrl);
}
