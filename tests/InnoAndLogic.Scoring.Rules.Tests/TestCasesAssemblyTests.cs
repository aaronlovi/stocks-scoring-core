using System.Reflection;
using Xunit;

namespace InnoAndLogic.Scoring.Rules.Tests;

/// <summary>
/// The rules tests run every shared case (LLD 11), so they reference the test-case package.
/// </summary>
public class TestCasesAssemblyTests {
    [Fact]
    public void TestCasesAssembly_LoadsFromTheRulesTestProject() {
        Assembly testCasesAssembly = Assembly.Load(new AssemblyName("InnoAndLogic.Scoring.TestCases"));

        Assert.Equal("InnoAndLogic.Scoring.TestCases", testCasesAssembly.GetName().Name);
    }
}
