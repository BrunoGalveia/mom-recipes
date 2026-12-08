using System.Net;
using System.Net.Http.Json;
using System.Text;
using MomRecipes.Application.Catalog;
using MomRecipes.Application.Pagination;
using MomRecipes.Application.Recipes;
using Xunit;

namespace MomRecipes.IntegrationTests;

public sealed class RecipeEndpointsTests(PostgreSqlApiFixture fixture)
    : IClassFixture<PostgreSqlApiFixture>
{
    private const string RecipesUrl = "/api/recipes";
    private readonly HttpClient _client = fixture.AdminClient;

    [Fact]
    public async Task PostJson_CreatesRecipeAndReturnsItsLocation()
    {
        const string json = """
            {
              "title": "  Tomato Soup  ",
              "description": "A simple soup",
              "imageUrl": "https://example.com/soup.jpg",
              "servings": 4,
              "totalTimeInMinutes": 30,
              "ingredients": [
                { "name": "Soup Tomato", "quantity": 400, "unit": "g" },
                { "name": "Soup Salt", "notes": "To taste" }
              ],
              "steps": ["Chop the tomatoes.", "Simmer."],
              "tagNames": ["Soup Vegan", "soup vegan"]
            }
            """;

        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(RecipesUrl, content);
        var created = await ReadAsync<RecipeDto>(response, HttpStatusCode.Created);

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Tomato Soup", created.Title);
        Assert.Equal("A simple soup", created.Description);
        Assert.Equal("https://example.com/soup.jpg", created.ImageUrl);
        Assert.Equal(4, created.Servings);
        Assert.Equal(30, created.TotalTimeInMinutes);
        Assert.Equal(new[] { "Soup Tomato", "Soup Salt" }, created.Ingredients.Select(item => item.Name));
        Assert.All(created.Ingredients, item => Assert.True(item.IngredientId > 0));
        Assert.Equal(400m, created.Ingredients[0].Quantity);
        Assert.Equal("g", created.Ingredients[0].Unit);
        Assert.Equal("To taste", created.Ingredients[1].Notes);
        Assert.Equal(new[] { 1, 2 }, created.Steps.Select(step => step.Position));
        Assert.Equal("Soup Vegan", Assert.Single(created.Tags).Name);

        var location = Assert.IsType<Uri>(response.Headers.Location);
        Assert.Equal($"{RecipesUrl}/{created.Id}", location.AbsolutePath);
        var stored = await GetAsync<RecipeDto>(location.PathAndQuery);
        Assert.Equal(created.Id, stored.Id);
        Assert.Equal(created.Title, stored.Title);
        Assert.Equal(created.Ingredients.ToArray(), stored.Ingredients.ToArray());
        Assert.Equal(created.Steps.ToArray(), stored.Steps.ToArray());
        Assert.Equal(created.Tags.ToArray(), stored.Tags.ToArray());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Save_RejectsMalformedJson(bool update)
    {
        var recipe = update ? await CreateAsync(new { title = "Malformed JSON target" }) : null;
        using var content = new StringContent("""{"title":""", Encoding.UTF8, "application/json");
        using var response = update
            ? await _client.PutAsync($"{RecipesUrl}/{recipe!.Id}", content)
            : await _client.PostAsync(RecipesUrl, content);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_RejectsUnknownCatalogueIds()
    {
        using var ingredientResponse = await _client.PostAsJsonAsync(RecipesUrl,
            new { title = "Unknown ingredient", ingredients = new[] { new { ingredientId = int.MaxValue } } });
        using var tagResponse = await _client.PostAsJsonAsync(RecipesUrl,
            new { title = "Unknown tag", tagIds = new[] { int.MaxValue } });

        Assert.Equal(HttpStatusCode.BadRequest, ingredientResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tagResponse.StatusCode);
    }

    [Fact]
    public async Task GetRecipes_PaginatesInStableOrderAndReturnsFilteredTotal()
    {
        var third = await CreateAsync(new { title = "Pagination fixture C" });
        var first = await CreateAsync(new { title = "Pagination fixture A" });
        var second = await CreateAsync(new { title = "Pagination fixture B" });
        const string query = RecipesUrl + "?name=Pagination%20fixture&pageSize=2";

        var pageOne = await GetAsync<PagedResult<RecipeDto>>(query + "&page=1");
        var pageTwo = await GetAsync<PagedResult<RecipeDto>>(query + "&page=2");
        var pastLastPage = await GetAsync<PagedResult<RecipeDto>>(query + "&page=3");

        Assert.Equal(1, pageOne.Page);
        Assert.Equal(2, pageOne.PageSize);
        Assert.Equal(3, pageOne.TotalCount);
        Assert.Equal(3, pageTwo.TotalCount);
        Assert.Equal(3, pastLastPage.TotalCount);
        Assert.Equal(new[] { first.Id, second.Id }, pageOne.Items.Select(item => item.Id));
        Assert.Equal(third.Id, Assert.Single(pageTwo.Items).Id);
        Assert.Empty(pastLastPage.Items);
    }

    [Fact]
    public async Task GetRecipes_CombinesTitleIngredientTagAndTimeFilters()
    {
        var matching = await CreateAsync(new
        {
            title = "Filter Salad %_ Match",
            totalTimeInMinutes = 15,
            ingredients = new[] { new { name = "Filter Tomato" }, new { name = "Filter Salt" } },
            tagNames = new[] { "Filter Vegan", "Filter Quick" }
        });
        var ingredientIds = matching.Ingredients.Select(item => item.IngredientId).ToArray();
        var tagIds = matching.Tags.Select(tag => tag.Id).ToArray();
        await CreateAsync(new
        {
            title = "Filter Salad %_ With one ingredient",
            totalTimeInMinutes = 15,
            ingredients = new[] { new { ingredientId = ingredientIds[0] } },
            tagIds
        });
        await CreateAsync(new
        {
            title = "Filter Salad %_ With one tag",
            totalTimeInMinutes = 15,
            ingredients = ingredientIds.Select(ingredientId => new { ingredientId }),
            tagIds = new[] { tagIds[0] }
        });
        await CreateAsync(new
        {
            title = "Filter Salad %_ With unknown time",
            ingredients = ingredientIds.Select(ingredientId => new { ingredientId }),
            tagIds
        });
        await CreateAsync(new
        {
            title = "Filter Salad XY With wildcard lookalike",
            totalTimeInMinutes = 15,
            ingredients = ingredientIds.Select(ingredientId => new { ingredientId }),
            tagIds
        });

        var byIds = await GetAsync<PagedResult<RecipeDto>>(
            $"{RecipesUrl}?name=filter%20salad%20%25_&minTimeInMinutes=15&maxTimeInMinutes=15" +
            $"&ingredientIds={ingredientIds[0]}&ingredientIds={ingredientIds[1]}&tagIds={tagIds[0]}&tagIds={tagIds[1]}");
        var byNames = await GetAsync<PagedResult<RecipeDto>>(
            RecipesUrl + "?name=filter%20salad%20%25_&maxTimeInMinutes=15" +
            "&ingredientNames=FILTER%20TOMATO&ingredientNames=FILTER%20SALT&tagNames=FILTER%20VEGAN&tagNames=FILTER%20QUICK");

        Assert.Equal(1, byIds.TotalCount);
        Assert.Equal(matching.Id, Assert.Single(byIds.Items).Id);
        Assert.Equal(matching.Id, Assert.Single(byNames.Items).Id);
    }

    [Fact]
    public async Task GetCatalogue_ListsIngredientsAndTagsWithPagination()
    {
        var recipe = await CreateAsync(new
        {
            title = "Catalogue fixture",
            ingredients = new[] { new { name = "Catalogue Ginger" } },
            tagNames = new[] { "Catalogue Spicy" }
        });

        var ingredients = await GetAsync<PagedResult<IngredientDto>>("/api/ingredients?page=1&pageSize=100");
        var tags = await GetAsync<PagedResult<TagDto>>("/api/tags?page=1&pageSize=100");
        var pageOfIngredients = await GetAsync<PagedResult<IngredientDto>>("/api/ingredients?page=1&pageSize=1");
        var pageOfTags = await GetAsync<PagedResult<TagDto>>("/api/tags?page=1&pageSize=1");

        var ingredient = Assert.Single(ingredients.Items, item => item.Id == recipe.Ingredients[0].IngredientId);
        Assert.Equal("Catalogue Ginger", ingredient.Name);
        Assert.Contains(recipe.Tags[0], tags.Items);
        Assert.Equal(ingredients.Items[0], Assert.Single(pageOfIngredients.Items));
        Assert.Equal(tags.Items[0], Assert.Single(pageOfTags.Items));
        Assert.Equal(ingredients.TotalCount, pageOfIngredients.TotalCount);
        Assert.Equal(tags.TotalCount, pageOfTags.TotalCount);
    }

    [Theory]
    [InlineData("/api/recipes?page=0")]
    [InlineData("/api/recipes?pageSize=101")]
    [InlineData("/api/recipes?minTimeInMinutes=20&maxTimeInMinutes=10")]
    [InlineData("/api/recipes?ingredientIds=-1")]
    [InlineData("/api/ingredients?pageSize=0")]
    [InlineData("/api/tags?page=0")]
    public async Task GetCollections_RejectsInvalidQuery(string url)
    {
        using var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_ReplacesRecipeAndRejectsAnInvalidEditWithoutSavingIt()
    {
        var original = await CreateAsync(new
        {
            title = "Before edit",
            imageUrl = "https://example.com/original.jpg",
            ingredients = new[] { new { name = "Edit Flour" } },
            steps = new[] { "Mix.", "Bake.", "Cool." },
            tagNames = new[] { "Edit Old", "Edit Keep" }
        });
        var retainedTag = Assert.Single(original.Tags, tag => tag.Name == "Edit Keep");
        var url = $"{RecipesUrl}/{original.Id}";
        using var invalid = await _client.PutAsJsonAsync(url, new { title = "Invalid edit", servings = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(original.Title, (await GetAsync<RecipeDto>(url)).Title);

        var replacement = new
        {
            title = "After edit",
            servings = 2,
            ingredients = new[] { new { ingredientId = original.Ingredients[0].IngredientId, quantity = 50 } },
            steps = new[] { "Mix well.", "Serve." },
            tagIds = new[] { retainedTag.Id },
            tagNames = new[] { "Edit New" }
        };
        using var update = await _client.PutAsJsonAsync(url, replacement);
        var updated = await ReadAsync<RecipeDto>(update, HttpStatusCode.OK);
        using var repeat = await _client.PutAsJsonAsync(url, replacement);
        Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);

        var stored = await GetAsync<RecipeDto>(url);
        Assert.Equal(original.Id, updated.Id);
        Assert.Equal(updated.Id, stored.Id);
        Assert.Equal("After edit", stored.Title);
        Assert.Equal(2, stored.Servings);
        Assert.Null(stored.ImageUrl);
        Assert.Equal(50m, Assert.Single(stored.Ingredients).Quantity);
        Assert.Equal(new[] { "Mix well.", "Serve." }, stored.Steps.Select(step => step.Instruction));
        Assert.Equal(new[] { "Edit Keep", "Edit New" }, stored.Tags.Select(tag => tag.Name));
        Assert.Contains(retainedTag, stored.Tags);
    }

    [Fact]
    public async Task ConcurrentPuts_LeaveOneCompleteReplacement()
    {
        var original = await CreateAsync(new { title = "Concurrent original" });
        var url = $"{RecipesUrl}/{original.Id}";
        var replacements = new[]
        {
            new { title = "Concurrent A", steps = new[] { "Step A1", "Step A2" } },
            new { title = "Concurrent B", steps = new[] { "Step B1", "Step B2", "Step B3" } }
        };

        var responses = await Task.WhenAll(replacements.Select(body => _client.PutAsJsonAsync(url, body)));
        foreach (var response in responses)
        {
            using (response)
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }

        var stored = await GetAsync<RecipeDto>(url);
        var expected = Assert.Single(replacements, body => body.title == stored.Title);
        Assert.Equal(expected.steps, stored.Steps.Select(step => step.Instruction));
    }

    [Fact]
    public async Task Delete_RemovesRecipeAndPreservesSharedCatalogue()
    {
        var original = await CreateAsync(new
        {
            title = "Delete target",
            ingredients = new[] { new { name = "Delete Shared Pepper" } },
            steps = new[] { "Season." },
            tagNames = new[] { "Delete Shared Quick" }
        });
        var ingredientId = Assert.Single(original.Ingredients).IngredientId;
        var tagId = Assert.Single(original.Tags).Id;
        var other = await CreateAsync(new
        {
            title = "Delete sibling",
            ingredients = new[] { new { ingredientId } },
            tagIds = new[] { tagId }
        });
        var url = $"{RecipesUrl}/{original.Id}";

        using var deleted = await _client.DeleteAsync(url);
        using var missing = await _client.GetAsync(url);
        using var deletedAgain = await _client.DeleteAsync(url);
        using var updateMissing = await _client.PutAsJsonAsync(url, new { title = "Missing recipe" });

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deletedAgain.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, updateMissing.StatusCode);
        var remaining = await GetAsync<PagedResult<RecipeDto>>(
            $"{RecipesUrl}?ingredientIds={ingredientId}&tagIds={tagId}");
        Assert.Equal(other.Id, Assert.Single(remaining.Items).Id);
        Assert.Equal(ingredientId, Assert.Single(remaining.Items[0].Ingredients).IngredientId);
        Assert.Equal(tagId, Assert.Single(remaining.Items[0].Tags).Id);
    }

    [Fact]
    public async Task Permissions_AllowReadAndRejectNonAdminWritesAndMissingCsrfToken()
    {
        using var visitor = fixture.CreateClient();
        using var anonymousWrite = await visitor.PostAsJsonAsync(RecipesUrl, new { title = "Denied" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousWrite.StatusCode);

        using var user = fixture.CreateClient();
        await PostgreSqlApiFixture.SignInAsync(user, "user");
        using var read = await user.GetAsync(RecipesUrl + "?name=recipe");
        using var recipeWrite = await user.PostAsJsonAsync(RecipesUrl, new { title = "Denied" });
        using var ingredientWrite = await user.PostAsJsonAsync("/api/ingredients", new { name = "Denied" });
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, recipeWrite.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, ingredientWrite.StatusCode);

        using var admin = fixture.CreateClient();
        await PostgreSqlApiFixture.SignInAsync(admin, "admin");
        admin.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        using var withoutToken = await admin.PostAsJsonAsync(RecipesUrl, new { title = "Denied" });
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);
    }

    [Fact]
    public async Task Admin_ManagesIngredientsAndCannotDeleteAnIngredientInUse()
    {
        using var create = await _client.PostAsJsonAsync("/api/ingredients", new { name = "Managed carrot" });
        var ingredient = await ReadAsync<IngredientDto>(create, HttpStatusCode.Created);
        var url = "/api/ingredients/" + ingredient.Id;
        using var edit = await _client.PutAsJsonAsync(url, new { name = "Edited carrot" });
        var updated = await ReadAsync<IngredientDto>(edit, HttpStatusCode.OK);
        Assert.Equal("Edited carrot", updated.Name);

        var recipe = await CreateAsync(new { title = "Ingredient management fixture",
            ingredients = new[] { new { ingredientId = ingredient.Id } } });
        using var blocked = await _client.DeleteAsync(url);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);

        using var recipeDeleted = await _client.DeleteAsync(RecipesUrl + "/" + recipe.Id);
        using var ingredientDeleted = await _client.DeleteAsync(url);
        using var missing = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.NoContent, recipeDeleted.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, ingredientDeleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private async Task<RecipeDto> CreateAsync<T>(T body)
    {
        using var response = await _client.PostAsJsonAsync(RecipesUrl, body);
        return await ReadAsync<RecipeDto>(response, HttpStatusCode.Created);
    }

    private async Task<T> GetAsync<T>(string url)
    {
        using var response = await _client.GetAsync(url);
        return await ReadAsync<T>(response, HttpStatusCode.OK);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<T>();
        return Assert.IsType<T>(body);
    }
}
