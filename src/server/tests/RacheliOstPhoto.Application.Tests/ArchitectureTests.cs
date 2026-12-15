using RacheliOstPhoto.Application.Common.Interfaces;

namespace RacheliOstPhoto.Application.Tests;

/// <summary>
/// Guards the rule that Application may reference the core EF package but never a database provider,
/// and it never references Infrastructure or the Api.
/// </summary>
public class ArchitectureTests
{
    [Fact]
    public void ApplicationAssembly_ReferencesNoProviderAndNoOuterLayer()
    {
        var references = typeof(IAppDbContext).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain("Microsoft.EntityFrameworkCore.Sqlite", references);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore.Relational", references);
        Assert.DoesNotContain("RacheliOstPhoto.Infrastructure", references);
        Assert.DoesNotContain("RacheliOstPhoto.Api", references);
    }
}
