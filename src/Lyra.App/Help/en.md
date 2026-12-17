# Welcome {#start}
Lyra shows song texts on the projector. The projector shows only the song, never a menu.

The window has three areas:
- At the left, the songs or the lists.
- In the middle, the selected song, to read and to edit.
- At the right, the live zone: it shows what is on the projector now.

Drag the gap between two areas to make them wider or narrower. Lyra keeps the width.

## How to start
- Type the song number and press Enter. Lyra shows the song at once.
- Jump to verse and refrain with the keys 1 to 9.
- Press Esc when the song is done.

[topic] show :: Show a song
[topic] keys :: Keyboard shortcuts

# Show a song {#show}
Type a number or a word of the song into the search at the top. Enter shows the first song of the list on the projector. You do not have to click the search first: just type.

- Use ↑ and ↓ to select another song in the list.
- "Show" in the song shows this song on the projector.
- "Search titles only" searches only in the titles.
- Use # to search for tags: "#advent" finds all songs with this tag. A click on a tag in a song also searches it.
- "Save as list" above the results makes a list from the search.

[keys] Ctrl+F / / :: Search
[keys] 123 + Enter :: Show the song with this number

# Live zone and anchors {#live}
The live zone at the right shows a preview of the projector. Below it are the anchors of the song, from top to bottom as in the text. The current anchor has a coloured bar.

An anchor is a jump mark, for example "Verse 2" or "Refrain". Click an anchor or press its number.

- The arrows at the far left and the far right change to the song before or after in the list. The names of these songs are below them.
- The mouse wheel over the preview scrolls the text on the projector.
- When a song has many anchors, their list scrolls. In full screen, the row of anchors scrolls sideways. The current anchor always stays in view.

"Style" sets the look:
- Choose another theme for this song on the spot. Lyra does not save it: it holds until you close Lyra. The round arrow loads the saved theme again.
- The sun and the moon select the light or dark mode of the projector.

"Presentation" sets what shows:
- "Hide text" hides the text. "Show text" shows it again.
- "Controls" switches the bar with the buttons in full screen on or off. When it is off, a mouse move shows only the button "Show controls" at the bottom centre.
- "Stop" ends the presentation.

[keys] 1–9 :: Jump to an anchor
[keys] Tab / Shift+Tab :: Next, previous anchor
[keys] ↑ / ↓ :: One line
[keys] Space / Shift+Space :: One screen on, back
[keys] B :: Hide and show the text
[keys] C :: Switch the controls in full screen on and off
[keys] Esc :: End the presentation

# Projector and full screen {#projector}
Lyra opens the projector window on the second screen. Select another screen in the settings.

While a song is live, you choose at the top of the live zone where it shows:
- "Projector" (or "Window" without a second screen) shows the song in the projector window. Without a projector, the window shows the same buttons as the full screen when you move the mouse. "Open full screen" changes to the full screen.
- "Off" closes the window. The presentation continues in the live zone.
- The dot next to "Live" glows red while a window shows the song. Without a song, it is an empty ring.
- "Full screen" shows the song on this screen when you have no projector. The buttons show at the bottom when you move the mouse. The bar also shows the number and the title of the song. A permanent number or title is a setting of the theme.
- Esc leaves the full screen.

[keys] F5 :: Full screen on this screen
[keys] Esc :: Leave full screen

# Phone remote {#remote}
With the phone remote, you control the presentation from a phone. The phone shows the same buttons as the live zone: preview, slides, anchors, scroll, previous and next song, theme, light or dark, hide text, controls, and stop. You do not install an app.

- Switch on the remote in the settings, or click the phone at the top right of the live zone.
- At the first start, Windows asks if Lyra can be reached in the network. Allow it for private networks only.
- Scan the QR code with the camera of the phone. The phone must be in the same network as the PC.
- The code holds a secret key. Without the key, Lyra refuses each phone.
- "New key" locks out all phones. Each phone must then scan the new code.
- The remote runs only while Lyra runs on the PC. More than one phone can connect at the same time.
- Some guest Wi-Fi networks keep the devices apart. Then the phone cannot find the PC. Use another Wi-Fi network.

# Lists {#lists}
All lists are at the top. The icon shows the kind of the list. The field above them filters the lists by their name.

- A **song list** holds the songs for one service, in their order. "+" makes a song list. Add songs with their number, or in a song with the menu ···. Alt+↑ and Alt+↓ move a song, Del removes it.
- A **saved search** always shows the current results of a search, for example "#christmas". You can change the search, but not the order. "Copy as song list" makes a song list from it.
- **Shown today** collects all songs that you showed today. "Save as list" makes a song list from them.
- The arrow at the far right of the live zone shows the next song of the list.

[keys] {next} :: Next song
[keys] {previous} :: Previous song
[keys] Alt+↑ / Alt+↓ :: Move a song in the song list
[keys] Del :: Remove a song from the song list

# Edit songs {#edit}
"Edit" opens the editor. Ctrl+N makes a new song. The text is plain text with a few marks for the form. The buttons above the text set these marks for you. They are in three groups: "Format" (refrain, aside, bold, italic, indent), "Navigation" (slide, anchor) and "Insert" (image, background, note, quote).

Tags sort a song, for example "#advent" or "#kids". Type a tag and press Enter. Lyra proposes the tags that exist. The "x" on a tag removes it.

