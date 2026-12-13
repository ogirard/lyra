# 0009 – The main window draws its own title bar

Status: accepted, 2026-12-13

## Context

The Windows title bar was a separate grey strip above the app. The owner wants one calm top row: the logo at the left, the search in the middle, the navigation and the window buttons at the right.

## Decision

- The main window sets `ExtendClientAreaToDecorationsHint` and hides the drawn title bar decorations (`WindowDrawnDecorations.TitleBarDecorations="None"`).
- The top row of the app is the title bar. It has the role `TitleBar` (`WindowDecorationProperties.ElementRole`), so an empty place moves the window and a double click maximizes it.
- Lyra draws the minimize, maximize and close buttons. They have the roles `MinimizeButton`, `MaximizeButton` and `CloseButton`, so Windows 11 shows the snap layouts on the maximize button.
- The presentation window and the projector window do not change. They show no decorations.

## Consequences

- The window buttons follow the Lyra tokens in light and dark mode.
- The resize border stays with Windows.
- The title bar has the role "TitleBar", so Windows takes its clicks. The search and the navigation have the role "User": they get their own clicks and hover.
- A test in the headless platform cannot check the drag and the snap layouts. Check them by hand after a change.
