# Stardew Mod Manager (Windows)

A native Windows mod manager for Stardew Valley with Nexus Mods integration, modpack profiles, and a Stardew-themed UI.

> **Looking for the macOS version?** See [StardewValleyMod](https://github.com/josuediazflores/StardewValleyMod)

---

## Features

- **Manage mods** — Enable, disable, and delete mods with one click
- **Modpack profiles** — Save different mod configurations and switch between them
- **Browse Nexus Mods** — Search trending, latest, and popular mods with infinite scroll
- **Install from Nexus URL** — Paste a mod link to auto-download and install
- **Import mods** — Drag & drop ZIP files or folders
- **Share modpacks** — Export as `.smm` files or copy to clipboard
- **Compare profiles** — See which mods differ between two profiles
- **Auto-updates** — Check for and install updates from within the app
- **Themed UI** — Stardew-themed golden parchment aesthetic

---

## Requirements

- Windows 10/11
- .NET 8.0 Runtime
- [SMAPI](https://smapi.io) installed
- Stardew Valley (Steam, GOG, or Xbox)

---

## Building from Source

Requires .NET 8.0 SDK.

```bash
cd StardewModManager
dotnet build
dotnet run
```

Or open `StardewModManager.csproj` in Visual Studio 2022.

---

## Cross-Platform Modpack Sharing

Both the macOS and Windows versions use the `.smm` (Stardew Mod Manifest) format for sharing modpacks. Export on one platform, import on the other.

---

## License

Provided as-is. All mods belong to their respective authors — check individual mod pages on [NexusMods](https://www.nexusmods.com/stardewvalley) for licenses and credits.
