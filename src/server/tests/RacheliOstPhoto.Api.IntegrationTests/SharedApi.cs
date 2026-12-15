namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// One API host for all integration test classes. Starting several WebApplicationFactory instances at the same
/// time races inside the host resolver, so the classes share a collection fixture and run one after another.
/// </summary>
[CollectionDefinition(Name)]
public sealed class SharedApi : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
