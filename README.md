# Vanta

A graphical server browser, launcher and mod manager for the San Andreas Multiplayer client modification, written in C# for Windows. Made by Winchester for [exuse](https://github.com/exus3).

SA-MP is a client modification and server for Grand Theft Auto: San Andreas (2004) that adds multiplayer, with custom gamemodes such as roleplay, PVP, racing and stunt driving. [open.mp](https://open.mp) is an open-source reimplementation that keeps this multiplayer scene going. Vanta brings the server browser, single player and your mods together in one window.

> **Status:** early version, see [Project status](#project-status).

## Features

- **Server browser:** Internet list and Favorites, with players and ping
- **Sorting and filters:** by players, ping or language; not full, not empty, no password
- **Single player:** start the original game
- **Mods:** browse and search GTA San Andreas mods from [Nexus Mods](https://www.nexusmods.com/games/gtasanandreas), open a mod's page, install downloaded files, and turn mods on or off
- **Scripts and saves:** install CLEO scripts and save games
- **Themes:** Light, Dark and two high-contrast themes
- **30 languages** (translations are partial and may contain mistakes)
- **Options:** interface scale, animations, auto refresh, fullscreen and more

## Requirements

- Windows 10 or 11
- Your own copy of **GTA San Andreas version 1.0**
- **SA-MP** installed into the game folder (for online play)

Vanta does not include the game or SA-MP.

## Install on Windows

1. Open the [Releases](../../releases) page.
2. Download `Vanta.exe`.
3. Put it in any folder, for example `Documents\Vanta`.
4. Double-click it.
5. Vanta looks for your game automatically. If it does not find it, click **Game folder** and choose the folder that contains `gta_sa.exe`.

If your antivirus blocks the file, do not turn your protection off. You can build the app yourself from the source code (see below) or open an [issue](../../issues) with the detection name.

## Install on Linux (untested)

Vanta is a Windows app. It may run through [Wine](https://www.winehq.org), but nobody has tested this yet.

1. Install `wine` and `winetricks` with your distribution's package manager.
2. Create a Wine prefix and install .NET Framework 4.8:
   ```bash
   export WINEPREFIX="$HOME/.wine-vanta"
   winetricks dotnet48
   ```
3. Install GTA San Andreas 1.0 and SA-MP in the same prefix.
4. Download `Vanta.exe` and start it:
   ```bash
   WINEPREFIX="$HOME/.wine-vanta" wine Vanta.exe
   ```
5. Click **Game folder** and choose the folder with `gta_sa.exe`.

Possible problems: missing icons (Windows icon font), missing mod pictures, or game detection not working.

## How to use

### Play online
1. Type your **nickname** (3 to 20 characters, no spaces).
2. Open **Internet** and pick a server, or type its address.
3. Click **Play**.

For a locked server, Vanta asks for the password and copies it to your clipboard. Paste it in the game with **Ctrl+V**.

Right-click a server to connect, add it to favorites or copy its details.

### Play alone
Open **Single player** and click **Play**.

### Mods
1. The first time you open Vanta, it offers to install [Mod Loader](https://github.com/thelink2012/modloader/releases) and [CLEO Redux](https://github.com/cleolibrary/CLEO-Redux/releases) from their official GitHub pages. You also need an ASI Loader.
2. Open **Mods** and click a mod to see its page on Nexus Mods.
3. Download the file on Nexus Mods.
4. In Vanta, click **Install downloaded mod** (or **Add file**) and choose the download (`.zip`, `.7z`, `.rar`, `.cs`, `.cleo`, `.asi`, `.fxt` or a `.b` save). CLEO scripts also need CLEO. Saves go into an empty slot in your GTA San Andreas User Files folder.
5. Open **My mods** to turn mods on or off, or remove them.

Mods can crash SA-MP or get you banned on some servers. Check the server's rules and only install mods you trust. Keeping a separate copy of the game for mods is a good idea.

### Controls

| Action | Result |
|---|---|
| Click `Players` or `Ping` | Sort the list; the third click restores the default order |
| Click `Language` | Filter by one or more languages |
| Right-click a server | Connect, add to favorites or copy server info |
| Double-click a server | Connect |
| `F11` or `Esc` | Switch fullscreen |

### Add a server by hand
Type its address in the **Server address** box and click **Add favorite**. If you leave out the port, `7777` is used:

```
127.0.0.1:7777
127.0.0.1
```

### Settings
Your settings and favorites are saved in `%AppData%\SampLauncher`. Delete that folder to start fresh.

## Build from source

1. Download this repository (**Code → Download ZIP**) and unzip it.
2. Double-click `build.bat`. It uses the C# compiler that comes with Windows.
3. `Vanta.exe` appears in the same folder.

Every push is also compiled by GitHub Actions, see the **Actions** tab. The source code is in [`src`](src).

## How it was made

| Part | Used |
|---|---|
| Language | C# |
| Interface | Windows Forms with custom GDI+ drawing and animations |
| Server info | SA-MP query protocol (UDP) |
| Internet server list | [open.mp API](https://api.open.mp/servers) |
| Mods | Nexus Mods API |
| Saved passwords | Windows Data Protection (DPAPI) |
| Compilers | Mono `mcs`, or the .NET Framework `csc` |

The code was written with the help of **Claude**, an AI assistant by Anthropic.

## Project status

Vanta is an early version and has had little testing.

- It is not code-signed, and some antivirus programs may flag it.
- Instant downloads use **Sign in to Nexus** (OAuth) and need a Nexus Premium account. They start working once Nexus Mods has registered Vanta. Until then, download from the mod's page and Vanta installs the file.
- The creator contact and support options are coming later.

## Portability

Vanta depends on Windows Forms and several Windows features (registry, DPAPI, Segoe MDL2 icons), so there is no native Linux or macOS version. Wine is the only option there, and it is untested.

## Credits

- **Rockstar Games / Take-Two:** GTA San Andreas
- **SA-MP team:** San Andreas Multiplayer
- **open.mp:** server list
- **Nexus Mods and the mod authors:** mods, pictures and descriptions
- **LINK/2012:** Mod Loader
- **Vercel:** Geist font (SIL Open Font License 1.1)
- **GitHub:** Primer Octicons (MIT)
- **Twemoji:** flag graphics (CC-BY 4.0)

Full licence texts are in [`res/licences.txt`](res/licences.txt) and in the app under **About**.

## Disclaimer

Vanta is a fan project. It is not affiliated with or endorsed by Rockstar Games, Take-Two Interactive, the SA-MP team, open.mp or Nexus Mods.
