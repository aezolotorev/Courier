# AGENTS.md

## Cursor Cloud specific instructions

This repo is the multiplayer delivery game **"Курьер" (Courier)**, split into two components:

| Component | Path | Stack | Runs in cloud VM? |
|---|---|---|---|
| **GameServerCourier** (authoritative game server) | `GameServerCourier/GameServerCourier/` | C# / .NET 8 console app (raw TCP+UDP sockets, `Newtonsoft.Json`) | ✅ Yes — headless, fully runnable/testable |
| **Courier** (game client) | `Courier/` | Unity `6000.1.3f1` (URP) | ❌ No — needs the Unity Editor + GUI + license, not available in this headless VM |

So in this environment, work and testing are scoped to the **.NET game server**. The Unity client can only be opened on a workstation with Unity `6000.1.3f1`.

### Server: build / run

- The `.NET SDK 8` is preinstalled in the VM image (`dotnet --version`).
- The server project file `GameServerCourier/GameServerCourier/GameServerCourier.csproj` is committed even though the root `.gitignore` blanket-ignores `*.csproj` (a generic Unity template rule). This standalone server genuinely needs its project file, so it is force-tracked. If it ever goes missing, recreate an SDK-style console csproj targeting `net8.0` with a `Newtonsoft.Json 13.0.4-beta1` package reference.
- Run the server (from the project dir): `cd GameServerCourier/GameServerCourier && dotnet run`. It prints `🚚 Запуск сервера...` and listens on **TCP 7777** (login + order commands) and **UDP 7778** (position sync + order broadcasts).
- Build only: `dotnet build`. Build emits benign warnings (`CS8618`, `CS4014`) — these are pre-existing and not errors.

### Non-obvious gotchas

- **No automated tests** exist in this repo. Verify the server by driving the network protocol directly (see below) and reading the server console log.
- **Working directory matters for saves.** `SaveManager` writes player JSON to a relative `saves/` folder, so files land under wherever the process was started (e.g. `GameServerCourier/GameServerCourier/saves/` when launched via `dotnet run`), *not* under `bin/`.
- **`bin/` and `obj/` are committed** (Windows-built artifacts). Running `dotnet build`/`run` rewrites them and creates large git churn — do **not** commit that churn. Revert it with `git checkout -- .../bin .../obj && git clean -fdq .../bin .../obj`.
- **Disconnect-save is currently broken when a UDP endpoint is attached.** On a non-`EXIT` disconnect the server tries `System.Text.Json.JsonSerializer.Serialize(player)`, but `Player.UdpEndpoint` is an `IPEndPoint`, which `System.Text.Json` cannot serialize (throws `SocketException: Operation not supported`). The exception is swallowed (fire-and-forget task), so no save file is written. This is a pre-existing server bug — don't rely on save files to verify deliveries; use the console log instead.

### Protocol cheat-sheet (for driving the server in tests)

1. TCP connect to `127.0.0.1:7777`, send `LOGIN:<name>`. Reply is `ID:<guid>\n` followed by a length-prefixed (4-byte little-endian int) JSON array of active orders.
2. Send a UDP `PlayerUpdate` JSON (must contain `"PlayerId"` and `"Yaw"` keys) to `127.0.0.1:7778` to register your UDP endpoint and position. The server then unicasts new orders (generated every 10s) back to that endpoint.
3. To complete a delivery, send these TCP commands while your UDP position is within 3.0 units of the relevant point: `TAKE_ORDER:<id>` → move to pickup → `PICKUP_ORDER:<id>` → move to dropoff → `DELIVER_ORDER:<id>`. `EXIT` disconnects.
