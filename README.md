# AutoEqApo

**Pick your headphone, see what you hear, and take it where you want.**

A minimal Windows app that applies [AutoEQ](https://github.com/jaakkopasanen/AutoEq) equalizations to your headphones through [Equalizer APO](https://sourceforge.net/projects/equalizerapo/), computes its own toward the curve you choose, and can measure your DAC or amplifier with a simple cable.

[**Download**](https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest) · [**Manual**](docs/manual.md) · [**Manual em português**](docs/manual.pt-BR.md)

<p align="center">
  <img src="docs/screenshot.png" alt="AutoEqApo in the dark theme: my headphones and their equalizations on the left, and one chart with the sound with and without equalization against the target" width="49%">
  <img src="docs/screenshot-light.png" alt="The same window in the light theme" width="49%">
</p>

> The interface is currently in Brazilian Portuguese. The English manual translates every name on the screen.

## What it does

**Equalizes in two clicks.** Search more than 4,000 headphones by brand or model and the measurement AutoEQ recommends starts playing. `hd600`, `he400 se` and `senheiser` all find what you mean. Your headphones stay in a list, and switching between them works offline.

**Shows one honest chart.** The thick line is what you hear, the thin one is the alternative, and the dashed one is the target. Named ranges, from sub-bass to air, connect the drawing to the sound, and the ends that are not worth worrying about are shaded.

**Computes an automatic equalization.** Choose a target (Harman, oratory1990, diffuse field, flat and dozens more) and the app works out up to ten filters that take *your* headphone on *your* device to it.

**Compares fairly.** Click a curve, or press Space, to hear with or without equalization at the same perceived volume, so the louder one does not win just for being louder.

**Measures your DAC or amplifier.** With a 3.5 mm cable and the PC's line input, the app finds out what the device does to the sound and adds it to the result.

<p align="center"><img src="docs/manual/measuring.png" alt="Live measurement: the distance to the target is filled in, with a number for each range" width="75%"></p>

**Follows the real sound live.** Turn a knob or switch equalizations and see, range by range, how many dB you are above or below the target.

**Also:**

- Preamp calculated automatically to prevent clipping, with a light that turns red if the sound sent to your device clips
- Remembers a favourite position of your device's tone controls and helps you return to it
- Several devices, with export, import and automatic backups
- Light and dark theme, following Windows
- Tray icon with an on/off toggle and an option to start with Windows
- No account and no telemetry: your measurements never leave your computer

## Getting started

You need Windows 10 or 11 (64-bit), [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) and the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Download `AutoEqApo.exe` from the [latest release](https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest) and run it. There is no installer.
2. The first time, click **Configurar** (Set up). It adds the line `Include: autoeq-ui.txt` to Equalizer APO's `config.txt`.
3. Type the name of your headphone and click it.

The executable is not code-signed, so Windows SmartScreen may warn you on first launch. Click **More info → Run anyway**.

> If you use Peace or another Equalizer APO interface, turn its equalization off: both would add up.

The [manual](docs/manual.md) covers everything else: reading the chart, choosing a target, measuring a device, shortcuts and troubleshooting.

## What it cannot tell you

- Headphone curves are published measurements of another unit. The result is a prediction of the frequency response, not a measurement at your ear.
- Above 8 kHz, headphone measurements depend on placement. Do not read too much into that region.
- It measures frequency response only: no distortion, noise, output impedance or power.
- The PC reference includes both the output and the input of the sound card, so any deviation of the output is subtracted too.

## How it works

The headphone list comes from the AutoEQ repository index (`results/INDEX.md`, plus the recommended list in `results/README.md`) and is cached for 7 days in `%LOCALAPPDATA%\AutoEqApo`. Ready-made profiles are AutoEQ's `ParametricEQ.txt` files, already in Equalizer APO's format. The app writes only to `config\autoeq-ui.txt`, and Equalizer APO applies changes instantly.

**Preamp.** Computed from the combined response of all filters (RBJ Audio EQ Cookbook biquads).

**Automatic equalization.** A low shelf, a high shelf and up to eight peaking filters are fitted by least squares to *target − headphone − device*. Boost is limited to 12 dB up to 200 Hz and 8 dB above, and beyond 8 kHz only the general trend counts.

**Fair comparison.** While you hear the original, the app replaces the filters with a single gain: the preamp plus the loudness change caused by the equalization, estimated on pink noise with the ITU-R BS.1770 K-weighting (the one used for LUFS). It is an estimate: the exact match varies slightly with the music.

**Measurement.** A test signal plays on the device and is recorded by the line input. The response of the PC's sound card, measured once, is subtracted.

## Building

With the .NET 10 SDK:

```powershell
dotnet publish AutoEqApo\AutoEqApo.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Credits

Equalization profiles, headphone measurements and target curves come from the [AutoEQ](https://github.com/jaakkopasanen/AutoEq) project by Jaakko Pasanen and from the measurement sources credited in each profile. Equalization is applied by [Equalizer APO](https://sourceforge.net/projects/equalizerapo/), by Jonas Thedering.

## License

[MIT](LICENSE)
