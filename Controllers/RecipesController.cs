using Microsoft.AspNetCore.Mvc;

namespace ContosoRecipes.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController : ControllerBase
{
    // Penyimpanan sementara di memori, hanya untuk latihan.
    private static readonly List<Recipe> _recipes =
    [
        new Recipe
        {
            Id = 1,
            Name = "Spaghetti Bolognese",
            Category = "Pasta",
            PrepTimeMinutes = 40,
            Ingredients =
            [
                new Ingredient { Name = "Spaghetti", Quantity = "200 g" },
                new Ingredient { Name = "Ground beef", Quantity = "250 g" },
                new Ingredient { Name = "Tomato sauce", Quantity = "1 can" }
            ]
        },
        new Recipe
        {
            Id = 2,
            Name = "Chicken Curry",
            Category = "Main",
            PrepTimeMinutes = 35,
            Ingredients =
            [
                new Ingredient { Name = "Chicken", Quantity = "500 g" },
                new Ingredient { Name = "Curry paste", Quantity = "2 tbsp" },
                new Ingredient { Name = "Coconut milk", Quantity = "400 ml" }
            ]
        },
        new Recipe
        {
            Id = 3,
            Name = "Vegetable Stir Fry",
            Category = "Vegetarian",
            PrepTimeMinutes = 20,
            Ingredients =
            [
                new Ingredient { Name = "Broccoli", Quantity = "1 head" },
                new Ingredient { Name = "Carrot", Quantity = "2 pcs" },
                new Ingredient { Name = "Soy sauce", Quantity = "3 tbsp" }
            ]
        },
        new Recipe
        {
            Id = 4,
            Name = "Beef Tacos",
            Category = "Mexican",
            PrepTimeMinutes = 30,
            Ingredients =
            [
                new Ingredient { Name = "Tortilla", Quantity = "6 pcs" },
                new Ingredient { Name = "Ground beef", Quantity = "300 g" },
                new Ingredient { Name = "Cheddar", Quantity = "100 g" }
            ]
        },
        new Recipe
        {
            Id = 5,
            Name = "Grilled Salmon",
            Category = "Seafood",
            PrepTimeMinutes = 25,
            Ingredients =
            [
                new Ingredient { Name = "Salmon", Quantity = "2 fillets" },
                new Ingredient { Name = "Lemon", Quantity = "1 pc" },
                new Ingredient { Name = "Olive oil", Quantity = "2 tbsp" }
            ]
        }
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
                .Select(i => new Ingredient { Name = i.Name, Quantity = i.Quantity })
                .ToList()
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
        recipe.Ingredients
            .Select(i => new IngredientDto(i.Name, i.Quantity))
            .ToList());
}
