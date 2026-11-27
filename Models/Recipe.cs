using System.ComponentModel.DataAnnotations;

namespace ContosoRecipes;

public class Recipe
{
    public string RecipeId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<string>? Directions { get; set; }

    public List<Ingredient>? Tags { get; set; }

    public List<Ingredient> Ingredients { get; set; } = [];

    public DateTime Updated { get; set; }
}
