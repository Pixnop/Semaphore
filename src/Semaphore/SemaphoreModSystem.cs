using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Semaphore;

/// <summary>
/// Entry point of the Semaphore mod. Scopes the general chat channel to the
/// dimension the sender is standing in, so chat does not leak across Manifold
/// custom dimensions.
/// </summary>
public sealed class SemaphoreModSystem : ModSystem
{
    /// <summary>
    /// Runs after Manifold (0.05) so its server facade is available when this
    /// system starts.
    /// </summary>
    /// <returns>The execution order of this system.</returns>
    public override double ExecuteOrder() => 0.5;

    /// <summary>
    /// Semaphore routes chat entirely server-side; vanilla clients can join
    /// without it.
    /// </summary>
    /// <param name="forSide">The app side the mod loader is probing.</param>
    /// <returns>True only on the server side.</returns>
    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Server;

    /// <inheritdoc/>
    public override void StartServerSide(ICoreServerAPI api)
    {
        Mod.Logger.Notification("Semaphore {0} loaded", Mod.Info.Version);
    }
}
