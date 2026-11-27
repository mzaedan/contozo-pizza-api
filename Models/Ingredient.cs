using System.ComponentModel.DataAnnotations;

namespace ContosoRecipes;

public class Ingredient
{
    public string Name { get; set; } = string.Empty;

    public string? Amount { get; set; }

    public string? Unit { get; set; }
}
