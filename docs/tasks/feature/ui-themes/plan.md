# Plan

Issue: #30. Colors, themes and design tokens. The branch starts from `feature/ui-design` (#29), which is not merged yet.

## Significant decisions

- Mood: calm and work-like. One neutral palette without accent colors, only errors are red.
- The status of an event is shown by the relief and the icon: a draft has a dashed outline, a published event is raised,
  a running one is filled with the main color, a completed or cancelled one is pressed in.
- The light comes from the top left, shadows fall to the bottom right. A button has three depths: raised, slightly
  pressed under the pointer, pressed deeper and darker while it is held. A text field looks
  the same as a held button. A disabled button is flat.
- The tokens cover colors, shadows, the font, spacing and radii.
- The values approved in the mockup are the tokens now. `--color-outline` (3:1) is new: in the mockup the edge of a field
  is visible only by its shade, #31 decides how to use it.
- Inlining of critical CSS is off in the production build: it drops the `data-theme` rules and the page flashes.
- The control that switches the theme is not here: it belongs to the button "A" (#64) and the app shell (#32).

## 1. Choose the palette and the font

- **Status:** Done
- **What:** the owner chose neumorphism and Inter in [styles.html](styles.html), with the event cover on top of the event
  card. Rejected: three pastel palettes ([palettes.html](palettes.html)), soft minimalism and monochrome (`styles.html`),
  four thematic directions ([directions.html](directions.html)).

## 2. Tokens and themes in `@vyat/ui`

- **Status:** Done
- **What:** semantic tokens, one file of values per theme, the theme registry, a Stylelint rule against raw colors.

## 3. Theme switching in the application

- **Status:** Done
- **What:** `ThemeSwitcher`: the system theme by default, the choice in `localStorage`; a script in `index.html` applies the
  theme before the first paint.

## 4. Review, tests, documentation

- **Status:** Done
