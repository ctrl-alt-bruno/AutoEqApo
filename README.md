# AutoEqApo

A minimal interface for [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) with a single purpose: applying [AutoEQ](https://github.com/jaakkopasanen/AutoEq) equalization profiles to your headphones.

<p align="center">
  <img src="docs/screenshot-light.png" alt="AutoEqApo in the light theme: the response curve on top, my headphones and their measurements below" width="360">
  <img src="docs/screenshot.png" alt="The same window in the dark theme" width="360">
</p>

- **The curve and your headphones, nothing else.** Click a headphone to switch to it, and pick its measurement (oratory1990, crinacle, Rtings...) in the list below. Switching headphones works offline
- Adding a headphone opens a separate search over more than 4,000 models, by brand or by name, and starts with the measurement AutoEQ recommends. `hd600`, `he400 se`, `qc45` and `senheiser` all find what you mean
- Turn the equalization on and off with one click
- Preamp is calculated automatically to prevent clipping
- **Hold the curve to hear the original**: the curve flattens and the un-equalized sound plays at the same perceived volume, so the louder one does not win just for being louder. Release to bring the EQ back
- Follows the Windows light or dark theme, switching on the fly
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
3. Find your headphone by brand or model and click it. Later, use **Adicionar** (or Ctrl+F) to add another one.
4. Click a headphone to switch to it. Its measurements are listed below.
5. To compare, hold the curve (or focus it and hold Space) to hear the original sound. A quick click keeps the original playing until you click again.

The app only writes Equalizer APO's `config\autoeq-ui.txt` file, and Equalizer APO applies changes instantly.

> If you use Peace or another Equalizer APO interface, turn its equalization off: both will stack.

The executable is not code-signed, so Windows SmartScreen may warn you on first launch. Click **More info → Run anyway**.

## How it works

The headphone list comes from the AutoEQ repository index (`results/INDEX.md`, plus the recommended list in `results/README.md`) and is cached for 7 days in `%LOCALAPPDATA%\AutoEqApo`. Each profile is AutoEQ's `ParametricEQ.txt`, which is already in Equalizer APO's format. The preamp is computed from the combined response of all filters (RBJ Audio EQ Cookbook biquads).

While you hear the original, the app replaces the filters with a single gain. That gain is the preamp plus the loudness change caused by the EQ, estimated on pink noise with the ITU-R BS.1770 K-weighting (the one used for LUFS). It is an estimate: the exact match varies slightly with the music.

## Building

```powershell
dotnet publish AutoEqApo\AutoEqApo.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Credits

Equalization profiles come from the [AutoEQ](https://github.com/jaakkopasanen/AutoEq) project by Jaakko Pasanen and from the measurement sources credited in each profile.

## License

[MIT](LICENSE)
