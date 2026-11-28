using Microsoft.EntityFrameworkCore;

namespace ArchitectureTests;

/// <summary>The modules' DbContexts, built from the model alone, without a database.</summary>
internal static class ModuleDbContexts
{
    public static DbContext Of(string module)
    {
        var type = Repository.Assembly($"{module}.Infrastructure").GetTypes()
            .Single(t => !t.IsAbstract && typeof(DbContext).IsAssignableFrom(t));
        var builder = (DbContextOptionsBuilder)Activator.CreateInstance(typeof(DbContextOptionsBuilder<>).MakeGenericType(type))!;
        builder.UseNpgsql("Host=localhost", npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", module.ToLowerInvariant()));
        return (DbContext)Activator.CreateInstance(type, builder.Options)!;
    }
}
