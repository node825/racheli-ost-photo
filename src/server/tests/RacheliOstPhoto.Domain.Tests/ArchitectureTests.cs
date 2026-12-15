using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Tests;

/// <summary>Guards the hard rule that the Domain assembly depends on nothing but the base class library.</summary>
public class ArchitectureTests
{
    [Fact]
    public void DomainAssembly_ReferencesOnlyTheBaseClassLibrary()
    {
        var references = typeof(Entity).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToList();

        var foreign = references
            .Where(name => !name.StartsWith("System", StringComparison.Ordinal)
                           && !name.StartsWith("netstandard", StringComparison.Ordinal)
                           && !name.StartsWith("Microsoft.CSharp", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(foreign);
    }
}
