using ContosoRecipes.Data;
using Microsoft.AspNetCore.JsonPatch;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContosoRecipes.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("Recipes")]
public class RecipesController : ControllerBase
{
    private readonly AppDbContext _context;

    public RecipesController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Returns a paginated list of recipes</summary>
    /// <remarks>
    /// Resep diurutkan berdasarkan waktu update terakhir, lalu dipotong memakai count dan offset
    /// (mirip LIMIT/OFFSET). Response berupa array JSON polos tanpa metadata total, sehingga
    /// client perlu meminta halaman berikutnya sampai hasil yang dikembalikan lebih sedikit dari count.
    /// </remarks>
    /// <param name="count">Jumlah maksimum resep yang dikembalikan. Default 5. Nilai kurang dari 1 ditolak.</param>
    /// <param name="offset">Jumlah resep yang dilewati dari awal. Default 0. Nilai negatif ditolak.</param>
    /// <param name="cancellationToken">Token pembatalan request.</param>
    /// <response code="200">Success</response>
    /// <response code="400">count kurang dari 1 atau offset negatif.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Recipe>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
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

    /// <summary>Returns a recipe for a given id</summary>
    /// <param name="id">Id resep yang dicari.</param>
    /// <param name="cancellationToken">Token pembatalan request.</param>
    /// <response code="200">Success</response>
    /// <response code="404">Resep dengan id tersebut tidak ditemukan.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(Recipe), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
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

    /// <summary>Updates an existing recipe using a JSON Patch document</summary>
    /// <remarks>
    /// Body berisi array operasi JSON Patch (add, replace, remove, ...) yang diterapkan ke
    /// CreateRecipeRequest, bukan langsung ke entity. RecipeId dan Updated tidak bisa diubah.
    /// Daftar Ingredients selalu diganti seluruhnya bila ada operasi yang menyentuhnya.
    ///
    /// Contoh body:
    ///
    ///     [
    ///       { "op": "replace", "path": "/title", "value": "Nasi Goreng Spesial" }
    ///     ]
    /// </remarks>
    /// <param name="id">Id resep yang akan diubah.</param>
    /// <param name="patchDoc">Dokumen JSON Patch berisi perubahan yang diinginkan.</param>
    /// <param name="cancellationToken">Token pembatalan request.</param>
    /// <response code="204">Resep berhasil diubah.</response>
    /// <response code="400">Patch document kosong atau tidak valid menurut validasi CreateRecipeRequest.</response>
    /// <response code="404">Resep dengan id tersebut tidak ditemukan.</response>
    [HttpPatch("{id}")]
    [Consumes("application/json-patch+json", "application/json")]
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

    /// <summary>Creates a new recipe</summary>
    /// <remarks>
    /// Title dan Ingredients wajib diisi; request yang tidak valid langsung ditolak
    /// dengan 400 oleh [ApiController] berdasarkan atribut [Required] pada CreateRecipeRequest.
    /// RecipeId dibuat otomatis dan Updated diisi waktu server.
    /// </remarks>
    /// <param name="request">Data resep baru.</param>
    /// <param name="cancellationToken">Token pembatalan request.</param>
    /// <response code="201">Resep berhasil dibuat. Header Location berisi URL resep baru.</response>
    /// <response code="400">Request tidak valid, misalnya Title kosong atau Ingredients tidak ada.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Recipe), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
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

    /// <summary>Deletes a recipe</summary>
    /// <remarks>Ingredient milik resep ikut terhapus lewat cascade delete di database.</remarks>
    /// <param name="id">Id resep yang akan dihapus.</param>
    /// <param name="cancellationToken">Token pembatalan request.</param>
    /// <response code="204">Resep berhasil dihapus.</response>
    /// <response code="404">Resep dengan id tersebut tidak ditemukan.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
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
