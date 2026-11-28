using Microsoft.EntityFrameworkCore;

namespace ContosoRecipes.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Recipe>()
            .HasKey(r => r.RecipeId);
        modelBuilder.Entity<Ingredient>()
            .HasKey(i => i.IngredientId);

        // Ingredients = koleksi utama (cascade delete)
        modelBuilder.Entity<Recipe>()
            .HasMany(r => r.Ingredients)
            .WithOne()
            .HasForeignKey("RecipeId")
            .OnDelete(DeleteBehavior.Cascade);

        // Tags = koleksi tambahan, tanpa cascade
        modelBuilder.Entity<Recipe>()
            .HasMany(r => r.Tags)
            .WithOne()
            .HasForeignKey("TagRecipeId")
            .OnDelete(DeleteBehavior.SetNull);
    }
}