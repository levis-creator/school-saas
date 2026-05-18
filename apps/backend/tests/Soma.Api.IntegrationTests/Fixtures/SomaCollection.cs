namespace Soma.Api.IntegrationTests.Fixtures;

[CollectionDefinition("Soma")]
public sealed class SomaCollection :
    ICollectionFixture<SeededPostgresFixture>,
    ICollectionFixture<RedisFixture>,
    ICollectionFixture<SomaWebFactory>
{
}
