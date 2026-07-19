namespace Semaphore.Scenarios;

using Atlas.Api;
using Atlas.XUnit;
using Vintagestory.API.Config;
using Xunit;

/// <summary>
/// Answers the three closed-source-engine unknowns Semaphore's dimension-scoped chat feature is
/// built on, by driving the real <c>ServerMain</c> chat pipeline through the semaphorefixture mod
/// (see its <c>OnSay</c> handler for why a reflection shim is needed: Atlas 0.11.0's
/// <c>ITestPlayer</c> exposes no chat-sending API) and reading back what
/// <see cref="Vintagestory.API.Server.IServerEventAPI.PlayerChat"/> actually saw. Every assertion
/// below records an EMPIRICALLY OBSERVED engine fact (VS 1.22.3 / Atlas 0.11.0 / Manifold 0.4.2),
/// not an assumption: a failure here means the engine, Atlas, or Manifold changed this behavior,
/// not that Semaphore itself broke.
/// </summary>
[Trait("Category", "E2E")]
public class ChatAssumptionScenarios : SemaphoreScenarioBase
{
    /// <summary>
    /// A1: pins the exact content of PlayerChatDelegate's <c>message</c>/<c>data</c> and the
    /// channel id for a normal chat message.
    /// </summary>
    [AtlasScenario]
    public async Task PlayerChat_Should_CarryFormattedHtmlLineAndSyntheticData_When_PlayerSendsNormalMessage()
    {
        await World.JoinPlayer("A1Alice");
        await ClearChatLog();

        CommandResult sendResult = await Say("A1Alice", GlobalConstants.GeneralChatGroup, "hello world");
        Assert.True(sendResult.Ok, sendResult.Message);

        IReadOnlyList<ChatLogEntry> log = await ReadChatLog();
        ChatLogEntry entry = Assert.Single(log);

        Assert.Equal("A1Alice", entry.PlayerName);

        // OBSERVED: channelId for general chat is GlobalConstants.GeneralChatGroup (0), as expected.
        Assert.Equal(GlobalConstants.GeneralChatGroup, entry.ChannelId);
        Assert.Equal(0, entry.ChannelId);

        // OBSERVED: message is ALREADY the formatted "<strong>Name:</strong> text" broadcast
        // line by the time PlayerChat fires - NOT the raw typed text. A scoping mod that wants
        // the raw text (to re-route or re-format per dimension) must strip this itself; it
        // cannot assume PlayerChat hands it the player's unformatted input.
        Assert.Equal("<strong>A1Alice:</strong> hello world", entry.Message);

        // OBSERVED: data is NOT null here - it is "from: {clientId},withoutPrefix:{message}",
        // e.g. "from: 3,withoutPrefix:hello world". This is a synthetic value the engine's
        // 3-argument ServerMain.HandleChatMessage(IServerPlayer, int, string) overload builds
        // internally (confirmed present as a UTF-16 literal split "from: " / ",withoutPrefix:"
        // in VintagestoryLib.dll), since that overload has no data parameter to forward a real
        // one through. Caveat: this is the overload the fixture's reflection shim calls (the
        // closest available substitute for "a player typed this" - see OnSay); the raw
        // network ChatLine packet path (private ServerMain.HandleChatLine) is not exercised
        // directly, so a genuine client-typed message's data could differ if that packet's own
        // Data field is non-null. What IS pinned: data is never guaranteed null, so Semaphore
        // must not assume it can ignore this field.
        Assert.Equal("from: " + entry.ClientId + ",withoutPrefix:hello world", entry.Data);
    }

