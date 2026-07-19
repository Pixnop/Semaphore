namespace Semaphore.Scenarios;

using Atlas.XUnit;
using Xunit;

/// <summary>
/// Boot-level smoke checks: the embedded server starts with the published Manifold release zip
/// and the semaphorefixture mod staged, and the ModLoader accepts both.
/// </summary>
[Trait("Category", "E2E")]
public class SmokeScenarios : SemaphoreScenarioBase
{
    [AtlasScenario]
    public async Task Server_Should_LoadManifoldReleaseAndFixture_When_Booting()
    {
        Assert.True(
            World.Api.ModLoader.IsModEnabled("manifold"),
            "The manifold mod (published release zip) is not enabled in the embedded server.");

        Assert.True(
            World.Api.ModLoader.IsModEnabled("semaphorefixture"),
            "The semaphorefixture test mod is not enabled in the embedded server.");

        // Looked up by name: scenario code must not reference Manifold types
        // (the ModLoader loads its own copy of Manifold.dll).
        Assert.NotNull(World.Api.ModLoader.GetModSystem("Manifold.ManifoldModSystem"));
        Assert.NotNull(World.Api.ModLoader.GetModSystem("SemaphoreFixture.SemaphoreFixtureModSystem"));

        Atlas.Api.CommandResult result = await World.ExecuteCommand("/semfx clear");
        Assert.True(result.Ok, result.Message);
        Assert.Equal("cleared", result.Message);
    }
}
