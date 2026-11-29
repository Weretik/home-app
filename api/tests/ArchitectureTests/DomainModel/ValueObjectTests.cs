using System.Reflection;
using System.Runtime.CompilerServices;

namespace ArchitectureTests.DomainModel;

/// <summary>
/// A value without an identity of its own (an amount step, a parsed line, a profile) is a <c>readonly record struct</c>:
/// immutable, equal by its fields, never null (API rules, «Domain model»). The Domain holds no record classes and no
/// hand-written equality on a class.
/// </summary>
public sealed class ValueObjectTests
{
    [Fact]
    public void The_Domain_HoldsNoRecordClasses()
    {
        var violations =
            from type in DomainTypes()
            where type.IsClass && IsRecord(type)
            select type.FullName;

        Assert.Empty(violations);
    }

    [Fact]
    public void Record_Structs_AreReadOnly()
    {
        var violations =
            from type in DomainTypes()
            where type.IsValueType && IsRecord(type) && !type.IsDefined(typeof(IsReadOnlyAttribute), false)
            select type.FullName;

        Assert.Empty(violations);
    }

    [Fact]
    public void No_Class_ComparesItselfByValue()
    {
        var violations =
            from type in DomainTypes()
            where type.IsClass && typeof(IEquatable<>).MakeGenericType(type).IsAssignableFrom(type)
            select type.FullName;

        Assert.Empty(violations);
    }

    private static IEnumerable<Type> DomainTypes() =>
        from module in Repository.Modules
        from type in Repository.Assembly($"{module}.Domain").GetTypes()
        where !type.IsDefined(typeof(CompilerGeneratedAttribute), false) && !type.ContainsGenericParameters
        select type;

    /// <summary>The compiler gives every record, class or struct, a <c>PrintMembers</c> method.</summary>
    private static bool IsRecord(Type type) =>
        type.GetMethod("PrintMembers", BindingFlags.NonPublic | BindingFlags.Instance, [typeof(System.Text.StringBuilder)]) is not null;
}
