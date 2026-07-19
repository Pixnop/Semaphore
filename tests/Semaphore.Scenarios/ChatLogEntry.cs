namespace Semaphore.Scenarios;

/// <summary>One parsed <c>/semfx chatlog</c> entry.</summary>
/// <param name="Index">Monotonic index since boot or the last <c>/semfx clear</c>.</param>
/// <param name="PlayerName">The sender's player name.</param>
/// <param name="ClientId">The sender's engine-assigned client id.</param>
/// <param name="ChannelId">The chat group id the message was sent from.</param>
/// <param name="Message">The message content, or <see langword="null"/> if the delegate's
/// <c>message</c> ref was null when the fixture read it.</param>
/// <param name="Data">The message's <c>data</c> parameter, or <see langword="null"/>.</param>
/// <param name="OnlinePlayerCount">How many players were online when this fired.</param>
public sealed record ChatLogEntry(int Index, string PlayerName, int ClientId, int ChannelId, string? Message, string? Data, int OnlinePlayerCount);
