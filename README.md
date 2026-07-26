# Snug

A quiet place for the things you write down.

Snug is a desktop app for notes and tasks that never asks you to organize anything. No projects, no folders, no priorities, no tags you have to invent before you're allowed to start typing. You write something down, and later you find it by searching — the way you'd use a paper notebook, if paper had a search field.

> **Status: early development.** Nothing is usable yet. Watch the repo if you want to know when the first release lands.

## Why

Most todo apps make you serve the system. Pick a project. Set a priority. Learn a dozen shortcuts. Decide, before you've even finished the thought, where it belongs.

Snug is built on one rule:

**Writing is instant. Organizing is optional. Finding is search, not navigation.**

If a feature would make you stop and decide something while you're trying to get a thought out of your head, it doesn't go in.

## How it works

**One field does everything.** Start typing and the list filters as you go. Press Enter and what you typed becomes a new entry. There is no separate "search" box and "add" button — it's the same field.

**Notes and tasks are the same thing.** A task is just a note you can finish. Every entry has a "done" circle that stays out of the way until you reach for it. Never click it, and the entry is simply a note.

**Three keys, total.** A configurable global shortcut to summon the quick-capture bar, Enter to save, Esc to dismiss. Everything else is a click.

**Tags only if you want them.** Type `#home` inside the text and it becomes a filter you can click. Don't type it, and you'll never see a tag anywhere in the interface.

**Dates in plain words.** Write "call the bank tomorrow" and Snug quietly picks up the date. No calendar popups, no date pickers.

**Nothing disappears by accident.** Removing an entry archives it. Permanent deletion only happens from the archive, on purpose.

## Your data

Everything lives in a single JSON file on your machine. No account, no sign-up, no sync, no telemetry, no server. You can open the file in any text editor, back it up, or copy it to another computer. It's yours, and it's plain text.

## What Snug deliberately doesn't have

Projects, sub-tasks, priorities, recurring tasks, reminders that nag, collaboration, streaks, productivity charts, onboarding tours, and subscriptions.

This list is not an apology. It's the design.

## Appearance

Warm neutral palette in both light and dark themes — cream instead of white, warm charcoal instead of grey. The accent color is yours to pick, from presets or a custom color, and it changes instantly. If your color would be hard to read, Snug says so and then respects your choice anyway.

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/jinxinzero7/snug.git
cd snug
dotnet run
```

## Built with

C# and .NET 10, [Avalonia UI](https://avaloniaui.net/) for the interface, MVVM via CommunityToolkit.Mvvm. Windows first; macOS and Linux come from the same codebase.

## Language

The interface is in English, with translations added as plain files — no code changes needed to add a language. Contributions welcome, especially from native speakers.

## License

MIT — see [LICENSE](LICENSE).
