using MomRecipes.Application.Catalog;
using MomRecipes.Application.Pagination;
using MomRecipes.Application.Recipes;
using MomRecipes.Domain.Entities;
using Xunit;

namespace MomRecipes.UnitTests.Application;

public sealed class RecipeServiceTests
{
    private readonly RecipeRepositoryStub _repository = new();
    private RecipeService Service => new(_repository, new EmptyCatalog());

    [Fact]
    public async Task CreateAsync_ReusesRepeatedNamesAndPreservesIngredientQuantities()
    {
        var request = new SaveRecipeRequest("Soup", null, 2,
            [
                new RecipeIngredientRequest(" Tomato ", 2, null),
                new RecipeIngredientRequest("TOMATO", 1, null, Notes: "For serving")
            ],
            ["Mix."], TagNames: [" Vegan ", "VEGAN"]);

        var result = await Service.CreateAsync(request, CancellationToken.None);

        var saved = Assert.IsType<Recipe>(_repository.Added);
        Assert.Equal(saved.Id, result.Id);
        Assert.Same(saved.Ingredients[0].Ingredient, saved.Ingredients[1].Ingredient);
        Assert.Equal(new decimal?[] { 2, 1 }, result.Ingredients.Select(item => item.Quantity));
        Assert.Equal("For serving", result.Ingredients[1].Notes);
        Assert.Equal("Vegan", Assert.Single(result.Tags).Name);
    }

    [Theory]
    [InlineData(true, "Ingredients")]
    [InlineData(false, "TagIds")]
    public async Task CreateAsync_RejectsUnknownCatalogueReferences(bool ingredient, string parameter)
    {
        var request = new SaveRecipeRequest("Soup", null, null,
            ingredient ? [new RecipeIngredientRequest(null, null, null, IngredientId: 10)] : null,
            null, TagIds: ingredient ? null : [10]);

        await Assert.ThrowsAsync<ArgumentException>(parameter,
            () => Service.CreateAsync(request, CancellationToken.None));
        Assert.Null(_repository.Added);
    }

    [Theory]
    [InlineData(-1, null)]
    [InlineData(null, -1)]
    [InlineData(20, 10)]
    public async Task SearchAsync_RejectsInvalidTimeRanges(int? minimum, int? maximum)
    {
        var request = new RecipeSearchRequest { MinTimeInMinutes = minimum, MaxTimeInMinutes = maximum };

        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(request, CancellationToken.None));
        Assert.Null(_repository.SearchRequest);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SearchAsync_RejectsNonPositiveFilterIds(bool ingredient)
    {
        var request = new RecipeSearchRequest
        {
            IngredientIds = ingredient ? [0] : [],
            TagIds = ingredient ? [] : [-1]
        };

        await Assert.ThrowsAsync<ArgumentException>(() => Service.SearchAsync(request, CancellationToken.None));
        Assert.Null(_repository.SearchRequest);
    }

    [Fact]
    public async Task SearchAsync_PreservesThePageMetadataWhenMappingRecipes()
    {
        var recipe = new Recipe("Soup");
        var request = new RecipeSearchRequest { Name = "soup", Page = 2, PageSize = 1 };
        _repository.SearchResult = new PagedResult<Recipe>([recipe], 2, 1, 3);

        var result = await Service.SearchAsync(request, CancellationToken.None);

        Assert.Same(request, _repository.SearchRequest);
        Assert.Equal(2, result.Page);
        Assert.Equal(1, result.PageSize);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(recipe.Id, Assert.Single(result.Items).Id);
    }

    private sealed class RecipeRepositoryStub : IRecipeRepository
    {
        public Recipe? Added { get; private set; }
        public RecipeSearchRequest? SearchRequest { get; private set; }
        public PagedResult<Recipe>? SearchResult { get; set; }

        public Task AddAsync(Recipe recipe, CancellationToken cancellationToken)
        {
            Added = recipe;
            return Task.CompletedTask;
        }

        public Task<PagedResult<Recipe>> SearchAsync(RecipeSearchRequest request, CancellationToken cancellationToken)
        {
            SearchRequest = request;
            return Task.FromResult(SearchResult ?? throw new InvalidOperationException("Unexpected search."));
        }

        public Task<Recipe?> ReplaceAsync(Guid id, Recipe replacement, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<Recipe?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private sealed class EmptyCatalog : ICatalogRepository
    {
        public Task<IReadOnlyList<Ingredient>> FindIngredientsAsync(
            int[] ids, string[] names, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Ingredient>>([]);

        public Task<IReadOnlyList<Tag>> FindTagsAsync(int[] ids, string[] names, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Tag>>([]);

        public Task<PagedResult<IngredientDto>> ListIngredientsAsync(
            PageRequest request, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<PagedResult<TagDto>> ListTagsAsync(PageRequest request, CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
