# AutoEqApo

A minimal interface for [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) that applies [AutoEQ](https://github.com/jaakkopasanen/AutoEq) equalization profiles to your headphones, and shows what your own DAC or amplifier does to them.

<p align="center">
  <img src="docs/screenshot-light.png" alt="AutoEqApo in the light theme: the response curve on top, my headphones and their measurements below" width="360">
  <img src="docs/screenshot.png" alt="The same window in the dark theme" width="360">
</p>

- **The curve and your headphones, nothing else.** Click a headphone to switch to it, and pick its measurement (oratory1990, crinacle, Rtings...) in the list below. Switching headphones works offline
- Adding a headphone opens a separate search over more than 4,000 models, by brand or by name, and starts with the measurement AutoEQ recommends. `hd600`, `he400 se`, `qc45` and `senheiser` all find what you mean
- Turn the equalization on and off with one click
- Preamp is calculated automatically to prevent clipping
- **Hold the curve to hear the original**: the curve flattens and the un-equalized sound plays at the same perceived volume, so the louder one does not win just for being louder. Release to bring the EQ back
- **Measure your own DAC / AMP** with a cable, then turn its bass and treble knobs while watching the curve move toward your headphone's target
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

## Measuring your DAC / AMP

The **DAC / AMP** tab starts empty: the app ships with no device data. You measure yours, and the result stays on your computer.

You need a stereo 3.5 mm male-to-male cable and a PC with a **line input** (usually the blue jack; a microphone input will not do).

1. Open **DAC / AMP**, click **Medir meu aparelho**, and pick your device and the line input.
2. **Measure the PC first**: connect the green output to the blue input. This captures your sound card so its effect can be subtracted. It is done once per input.
3. **Measure the device**: move the cable to its headphone output, set the tone knobs to the center and the volume halfway, and start. Nobody should be wearing headphones.

The equalizer is bypassed while the device is being measured and restored afterwards. The test signal stays nearly inaudible until the app detects the cable.

After that, the tab shows three curves for the headphone in use: **de fábrica** (as it comes), **alvo** (AutoEQ's target) and **com o aparelho** (through your device). Click **Medir ao vivo** to see the last one follow the knobs, with or without the equalizer. **Guardar posição** saves a knob position you like, so you can find it again.

You can keep several devices, or several measurements of the same one: rename, measure again or delete each of them. Deleting a device never deletes the PC measurement. Before every change the app keeps a dated copy in the `backup` folder next to `aparelhos.json`, and **Exportar** / **Importar** move everything to a file of your choice.

What this does and does not tell you:

- The headphone curves are the published measurements, not of your own unit. The result is a prediction of the frequency response, not a measurement at your ear.
- Above 8 kHz, headphone measurements depend on placement. The chart shows that range, but the numbers ignore it.
- The PC reference includes both the output and the input of the sound card, so any deviation of the output is subtracted too.
- It measures frequency response only: no distortion, noise, output impedance or power.

## How it works

The headphone list comes from the AutoEQ repository index (`results/INDEX.md`, plus the recommended list in `results/README.md`) and is cached for 7 days in `%LOCALAPPDATA%\AutoEqApo`. Your device measurements are in `aparelhos.json`, in the same folder. Each profile is AutoEQ's `ParametricEQ.txt`, which is already in Equalizer APO's format. The preamp is computed from the combined response of all filters (RBJ Audio EQ Cookbook biquads).

While you hear the original, the app replaces the filters with a single gain. That gain is the preamp plus the loudness change caused by the EQ, estimated on pink noise with the ITU-R BS.1770 K-weighting (the one used for LUFS). It is an estimate: the exact match varies slightly with the music.

## Building

```powershell
dotnet publish AutoEqApo\AutoEqApo.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Credits

Equalization profiles come from the [AutoEQ](https://github.com/jaakkopasanen/AutoEq) project by Jaakko Pasanen and from the measurement sources credited in each profile.

## License

[MIT](LICENSE)
