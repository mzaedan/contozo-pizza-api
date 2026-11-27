using System.ComponentModel.DataAnnotations;

namespace ContosoRecipes;

public class CreateRecipeRequest
{
    [Required]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<string>? Directions { get; set; }

    public List<Ingredient>? Tags { get; set; }

    [Required]
    public List<Ingredient> Ingredients { get; set; } = [];
}
