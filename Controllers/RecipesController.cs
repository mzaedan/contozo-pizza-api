using Microsoft.AspNetCore.JsonPatch;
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
            RecipeId = "1",
            Title = "Spaghetti Bolognese",
            Updated = new DateTime(2026, 1, 1),
            Ingredients =
            [
                new Ingredient { Name = "Spaghetti", Amount = "200 g" },
                new Ingredient { Name = "Ground beef", Amount = "250 g" },
                new Ingredient { Name = "Tomato sauce", Amount = "1 can" }
            ]
        },
        new Recipe
        {
            RecipeId = "2",
            Title = "Chicken Curry",
            Updated = new DateTime(2026, 1, 2),
            Ingredients =
            [
                new Ingredient { Name = "Chicken", Amount = "500 g" },
                new Ingredient { Name = "Curry paste", Amount = "2 tbsp" },
                new Ingredient { Name = "Coconut milk", Amount = "400 ml" }
            ]
        },
        new Recipe
        {
            RecipeId = "3",
            Title = "Vegetable Stir Fry",
            Updated = new DateTime(2026, 1, 3),
            Ingredients =
            [
                new Ingredient { Name = "Broccoli", Amount = "1 head" },
                new Ingredient { Name = "Carrot", Amount = "2 pcs" },
                new Ingredient { Name = "Soy sauce", Amount = "3 tbsp" }
            ]
        },
        new Recipe
        {
            RecipeId = "4",
            Title = "Beef Tacos",
            Updated = new DateTime(2026, 1, 4),
            Ingredients =
            [
                new Ingredient { Name = "Tortilla", Amount = "6 pcs" },
                new Ingredient { Name = "Ground beef", Amount = "300 g" },
                new Ingredient { Name = "Cheddar", Amount = "100 g" }
            ]
        },
        new Recipe
        {
            RecipeId = "5",
            Title = "Grilled Salmon",
            Updated = new DateTime(2026, 1, 5),
            Ingredients =
            [
                new Ingredient { Name = "Salmon", Amount = "2 fillets" },
                new Ingredient { Name = "Lemon", Amount = "1 pc" },
                new Ingredient { Name = "Olive oil", Amount = "2 tbsp" }
            ]
        }
    ];

    private static int _nextId = _recipes.Max(r => int.Parse(r.RecipeId)) + 1;

    [HttpGet]
    public ActionResult<IEnumerable<Recipe>> GetRecipes([FromQuery] int count = 5)
    {
        var recipes = _recipes
            .Take(count);

        return Ok(recipes);
    }

    [HttpGet("{id}")]
    public ActionResult<Recipe> GetRecipe(string id)
    {
        var recipe = _recipes.FirstOrDefault(r => r.RecipeId == id);

        if (recipe is null)
        {
            return NotFound($"Recipe with id {id} not found.");
        }

        return Ok(recipe);
    }

    [HttpPatch("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult UpdateRecipe(string id, [FromBody] JsonPatchDocument<CreateRecipeRequest>? patchDoc)
    {
        if (patchDoc is null)
        {
            return BadRequest("Patch document is required.");
        }

        var recipe = _recipes.FirstOrDefault(r => r.RecipeId == id);

        if (recipe is null)
        {
            return NotFound($"Recipe with id {id} not found.");
        }

        // Terapkan patch ke DTO, bukan langsung ke entity,
        // supaya RecipeId dan Updated tidak bisa diubah dari luar.
        var dto = new CreateRecipeRequest
        {
            Title = recipe.Title,
            Description = recipe.Description,
            Directions = recipe.Directions,
            Tags = recipe.Tags,
            Ingredients = recipe.Ingredients
        };

        patchDoc.ApplyTo(dto, ModelState);

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        recipe.Title = dto.Title;
        recipe.Description = dto.Description;
        recipe.Directions = dto.Directions;
        recipe.Tags = dto.Tags;
        recipe.Ingredients = dto.Ingredients;
        recipe.Updated = DateTime.UtcNow;

        return NoContent();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<Recipe> CreateNewRecipe([FromBody] CreateRecipeRequest request)
    {
        // [ApiController] otomatis memvalidasi request berdasarkan [Required]
        // di CreateRecipeRequest, lalu mengembalikan 400 bila tidak valid.
        var recipe = new Recipe
        {
            RecipeId = (_nextId++).ToString(),
            Title = request.Title,
            Description = request.Description,
            Directions = request.Directions,
            Tags = request.Tags,
            Ingredients = request.Ingredients,
            Updated = DateTime.UtcNow
        };

        _recipes.Add(recipe);

        return CreatedAtAction(nameof(GetRecipe), new { id = recipe.RecipeId }, recipe);
    }

    [HttpDelete("{id}")]
    public IActionResult DeleteRecipe(string id)
    {
        var recipe = _recipes.FirstOrDefault(r => r.RecipeId == id);

        if (recipe is null)
        {
            return NotFound($"Recipe with id {id} not found.");
        }

        _recipes.Remove(recipe);
        return NoContent();
    }
}
