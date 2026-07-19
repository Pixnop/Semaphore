namespace SemaphoreFixture;

using System.Globalization;
using System.Reflection;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

/// <summary>
/// Server-side fixture driven by the Semaphore.Scenarios suite. Subscribes to
/// <see cref="IServerEventAPI.PlayerChat"/> without ever consuming it, and records every
/// occurrence (channel id, message, data, and how many players were online at the time) so
/// scenarios can assert on engine chat behavior that Semaphore's dimension-scoping feature will
/// depend on. Exposes the recordings through the <c>/semfx</c> chat command because scenario code
/// cannot share assembly identity with this mod (the ModLoader loads its own copy of this
/// assembly) - all interaction happens through <see cref="ICoreServerAPI.ChatCommands"/> and
/// world state, mirroring the Chart.Scenarios.FixtureMod pattern.
/// </summary>
public sealed class SemaphoreFixtureModSystem : ModSystem
{
    internal const string Domain = "semaphorefixture";

    private readonly List<ChatRecord> _log = new();

    private ICoreServerAPI _sapi = null!;
    private int _nextIndex;

    /// <inheritdoc/>
    public override void StartServerSide(ICoreServerAPI api)
    {
        base.StartServerSide(api);
        _sapi = api;

        // Never sets consumed.value: this fixture only observes the chat pipeline, it never
        // participates in scoping it (that is Semaphore's own job, not tested by this fixture).
        api.Event.PlayerChat += OnPlayerChat;

        RegisterCommands(api);
    }

    private void OnPlayerChat(IServerPlayer byPlayer, int channelId, ref string message, ref string data, BoolRef consumed)
    {
        _log.Add(new ChatRecord(
            _nextIndex++,
            byPlayer.PlayerName,
            byPlayer.ClientId,
            channelId,
            message,
            data,
            _sapi.World.AllOnlinePlayers.Length));
    }

    private void RegisterCommands(ICoreServerAPI api)
    {
        var parsers = api.ChatCommands.Parsers;

        api.ChatCommands.Create("semfx")
            .WithDescription("Drives engine chat internals for Semaphore's Atlas assumption scenarios.")
            .RequiresPrivilege("controlserver")
            .BeginSubCommand("chatlog")
                .WithDescription("Dumps every PlayerChat occurrence recorded since boot or the last clear.")
                .HandleWith(OnChatLog)
            .EndSubCommand()
            .BeginSubCommand("clear")
                .WithDescription("Clears the recorded PlayerChat log.")
                .HandleWith(OnClear)
            .EndSubCommand()
            .BeginSubCommand("say")
                .WithDescription("Makes an already-joined player submit chat text through the real engine entry point.")
                .WithArgs(parsers.Word("player"), parsers.Int("channelid"), parsers.All("message"))
                .HandleWith(OnSay)
            .EndSubCommand();
    }

    private TextCommandResult OnChatLog(TextCommandCallingArgs args)
    {
        if (_log.Count == 0)
        {
            return TextCommandResult.Success("empty");
        }

        var sb = new StringBuilder();
        foreach (ChatRecord record in _log)
        {
            sb.Append(record.Index.ToString(CultureInfo.InvariantCulture)).Append('|')
              .Append(Escape(record.PlayerName)).Append('|')
              .Append(record.ClientId.ToString(CultureInfo.InvariantCulture)).Append('|')
              .Append(record.ChannelId.ToString(CultureInfo.InvariantCulture)).Append('|')
              .Append(record.Message is null ? "<null>" : Escape(record.Message)).Append('|')
              .Append(record.Data is null ? "<null>" : Escape(record.Data)).Append('|')
              .Append(record.OnlinePlayerCount.ToString(CultureInfo.InvariantCulture))
              .Append('\n');
        }

        return TextCommandResult.Success(sb.ToString());
    }

    private TextCommandResult OnClear(TextCommandCallingArgs args)
    {
        _log.Clear();
        _nextIndex = 0;
        return TextCommandResult.Success("cleared");
    }

    /// <summary>
    /// Simulates a joined test player submitting chat text. Atlas 0.11.0's <c>ITestPlayer</c>
    /// exposes no chat-sending API: the real client-&gt;server path is a raw <c>ChatLine</c>
    /// network packet (<c>Packet_ClientIdEnum.ChatLine == 4</c>, carrying
    /// Message/Groupid/ChatType/Data fields), decoded internally by the private
    /// <c>ServerMain.HandleChatLine(Packet_Client, ConnectedClient)</c> handler. That handler is
    /// not reachable without either a real network round trip or reflecting a private method;
    /// this calls the public <c>ServerMain.HandleChatMessage(IServerPlayer, int, string)</c>
    /// overload instead, which the same source class exposes and which fires
    /// <see cref="IServerEventAPI.PlayerChat"/> and the normal broadcast the same way. It is the
    /// closest available substitute for "a player typed this chat text" without touching
    /// non-public engine members, at the cost of not carrying a real packet's Data field through
    /// (see the A1 scenario's data-field caveat).
    /// </summary>
    private TextCommandResult OnSay(TextCommandCallingArgs args)
    {
        var playerName = (string)args[0];
        var channelId = (int)args[1];
        var message = (string)args[2];

        IServerPlayer? player = _sapi.World.AllOnlinePlayers
            .OfType<IServerPlayer>()
            .FirstOrDefault(p => p.PlayerName == playerName);
        if (player is null)
        {
            return TextCommandResult.Error($"no online player named '{playerName}'");
        }

        MethodInfo? handleChatMessage = _sapi.World.GetType().GetMethod(
            "HandleChatMessage",
            BindingFlags.Public | BindingFlags.Instance);
        if (handleChatMessage is null)
        {
            return TextCommandResult.Error(
                "ServerMain.HandleChatMessage not found by reflection; engine internals changed since Atlas 0.11.0/VS 1.22.");
        }

        handleChatMessage.Invoke(_sapi.World, new object[] { player, channelId, message });
        return TextCommandResult.Success("sent");
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("|", "\\|");

    /// <summary>One recorded <see cref="IServerEventAPI.PlayerChat"/> occurrence.</summary>
    /// <param name="Index">Monotonic index since boot or the last <c>/semfx clear</c>.</param>
    /// <param name="PlayerName">The sender's player name.</param>
    /// <param name="ClientId">The sender's engine-assigned client id.</param>
    /// <param name="ChannelId">The chat group id the message was sent from.</param>
    /// <param name="Message">The message content as seen by this (non-consuming) listener.</param>
    /// <param name="Data">The message's <c>data</c> parameter, or <see langword="null"/>.</param>
    /// <param name="OnlinePlayerCount">How many players were online when this fired: the best
    /// available proxy for "who could have received this", since Atlas exposes no API to observe
    /// what a joined test player actually receives (see A2 in the Atlas harness report).</param>
    private sealed record ChatRecord(int Index, string PlayerName, int ClientId, int ChannelId, string? Message, string? Data, int OnlinePlayerCount);
}