Type "<": Lyra proposes all marks, with a short explanation. In a picture line, Lyra proposes the values after align=" and width=". Ctrl+Space opens the proposals at any place.

## Refrain
Select the lines and click "Refrain":

    <refrain>Hallelujah, hallelujah</refrain>

## Aside
An aside is text that is not sung, for example "2×" or a translation. The projector shows it smaller.

    <aside>2×</aside>

## Anchor
"Anchor" puts a jump mark before the current line. Lyra proposes a name, for example "Verse 2". Change it as necessary:

    <anchor name="Verse 2" />

## Bold, italic, indent

    <b>bold</b>  <i>italic</i>

## Note and quote
A note is a box in the accent colour, for example for an announcement. A quote is a calm box with a bar at the left and italic text, for example for a Bible verse. Select the lines and click "Note" or "Quote":

    <note>Please stand.</note>
    <quote>The Lord is my shepherd.</quote>

"Try live" shows the current text on the projector without saving it. The remark at the bottom is only for you. The projector never shows it.

[keys] Ctrl+N :: New song
[keys] Ctrl+Space :: Proposals for marks
[topic] slides :: Slides and pictures

# Slides and pictures {#slides}
A song can have more than one slide, for example for a Bible text. A new slide covers the slide before it completely. The text before the first mark is slide 1.

## Slide
"Slide" puts a mark before the current line. Lyra proposes a name, for example "Slide 2". Change it as necessary. The name is optional: without a name, Lyra shows the number.

    <slide name="Psalm 23" />

The live zone shows a row with the slides above the anchors. The anchors are those of the slide on show. The next song always starts on slide 1.

## Picture
"Image" opens the file picker. Lyra copies the picture into the data folder and inserts this line:

    <image key="img-7f3a9c2d41e0b866.png" align="center" width="60%" />

- align: left, center or right.
- width: a percent of the text width (60%) or pixels (480px, for a projector with a height of 1080 pixels).
- A picture is never higher than the text area. It scrolls with the text.
- A PNG with a transparent background fits every theme, light and dark.
- A double click on the line shows the picture.

## Background
"Background" puts a picture behind the full slide that has the cursor. Each slide has its own background:

    <background key="img-7f3a9c2d41e0b866.jpg" dim="60" />

- dim: this percent of the theme colour lies over the picture (0 to 100). The dark mode makes the picture darker, the light mode makes it lighter. A higher value makes the text easier to read.
- "Background" replaces the background that the slide has.
- A double click on the line shows the picture.

Lyra deletes the pictures that no song and no theme needs. The backup holds all pictures.

[keys] → / ← :: Next, previous slide

# Themes {#themes}
A theme sets how a song looks on the projector: font, size, colours, title line and a background picture. Each theme has colours and its own background picture for the light and the dark mode.

- "Edit" opens the fields. The preview shows each change at once with a sample song. "Save" keeps the changes, "Cancel" drops them.
- Type a colour as a hex value, for example #1F7A6C. Or click the colour circle: the colour picker sets the hex value with "Apply".
- "Gradient to the bottom" is optional: with a second colour, the background runs from the top to the bottom into this colour.
- "Nacht", "Papier" and "See" are always there. You can change them, but you cannot delete them. "Reset" restores the state that Lyra ships. This gives you the new look after an update.

- One theme is the "Default". Songs without their own theme use it.
- In the editor, you can select another theme for a song.

# Data and backup {#data}
Lyra keeps all songs, themes and lists in one folder. The settings show it as "Data folder".

- A backup is a ZIP file with all data. "Back up now" makes one.
- "Restore" replaces the current data with a backup. Before that, Lyra backs up the current data.
- Lyra looks for updates at the start and asks you before it installs one.

# Keyboard shortcuts {#keys}
Hold Alt: Lyra shows the keys at the buttons.

## Search and show
[keys] Ctrl+F / / :: Search
[keys] 123 + Enter :: Show the song with this number
[keys] Ctrl+N :: New song

## During the presentation
[keys] ↑ / ↓ :: One line
[keys] Space / Shift+Space :: One screen on, back
[keys] Home / End :: Start, end
[keys] 1–9 :: Jump to an anchor
[keys] Tab / Shift+Tab :: Next, previous anchor
[keys] → / ← :: Next, previous slide
[keys] {next} :: Next song
[keys] {previous} :: Previous song
[keys] B :: Hide and show the text
[keys] C :: Switch the controls in full screen on and off
[keys] F5 :: Full screen on this screen
[keys] Esc :: End the presentation, leave full screen

## Everywhere
[keys] Alt :: Hold: show the keys at the buttons
[keys] F1 :: Show this help

# About Lyra {#about}
"Check for updates" asks for a new version now. Lyra asks you before it installs one.

## Who is behind Lyra
- Olivier Girard: author, idea
- Andreas Jost: co-author, idea
- Claude Opus: implementation of the app, the web site and the updates. An AI model by Anthropic.

Lyra is free and open. The source code is on GitHub.

[link] https://lyra.familiegirard.ch :: Lyra homepage
[link] https://github.com/ogirard/lyra :: Source code on GitHub
[link] https://github.com/ogirard/lyra/issues :: Report a problem or ask for a feature
