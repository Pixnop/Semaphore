# Semaphore

Dimension-scoped chat for [Vintage Story](https://www.vintagestory.at/) servers
running [Manifold](https://github.com/Pixnop/Manifold). Chat sent in a Manifold
custom dimension stays in that dimension instead of leaking into the global chat.
Companion for Manifold.

## What it does

- Scopes the general chat channel to the dimension the sender is standing in.
  Players in a vault, an arena or any other Manifold dimension only see chat from
  their own dimension; the overworld is scoped the same way.
- `/g <message>` (alias `/global`) broadcasts to every dimension when players
  want to reach the whole server.
- Dimensions can opt out and share a common chat space, either through the
  Manifold dimension metadata key `semaphore:sharedchat` (set by the mod owning
  the dimension) or through the server config file.
- Every scoped message is written to the server log with its dimension code, so
  moderation keeps a global view.

Server-side only: vanilla clients join without installing anything.

### Known limitations

- Join, leave and death announcements stay global: the game engine offers no
  server-side hook to cancel them, and Semaphore does not patch game internals.
- Private messages and player group chat are untouched and cross dimensions.

## Requirements

- Vintage Story 1.22+
- The [Manifold](https://mods.vintagestory.at/manifold) mod on the server

## Building

Set `VINTAGE_STORY` to the directory containing `VintagestoryAPI.dll`, then:

```sh
dotnet build Semaphore.slnx
```

## Testing

```sh
dotnet test tests/Semaphore.Pure.Tests
```

## Packaging

```sh
dotnet build src/Semaphore/Semaphore.csproj -c Release -t:PackMod
```

The Mod DB zip lands in `release/Semaphore-<version>.zip`.

## License

[MIT](LICENSE)
