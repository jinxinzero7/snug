# Snug

A quiet place for the things you write down.

Snug is a desktop app for notes and tasks that never asks you to organize anything. No projects, no folders, no priorities, no tags you have to invent before you're allowed to start typing. You write something down, and later you find it by searching — the way you'd use a paper notebook, if paper had a search field.

> **Status: early days, but it runs.** Capture, search, editing and storage all work. Several things described under [Not built yet](#not-built-yet) are still missing. Windows only for now.

## Download

Grab `Snug.exe` from the [latest release](https://github.com/jinxinzero7/snug/releases/latest) and run it. Nothing to install, no runtime to download — it's one self-contained file. Snug lives in the tray; press **Ctrl+Shift+N** anywhere to write something down.

Windows will most likely warn you that it doesn't recognize the publisher. That's SmartScreen reacting to an unsigned binary from a small project, and it will keep doing that until the app has been downloaded enough times or the certificate is paid for. Choose *More info → Run anyway*, or build it yourself from source below.

## Why

Most todo apps make you serve the system. Pick a project. Set a priority. Learn a dozen shortcuts. Decide, before you've even finished the thought, where it belongs.

Snug is built on one rule:

**Writing is instant. Organizing is optional. Finding is search, not navigation.**

If a feature would make you stop and decide something while you're trying to get a thought out of your head, it doesn't go in.

## How it works

**One field does everything.** Start typing and the list filters as you go. Press Enter and what you typed becomes a new entry. There is no separate "search" box and "add" button — it's the same field.

**Notes and tasks are the same thing.** A task is just a note you can finish. Every entry has a "done" circle that stays out of the way until you reach for it. Never click it, and the entry is simply a note.

**Three keys, total.** A global shortcut to summon the quick-capture bar, Enter to save, Esc to dismiss. Everything else is a click.

**The bar is a carousel.** Your recent entries are there before you type anything, so you can just glance at them. The selected one is simply the biggest — there's no highlight bar to read. The wheel and the arrow keys scroll; the mouse only picks. Rest on an entry for half a second and it opens up in full, without taking you out of the bar.

**It disappears the moment you're done.** The capture bar is not a window you manage. Write, press Enter, and it's gone.

## Not built yet

These are designed and intended, but not in the app you can download today:

- **Tags.** You can type `#home` and search for it, but it's still just text — no highlighting, nothing to click.
- **Dates in plain words.** "call the bank tomorrow" is not yet recognized as a date.
- **Archive.** There's no way to remove an entry yet, which also means nothing can be lost yet.
- **Settings.** The accent color, the theme and the global shortcut are all fixed for now.
- **Translations.** English only.
- **macOS and Linux builds.** The code is cross-platform apart from the global shortcut; the builds aren't made yet.

## Your data

Everything lives in a single JSON file on your machine — `%APPDATA%\Snug\entries.json` on Windows. No account, no sign-up, no sync, no telemetry, no server. You can open the file in any text editor, back it up, or copy it to another computer. It's yours, and it's plain text.

## What Snug deliberately doesn't have

Projects, sub-tasks, priorities, recurring tasks, reminders that nag, collaboration, streaks, productivity charts, onboarding tours, and subscriptions.

This list is not an apology. It's the design.

## Appearance

Warm neutral palette in both light and dark themes — cream instead of white, warm charcoal instead of grey; it follows whichever one your system is set to. The accent color will eventually be yours to pick, from presets or a custom color, and it will change instantly. If your color would be hard to read, Snug will say so and then respect your choice anyway.

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/jinxinzero7/snug.git
cd snug
dotnet run
```

To produce the same single file that's in the releases:

```bash
dotnet publish -c Release -r win-x64 --self-contained \
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish
```

## Built with

C# and .NET 10, [Avalonia UI](https://avaloniaui.net/) for the interface, MVVM via CommunityToolkit.Mvvm. Windows first; macOS and Linux come from the same codebase.

## Language

The interface is in English, with translations added as plain files — no code changes needed to add a language. Contributions welcome, especially from native speakers.

## License

MIT — see [LICENSE](LICENSE).