    /// <summary>
    /// A2: Atlas 0.11.0 exposes no API to observe what a joined test player actually receives.
    /// <c>ITestPlayer</c> (Atlas.Api) has only Entity/Player escape hatches, GiveItem, TeleportTo
    /// and connection state - nothing chat-related; <c>JoinPlayer</c>'s own remarks describe test
    /// players' inbound network stream as landing in "inert dummy buffers" that nothing decodes.
    /// This scenario pins that absence, and demonstrates the best available proxy for future
    /// scoping scenarios: the SENDER-side recipient candidate count the fixture records
    /// (<c>AllOnlinePlayers.Length</c> at the moment PlayerChat fires), not genuine receipt.
    /// </summary>
    [AtlasScenario(FreshWorld = true)]
    public async Task ITestPlayer_Should_ExposeNoChatReceiptApi_When_InspectedReflectively()
    {
        System.Reflection.MemberInfo[] members = typeof(ITestPlayer).GetMembers();
        Assert.DoesNotContain(members, m => m.Name.Contains("Chat", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(members, m => m.Name.Contains("Receive", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(members, m => m.Name.Contains("Inbox", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(members, m => m.Name.Contains("Message", StringComparison.OrdinalIgnoreCase));

        // FreshWorld: without it, this class's other scenarios' joined players (from the shared
        // class host) would still be online here too, inflating the recipient-candidate count
        // below - the class host and its world are shared across scenarios unless isolated.
        await World.JoinPlayer("A2Alice");
        await World.JoinPlayer("A2Bob");
        await ClearChatLog();

        CommandResult sendResult = await Say("A2Alice", GlobalConstants.GeneralChatGroup, "can bob see this");
        Assert.True(sendResult.Ok, sendResult.Message);

        ChatLogEntry entry = Assert.Single(await ReadChatLog());

        // Best available proxy, not a receipt confirmation: both joined players were online
        // when PlayerChat fired, so both were candidate recipients of the vanilla broadcast.
        // A future scoping scenario asserting "Bob did not receive it" cannot verify this from
        // Bob's side at all with Atlas 0.11.0; it can only assert on what the SENDING side did
        // (channel routing, SendMessageToGroup targets) - documented here as a real limitation,
        // not silently worked around.
        Assert.Equal(2, entry.OnlinePlayerCount);
    }

    /// <summary>
    /// A3a: does <c>/pm</c> or <c>/msg</c> exist as a registered server command at all, run as
    /// the Atlas console caller (admin role, every privilege - not a real player)?
    /// </summary>
    [AtlasScenario]
    public async Task PmAndMsgCommands_Should_BeUnregistered_When_ExecutedAsConsole()
    {
        CommandResult pm = await World.ExecuteCommand("/pm A3ConsoleTarget hello");
        CommandResult msg = await World.ExecuteCommand("/msg A3ConsoleTarget hello");

        // OBSERVED: neither /pm nor /msg exists on a vanilla dedicated server (VS 1.22.3,
        // no other mods besides Manifold + this fixture) - both fail with the engine's own
        // "unknown command" outcome, the same one ParameterizedScenarios's sample pins for
        // "/nosuchcommandanywhere". Vanilla private messaging does not exist as a slash command.
        Assert.False(pm.Ok);
        Assert.Equal("nosuchcommand", pm.Raw.ErrorCode);
        Assert.False(msg.Ok);
        Assert.Equal("nosuchcommand", msg.Raw.ErrorCode);
    }

    /// <summary>
    /// A3b: when a REAL joined player types <c>/pm</c> as chat text (the actual path a client
    /// uses - never <c>World.ExecuteCommand</c>'s console path), does
    /// <see cref="Vintagestory.API.Server.IServerEventAPI.PlayerChat"/> fire at all?
    /// </summary>
    [AtlasScenario]
    public async Task PlayerChat_Should_NotFire_When_PlayerTypesSlashPrefixedText()
    {
        await World.JoinPlayer("A3Alice");
        await World.JoinPlayer("A3Bob");
        await ClearChatLog();

        CommandResult sendResult = await Say("A3Alice", GlobalConstants.GeneralChatGroup, "/pm A3Bob hello");
        Assert.True(sendResult.Ok, sendResult.Message);

        IReadOnlyList<ChatLogEntry> log = await ReadChatLog();

        // OBSERVED: PlayerChat does NOT fire for slash-prefixed chat text, even for an unknown
        // command - the engine intercepts anything starting with "/" as a command attempt
        // before the event ever runs. Consequence for Semaphore: dimension-scoped chat only
        // needs to handle plain chat through PlayerChat; slash commands (including a future
        // real /pm, if one is ever added) are entirely outside PlayerChat's reach and would
        // need their own interception if they should also be dimension-scoped.
        Assert.Empty(log);
    }
}
