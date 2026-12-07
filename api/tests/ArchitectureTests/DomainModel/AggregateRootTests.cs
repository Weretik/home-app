using System.Reflection;
using BuildingBlocks.Domain.Modeling;
using Microsoft.EntityFrameworkCore;

namespace ArchitectureTests.DomainModel;

/// <summary>
/// Every stored Domain type is an entity, the entry points are marked with <see cref="IAggregateRoot"/>, only they get a
/// <c>DbSet</c>, and every other entity is a part that its root holds and changes (API rules, «Domain model»).
/// </summary>
public sealed class AggregateRootTests
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    public static TheoryData<string> Modules => new(Repository.Modules);

    [Theory]
    [MemberData(nameof(Modules))]
    public void Every_StoredDomainType_IsAnEntity(string module)
    {
        using var context = ModuleDbContexts.Of(module);

        var violations = context.Model.GetEntityTypes()
            .Where(e => !e.IsOwned() && IsDomainType(module, e.ClrType) && !IsEntity(e.ClrType))
            .Select(e => e.ClrType.Name);

        Assert.Empty(violations);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Only_AggregateRoots_HaveADbSet(string module)
    {
        using var context = ModuleDbContexts.Of(module);

        var violations = context.GetType().GetProperties()
            .Select(p => p.PropertyType)
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(DbSet<>))
            .Select(t => t.GetGenericArguments()[0])
            .Where(t => IsDomainType(module, t) && !IsRoot(t))
            .Select(t => t.Name);

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_AggregateRoot_IsAnEntity()
    {
        var violations =
            from module in Repository.Modules
            from type in Repository.Assembly($"{module}.Domain").GetTypes()
            where IsRoot(type) && !IsEntity(type)
            select $"{module}: {type.Name}";

        Assert.Empty(violations);
    }

    [Fact]
    public void Every_Part_IsHeldByItsRoot()
    {
        var violations =
            from module in Repository.Modules
            let types = Repository.Assembly($"{module}.Domain").GetTypes()
            from part in types
            where IsEntity(part) && !IsRoot(part) && !part.IsAbstract
            where !types.Any(root => IsRoot(root) && Holds(root, part))
            select $"{module}: {part.Name}";

        Assert.Empty(violations);
    }

    private static bool IsDomainType(string module, Type type) => type.Assembly.GetName().Name == $"{module}.Domain";

    private static bool IsRoot(Type type) => type.IsClass && typeof(IAggregateRoot).IsAssignableFrom(type);

    private static bool IsEntity(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(Entity<>))
                return true;
        }

        return false;
    }

    /// <summary>Whether a field or property of <paramref name="root"/> holds <paramref name="part"/>, alone or in a collection.</summary>
    private static bool Holds(Type root, Type part) =>
        root.GetFields(Declared).Select(f => f.FieldType)
            .Concat(root.GetProperties(Declared).Select(p => p.PropertyType))
            .Any(t => Carries(t, part));

    private static bool Carries(Type type, Type part) =>
        type == part
        || (type.HasElementType && Carries(type.GetElementType()!, part))
        || (type.IsGenericType && type.GetGenericArguments().Any(a => Carries(a, part)));
}
