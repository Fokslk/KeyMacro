<!-- impeccable:design-schema 1 -->

# Design

## Direction

**Precision bench instrument.** KeyMacro should feel like a well-made capture device on a
technician's desk: a matte chassis, etched rules, one signal-blue control, a red record lamp,
and monospaced counters that never lie. The interface is composition-led, not card-led; every
border and label earns its place.

This replaces the previous generic blue-on-white dashboard with its floating cards. The product
truth, content, and behavior stay; the visual world changes.

## World

- Cultural home: audio recorders, oscilloscopes, drafting tables, label makers — tools whose
  surfaces explain themselves through grouping, rules, and state lamps.
- Audience: a Windows power user who wants to trust the recording. They are not browsing; they
  are checking a mechanism before replaying it.
- First surface must prove: exactness, calm, locality, native Windows behavior.
- Ruts avoided: the generic productivity dashboard (uniform rounded cards, sidebar of icons,
  blue gradients) and the hacker terminal (black + neon green, decorative monospace everywhere).

## Visual Rules

1. **One accent.** Cobalt signal blue is used for primary action, selection, focus, and active
   state only. Recording/stop is a semantic red, never a second brand color.
2. **Rules before boxes.** Full-height panels and 1px separators carry structure. Cards are
   reserved for floating or genuinely separate objects; the editor is a workbench, not a stack
   of cards.
3. **Warm light, graphite dark.** Light is drafting paper, not pure white. Dark is a graphite
   rack with layered surfaces, not black with gray cards.
4. **Modest geometry.** 4–6px radii for controls, 8–10px for panels. No pills except the title
   status chip and compact counters. No oversized rounding.
5. **Depth is local.** Shadows only on menus, tooltips, and the recording overlay. Panels use
   borders and surface contrast.
6. **Type does the work.** Segoe UI Variable Text for UI, Display for the macro name and empty
   states, Cascadia Mono/Consolas for timings, hotkeys, step numbers, and versions.
7. **State is not color alone.** Lamps always pair with a label; disabled controls lose contrast
   and cursor; focus is a visible ring, not a glow.

## Signature

- A **signal rail**: the selected macro and selected step carry a 2px accent rail at the left
  edge, like a selected channel on a mixer.
- A **step index gutter**: monospaced row numbers, a thin vertical rule, then type and action.
  Delays align right in tabular figures.
- The **record lamp**: a small semantic lamp in the title bar that names the current state.
- The **app mark**: a geometric 24px mark of three input lines and a capture dot, drawn as a
  vector Path; no mascot, no emoji.

## Palette

### Light — drafting paper

| Token | Value | Use |
|---|---|---|
| WindowBackground | `#ECEDEA` | window fallback, rail |
| Surface | `#F8F8F5` | main workspace |
| SurfaceRaised | `#FFFFFF` | inputs, menus, floating content |
| SurfaceAlt | `#F1F2EE` | table header, inert bands |
| SurfaceSunken | `#E8E9E5` | search field, inset controls |
| SurfaceHover | `#E2E4DF` | hovered rows/buttons |
| Border | `#DADCD6` | separators |
| BorderStrong | `#C6C9C2` | input and panel borders |
| TextPrimary | `#1B1D1C` | headings, body |
| TextSecondary | `#565C57` | labels, hints |
| TextMuted | `#6E746D` | metadata (≥4.5:1 on Surface) |
| Accent | `#2F55D4` | primary action, selection, focus |
| AccentHover | `#2748B8` | hover |
| AccentPressed | `#1F3C9E` | pressed |
| AccentSoft | `#E5E9FA` | selected row, soft fills |
| AccentText | `#FFFFFF` | text on accent |
| Danger | `#C23B32` | record, destructive |
| Warning | `#8A5C00` | warnings |
| Success | `#2F6B4F` | idle/healthy lamp |
| ChipBackground | `#E5E6E1` | counters, version |
| TitleBar | `#F5F5F2` | title bar |
| StatusBar | `#EAEBE7` | bottom rail |

### Dark — graphite rack

| Token | Value | Use |
|---|---|---|
| WindowBackground | `#0C0E0F` | window fallback |
| Surface | `#1A1E21` | main workspace |
| SurfaceRaised | `#202428` | inputs, menus |
| SurfaceAlt | `#24292D` | table header |
| SurfaceSunken | `#141719` | search field |
| SurfaceHover | `#2A2F34` | hover |
| Border | `#2E3439` | separators |
| BorderStrong | `#414950` | input borders |
| TextPrimary | `#E9ECE8` | headings, body |
| TextSecondary | `#A8B0AB` | labels, hints |
| TextMuted | `#818A84` | metadata |
| Accent | `#7E9BFF` | primary action, selection, focus |
| AccentHover | `#93ABFF` | hover |
| AccentPressed | `#6A86E6` | pressed |
| AccentSoft | `#202A45` | selected row |
| AccentText | `#0B1020` | text on accent |
| Danger | `#E4776E` | record, destructive |
| Warning | `#D9AB55` | warnings |
| Success | `#6FC39A` | idle/healthy lamp |
| ChipBackground | `#292E33` | counters |
| TitleBar | `#16191C` | title bar |
| StatusBar | `#121416` | bottom rail |

