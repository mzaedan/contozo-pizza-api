using Microsoft.AspNetCore.Mvc;

namespace ContosoRecipes.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController : ControllerBase
{
    // Penyimpanan sementara di memori, hanya untuk latihan.
    private static readonly List<Recipe> _recipes =
    [
        new Recipe { Id = 1, Name = "Spaghetti Bolognese", Category = "Pasta", PrepTimeMinutes = 40, Ingredients = ["Spaghetti", "Ground beef", "Tomato sauce"] },
        new Recipe { Id = 2, Name = "Chicken Curry", Category = "Main", PrepTimeMinutes = 35, Ingredients = ["Chicken", "Curry paste", "Coconut milk"] },
        new Recipe { Id = 3, Name = "Vegetable Stir Fry", Category = "Vegetarian", PrepTimeMinutes = 20, Ingredients = ["Broccoli", "Carrot", "Soy sauce"] },
        new Recipe { Id = 4, Name = "Beef Tacos", Category = "Mexican", PrepTimeMinutes = 30, Ingredients = ["Tortilla", "Ground beef", "Cheddar"] },
        new Recipe { Id = 5, Name = "Grilled Salmon", Category = "Seafood", PrepTimeMinutes = 25, Ingredients = ["Salmon", "Lemon", "Olive oil"] }
    ];

    private static int _nextId = _recipes.Max(r => r.Id) + 1;

    [HttpGet]
    public ActionResult<IEnumerable<RecipeDto>> GetRecipes([FromQuery] int count = 5)
    {
        var recipes = _recipes
            .Take(count)
            .Select(ToDto);

        return Ok(recipes);
    }

    [HttpGet("{id:int}")]
    public ActionResult<RecipeDto> GetRecipe(int id)
    {
        var recipe = _recipes.FirstOrDefault(r => r.Id == id);

        if (recipe is null)
        {
            return NotFound($"Recipe with id {id} not found.");
        }

        return Ok(ToDto(recipe));
    }

    [HttpPost]
    public ActionResult<RecipeDto> CreateNewRecipe([FromBody] CreateRecipeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest("Recipe name is required.");
        }

        var recipe = new Recipe
        {
            Id = _nextId++,
            Name = request.Name,
            Category = request.Category,
            PrepTimeMinutes = request.PrepTimeMinutes,
            Ingredients = request.Ingredients
        };

        _recipes.Add(recipe);

        var dto = ToDto(recipe);
        return CreatedAtAction(nameof(GetRecipe), new { id = recipe.Id }, dto);
    }

    [HttpDelete("{id:int}")]
    public IActionResult DeleteRecipe(int id)
    {
        var recipe = _recipes.FirstOrDefault(r => r.Id == id);

        if (recipe is null)
        {
            return NotFound($"Recipe with id {id} not found.");
        }

        _recipes.Remove(recipe);
        return NoContent();
    }

    private static RecipeDto ToDto(Recipe recipe) => new(
        recipe.Id,
        recipe.Name,
        recipe.Category,
        recipe.PrepTimeMinutes,
        recipe.Ingredients);
}
