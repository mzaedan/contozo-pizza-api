using ContosoRecipes.Data;
using Microsoft.AspNetCore.JsonPatch;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoRecipes.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController : ControllerBase
{
    private readonly AppDbContext _context;

    public RecipesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Recipe>>> GetRecipes(
        [FromQuery] int count = 5,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        if (count < 1 || offset < 0)
        {
            return BadRequest("count harus >= 1 dan offset harus >= 0.");
        }

        var recipes = await _context.Recipes
            .AsNoTracking()
            .OrderBy(r => r.Updated)
            .Skip(offset)
            .Take(count)
            .ToListAsync(cancellationToken);

        return Ok(recipes);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Recipe>> GetRecipe(string id, CancellationToken cancellationToken)
    {
        var recipe = await _context.Recipes
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RecipeId == id, cancellationToken);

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
    public async Task<IActionResult> UpdateRecipe(
        string id,
        [FromBody] JsonPatchDocument<CreateRecipeRequest>? patchDoc,
        CancellationToken cancellationToken)
    {
        if (patchDoc is null)
        {
            return BadRequest("Patch document is required.");
        }

        var recipe = await _context.Recipes
            .Include(r => r.Ingredients)
            .FirstOrDefaultAsync(r => r.RecipeId == id, cancellationToken);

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
        ReplaceIngredients(recipe, dto.Ingredients);
        recipe.Updated = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Recipe>> CreateNewRecipe(
        [FromBody] CreateRecipeRequest request,
        CancellationToken cancellationToken)
    {
        // [ApiController] otomatis memvalidasi request berdasarkan [Required]
        // di CreateRecipeRequest, lalu mengembalikan 400 bila tidak valid.
        var recipe = new Recipe
        {
            RecipeId = Guid.NewGuid().ToString(),
            Title = request.Title,
            Description = request.Description,
            Directions = request.Directions,
            Tags = request.Tags,
            Updated = DateTime.UtcNow
        };

        ReplaceIngredients(recipe, request.Ingredients);

        _context.Recipes.Add(recipe);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetRecipe), new { id = recipe.RecipeId }, recipe);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRecipe(string id, CancellationToken cancellationToken)
    {
        var recipe = await _context.Recipes
            .FirstOrDefaultAsync(r => r.RecipeId == id, cancellationToken);

        if (recipe is null)
        {
            return NotFound($"Recipe with id {id} not found.");
        }

        _context.Recipes.Remove(recipe);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    // Mengganti seluruh daftar ingredients resep. Baris lama ditandai Deleted (cascade
    // delete di DB) dan bahan penanda lama dari request diabaikan agar EF membuat
    // baris baru, sehingga IngredientId tidak bentrok antar resep.
    private static void ReplaceIngredients(Recipe recipe, List<Ingredient>? ingredients)
    {
        recipe.Ingredients.Clear();

        foreach (var ingredient in ingredients ?? [])
        {
            recipe.Ingredients.Add(new Ingredient
            {
                Name = ingredient.Name,
                Amount = ingredient.Amount,
                Unit = ingredient.Unit
            });
        }
    }
}
