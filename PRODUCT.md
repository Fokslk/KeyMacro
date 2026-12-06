<!-- impeccable:product-schema 1 -->

# Product

## Platform

adaptive

Windows 11 primary, Windows 10 22H2 best effort. Native WPF desktop app, not a web surface. The `adaptive` value is the closest schema slot for this Windows-native product; no mobile/web adaptation is planned.

## Users

Windows users who repeat the same keyboard and mouse sequences: office workers, QA/testers, support engineers, power users, and people automating small local workflows. They work on their own machine, often with several apps open, and do not want an account, cloud sync, elevation, or a scripting language to get a task done.

## Product Purpose

KeyMacro records a keyboard/mouse sequence, lets the user inspect and edit every step, assigns a global hotkey, and plays the sequence back in any application. Success is a local macro that is fast to record, understandable at a glance, safe to stop, and still there after a restart.

## Positioning

A focused local macro recorder for Windows: capture exactly what happened, show it honestly, and replay it without hiding the mechanism. It is not a launcher, a gaming cheat, a cloud automation platform, or a scripting IDE.

## Operating Context

- The app lives in the tray and is summoned with a global hotkey.
- Recording is a short, focused flow: countdown, live overlay, stop, name, review.
- Playback often runs while another application has focus; the user may need an instant panic stop.
- The macro library is small and curated, not a dashboard. Search, selection, and step-level editing matter more than charts.
- Data stays under `%APPDATA%\KeyMacro`; logs under `%LOCALAPPDATA%\KeyMacro`.
- The interface is used in both light and dark Windows themes, at 100–200% DPI, on one or several monitors.

## Capabilities and Constraints

- Record key down/up, text, mouse clicks, wheel, movement (optional), and delays.
- Play back with speed, repeat modes, start delay, and a global panic key.
- Edit a macro's name, enabled state, hotkey, speed, repeat, start delay, and steps.
- Import/export one macro or the whole library as JSON.
- Persist settings and macros atomically with backup recovery.
- Localization: Russian and English, with system-language selection; language changes apply after restart.
- Themes: light, dark, system; high-contrast support.
- No network, telemetry, accounts, admin rights, kernel input, or anti-cheat bypass.
- WPF must remain the UI framework; existing MVVM and service boundaries should be preserved.
- The app must remain usable without a mouse and with a keyboard.

## Brand Commitments

- Name: KeyMacro.
- Voice: calm, precise, technical without being cryptic; Russian and English.
- No marketing claims, no cloud, no telemetry.
- The product should feel like a native Windows tool made by a careful team, not a web dashboard in a window.

## Evidence on Hand

- `SPEC.md` defines the MVP, acceptance criteria, data model, and architecture.
- The working WPF application, its styles, and its RU/EN resources are the real content.
- There is no logo asset beyond the app icon; the interface should work with a simple typographic/geometric mark rather than inventing a mascot.
- No customer logos, testimonials, benchmarks, or pricing exist and none should be fabricated.

## Product Principles

1. Show the mechanism: timing, key names, coordinates, and state are first-class information.
2. Make the next action obvious; keep destructive actions and recording state unmistakable.
3. Stay native: familiar Windows affordances, keyboard access, real window behavior.
4. Be calm under pressure: playback can be stopped instantly and the UI never fights the user.
5. Local by default: data, recovery, and privacy are visible parts of the product's character.

## Accessibility & Inclusion

- Keyboard navigation and visible focus for every interactive control.
- AutomationProperties names on icon-only controls and important fields.
- High-contrast theme support; do not encode state by color alone.
- Readable at 100–200% DPI and on 1366×768-class laptop screens.
- RU/EN resources for all user-visible strings.