High contrast replaces all tokens with system colors and removes translucency.

## Typography

| Role | Family | Size / weight | Use |
|---|---|---|---|
| Display | Segoe UI Variable Display | 26 / 600 | empty state title |
| Title | Segoe UI Variable Display | 20 / 600 | about title |
| Macro name | Segoe UI Variable Display | 22 / 600 | inline editor |
| Section | Segoe UI Variable Text | 15 / 600 | Library, Steps |
| Body | Segoe UI Variable Text | 13 / 400 | controls, rows |
| Small | Segoe UI Variable Text | 12 / 400 | hints, metadata |
| Caption | Segoe UI Variable Text | 11 / 600 | eyebrows, table headers |
| Data | Cascadia Mono / Consolas | 11–12 / 400 | hotkeys, delays, version |

Line height is generous (1.35–1.5 for prose). Letter spacing is not artificially tightened;
headlines rely on weight and space.

## Spacing and Geometry

- 4px base grid: 4, 8, 12, 16, 20, 24, 32.
- Window padding: 20–24; panel padding: 16; row height: 34 (steps), 52 (macros).
- Control height: 32 (standard), 28 (compact), 36 (prominent).
- Radii: 4 (chips), 6 (controls), 8 (menus/tooltips), 10 (panels), 12 (floating overlay).
- Focus ring: 2px accent, 3px outside the control edge.
- Scrollbars: 10px lane, 4px thumb that darkens on hover.

## Layout

```
┌────────────────────────────────────────────────────────────────┐
│ mark  KeyMacro  v0.1.0        ● Ready          ⚙  —  □  ×     │ 44
├───────────────────┬────────────────────────────────────────────┤
│ LIBRARY           │  MACRO                                     │
│ 12 macros         │  Invoice reply                  ▶  ● REC   │
│ [search         ] │  Enabled  Ctrl+Alt+1                       │
│                   ├────────────────────────────────────────────┤
│ ▌Invoice reply    │  HOTKEY     SPEED     REPEAT    START      │
│  Draft note       │  Ctrl+Alt+1 1.0×      Once      300 ms     │
│  Cleanup          ├────────────────────────────────────────────┤
│                   │  STEPS · 24            + Delay + Text ...  │
│                   │  #   TYPE     ACTION             DELAY     │
│                   │  1   Key      Press Ctrl          20       │
│                   │  2   Click    Left click (840,512)         │
│                   │                                            │
├───────────────────┴────────────────────────────────────────────┤
│ Ready · F12 stops   Import  Export  About   All changes saved  │ 28
└────────────────────────────────────────────────────────────────┘
```

- Title bar 44px, custom chrome, drag/double-click/system menu preserved, Mica best-effort.
- Library 280px fixed with a 1px right rule.
- Workspace minimum 640px; below 940px width the window refuses to shrink (MinWidth).
- Status bar 28px with live status, panic hint, save state, and import/export/about actions.
- Settings uses a left section nav (General, Recording, Playback, Data), one scrolling
  content column, and a fixed Save/Cancel footer.

## Components

Every interactive component has Default / Hover / Pressed / Focused / Disabled states.

- **Buttons**: primary (accent), secondary (surface + border), ghost (transparent), danger
  (semantic red), icon (32px ghost), window controls (46×32, close turns red).
- **Inputs**: text field, numeric field, search field, combo box, slider, toggle switch,
  hotkey recorder. Hover darkens the border; focus adds a 2px accent ring; disabled drops to
  40% and ignores input.
- **Lists**: macro rows (name + hotkey/step count + lamp), step rows (index, type, action,
  delay) with selection rail. Double-click edits; steps can be dragged to reorder. Context
  menus mirror the toolbar. List items expose a readable automation name, not the view-model
  type.
- **Menus/tooltips**: 8px radius, 1px border, soft offset shadow, 6px inner padding.
- **Status**: title-bar state lamp; warning banner with icon and text; empty states with one
  primary action.
- **Overlay**: compact topmost recorder/player card with a mode lamp, elapsed time/actions or
  pass counter, and a clear Stop button.
- **Motion**: 120–180ms fade/slide for windows, overlay, and selection changes; no loops,
  pulses, or decorative glow. Hover transitions are short opacity/color shifts.

## Accessibility

- Focus visible on every control; `FocusVisualStyle` replaced by template rings.
- Icon-only buttons carry `AutomationProperties.Name` and tooltips.
- State is announced with text, never color alone.
- Minimum contrast 4.5:1 for body and hints, 3:1 for large text and rails.
- All controls reachable by Tab; lists support arrow keys, Delete, F2.
- High contrast uses system brushes; Mica and shadows are disabled.

## Do / Don't

Do: use rules, generous whitespace, one accent, monospaced data, native affordances,
keyboard access, and a calm hierarchy.

Don't: nest every section in a card, use giant radii, neon, gradients as decoration, emoji
icons, glass everywhere, constant animation, or a web-dashboard grid of equal cards.
