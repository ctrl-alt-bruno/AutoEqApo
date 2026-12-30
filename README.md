<h1 align="center">AutoEqApo</h1>

<p align="center"><b>Your DAC colours the sound too. This equalizer knows by how much.</b></p>

<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/hero-still.svg">
    <img src="docs/hero.svg" alt="Animated chart. A headphone falls 7 dB short of the target in the sub-bass. Through a DAC it falls 11 dB short. Automatic equalization brings every range onto the target." width="100%">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest"><b>Download for Windows</b></a> ·
  <a href="docs/manual.md">Manual</a> ·
  <a href="docs/manual.pt-BR.md">Manual em português</a>
</p>

Most headphone equalizers correct the headphone and assume everything before it is perfect. AutoEqApo lets you **measure your own DAC or amplifier with a simple cable**, then computes an equalization for that exact pair: your headphone, on your device, toward the sound you choose.

## The equation

<p align="center"><img src="docs/equation.svg" alt="Target minus headphone minus your DAC equals your equalization" width="100%"></p>

You pick a target. The app fits up to ten filters to whatever is missing, and redoes the maths by itself when you change the target, the headphone or the device.

What that is worth, on the example above (HIFIMAN HE400se, target Harman over-ear 2018, on an amplifier that loses some bass):

| Distance to the target | sub-bass | impact | body | mids | clarity | treble |
|---|:---:|:---:|:---:|:---:|:---:|:---:|
| No equalization | −11 dB | −7 dB | −1 dB | on target | −4 dB | −2 dB |
| Ready-made profile, blind to the DAC | −4 dB | −2 dB | −1 dB | on target | on target | −1 dB |
| **Automatic, with the DAC measured** | **on target** | **on target** | **on target** | **on target** | **on target** | **on target** |

<sub>Computed by the app. The amplifier is a made-up example, 4 dB down in the sub-bass. With a neutral one, the ready-made profile gets there too, and the measurement is how you find out which one you own.</sub>

## See what your DAC really does

<p align="center"><img src="docs/live-dac.gif" alt="DAC / AMP tab measuring live: the bass knob is turned up until the device's curve becomes a straight line and every range reads on target" width="88%"></p>

A straight line means the device leaves the sound alone. Anything else is its signature, and now you can see it. Turn a knob and the curve follows, with the distance in dB for each range, from sub-bass to treble.

All it takes is a 3.5 mm cable from the headphone output to your PC's line input:

1. **Measure the PC once**, so its sound card can be subtracted.
2. **Measure the device.** It takes seconds and stays saved.
3. **Listen.** From then on, every result includes it.

## Do not trust the prediction. Check it.

<p align="center"><img src="docs/live-auto-2.gif" alt="Live measurement in the Headphones tab: without equalization the curve is far from the target; with Automatic it moves onto it and every range reads on target" width="88%"></p>

Plug the cable in and the chart stops predicting: it shows what is coming out of your device right now, on top of your headphone's published curve. The grey area is the headphone with no adjustment at all, and each range tells you how far you are from the target. Switch equalizations and watch the line move.

Stop measuring and the line stays, with its date, until the equalization changes.

<sub>Animations recorded in the app with a simulated device.</sub>

## Are you boosting something you cannot hear?

<p align="center"><img src="docs/en/limits.png" alt="The chart with the regions below 27 Hz and above 15 kHz faded out" width="88%"></p>

A one-minute test finds where your hearing starts and ends, with your headphone, at your volume. The chart then fades whatever falls outside, so you can see when a boost is going to a region you do not hear.

<sub>New since 0.6.1: it arrives with the next release, together with the measured line that stays on the chart. The limits in the picture are an example. This is a guide for the chart, not a medical hearing test.</sub>

## No measurement gear? Two clicks.

Measuring is optional. Type your headphone, click it, and the equalization recommended by [AutoEQ](https://github.com/jaakkopasanen/AutoEq) is already playing.

<p align="center">
  <img src="docs/en/app-dark-2.png" alt="AutoEqApo in the dark theme" width="49%">
  <img src="docs/en/app-light-2.png" alt="The same window in the light theme" width="49%">
</p>

- **More than 4,000 headphones.** `hd600`, `he400 se` and `senheiser` all find what you mean.
- **Dozens of targets.** Harman, oratory1990, diffuse field, flat. The choice is yours, not the app's.
- **Fair comparison.** Press Space to hear with or without equalization at the same perceived volume, so the louder one does not win just for being louder.
- **No clipping surprises.** The volume is lowered just enough for the boost, and a small light turns red if the sound still clips.
- **Your knob, remembered.** Save a favourite position of your device's tone controls and find your way back to it.
- **English, Português, Español.** Language and light or dark theme follow Windows, or your choice in the menu.
- **Private.** No account and no telemetry. Your measurements never leave your computer.

## Getting started

You need Windows 10 or 11 (64-bit), [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) and the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Download `AutoEqApo.exe` from the [latest release](https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest) and run it. There is no installer.
2. The first time, click **Set up**. It adds the line `Include: autoeq-ui.txt` to Equalizer APO's `config.txt`.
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

**Hearing limits.** A quiet tone glides from 100 Hz down to 20 Hz and back, then from 4 kHz up to 20 kHz and back. Each limit is the geometric mean of the two answers, which cancels the delay of your click. Answers too far apart are asked again.

## Building

With the .NET 10 SDK:

```powershell
dotnet publish AutoEqApo\AutoEqApo.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Credits

Equalization profiles, headphone measurements and target curves come from the [AutoEQ](https://github.com/jaakkopasanen/AutoEq) project by Jaakko Pasanen and from the measurement sources credited in each profile. Equalization is applied by [Equalizer APO](https://sourceforge.net/projects/equalizerapo/), by Jonas Thedering.

## License

[MIT](LICENSE)
