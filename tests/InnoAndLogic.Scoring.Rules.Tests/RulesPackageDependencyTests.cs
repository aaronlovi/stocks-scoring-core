using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests;

/// <summary>
/// Guards LLD 2: the rules package has no package references, so its compiled
/// assembly may reference only the .NET framework itself.
/// </summary>
public class RulesPackageDependencyTests {
    private const string RulesAssemblyName = "InnoAndLogic.Scoring.Rules";

    [Fact]
    public void RulesAssembly_ReferencesOnlyFrameworkAssemblies() {
        Assembly rulesAssembly = Assembly.Load(new AssemblyName(RulesAssemblyName));

        List<string> nonFrameworkReferences = rulesAssembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? "")
            .Where(name => !IsFrameworkAssembly(name))
            .ToList();

        Assert.Empty(nonFrameworkReferences);
    }

    [Theory]
    [InlineData("System.Runtime", true)]
    [InlineData("System", true)]
    [InlineData("netstandard", true)]
    [InlineData("mscorlib", true)]
    [InlineData("InnoAndLogic.Shared", false)]
    [InlineData("Systematic.Trading", false)]
    [InlineData("", false)]
    public void IsFrameworkAssembly_ClassifiesNamesByFrameworkPrefix(string assemblyName, bool expected) {
        Assert.Equal(expected, IsFrameworkAssembly(assemblyName));
    }

    private static bool IsFrameworkAssembly(string assemblyName) =>
        assemblyName == "System"
        || assemblyName.StartsWith("System.", StringComparison.Ordinal)
        || assemblyName == "netstandard"
        || assemblyName == "mscorlib";
}
