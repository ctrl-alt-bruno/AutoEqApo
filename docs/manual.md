# AutoEqApo manual

[Português](manual.pt-BR.md) · [Project page](../README.md)

AutoEqApo equalizes your headphones on Windows. You pick your headphone, the app applies the equalization through [Equalizer APO](https://sourceforge.net/projects/equalizerapo/), and a chart shows what you hear against the curve you want to reach. With a cable, it also measures your DAC or amplifier and takes its effect into account.

The interface is in Brazilian Portuguese. This manual gives each on-screen name in **bold**, with its meaning.

<p align="center"><img src="screenshot.png" alt="The AutoEqApo window: headphones and equalizations on the left, chart on the right" width="80%"></p>

The screenshots use a made-up device called "Meu DAC" (My DAC).

**Contents**

1. [Install](#1-install)
2. [First steps](#2-first-steps)
3. [The window](#3-the-window)
4. [Choosing a headphone and an equalization](#4-choosing-a-headphone-and-an-equalization)
5. [Reading the chart](#5-reading-the-chart)
6. [Target curve](#6-target-curve)
7. [Automatic equalization](#7-automatic-equalization)
8. [Comparing with and without equalization](#8-comparing-with-and-without-equalization)
9. [Power button and status light](#9-power-button-and-status-light)
10. [Measuring your DAC or amplifier](#10-measuring-your-dac-or-amplifier)
11. [Checking with the cable](#11-checking-with-the-cable)
12. [Saving a device setting](#12-saving-a-device-setting)
13. [Several devices and backup](#13-several-devices-and-backup)
14. [Tray icon](#14-tray-icon)
15. [Keyboard shortcuts](#15-keyboard-shortcuts)
16. [Troubleshooting](#16-troubleshooting)
17. [Limits: what the app cannot know](#17-limits-what-the-app-cannot-know)
18. [Your data, updating and removing](#18-your-data-updating-and-removing)

## 1. Install

You need:

- Windows 10 or 11, 64-bit
- [Equalizer APO](https://sourceforge.net/projects/equalizerapo/). While installing it, tick the device your headphone is plugged into
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)

Download `AutoEqApo.exe` from the [latest release](https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest) and put it in any folder. There is no installer.

The executable is not code-signed, so Windows may warn you the first time. Click **More info → Run anyway**.

> If you use Peace or another Equalizer APO interface, turn its equalization off. The two would add up.

## 2. First steps

1. Open the app. If a notice appears at the top, click **Configurar** (Set up). It adds one line to Equalizer APO's `config.txt`, once. Windows may ask for administrator permission.
2. Type the brand or model of your headphone and click it.
3. That is it: the recommended equalization is already playing.

Measuring the DAC is optional. Without it, the app assumes the device does not change the sound.

## 3. The window

- **Fones** (Headphones): your headphones, their equalizations and the resulting chart.
- **DAC / AMP**: the devices you have measured.
- **Round button**: turns the equalization on and off. The light next to it shows the state.

Only the height of the window can be changed. It follows the Windows light or dark theme on the fly.

## 4. Choosing a headphone and an equalization

Click **Adicionar** (Add), or press `Ctrl+F`, to search more than 4,000 AutoEQ models.

<p align="center"><img src="manual/search.png" alt="Search with the text zero red and the headphone found" width="70%"></p>

- Search accepts nicknames, missing spaces and typos: `hd600`, `he400 se` and `senheiser` all find what you mean.
- With nothing typed, it lists the brands.
- A headphone starts with the measurement AutoEQ recommends. If none is recommended, the app shows the options.
- Clicking another headphone in your list switches at once, even offline.
- Choosing a headphone or an equalization also turns the equalization on if it was off.
- To remove a headphone, hover over it and click **✕**. The one in use cannot be removed.

**Equalização** lists the options for the headphone in use:

- **Automática** (Automatic): computed by the app for the target you chose. See [section 7](#7-automatic-equalization).
- **The others**: ready-made AutoEQ profiles, named after who measured the headphone (oratory1990, crinacle, Rtings...). They differ because each person measured another unit, on other equipment.

Some headphones have separate versions in the catalogue, for example with other pads, noise cancelling or an adapter. Pick the one that matches how you use yours.

## 5. Reading the chart

The chart runs from bass on the left to treble on the right. Higher means louder.

| Line | Meaning |
|---|---|
| Thick | what you are hearing |
| Thin | the alternative: with or without equalization |
| Dashed | the target (**alvo**) |

The closer the thick line is to the dashed one, the closer you are to the target.

The ranges below the chart connect the drawing to what you hear:

| Range | Frequencies | What you notice |
|---|---|---|
| **subgrave** (sub-bass) | 20 to 40 Hz | rumble, depth |
| **impacto** (impact) | 40 to 100 Hz | the kick of the drum |
| **corpo** (body) | 100 to 300 Hz | the body of the bass; too much sounds muffled |
| **médios** (mids) | 300 Hz to 1.3 kHz | the foundation of voices and instruments |
| **clareza** (clarity) | 1.3 to 4 kHz | vocal presence; too little sounds distant |
| **brilho** (treble) | 4 to 10 kHz | cymbals and "s" sounds; too much is tiring |
| **ar** (air) | above 10 kHz | sense of space |

The **shaded ends** are not worth worrying about: below 30 Hz is barely audible, and above 10 kHz headphone measurements are unreliable.

The text under the chart says where the curve comes from:

- **Previsto no *(your device)***: computed with the measurement of your device.
- **Previsto, sem contar o DAC**: no device measured yet.
- **Previsto. Este alvo pede mais que o reforço máximo**: Automatic has reached its boost limit.
- **Medindo ao vivo**: the real sound, through the cable.

## 6. Target curve

The target is the sound you want to reach. Click its name above the chart to change it.

<p align="center"><img src="manual/targets.png" alt="List of target curves open over the chart" width="70%"></p>

- The choice is yours and applies to every headphone. The app only suggests Harman over-ear 2018 at first.
- **Harman** targets were preferred by most listeners in studies, with raised bass. Use **over-ear** for headphones that cover the ear and **in-ear** for earphones.
- **sem reforço de grave**: the same curve without the bass boost.
- **Campo difuso** (diffuse field) and **Plano** (flat) are more technical references.
- **Ver todos** (See all) shows everything else AutoEQ publishes. The last group was made for other measurement equipment and may sound off with Automatic.

With a ready-made AutoEQ profile, changing the target only changes the comparison. With **Automática**, it changes the sound.

## 7. Automatic equalization

The first option in the list. The app computes up to ten filters that take your headphone, playing on your device, to the target:

> filters = target − headphone − device

It redoes them whenever you change the target, the headphone or the device.

- Boost is limited to 12 dB in the bass and 8 dB elsewhere.
- Above 8 kHz it follows only the general trend, without chasing each peak.
- The overall volume is lowered as much as needed to keep the boost from clipping, so the sound gets quieter. Make up for it with your device's volume.
- It uses the **saved** measurement of the device. If you later raise the bass with a knob on it, that extra bass is kept. To have it compensated instead, use **Medir de novo** (Measure again).

## 8. Comparing with and without equalization

Click the thin line in the chart, or **sem equalização** (without equalization) in the legend. The space bar also switches.

<p align="center"><img src="manual/compare.png" alt="The sound without equalization as a thick line and the equalized one as a thin line" width="70%"></p>

Both play at the same perceived volume, so the louder one does not seem better just for being louder. It is an estimate: the exact match varies slightly with the music.

When you close the window or go to the DAC / AMP tab, the equalized sound comes back by itself.

## 9. Power button and status light

The round button turns the equalization off completely. The screen dims, leaving the headphone's original sound and the target. The lists light up under the mouse.

<p align="center"><img src="manual/off.png" alt="Equalization off: only the original curve and the target stand out" width="70%"></p>

"Off" and "without equalization" are different: off is the plain Windows sound at its original volume; without equalization is the same sound with the volume matched for comparison.

| Light | Meaning |
|---|---|
| Green | equalization on |
| Clear | off |
| Red | the sound is clipping (**O som está clipando**) |

<p align="center"><img src="manual/clipping.png" alt="Red light with the clipping warning" width="70%"></p>

Red stays on for 5 seconds, because a clipped peak is very short. If it shows up often, lower the volume in your music player.

The light follows what Windows sends to the device. It cannot see distortion that is already in the recording, or that happens in the device or the headphone. When the equalization in use does not lower the volume, reaching the maximum is normal and does not turn the light red.

## 10. Measuring your DAC or amplifier

This shows whether the device changes the sound, and includes that in the result. You need:

- a stereo 3.5 mm cable, male on both ends;
- a PC with a **line input**, usually the blue jack. A microphone input will not do.

> **Take your headphones off before you start.** A hiss plays during the measurement.

1. Open **DAC / AMP** and click **Medir meu aparelho** (Measure my device).
2. Choose the device and the PC input. Click **Continuar** (Continue).
3. **The PC first**: connect the green output to the blue input and click **Começar** (Start). The app measures your sound card so it can subtract its effect. This is done once per input. You can skip it with **Pular**, but the result will include the effect of the card.
4. **Then the device**: move the cable to its headphone output, set the volume halfway and any bass and treble controls to neutral. Click **Começar**.

A measurement is only kept once the curve has been still for 2 seconds. The equalization is switched off while measuring and comes back afterwards. Until the cable is found, the signal is almost inaudible.

In the **DAC / AMP** tab, a straight line means the device does not change the sound.

<p align="center"><img src="manual/device.png" alt="DAC / AMP tab measuring a device with boosted bass live" width="70%"></p>

## 11. Checking with the cable

Once the device is measured, **Conferir com o cabo** (Check with the cable), in the Fones tab, replaces the prediction with the sound that really comes out. Connect the device's headphone output to the PC's line input before clicking.

<p align="center"><img src="manual/measuring.png" alt="Live measurement with the distance to the target filled in and a number for each range" width="70%"></p>

- The area between your curve and the target is filled in.
- Each range shows its average difference: **+2 dB** is above the target, **−2 dB** is below, and **no alvo** (on target) means the difference is too small to matter.
- Switch equalizations or turn the device's controls and see the effect right away.

The numbers are a ruler, not a grade. If you like more bass than the target, that is fine.

Click **Parar** (Stop) when done. Measuring also stops when you switch tabs or close the window.

The headphone takes no part in this measurement: the app measures the device and adds the headphone's published curve. An adapter that acts on the headphone, such as an impedance adapter, will not show up.

## 12. Saving a device setting

For devices with bass and treble controls. The app cannot turn the knob for you, but it remembers the effect of that position. Useful if you prefer the device's own controls to an equalizer.

**Save**

1. Turn the equalization off and set the controls the way you like.
2. In the **DAC / AMP** tab, click **Medir ao vivo** (Measure live).
3. When the curve appears, click **Salvar ajuste** (Save setting).

**Return to it**

1. Under **Comparar com** (Compare with), choose **Meu ajuste** (My setting).
2. Click **Medir ao vivo**.
3. Turn the control until the ranges read **no alvo**.

Each device keeps one setting.

## 13. Several devices and backup

In **DAC / AMP**, **Adicionar** measures another device. The selected one is used in the Fones tab. You can measure the same device more than once, for example with different settings.

<p align="center"><img src="manual/device-options.png" alt="Options menu of a device" width="70%"></p>

The **Opções** (Options) menu has:

- **Renomear**: rename
- **Medir de novo**: measure again, keeping the name and the saved setting
- **Apagar**: delete; the measurement of the PC sound card is kept
- **Exportar medições**: save the PC sound card and all devices to a file
- **Importar medições**: merge such a file into what you already have

The app also keeps dated copies by itself before replacing, deleting or importing measurements.

## 14. Tray icon

Closing the window does not close the app: it stays near the clock. Click the icon to open the window. Right-click for:

- **Equalização ligada**: equalization on or off
- **Abrir**: open
- **Iniciar com o Windows**: start with Windows, showing only the icon
- **Sair**: exit

The icon is blue with the equalization on and grey with it off. After you exit, the last equalization stays active, because Equalizer APO is what applies it. To be without it, turn it off before exiting.

## 15. Keyboard shortcuts

| Key | Action |
|---|---|
| `Space` | switches between with and without equalization, in the Fones tab |
| `Ctrl+F` | search for a headphone |
| `Enter` in the search | picks the first result |
| `Esc` | goes back or closes the open list |
| Arrows and `Enter` | move through the lists and choose |
| `Delete` | removes the selected headphone or deletes the selected device |

## 16. Troubleshooting

**I changed the equalization and the sound did not change.**
Check that the light is green. Then open Equalizer APO's *Configurator* (or *Device Selector*) and make sure the device your headphone is plugged into is ticked; a restart may be needed. Programs playing in exclusive mode or through ASIO bypass Equalizer APO.

**"EqualizerAPO não está instalado neste computador."**
Equalizer APO is not installed. Install it and open the app again.

**"O EqualizerAPO ainda não está lendo este app."**
Equalizer APO is not reading the app's file yet. Click **Configurar** and accept the Windows prompt.

**The sound got quieter.**
This is normal: the app lowers the overall volume so the boost does not clip. Turn up your device.

**The sound is exaggerated.**
Check whether Peace, the manufacturer's software or the device's bass control are also on. The effects add up.

**"Sem sinal. Confira o cabo e o volume."**
No signal. Check that the cable is stereo, that it is in the **line** input, and that the device's volume is around halfway.

**"Sinal alto demais."** The signal is too loud. Lower the device's volume.

**"Só um canal chegou."** Only one channel arrived. Push the plug all the way in. Mono cables and headset adapters cause this.

**"Medindo com ruído."** The measurement is noisy. Pause other sounds on the PC or raise the device's volume a little.

## 17. Limits: what the app cannot know

- **Your own headphone.** The curves are published measurements of another unit. The result is a prediction, not a measurement at your ear.
- **Fit.** Position, pads, ear tips and ear shape change the sound, mostly in the bass and above 8 kHz.
- **Distortion, noise, power and output impedance.** The app only measures the balance between frequencies.
- **The PC sound card with perfect accuracy.** Its measurement joins output and input, so any deviation of the output is subtracted too.

## 18. Your data, updating and removing

Everything stays on your computer, in `%LOCALAPPDATA%\AutoEqApo`: your headphones, the downloaded curves, the measurements (`aparelhos.json`) and the copies (`backup` folder). The app does not send your measurements or choices anywhere. It uses the internet only to download AutoEQ's lists, profiles and curves from GitHub, and what has been downloaded works offline.

In Equalizer APO it writes only to `config\autoeq-ui.txt`, besides the single line added by **Configurar**.

**Update**: click **Sair** on the tray icon and replace `AutoEqApo.exe` with the new one. Your data stays.

**Remove**:

1. On the tray icon, untick **Iniciar com o Windows** and click **Sair**.
2. Delete the line `Include: autoeq-ui.txt` from Equalizer APO's `config.txt`, and the file `autoeq-ui.txt`.
3. Delete `AutoEqApo.exe` and, if you do not want to keep the measurements, the folder `%LOCALAPPDATA%\AutoEqApo`.
