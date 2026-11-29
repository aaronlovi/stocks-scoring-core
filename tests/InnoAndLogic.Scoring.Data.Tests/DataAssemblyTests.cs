using System.Reflection;
using Xunit;

namespace InnoAndLogic.Scoring.Data.Tests;

public class DataAssemblyTests {
    [Fact]
    public void DataAssembly_LoadsFromTheDataTestProject() {
        Assembly dataAssembly = Assembly.Load(new AssemblyName("InnoAndLogic.Scoring.Data"));

        Assert.Equal("InnoAndLogic.Scoring.Data", dataAssembly.GetName().Name);
    }
}
