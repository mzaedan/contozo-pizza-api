namespace ContosoRecipes;

/// <summary>
/// Bentuk data resep yang dikirim ke client.
/// </summary>
public record RecipeDto(
    int Id,
    string Name,
    string Category,
    int PrepTimeMinutes,
    List<IngredientDto> Ingredients);

/// <summary>
/// Bahan resep (hanya data, tanpa Id) yang dikirim ke/dari client.
/// </summary>
public record IngredientDto(
    string Name,
    string Quantity);

/// <summary>
/// Bentuk data yang dikirim client saat membuat resep baru.
/// Tidak ada Id — Id ditentukan oleh server.
/// </summary>
public record CreateRecipeRequest(
    string Name,
    string Category,
    int PrepTimeMinutes,
    List<IngredientDto> Ingredients);
