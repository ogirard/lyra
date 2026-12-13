# 0007 – Key caps on Alt hold, and full screen on the screen of the main window

Status: accepted
Date: 2026-12-13
Deciders: owner, Claude

## Context

The live zone showed a key legend at all times, and some buttons showed their key as text. This made the screen busy. The owner wants the same rule as in Blockwerk: the keys show only when the user holds Alt for a moment.

With one screen, the presentation opened as a small window. The owner wants to open it on purpose as full screen on the same screen, with controls on a mouse move.

## Options

1. Key caps always visible (as before).
2. Key caps on Alt hold. A control gets its caps as an adorner, so the layout does not move.
3. Key caps only in tooltips.

For the full screen:

1. Keep the small window only.
2. A mode "full screen here" in the presentation window, with an overlay bar that shows on a mouse move.

## Decision

- Option 2 for the caps. `KeyHints.Keys="Ctrl+F"` on a control adds the caps at its top right corner. They show after 0.8 seconds of Alt (first 2 seconds, too slow in use) and hide on Alt up, on any other key, on Ctrl + Alt (AltGr) and when the window loses the focus. The live zone shows the line "[Alt] hold: show the keys" and a flyout with all keys. A key list always shows its caps.
- `KeyCaps` draws "Ctrl+F" as two caps with a muted "+" between them, and "A / B" as alternatives.
- Option 2 for the full screen. F5 or the button "Full screen" opens it on the screen of the main window. The window has the focus, so it uses the same live keys as the main window. Esc or F5 ends it. Stop in the main window ends the presentation. A projector window that was open before opens again.

## Consequences

- The screen is calm. A user who looks for a key holds Alt or opens the key flyout.
- The overlay controls show only in "full screen here", never on a projector. The rule "the projector shows no UI" stays.
- Screenshots use `KeyHints.AlwaysShow` for the shots with caps.
