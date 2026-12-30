# AutoEqApo manual

[Português](manual.pt-BR.md) · [Project page](../README.md)

AutoEqApo equalizes your headphones on Windows. You pick your headphone, the app applies the equalization through [Equalizer APO](https://sourceforge.net/projects/equalizerapo/), and a chart shows what you hear against the curve you want to reach. With a cable, it also measures your DAC or amplifier and takes its effect into account.

The interface speaks English, Portuguese and Spanish. This manual uses the English names.

<p align="center"><img src="en/app-dark-2.png" alt="The AutoEqApo window: headphones and equalizations on the left, chart on the right" width="80%"></p>

The screenshots use a made-up device called "My DAC".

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
19. [Your hearing limits](#19-your-hearing-limits)

## 1. Install

You need:

- Windows 10 or 11, 64-bit
- [Equalizer APO](https://sourceforge.net/projects/equalizerapo/). While installing it, tick the device your headphone is plugged into
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)

Download `AutoEqApo.exe` from the [latest release](https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest) and put it in any folder. There is no installer.

The executable is not code-signed, so Windows may warn you the first time. Click **More info → Run anyway**.

> If you use Peace or another Equalizer APO interface, turn its equalization off. The two would add up.

## 2. First steps

1. Open the app. If a notice appears at the top, click **Set up**. It adds one line to Equalizer APO's `config.txt`, once. Windows may ask for administrator permission.
2. Type the brand or model of your headphone and click it.
3. That is it: the recommended equalization is already playing.

Measuring the DAC is optional. Without it, the app assumes the device does not change the sound.

## 3. The window

- **Menu** (the three lines at the top left): theme, language and [your hearing limits](#19-your-hearing-limits).
- **Headphones**: your headphones, their equalizations and the resulting chart.
- **DAC / AMP**: the devices you have measured.
- **Round button**: turns the equalization on and off. The light next to it shows the state.

Only the height of the window can be changed.

<p align="center"><img src="en/menu-2.png" alt="Menu open with the theme, language and hearing options" width="70%"></p>

**Theme** and **Language** start on **Automatic**, which follows Windows: the theme changes on the fly, and the language is English unless Windows is in Portuguese or Spanish. Pick another option to override it. It applies at once and is remembered.

## 4. Choosing a headphone and an equalization

Click **Add**, or press `Ctrl+F`, to search more than 4,000 AutoEQ models.

<p align="center"><img src="en/search-2.png" alt="Search with the text zero red and the headphone found" width="70%"></p>

- Search accepts nicknames, missing spaces and typos: `hd600`, `he400 se` and `senheiser` all find what you mean.
- With nothing typed, it lists the brands.
- A headphone starts with the measurement AutoEQ recommends. If none is recommended, the app shows the options.
- Clicking another headphone in your list switches at once, even offline.
- Choosing a headphone or an equalization also turns the equalization on if it was off.
- To remove a headphone, hover over it and click **✕**. The one in use cannot be removed.

**Equalization** lists the options for the headphone in use:

- **Automatic**: computed by the app for the target you chose. See [section 7](#7-automatic-equalization).
- **The others**: ready-made AutoEQ profiles, named after who measured the headphone (oratory1990, crinacle, Rtings...). They differ because each person measured another unit, on other equipment.

Some headphones have separate versions in the catalogue, for example with other pads, noise cancelling or an adapter. Pick the one that matches how you use yours.

## 5. Reading the chart

The chart runs from bass on the left to treble on the right. Higher means louder.

| On the chart | Meaning |
|---|---|
| Thick line | what is playing now: **predicted** by calculation or **measured** with the cable |
| Grey area | your headphone on your device, with no adjustment in the app or on the device |
| Dashed line | the target |

The distance between the thick line and the grey area is what the equalization and the device's controls are adding or removing. The device's controls only show up when measured.

The closer the thick line is to the dashed one, the closer you are to the target.

The ranges below the chart connect the drawing to what you hear:

| Range | Frequencies | What you notice |
|---|---|---|
| sub-bass | 20 to 40 Hz | rumble, depth |
| impact | 40 to 100 Hz | the kick of the drum |
| body | 100 to 300 Hz | the body of the bass; too much sounds muffled |
| mids | 300 Hz to 1.3 kHz | the foundation of voices and instruments |
| clarity | 1.3 to 4 kHz | vocal presence; too little sounds distant |
| treble | 4 to 10 kHz | cymbals and "s" sounds; too much is tiring |
| air | above 10 kHz | sense of space |

The **ends** are not worth worrying about: below 30 Hz is barely audible, and above 10 kHz headphone measurements are unreliable. That is why **air** never gets a number. In the DAC / AMP tab these ends are shaded. To fade the chart by your own hearing, see [section 19](#19-your-hearing-limits).

The text under the chart says where the curve comes from:

- **Predicted on *(your device)***: computed with the measurement of your device.
- **Predicted, not including the DAC**: no device measured yet.
- **Predicted. This target asks for more than the maximum boost**: Automatic has reached its boost limit.
- **Measuring live**: the real sound, through the cable.
- **Measured today at...** or **Measured on...**: the last measurement with the cable, kept on the chart. See [section 11](#11-checking-with-the-cable).

## 6. Target curve

The target is the sound you want to reach. Click its name above the chart to change it.

<p align="center"><img src="en/targets-2.png" alt="List of target curves open over the chart" width="70%"></p>

- The choice is yours and applies to every headphone. The app only suggests Harman over-ear 2018 at first.
- **Harman** targets were preferred by most listeners in studies, with raised bass. Use **over-ear** for headphones that cover the ear and **in-ear** for earphones.
- **no bass boost**: the same curve without the bass boost.
- **Diffuse field** and **Flat** are more technical references.
- **See all** shows everything else AutoEQ publishes. The last group was made for other measurement equipment and may sound off with Automatic.

With a ready-made AutoEQ profile, changing the target only changes the comparison. With **Automatic**, it changes the sound.

## 7. Automatic equalization

The first option in the list. The app computes up to ten filters that take your headphone, playing on your device, to the target:

> filters = target − headphone − device

It redoes them whenever you change the target, the headphone or the device.

- Boost is limited to 12 dB in the bass and 8 dB elsewhere.
- Above 8 kHz it follows only the general trend, without chasing each peak.
- The overall volume is lowered as much as needed to keep the boost from clipping, so the sound gets quieter. Make up for it with your device's volume.
- It uses the **saved** measurement of the device. If you later raise the bass with a knob on it, that extra bass is kept. To have it compensated instead, use **Measure again**.

## 8. Comparing with and without equalization

With the equalization on, press the space bar in the Headphones tab. Press it again to go back. The thick line shows which one is playing.

Both play at the same perceived volume, so the louder one does not seem better just for being louder. It is an estimate: the exact match varies slightly with the music.

When you close the window or go to the DAC / AMP tab, the equalized sound comes back by itself.

## 9. Power button and status light

The round button turns the equalization off completely. The screen dims, leaving the headphone's original sound and the target. The curve glides to the target when you turn it on and away from it when you turn it off; the sound itself changes at once. If animation effects are off in Windows, the chart also changes at once. The lists light up under the mouse.

<p align="center"><img src="en/off-2.png" alt="Equalization off: only the original curve and the target stand out" width="70%"></p>

Turning it off and comparing with the space bar are different: off is the plain Windows sound at its original volume; the space bar plays the same sound with the volume matched for comparison.

| Light | Meaning |
|---|---|
| Green | equalization on |
| Clear | off |
| Red | the sound is clipping |

<p align="center"><img src="en/clipping-2.png" alt="Red light with the clipping warning" width="70%"></p>

Red stays on for 5 seconds, because a clipped peak is very short. If it shows up often, lower the volume in your music player.

The light follows what Windows sends to the device. It cannot see distortion that is already in the recording, or that happens in the device or the headphone. When the equalization in use does not lower the volume, reaching the maximum is normal and does not turn the light red.

## 10. Measuring your DAC or amplifier

This shows whether the device changes the sound, and includes that in the result. You need:

- a stereo 3.5 mm cable, male on both ends;
- a PC with a **line input**, usually the blue jack. A microphone input will not do.

> **Take your headphones off before you start.** A hiss plays during the measurement.

1. Open **DAC / AMP** and click **Measure my device**.
2. Choose the device and the PC input. Click **Continue**.
3. **The PC first**: connect the green output to the blue input and click **Start**. The app measures your sound card so it can subtract its effect. This is done once per input. You can skip it with **Skip**, but the result will include the effect of the card.
4. **Then the device**: move the cable to its headphone output, set the volume halfway and any bass and treble controls to neutral. Click **Start**.

A measurement is only kept once the curve has been still for 2 seconds. The equalization is switched off while measuring and comes back afterwards. Until the cable is found, the signal is almost inaudible.

In the **DAC / AMP** tab, a straight line means the device does not change the sound.

<p align="center"><img src="en/device.png" alt="DAC / AMP tab measuring a device with boosted bass live" width="70%"></p>

## 11. Checking with the cable

Once the device is measured, **Check with cable**, in the Headphones tab, replaces the prediction with the sound that really comes out. Connect the device's headphone output to the PC's line input before clicking.

<p align="center"><img src="en/measuring-2.png" alt="Live measurement over the headphone's grey area, with a number for each range" width="70%"></p>

- The thick line becomes **measured**, over the grey area of the headphone with no adjustment.
- Each range shows its average difference: **+2 dB** is above the target, **−2 dB** is below, and **on target** means the difference is too small to matter.
- Switch equalizations or turn the device's controls and see the effect right away.

The numbers are a ruler, not a grade. If you like more bass than the target, that is fine.

Click **Stop** when done. Measuring also stops when you switch tabs or close the window.

The measured line stays on the chart, with its date.

<p align="center"><img src="en/measured.png" alt="The chart after measuring: the measured line stays, with the time under it" width="70%"></p>

- The app keeps one measurement with the equalization on and one with it off, for each headphone and device.
- If the filters change, the chart goes back to the prediction until you measure again.
- It does not know when you turn a knob on the device. After doing that, measure again.
- With a splitter, the headphone and the cable can stay plugged in together. The headphone may slightly change what the device puts out, and the measurement includes that.

The headphone takes no part in this measurement: the app measures the device and adds the headphone's published curve. An adapter that acts on the headphone, such as an impedance adapter, will not show up.

## 12. Saving a device setting

For devices with bass and treble controls. The app cannot turn the knob for you, but it remembers the effect of that position. Useful if you prefer the device's own controls to an equalizer.

**Save**

1. Turn the equalization off and set the controls the way you like.
2. In the **DAC / AMP** tab, click **Measure live**.
3. When the curve appears, click **Save setting**.

**Return to it**

1. Under **Compare with**, choose **My setting**.
2. Click **Measure live**.
3. Turn the control until the ranges read **on target**.

Each device keeps one setting.

## 13. Several devices and backup

In **DAC / AMP**, **Add** measures another device. The selected one is used in the Headphones tab. You can measure the same device more than once, for example with different settings.

<p align="center"><img src="en/device-options.png" alt="Options menu of a device" width="70%"></p>

The **Options** menu has:

- **Rename**
- **Measure again**: replaces the measurement and keeps the name and the saved setting
- **Delete**: the measurement of the PC sound card is kept
- **Export measurements**: saves the PC sound card and all devices to a file
- **Import measurements**: merges such a file into what you already have

The app also keeps dated copies by itself before replacing, deleting or importing measurements.

## 14. Tray icon

Closing the window does not close the app: it stays near the clock. Click the icon to open the window. Right-click for:

- **Equalization on**: turns it on or off
- **Open**
- **Start with Windows**: opens only the icon
- **Exit**

The icon is blue with the equalization on and grey with it off. After you exit, the last equalization stays active, because Equalizer APO is what applies it. To be without it, turn it off before exiting.

## 15. Keyboard shortcuts

| Key | Action |
|---|---|
| `Space` | switches between with and without equalization, in the Headphones tab; answers in the hearing test |
| `Ctrl+F` | search for a headphone |
| `Enter` in the search | picks the first result |
| `Esc` | goes back or closes the open list |
| Arrows and `Enter` | move through the lists and choose |
| `Delete` | removes the selected headphone or deletes the selected device |

## 16. Troubleshooting

**I changed the equalization and the sound did not change.**
Check that the light is green. Then open Equalizer APO's *Configurator* (or *Device Selector*) and make sure the device your headphone is plugged into is ticked; a restart may be needed. Programs playing in exclusive mode or through ASIO bypass Equalizer APO.

**"EqualizerAPO is not installed on this computer."**
Install Equalizer APO and open the app again.

**"EqualizerAPO is not reading this app yet."**
Click **Set up** and accept the Windows prompt.

**The sound got quieter.**
This is normal: the app lowers the overall volume so the boost does not clip. Turn up your device.

**The sound is exaggerated.**
Check whether Peace, the manufacturer's software or the device's bass control are also on. The effects add up.

**"No signal. Check the cable and the volume."**
Check that the cable is stereo, that it is in the **line** input, and that the device's volume is around halfway.

**"The signal is too loud."** Lower the device's volume.

**"Only one channel arrived."** Push the plug all the way in. Mono cables and headset adapters cause this.

**"Measuring with noise."** Pause other sounds on the PC or raise the device's volume a little.

## 17. Limits: what the app cannot know

- **Your own headphone.** The curves are published measurements of another unit. The result is a prediction, not a measurement at your ear.
- **Fit.** Position, pads, ear tips and ear shape change the sound, mostly in the bass and above 8 kHz.
- **Distortion, noise, power and output impedance.** The app only measures the balance between frequencies.
- **The PC sound card with perfect accuracy.** Its measurement joins output and input, so any deviation of the output is subtracted too.

## 18. Your data, updating and removing

Everything stays on your computer, in `%LOCALAPPDATA%\AutoEqApo`: your headphones, your hearing limits, the downloaded curves, the measurements (`aparelhos.json`) and the copies (`backup` folder). The app does not send your measurements or choices anywhere. It uses the internet only to download AutoEQ's lists, profiles and curves from GitHub, and what has been downloaded works offline.

In Equalizer APO it writes only to `config\autoeq-ui.txt`, besides the single line added by **Set up**.

**Update**: click **Exit** on the tray icon and replace `AutoEqApo.exe` with the new one. Your data stays.

**Remove**:

1. On the tray icon, untick **Start with Windows** and click **Exit**.
2. Delete the line `Include: autoeq-ui.txt` from Equalizer APO's `config.txt`, and the file `autoeq-ui.txt`.
3. Delete `AutoEqApo.exe` and, if you do not want to keep the measurements, the folder `%LOCALAPPDATA%\AutoEqApo`.

## 19. Your hearing limits

Hearing is weaker at both ends of the chart, and in the treble it narrows with age. This test finds where your hearing starts and ends, so you can see whether a boost goes to a region you do not hear.

> **Do not raise the volume during the test.** A sound you cannot hear may still be loud.

1. Put your headphones on, set the volume you use for music and pause other sounds. Leave the equalization and the device's controls as you normally use them.
2. Open the menu and click **My limits**, then **Start**.
3. A tone gets lower and lower. Click **I stopped hearing it** when it disappears. It then comes back: click **I hear it again**.
4. The same happens in the treble. It takes about a minute. The space bar answers too.

<p align="center"><img src="en/hearing.png" alt="The hearing test asking for a click when the tone disappears" width="70%"></p>

If the two answers are too far apart, the app repeats that part. **Stop** or `Esc` ends the test without saving.

The chart in the Headphones tab then fades what is outside your limits. While measuring, the number of each range counts only the part you hear, and a range entirely outside gets no number.

<p align="center"><img src="en/limits.png" alt="The chart faded below 27 Hz and above 15 kHz" width="70%"></p>

- If the thick line is well above the grey area in the faded part, that boost goes to a region you do not hear.
- The result depends on the headphone and the volume. The app keeps only one, so repeat the test when you change either.
- The limits only change the chart, never the sound.
- **Forget my limits** brings the whole chart back.
- This is a guide for the chart, not a medical hearing test.
