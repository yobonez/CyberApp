using CyberApp.Tests.Support;

namespace CyberApp.Tests.Integration;

/// <summary>One API + database for all tests of the "api" collection (they run sequentially).</summary>
public sealed class MainFixture : IDisposable
{
    public ApiFactory Factory { get; } = new();
    public void Dispose() => Factory.Dispose();
}

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<MainFixture>;
