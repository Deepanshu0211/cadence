<p align="center">
  <img src="docs/icon.png" width="112" alt="Cadence icon">
</p>

<h1 align="center">Cadence</h1>

<p align="center">
  <b>Learn to type with all ten fingers — from never-touched-a-home-row to 80 wpm.</b><br>
  A free, offline typing tutor for Windows with a real 59-lesson course, a typing test, and a level ladder that never ends.
</p>

<p align="center">
  <a href="../../releases/latest"><img src="https://img.shields.io/github/v/release/Deepanshu0211/cadence?label=download&style=for-the-badge&color=FF9F0A" alt="Download"></a>
  <a href="../../releases"><img src="https://img.shields.io/github/downloads/Deepanshu0211/cadence/total?style=for-the-badge&color=1C1C1E" alt="Downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-1C1C1E?style=for-the-badge" alt="MIT license"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-1C1C1E?style=for-the-badge" alt="Windows 10 and 11">
</p>

<p align="center">
  <img src="docs/hero.gif" width="760" alt="All 59 lessons and their 177 stars filling in, then the app typing a home-row drill">
</p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9NW8N0JCQSDP?mode=direct"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200" alt="Get it from Microsoft"></a>
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Or download Cadence-Setup.exe</b></a> &nbsp;·&nbsp;
  <a href="#features">Features</a> &nbsp;·&nbsp;
  <a href="#build-from-source">Build</a>
</p>

<p align="center"><sub>No account · No ads · No tracking · Works offline · If Cadence helps you, a ⭐ helps other people find it.</sub></p>

<p align="center">
  <img src="docs/lesson-intro.png" width="760" alt="A lesson intro with the keyboard and two hands showing which finger to use">
</p>

## Why

**Who it's for:** anyone who still looks at the keyboard or types with a few fingers, students learning to type for the first time, and developers who want to stop hunting for `{` and `;`.

Most typing sites assume you already touch-type and just want to get faster. Cadence is for people who don't:
it starts with how to sit and where your fingers rest, and walks you, key by key, all the way to mastery.
No account, no ads, no internet connection. Your progress lives on your machine.

## Features

### The course — zero to master
- **59 lessons in 11 units:** home row → top row → bottom row → real words → capitals → punctuation → numbers → symbols → speed → mastery.
- **Every lesson explains before it drills:** which keys are new, which finger owns each one, and the goal to hit.
- **Two drawn hands light up the finger to use** for every key, including which Shift to hold for capitals.
- **1–3 stars per lesson.** Pass to unlock the next one, and earn a title for every finished unit.
- **A final exam:** 80 wpm at 97% accuracy on real passages.

<p align="center">
  <img src="docs/course.png" width="760" alt="The course map with units, lessons and stars">
</p>

### Practice, test, and keep climbing
- **Type:** a clean typing test with time, words, prose and zen modes, plus punctuation and numbers options.
- **Practice:** adaptive drills that find your slowest, most error-prone keys and work on them.
- **Endless:** level after level, each a bit faster and more precise. There is no last level.
- **Progress:** XP and ranks, streaks, a daily goal ring, an activity calendar, a speed history chart, a per-key heatmap, personal bests and 23 achievements.

<p align="center">
  <img src="docs/drill.png" width="760" alt="A lesson drill with the next key and finger highlighted">
</p>

### Made with care
- **Seven keyboard sound packs** (Creamy, Thock, Clicky, Typewriter, Bubble, Whisper, Off), all synthesized live, with low-latency audio.
- **Six themes, eleven accent colours,** a smooth caret, focus mode and a command palette (`Esc` / `Ctrl + K`).
- **A custom installer and uninstaller:** no admin rights, no .NET to install first, and your progress survives updates.

<p align="center">
  <img src="docs/installer.png" width="380" alt="The Cadence installer">
  <img src="docs/uninstaller.png" width="380" alt="The Cadence uninstaller">
</p>

## Install

**Easiest:** get it from the [Microsoft Store](https://apps.microsoft.com/detail/9NW8N0JCQSDP?mode=direct). It installs in one click, updates itself, and shows no SmartScreen warning.

**Or use the installer:**

1. Download **`Cadence-Setup.exe`** from the [latest release](../../releases/latest).
2. Run it and press **Install**. It installs for your user only, so no admin prompt appears.
3. To uninstall, use **Start → Cadence → Uninstall Cadence**, or Windows **Settings → Apps → Installed apps**.

Windows SmartScreen may warn you because the installer isn't code-signed yet. Choose **More info → Run anyway**.

Silent options for scripts: `Cadence-Setup.exe --quiet [--dir <folder>] [--no-desktop] [--no-start-menu]` and `Cadence.exe --uninstall --quiet [--delete-data]`.

## Keyboard shortcuts

| Key | Action |
|---|---|
| `Tab` | Restart |
| `Shift + Tab` | Repeat the same text |
| `Enter` | Start a lesson / next lesson / next test |
| `Esc` or `Ctrl + K` | Command palette (themes, sounds, modes, pages) |
| `Ctrl + Backspace` | Delete the whole word |

## Build from source

Requires Windows and the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```powershell
git clone https://github.com/Deepanshu0211/cadence.git
cd cadence
dotnet run
```

To build the installer (one self-contained file):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
Copy-Item dist\Cadence.exe dist\Cadence-Setup.exe
```

The same executable acts as the installer when its file name contains `setup`, and as the uninstaller with `--uninstall`.

## Where your data lives

`%AppData%\Cadence\profile.json`. You can export it any time from **Settings → Data**.

## Roadmap

- Linux (Ubuntu) and macOS builds through a port to Avalonia
- More keyboard layouts (Dvorak, Colemak, QWERTZ, AZERTY)
- Custom texts and lesson packs

Ideas and bug reports are very welcome. Open an issue.

## License

[MIT](LICENSE)
