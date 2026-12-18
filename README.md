# AutoEqApo

A minimal interface for [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) with a single purpose: applying [AutoEQ](https://github.com/jaakkopasanen/AutoEq) equalization profiles to your headphones.

<p align="center">
  <img src="docs/screenshot.png" alt="AutoEqApo window showing a HIFIMAN HE400se profile, its frequency response curve and the bass, mid and treble knobs" width="360">
</p>

- Search for your headphone model and pick a measurement source (oratory1990, crinacle, Rtings...)
- Turn the equalization on and off with one click
- Fine-tune with three knobs: **bass** (105 Hz), **mid** (1 kHz) and **treble** (8 kHz)
- Preamp is calculated automatically to prevent clipping
- System tray icon with an on/off toggle on right-click, plus an option to start with Windows

> The interface is currently in Brazilian Portuguese.

## Download

Get `AutoEqApo.exe` from the [latest release](https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest).

## Requirements

- Windows 10/11 (64-bit)
- [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) installed
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)

## Usage

1. Run `AutoEqApo.exe`.
2. The first time, click **Configurar** (Set up). This adds the line `Include: autoeq-ui.txt` to Equalizer APO's `config.txt`.
3. Type your headphone model and click a result.

The app only writes Equalizer APO's `config\autoeq-ui.txt` file, and Equalizer APO applies changes instantly.

> If you use Peace or another Equalizer APO interface, turn its equalization off: both will stack.

The executable is not code-signed, so Windows SmartScreen may warn you on first launch. Click **More info → Run anyway**.

## How it works

The headphone list comes from the AutoEQ repository index (`results/INDEX.md`) and is cached for 7 days in `%LOCALAPPDATA%\AutoEqApo`. Each profile is AutoEQ's `ParametricEQ.txt`, which is already in Equalizer APO's format. The three knobs add shelf/peak filters, and the preamp is computed from the combined response of all filters (RBJ Audio EQ Cookbook biquads).

## Building

```powershell
dotnet publish AutoEqApo\AutoEqApo.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Credits

Equalization profiles come from the [AutoEQ](https://github.com/jaakkopasanen/AutoEq) project by Jaakko Pasanen and from the measurement sources credited in each profile.

## License

[MIT](LICENSE)
