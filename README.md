# FT-891 Front End

A WPF desktop control panel for the **Yaesu FT-891** HF/50 MHz transceiver. It renders a
skinned facsimile of the radio and drives the rig over its **CAT** (Computer Aided Transceiver)
serial protocol — VFO tuning, mode/band selection, AF/RF gain, filters, meters, a simulated
spectrum/waterfall scope, a CW decoder, and station-seek/memory functions.

> Origin: this started from a YouTube build-along and is being cleaned up into a maintainable
> application. See `CHANGELOG` in the git history for the refactor progression.

## Requirements

- **Windows** (WPF app).
- **.NET SDK 8.0+** — the project targets **.NET Framework 4.8** but builds with the modern
  `dotnet` CLI (no Visual Studio required). The net48 reference assemblies are pulled in as a
  NuGet package, so a standalone SDK install is enough.
- A Yaesu FT-891 connected over USB/serial for live control (the UI runs without one).

## Build & run

```sh
dotnet build                 # restore + compile
dotnet run                   # launch the app
```

The build output lands in `bin\Debug\`. `dotnet run` from the project directory launches the
WPF front end.

## Connecting to the radio

1. Set the radio's **CAT rate** (menu 05-06) to match the app (38400 8N1 by default).
2. Plug in the FT-891's USB cable; note the **enhanced COM port** it exposes.
3. Pick that COM port in the app's port selector.

The UI is fully interactive without a rig attached — only the live CAT round-trip needs hardware.

## Pluggable CAT engine

The front end talks to the radio through a swappable transport (`ICatChannel`), chosen at
runtime in **Settings → CAT ENGINE**:

- **Built-in serial (tutorial engine)** — the original serial path.
- **FT891.Core library (over serial)** — routes all radio I/O through the vendored
  [FT891.Core](lib/FT891.Core) library (connection, framing, command pacing, timeout/retry).

The frame-building and reply-parsing are shared; only the engine that moves the bytes changes.
Switching is live — it stops the poll loop, reconnects on the chosen engine, and resumes.
Adding another engine is a single entry in `Cat/CatChannelRegistry.cs`.

`lib/FT891.Core` is a vendored copy (GPL-3.0-or-later — the reason this app offers GPL-3.0);
see [`lib/FT891.Core/VENDORED.md`](lib/FT891.Core/VENDORED.md) for its origin and how to re-sync.

## Project layout

| Path | Purpose |
|------|---------|
| `MainWindow.xaml(.cs)` | The main control-panel window and its interaction logic. |
| `CatControl/` | CAT command model, parsing, and the outgoing/incoming command manager. |
| `Serial/` | Serial-port transport for CAT. |
| `SpectrumScope/` | Simulated waterfall / band-scope rendering. |
| `CWDecoder/` | Morse (CW) audio decoder (NAudio). |
| `RadioMode/` | Operating-mode model and rig-specific mode mappers. |
| `UserControls/` | Reusable WPF controls (meters, seven-segment display, dial, etc.). |
| `Memory/`, `StationSeek/`, `FunctionMenu/`, `Management/` | Memory channels, scanning, the function menu, frequency/packet helpers. |
| `Resources/`, `Images/`, `Fonts/` | Styles, skin artwork, and the display font. |

## Licence

Dual-licensed — you may use this software under **either**:

- the [MIT License](LICENSE), or
- the [GNU General Public License v3.0](COPYING).

Choose whichever suits your use.
