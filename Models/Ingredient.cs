namespace ContosoRecipes;

public class Ingredient
{
    // PK berupa identity per baris: satu nama bahan boleh muncul di beberapa resep
    // (mis. "Telur" di beberapa resep), dengan Amount/Unit berbeda tiap resep.
    // Nullable supaya request yang mengirim "ingredientId": null tidak ditolak;
    // nilai dari client tetap diabaikan saat ReplaceIngredients.
    public int? IngredientId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Amount { get; set; }

    public string? Unit { get; set; }
}
