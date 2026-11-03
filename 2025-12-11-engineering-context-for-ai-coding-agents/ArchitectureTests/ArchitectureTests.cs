using System.Reflection;
using Xunit;

// Turns the dependency rules from docs/architecture.md into a failing test.
// An agent that breaks a rule finds out from the build, in seconds, instead of from a reviewer.
public class ArchitectureTests
{
    [Theory]
    [InlineData("Contoso.Inventory.Domain", "Contoso.Inventory.Application")]
    [InlineData("Contoso.Inventory.Domain", "Contoso.Inventory.Infrastructure")]
    [InlineData("Contoso.Inventory.Application", "Contoso.Inventory.Infrastructure")]
    [InlineData("Contoso.Inventory.Application", "Microsoft.EntityFrameworkCore")]
    public void Dependencies_point_inward(string assembly, string forbidden)
    {
        // Only references the compiled code actually uses appear here, which is exactly what the rule is about.
        IEnumerable<string?> references = Assembly.Load(assembly).GetReferencedAssemblies().Select(r => r.Name);
        Assert.DoesNotContain(forbidden, references);
    }
}
