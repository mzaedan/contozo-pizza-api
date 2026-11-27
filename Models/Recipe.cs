namespace ContosoRecipes;

public class Recipe
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public int PrepTimeMinutes { get; set; }

    public List<Ingredient> Ingredients { get; set; } = [];
}
