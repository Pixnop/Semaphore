namespace Semaphore.Scenarios;

using Atlas.Api;
using Atlas.XUnit;

/// <summary>
/// Shared helpers for driving the semaphorefixture mod's <c>/semfx</c> commands and parsing its
/// pipe-delimited chatlog dump. Command outcomes come back directly from ExecuteCommand's
/// CommandResult; the chatlog itself rides the command's resolved message string, since scenario
/// code cannot share assembly identity with the fixture mod (the ModLoader loads its own copy).
/// </summary>
public abstract class SemaphoreScenarioBase : AtlasScenarioBase
{
    /// <summary>Clears the fixture's recorded PlayerChat log.</summary>
    protected async Task ClearChatLog()
    {
        CommandResult result = await World.ExecuteCommand("/semfx clear");
        if (!result.Ok)
        {
            throw new InvalidOperationException($"/semfx clear failed: {result.Message}");
        }
    }

    /// <summary>Makes an already-joined player submit chat text through the fixture's reflection
    /// shim onto <c>ServerMain.HandleChatMessage</c> (see the fixture's <c>OnSay</c> handler for
    /// why: Atlas 0.11.0's <c>ITestPlayer</c> has no chat-sending API).</summary>
    /// <param name="playerName">The joined test player's name.</param>
    /// <param name="channelId">The chat group id to submit on (0 == <c>GlobalConstants.GeneralChatGroup</c>).</param>
    /// <param name="message">The chat text, exactly as a real client would have typed it
    /// (including a leading slash for a command).</param>
    protected async Task<CommandResult> Say(string playerName, int channelId, string message)
        => await World.ExecuteCommand($"/semfx say {playerName} {channelId} {message}");

    /// <summary>Reads and parses the fixture's recorded PlayerChat log.</summary>
    protected async Task<IReadOnlyList<ChatLogEntry>> ReadChatLog()
    {
        CommandResult result = await World.ExecuteCommand("/semfx chatlog");
        if (!result.Ok)
        {
            throw new InvalidOperationException($"/semfx chatlog failed: {result.Message}");
        }

        if (result.Message == "empty")
        {
            return Array.Empty<ChatLogEntry>();
        }

        var entries = new List<ChatLogEntry>();
        foreach (string line in result.Message.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] fields = SplitUnescaped(line);
            entries.Add(new ChatLogEntry(
                int.Parse(fields[0], System.Globalization.CultureInfo.InvariantCulture),
                fields[1],
                int.Parse(fields[2], System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(fields[3], System.Globalization.CultureInfo.InvariantCulture),
                fields[4] == "<null>" ? null : fields[4],
                fields[5] == "<null>" ? null : fields[5],
                int.Parse(fields[6], System.Globalization.CultureInfo.InvariantCulture)));
        }

        return entries;
    }

    /// <summary>Splits a fixture chatlog line on unescaped <c>|</c>, reversing the fixture's own
    /// escaping (<c>\\</c>, <c>\|</c>, <c>\n</c>).</summary>
    private static string[] SplitUnescaped(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '\\' && i + 1 < line.Length)
            {
                i++;
                current.Append(line[i] switch
                {
                    'n' => '\n',
                    '|' => '|',
                    '\\' => '\\',
                    var other => other,
                });
            }
            else if (c == '|')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
