namespace api.Data.Seeds;

/// <summary>Runs every <see cref="ISeeder"/> after migrations on every startup, in every environment.</summary>
public static class DataSeeder
{
    // No tables need seed data yet. Add new seeders here.
    private static readonly ISeeder[] Seeders = [];

    public static async Task SeedAsync(ApiDbContext dbContext, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in Seeders)
        {
            await seeder.SeedAsync(dbContext, cancellationToken);
        }
    }
}
