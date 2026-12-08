using MomRecipes.Domain.Entities;
using Xunit;

namespace MomRecipes.UnitTests.Domain;

public sealed class RecipeTests
{
    [Fact]
    public void Constructor_NormalizesTextAndAllowsAnEmptyDraft()
    {
        var recipe = new Recipe("  Tomato soup  ", description: " ", imageUrl: " https://example.com/soup.jpg ");

        Assert.NotEqual(Guid.Empty, recipe.Id);
        Assert.Equal("Tomato soup", recipe.Title);
        Assert.Null(recipe.Description);
        Assert.Equal("https://example.com/soup.jpg", recipe.ImageUrl);
        Assert.Empty(recipe.Ingredients);
        Assert.Empty(recipe.Steps);
        Assert.Empty(recipe.RecipeTags);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_RejectsBlankTitle(string title)
    {
        Assert.Throws<ArgumentException>("title", () => new Recipe(title));
    }

    [Theory]
    [InlineData(0, null, "servings")]
    [InlineData(-1, null, "servings")]
    [InlineData(null, -1, "totalTimeInMinutes")]
    public void Constructor_RejectsInvalidNumbers(int? servings, int? duration, string parameter)
    {
        Assert.Throws<ArgumentOutOfRangeException>(parameter,
            () => new Recipe("Soup", servings: servings, totalTimeInMinutes: duration));
    }

    [Fact]
    public void AddIngredient_AllowsSeparateOccurrencesAndUnmeasuredAmounts()
    {
        var recipe = new Recipe("Soup");
        var salt = new Ingredient("Salt");

        recipe.AddIngredient(salt, 2, " g ");
        recipe.AddIngredient(salt, notes: " To taste ");

        Assert.Collection(recipe.Ingredients,
            measured =>
            {
                Assert.Same(salt, measured.Ingredient);
                Assert.Equal(2m, measured.Quantity);
                Assert.Equal("g", measured.Unit);
            },
            unmeasured =>
            {
                Assert.Same(salt, unmeasured.Ingredient);
                Assert.Null(unmeasured.Quantity);
                Assert.Null(unmeasured.Unit);
                Assert.Equal("To taste", unmeasured.Notes);
            });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddIngredient_RejectsNonPositiveQuantities(int quantity)
    {
        var recipe = new Recipe("Soup");

        Assert.Throws<ArgumentOutOfRangeException>("quantity",
            () => recipe.AddIngredient(new Ingredient("Salt"), quantity));
        Assert.Empty(recipe.Ingredients);
    }

    [Fact]
    public void AddStep_UsesConsecutivePositionsEvenAfterAnInvalidInstruction()
    {
        var recipe = new Recipe("Soup");
        recipe.AddStep(" Chop. ");

        Assert.Throws<ArgumentException>("instruction", () => recipe.AddStep(" "));
        recipe.AddStep("Simmer.");

        Assert.Equal(new[] { 1, 2 }, recipe.Steps.Select(step => step.Position));
        Assert.Equal(new[] { "Chop.", "Simmer." }, recipe.Steps.Select(step => step.Instruction));
    }

    [Fact]
    public void AddTag_DoesNotDuplicateTheSameTagOnARecipeOrIngredient()
    {
        var recipe = new Recipe("Soup");
        var ingredient = new Ingredient("Tomato");
        var vegan = new Tag("Vegan");
        var quick = new Tag("Quick");

        recipe.AddTag(vegan);
        recipe.AddTag(vegan);
        recipe.AddTag(quick);
        ingredient.AddTag(vegan);
        ingredient.AddTag(vegan);

        Assert.Equal(new[] { vegan, quick }, recipe.RecipeTags.Select(link => link.Tag));
        Assert.Same(vegan, Assert.Single(ingredient.IngredientTags).Tag);
    }

    [Fact]
    public void ReplaceContents_KeepsIdentityAndUpdatesExistingStepPositions()
    {
        var recipe = new Recipe("Old soup", imageUrl: "https://example.com/old.jpg");
        var originalId = recipe.Id;
        recipe.AddStep("Old first step.");
        recipe.AddStep("Old second step.");
        var firstStep = recipe.Steps[0];
        recipe.AddIngredient(new Ingredient("Onion"));
        recipe.AddTag(new Tag("Old"));

        var updated = new Recipe("New soup", servings: 2);
        updated.AddStep("Mix.");
        var tomato = new Ingredient("Tomato");
        updated.AddIngredient(tomato, 3);
        var vegan = new Tag("Vegan");
        updated.AddTag(vegan);

        recipe.ReplaceContents(updated);

        Assert.Equal(originalId, recipe.Id);
        Assert.Equal("New soup", recipe.Title);
        Assert.Equal(2, recipe.Servings);
        Assert.Null(recipe.ImageUrl);
        Assert.Same(firstStep, Assert.Single(recipe.Steps));
        Assert.Equal("Mix.", firstStep.Instruction);
        var ingredient = Assert.Single(recipe.Ingredients);
        Assert.Same(tomato, ingredient.Ingredient);
        Assert.Equal(originalId, ingredient.RecipeId);
        var tag = Assert.Single(recipe.RecipeTags);
        Assert.Same(vegan, tag.Tag);
        Assert.Equal(originalId, tag.RecipeId);
    }
}
