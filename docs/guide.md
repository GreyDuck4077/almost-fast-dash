# User guide

How to set up Almost Fast Dash and get the most out of it. If you haven't
installed it yet, start with [Installing](../README.md#installing).

- [Dashboards](#dashboards)
- [Flags](#flags)
- [Devices](#devices)
- [Screens](#screens)
- [The designer](#the-designer)
- [Light profiles](#light-profiles)
- [Overlays](#overlays)
- [Startup](#startup)
- [Settings](#settings)
- [Troubleshooting](#troubleshooting)

## Dashboards

The **Dashboards** page shows every dashboard you have. On a new install, a
welcome card at the top lists the first steps. It goes once you start the
dashboard, or when you click **Got it**.

On each dashboard's card:

- **Customize** opens the dashboard's page, with a live preview of the screen
  and your LEDs, its light profile and its track types.
- **Design** opens the [designer](#the-designer).
- **Set as default** makes it the dashboard used whenever no other one matches.

Right-click a dashboard in the sidebar for the same, plus Open, Edit the screen
design and Duplicate.

**Track types.** Under *Use automatically for* on a dashboard's page, choose
the track types it's for (Road, Oval, Dirt Road, Dirt Oval). When a session
starts, the app switches to the matching dashboard. Turn off **Settings ›
Switch dashboards by track type** to always show the default.

**Pages.** A dashboard can have several pages, such as timing, standings or
engine. In the designer, set a **Next page** button (and optionally a
**Previous page** button) on your wheel to step through them while you drive.

**Touch.** On a touch wheel screen, tapping a panel switches what it shows.

**Live preview.** A dashboard's page can play any moment of a race: an
animated lap, live iRacing, the shift point, cars alongside, the pit limiter or
each flag. **Show on my wheel** puts the preview on the real screen and LEDs
while the dashboard is stopped.

**Start and stop** the dashboards with the play button next to **Dashboards**
at the top of the window; the overlays have their own (see [Overlays](#overlays)).
They keep running in the background when you close the window. **Settings ›
Start with Windows** starts both when you sign in.

## Flags

A flag fills the screen as it comes out (the screen stays steady while the
lights flash), then hands the dashboard back. While a flag stays out (a
caution, the final lap, black, repairs or blue), a glow in its color runs
around the edge of the screen with a tab that names it. Red and checkered keep
the whole screen. The checkered flag shows your result: position, class, best
lap and places gained.

## Devices

**Devices › Add device** walks through four steps:

1. **Find.** The app asks each USB serial port whether it's an LED board. It
   only does this when you ask, and leaves alone ports already set up and
   Bluetooth ports. For WLED, it looks the controller up by its address.
2. **Name** the device.
3. **Shape.** Choose what the device looks like and how many LEDs each part
   has:
   - *Screen with LEDs*: LEDs down the left side, across the top, down the
     right side and along the bottom.
   - *Light bars*: how many bars, how many LEDs on each, and whether they're
     joined end to end into one long bar or work separately.
   - *LED strip*: its length.

   Each part gets a role: Shift lights, Left side, Right side, Light bar or
   Other. A light layer aimed at a role lights every part with that role, on
   every device.
4. **Map.** One LED at a time lights up on the device, and you click where it
   is on a drawing of the shape. After two neighbors the app follows the
   chain on its own, so most devices take two clicks. Wiring that jumps is
   asked about LED by LED. Then you click a few LEDs to check the right ones
   light, or place every LED by hand if something's off. If an LED doesn't
   light, the shape has more LEDs than the device, and the app takes you back
   to fix the count.

From then on, the device is drawn in its real shape everywhere. Fills run the
way each part runs: sides bottom to top, rows and bars left to right.

Each device's row shows its live state: connected (and how), connecting, not
found, in use by another program, or keeps disconnecting. **Settings** on a
row lets you change its name, power and on/off, set its LEDs up again, test
it or remove it.

**Power.** A device powered from the PC's USB port is held to about 250 mA.
Bright frames are dimmed to fit, so a whole bar lit white can't overload the
port. An overloaded port drops the device off USB with its LEDs stuck on.
Choose *a powered hub or its own power supply* to remove the limit.

**Fast updates** (several color changes per message) are used automatically
when a board accepts them. Messages are kept within what these boards can take
(26 bytes), and each one waits for the board's acknowledgement. A device that
keeps disconnecting is retried less and less often. Devices are found again by
their USB ID when Windows renumbers COM ports.

### Supported devices

- **Arduino LED boards** on the common sim-racing LED serial protocol, such as
  the LEDs on many wheel screens and light bars.
- **Adalight**: an Arduino driving a WS2812/NeoPixel strip with the open
  Adalight protocol. `Firmware\Adalight\Adalight.ino` is a ready-to-flash
  sketch.
- **WLED** controllers on your network, over WLED's real-time UDP protocol.

See [Compatibility](../README.md#compatibility) for what has been tested on
real hardware.

## Screens

The running dashboard shows in one place at a time: the wheel screen, or your
PC. Choose it with **Show on** at the top of the window:

- **Wheel screen** (greyed out while none is plugged in);
- **Window**;
- **Over the game**;
- **Full screen** (greyed out without a second display).

While it's on the PC, the wheel screen goes black and is let go, so other
programs can use it. Your LED devices keep working either way. You don't need
a wheel screen at all. The settings for each are at the bottom of the
**Devices** page.

**Show when**, next to it, chooses when it shows in iRacing. Turn each on or
off:

- **In car:** driving, or sitting in the car (in the pits too).
- **Out of car:** after you've got out of the car.
- **Garage:** on the garage and setup screen.
- **Spectating:** watching another driver, live or in a replay.

Anywhere it's off, the dashboard is hidden: the wheel screen goes black, a
window or the dashboard over the game goes away, and full screen on another
display goes black. Nothing is drawn while it's hidden. The Dashboard control
at the top then says so, for example **Hidden · out of the car**. Before
iRacing is running, and in previews, it always shows. All four are on until
you change them.

### The wheel screen

The app drives VoCore's M-PRO USB screens directly. Each one reports its model
(4", 4.3", 5", 5" OLED, 6.8", 3.4" or 10"), so the dashboard knows its size.
The **Wheel screen** card shows:

- **Status:** showing the dashboard, plugged in, or not found.
- **Screen brightness:** the backlight.
- **Frame rate:** at most 60 frames a second while racing (the default), or
  30 to use less of your PC.
- **Performance:** frames a second, and the time to draw and send each one,
  measured on the wheel.
- **Send only what changed:** each frame sends just the parts of the screen
  that moved, often a tenth of the screen or less, so the screen keeps up at a
  much higher frame rate. It's on unless you turn it off. If parts of your
  screen ever stop updating, turn it off and please send a
  [hardware report](https://github.com/GreyDuck4077/almost-fast-dash/issues/new?template=hardware_report.yml).

The dashboard draws the next frame while the last one is still being sent, at
up to the frame rate you chose, and only when something on it changed. How
many frames a second actually reach the screen depends on how much of it
changes: whole frames go at about 43 a second on a 5" screen.

To check a screen, stop the dashboard and run
`AlmostFastDash.exe --screen-test report.txt`. It shows a title, numbered
squares in each corner and the middle, then a sliding bar, sent as whole
frames and then as only what changed. It writes the screen's model and both
frame rates to the report.

### Dashboard on your PC

**Show on** puts the running dashboard on your PC's screens instead of the
wheel screen. The settings for each are under **Devices › Dashboard on your
PC**:

- **Window:** a window of its own on any display. Move and size it like any
  window. It keeps the dashboard's shape and opens where you left it. Clicks
  on the dashboard work like taps on a touch screen, and the game stays the
  active window. It stays open while the dashboard runs; choose **Off** to
  close it.
- **Over the game:** the dashboard floats on top of the game. Mouse clicks go
  through it to the game.
  - **Move and resize** (or the move button next to **Show on**) shows a frame
    around it: drag it to move it, and drag its corner to resize it. Click
    **Done** when it's placed. It locks again by itself if you close the
    settings window.
  - **Opacity** lets the game show through, from 30% to 100%.
  - **Only while racing** (on by default) hides it while iRacing isn't
    running, so it's never left over your desktop.
  - For a dashboard with no box around it, choose **None** as its background
    in the designer. Only the widgets are drawn, and the game shows between
    them. On a wheel screen, None shows as black.
  - If it doesn't show over iRacing, run iRacing in a window or borderless
    window. A game in exclusive full screen can cover everything.
- **Full screen:** the dashboard fills another display, such as an HDMI dash
  screen or a spare monitor. Any display except your main one can be chosen.
  If it's unplugged, the dashboard comes back on it when it's plugged in
  again.

For each of them:

- **No stretching:** the graphics card scales the dashboard to fit. For the
  sharpest picture, design it at the size you show it.
- **Keyboard stays with the game:** the dashboard never takes it.
- **Light on your PC:** only the parts of the dashboard that changed are
  copied to the graphics card. Nothing is drawn while the window is
  minimised, or while the overlay is hidden.
- **Frame rate:** the **Frame rate** setting applies here too.

## The designer

Dashboards are data, not code: a theme plus one or more screens of widgets. Open
**Design** on any dashboard to change it.

![The designer](images/app-designer.png)

The workspace is laid out like an image editor:

- **Tools** on the left rail:
  - **Move** (V): select, move, resize and rotate.
  - **Rectangle** (U), **Ellipse**, **Polygon** and **Line**: Shift+U steps
    through the shapes. Drag to draw one; Shift keeps it square, round, level
    or at 45°, and Alt draws from the middle. A polygon's sides, or a star, are
    set in Properties.
  - **Pen** (P): click for corners and drag for curves. Click the first point
    to close the shape; double-click, Enter or Esc to leave it open; Backspace
    takes the last point back.
  - **Text** (T): click where it goes, then type.
  - **Hand** (H, or hold Space): moves around the canvas.
  - **Zoom** (Z): click to zoom in, Alt+click to zoom out.

  What you draw becomes an ordinary widget, selected and ready to style, and
  the rail goes back to Move. Esc does the same at any time.
- **Canvas.** The screen at the dashboard's own resolution. Drag, resize and
  multi-select. Widgets snap to edges and centers (hold Alt to stop snapping),
  and Ctrl+wheel zooms. Shift+2 zooms to the selection, and Shift+1 (or
  Ctrl+0) fits the whole screen. An empty screen starts with a card of
  one-click starters: a gear and revs, shift lights, lap times.
- **What only shows at times** (a pit-lane banner, a low-fuel warning, a
  flag, the blind-spot bars) is drawn faintly in the designer, so it can be
  placed and styled. Point at one to see when it shows; select one and
  Properties says so too, with a button to preview that moment.
- **Keyboard shortcuts:** Ctrl+/ (or the keyboard button at the top) lists
  them all. Every setting says what it does when you point at its name.
- **Rulers and guides** (Rulers below the canvas, or Ctrl+R). Drag from a
  ruler onto the canvas for a guide: it snaps to the screen's edges and middle
  and to widgets as it goes (Alt stops it). Widgets snap to guides as they
  move. Drag a guide back onto its ruler to remove it, or right-click a ruler
  to clear them all. Guides are kept with the design.
- **Properties** on the right: every property of the selected widget, or the
  screen's own settings when nothing is selected. **Theme** sits beside it.
- **Layers** below Properties, always there, with the top layer first:
  - drag to reorder, double-click to rename, lock and hide;
  - buttons to bring forward, send back, group, duplicate and delete;
  - drag the line above the list to give Properties or Layers more room;
  - Alt-click a layer to clip it to the layer below (see Masks).
- **Drawing.** Shapes and pen paths share their look:
  - **Fill:** a color, a linear or radial gradient, or a pattern in two
    colors: stripes, checks, dots, carbon fibre, honeycomb, grid or brushed
    metal, at any size and angle. Leave the second color empty for
    see-through.
  - **Line:** a color or a gradient, solid, dashed, dotted or dash-dot, with
    round, flat or square ends and round, sharp or bevelled corners.
  - **Points:** double-click a path (or press Enter) to drag its points and
    their handles. Alt-click a point to switch it between corner and curve,
    Delete removes it, and Esc or Enter finishes. **Convert to path**, on a
    shape's Properties or right-click menu, turns a rectangle, ellipse,
    polygon or star into a path to reshape.
  - **Recolor › Pattern**, in any widget's Style, paints it in a pattern: a
    rectangle outline in red and white stripes makes a kerb, and digits in
    brushed metal look machined.
  - **Eyedropper:** every color picker has **Pick from the screen**. Then
    click any color in the designer, on the canvas or a picture in the
    Library, to use it. Esc stops.

  ![Drawn shapes, patterns and pen paths](images/app-drawing.png)
- **Repeat** (Ctrl+Shift+D, right-click, or the button in Properties) makes
  copies of the selection, shown on the canvas as you set them up:
  - **Rows and columns:** how many across and down, and the gap between them.
  - **Around a circle:** how many in all, the angle they cover (360 all the
    way around, 180 half, negative goes counterclockwise), the radius, and where
    the original sits (-90 the top, 0 the right). Copies either **follow the
    circle**, turning like a dial's ticks, or **keep upright**, like its
    numbers, and can take an **extra turn** each for a twisting ring.
  - **Number them as Slot 1, 2, 3…** puts each copy in its own group with the
    next number. One widget then does it all: a light filled with
    `=RevPct * 12 >= Slot ? $good : $track`, repeated twelve times, is a shift
    light row; a text of `=Slot - 1` around a dial gives its numbers.

  ![A dial's ticks and numbers, a row of lights and a ring, each from one widget](images/app-repeat.png)
- **Masks.** Ways to let one layer shape another:
  - **Clipping:** Alt-click a layer in Layers (or press Ctrl+Alt+G, or
    right-click › Clip to layer below) and it shows only where the layer
    beneath it is drawn. It indents in Layers, with an arrow down to that
    layer. Draw a rectangle outline, put a striped rectangle over it and clip
    it: only the outline is striped. A gradient clipped to a gear digit fills
    the digit. Several layers in a row can clip to the same layer, and they
    hide and show with it. Alt-click again to release.
  - **Fade**, in Style: fades a widget out towards an edge, both sides, top
    and bottom, every edge, or from the middle outwards, over the length you
    set.
  - **Blend**, in Style: mixes a widget with what's beneath it. Multiply
    tints, Screen and Add lighten (glows and light spills), and Overlay adds
    contrast.

  ![Clipping, fades and blends](images/app-masks.png)
- **Library** beside the tools. The grid button on the rail hides and shows it.
  Drag widgets and ready-made blocks onto the screen:
  - **Widgets**: text and values, the gear, bars and arc gauges (needles,
    ticks, numbers), shift lights, the leaderboard, the relative, tires, a
    self-tracing track map, a radar of the cars around you, a traffic strip in
    class colors, live graphs of any value, flags, blind-spot bars, panels,
    shapes, gradients and images.
  - **Live data**: one-click items for the engine, lap, sectors, tires,
    fuel, race, leaderboard, notices and the PC.
  - **Blocks**: ready-made cards, clusters and strips.
- **Modules.** Your own creations, kept to reuse and share:
  - **Save as module** (Ctrl+M, or right-click): select the widgets, a group
    or a single widget, then give it a name, a category, what it shows and
    who made it. It goes in the Library under **My modules**, with a picture
    of it, and it keeps the images it uses.
  - **Place one** with a click, or drag it to where it goes. It comes in as
    one group named after it. Built on a screen of another size, it's scaled
    to fit, evenly, so round gauges stay round.
  - **Share one:** right-click it › Export to a file to share. Anyone with
    Almost Fast Dash can add the `.afomodule` file with **Import…** in My
    modules, or drop it straight onto the screen. A module is widgets and
    formulas only, nothing that can run on a PC, so it's safe to pass around.
  - Right-click a module to edit its details or delete it (it goes to the
    Recycle Bin). Blocks saved by earlier versions are listed here too.
  - **Options** make a module easy to adapt. Right-click a setting's name in
    Properties › **Make this an option…**, and name it, such as "Color" or
    "Red from". Right-click other settings to link them to it too. Select the
    group and its options are at the top of Properties: change one and every
    linked setting follows. Saved as a module, the options are what people
    change when they use it. Formulas read them as `option("Name")`.

  ![Rulers, guides, and a tach's options](images/app-options.png)

  ![Modules in the Library, and a placed module's colors](images/app-modules.png)
- **Restyling a selection** (several widgets, a group or a placed module):
  - **Colors** lists every color they use. Change one and it changes
    everywhere it's used, so a module takes on your colors in a few clicks.
  - **Scale** resizes everything about its middle, text, lines and glows
    included, as if it had been built at that size.
- **ƒx** turns any property into a live formula. **Show when** shows a widget
  only while a condition is true.
- **Shared tools** on every widget where they fit:
  - shape: bend, taper, bulge, slant;
  - fill direction, flip and rotate;
  - style: recolor with a color, gradient or texture, outline, drop shadow,
    outer glow.
- **Several widgets** selected show the settings they share, edited together.
  Ctrl+Shift+C and Ctrl+Shift+V copy and paste a widget's look.
- **Groups** (Ctrl+G) have a number that formulas read as `Slot`. Build one
  driver row with `standing(Slot, "Name")`, then press Ctrl+D to copy it for the
  next place.
- **Screens.** A screen with a *Show when* condition (such as `OnPitRoad`) takes
  over while it's true. The others are pages that a wheel button steps through.
- **Theme.** Presets, the accent color, the font, the background and every
  theme color.
- **Display resolution** moves a dashboard to another screen size.
- **Undo and redo**, copy and paste, align and distribute.
- **Export and Import** a whole dashboard, with its images and lights, as one
  `.afodash` file.

**Formulas** read like `FuelLapsLeft < 2 ? $bad : $text`. They support:
- arithmetic and comparisons;
- `and`, `or`, `not`, and `cond ? a : b`;
- colors as `#RRGGBB` or as `$theme` names;
- about 135 data fields;
- about 40 functions, such as `format`, `laptime`, `fuel`, `steps`, `mix` and
  `blink`.

**The formula reference** (**Formulas** in the designer's toolbar, or F1) opens
a window to keep beside the designer, or on another display, while you build.
It has every data field and function, built from the same lists the formulas
use, so nothing is missing:

- **Live values:** each field shows its value from the preview as it plays.
- **Examples:** every function has a worked example with its answer.
- **The rest:** the language, the theme colors, the leaderboard and tire
  fields, groups, pages and taps, and recipes.

Search finds anything. **Insert** puts an entry into the formula you last
clicked, and **Copy** puts it on the clipboard. The **Insert** button beside a
formula opens a quick picker with the same lists, and a link to the full
reference.

**The track map** draws itself. Drive one clean lap at a track and the app
traces it from your speed and heading, then keeps it in `TrackMaps` for next
time.

**Readable text.** Every template keeps text at 16 px or larger on an 854×480
screen (14 px in dense tables), with strong contrast. Keep to the same sizes in
your own designs and they'll be readable at a glance while you drive.

## Light profiles

Open **Light designer** from a dashboard's page. A profile is a stack of
layers. Where layers overlap, the one higher in the list wins.

![The light designer](images/app-lights.png)

Each layer has:

- an **effect**: rev lights (from the car's own shift-light RPMs), meter,
  center meter, solid, blink, breathe, sweep, flag colors, blind spot,
  gradient or blank;
- the **LEDs** it lights: a role on every device (shift lights, sides, light
  bar, the light bar split down the middle…) or one device or part;
- **Show when**: a condition such as `OnPitRoad && PitLimiter`;
- a **blend** (over, or replace the whole target) and a brightness.

The **color theme** sets what `good`, `warn` and `bad` mean on the LEDs: the
low, middle and high of rev lights and meters, the shift flash and blind-spot
warnings. Pick one of 24 themes or choose your own three colors.

Out of the car or in a replay, the LEDs go dark. The checkered flag shows
once, for ten seconds.

## Overlays

Overlays are windows over iRacing, borderless, that your clicks pass through.
They show what iRacing's own screens don't: iRacing already has standings, the
relative, a track map, fuel, incidents, pit and damage boxes and a spotter, so
these fill the gaps. iRacing needs to run borderless or in a window for
anything to show over it.

**Start and stop** them with the play button next to **Overlays** at the top
of the window. It's separate from the dashboards' button, so you can run
either or both. They show only while you're in a session.

- **Standings tower**: the running order down the side of the screen, as on a
  race broadcast. With more cars than lines, it shows the leaders and the cars
  around you, and your own row always shows. In a multiclass race, each other
  class's leaders sit above yours, headed with the class's size and strength
  of field. Pick its columns and their order: gaps, intervals, last and best
  laps, iRating and its estimated change, license, positions gained, pit stops
  and more.
- **Lap log**: your laps, newest first, each against your best before it, with
  the track's temperature and laps with an incident or a pit stop marked.
- **Data blocks**: the numbers you pick, as tiles: position, laps left, fuel,
  lap times, temperatures, iRating and more, in the order you set.
- **Horizontal standings**: the cars around you as a strip across the top of
  the screen, with the gap to the car ahead or to you.

Each overlay has its own card on the **Overlays** page, with a switch and, when
you open it, its options. **Move** unlocks it over the game so you can drag
and resize it; click **Done** when it's where you want it. **Background** sets
how solid every overlay is behind its text.

**Demo mode** shows the overlays that are on with a made-up race, so you can
see and place them without iRacing running. Real standings take over as soon
as you're in a session.

## Startup

The **Startup** page gets the PC ready for a race when iRacing starts, and puts
it back afterwards. It works while the dashboards or the overlays run.

- **Close when iRacing starts**: programs that slow the PC down, such as a
  browser, game launchers, sync or RGB tools. Add them from the programs
  running now or browse for one. **Force** ends a program at once instead of
  asking it to close first. Windows and iRacing itself are never closed. **Open them again
  after iRacing** reopens them 20 seconds after iRacing closes.
- **Open when iRacing starts**: the apps you race with, such as Crew Chief,
  Garage 61, a spotter, SimHub or OBS. Each can wait a few seconds after the
  one before, and open minimized. One that's already open is left alone.
  **Close them after iRacing** closes only the apps opened from here.

**Run now** and **Put back** try both halves without starting iRacing.

## Settings

- **Parts you don't use** can be turned off where they live, and then never
  start: the wheel screen and LED devices with the switches on their
  **Devices** cards, the dashboards and the overlays with the switch at the top
  of their pages, and Startup on its page.
- **Units** for speed, fuel and temperature. A new install picks them to match
  your Windows region.
- **Fuel safety margin**: none, ½, 1 or 2 laps, added to *fuel to add*.
- The page the app opens on: any page in the sidebar.
- **Minimize to the system tray**.
- **Switch dashboards by track type**.
- **Start with Windows**.
- **Check for new versions**: when the app opens, it asks GitHub whether a
  newer release is out and shows a link to it. This is off until you turn it
  on.
- **Diagnostic logs** (on by default): small logs, in `Logs` next to the exe,
  of blind-spot decisions and which light layer lit which LEDs. Use them to
  look into an odd light after a race. No names or account details are
  recorded.

The wheel screen and the monitor have their own settings on the **Devices**
page (see [Screens](#screens)).

### Your settings are safe

Settings are saved whole or not at all, and the previous copy is kept as
`settings.json.bak`. A dated copy goes into `SettingsBackups` every ten minutes
of changes, and the last twelve are kept. If the settings file is ever
damaged, the newest backup that reads replaces it, and the damaged file is
kept beside it.

## Troubleshooting

**The wheel screen or an LED device isn't found.** Only one program can drive
a device at a time. Close other dashboard software (such as SimHub), then
check the Devices page, which says when another program has a device's port.

**An LED device keeps dropping off USB when lots of LEDs light.** The USB port
can't supply enough power. Leave the device's power setting on the PC's USB
port (the app then limits brightness), or plug the device into a powered hub.

**The wheel screen shows nothing.** Check **Devices › Wheel screen › Status**.
*Not found* means Windows can't see it: check the USB cable, and close other
dashboard software. Only VoCore-family M-PRO screens can be driven for now
(see [Compatibility](../README.md#compatibility)).

**Parts of the wheel screen stop updating.** Turn off **Devices › Wheel
screen › Send only what changed**, so every frame is sent whole. Then please
send a [hardware report](https://github.com/GreyDuck4077/almost-fast-dash/issues/new?template=hardware_report.yml)
with your screen's model (from `--screen-test`).

**A light came on and you don't know why.** Check **Settings › Diagnostic
logs** is on (it is unless you turned it off). After the race, the light log
in `Logs` lists which layer lit which LEDs, and when.

**Windows won't run the app.** See
["Windows protected your PC"](../README.md#windows-protected-your-pc).

Still stuck? [Open an issue](https://github.com/GreyDuck4077/almost-fast-dash/issues)
and describe what you see.
