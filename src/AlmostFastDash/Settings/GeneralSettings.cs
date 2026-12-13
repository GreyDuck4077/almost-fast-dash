using System.Collections.Generic;
using System.Linq;

namespace AlmostFastDash.Settings
{
    internal sealed class GeneralSettings
    {
        /// <summary>Every LED device that has been set up: the LEDs on a wheel screen, light bars, strips.</summary>
        public List<DeviceSettings> Devices { get; set; } = new List<DeviceSettings>();

        /// <summary>
        /// Parts of the app that can be turned off by their switches (Devices and Overlays pages). A part that's off never starts: no
        /// thread, no looking for its hardware, and its controls are hidden. Settings from before these existed read
        /// as on.
        /// </summary>
        public bool WheelScreenEnabled { get; set; } = true;
        public bool LightsEnabled { get; set; } = true;

        /// <summary>
        /// The standings tower over the game: the running order down the left of the screen, as on a race broadcast. Off
        /// until it's turned on, so an update never puts something new over the game unasked.
        /// </summary>
        /// <summary>
        /// The master switches of the sidebar's sections. Dashboards off: nothing is drawn on the wheel screen or the PC.
        /// Overlays off: no overlay over the game, whatever each one's own switch says. (Startup's is LauncherEnabled.)
        /// </summary>
        public bool DashboardsEnabled { get; set; } = true;
        public bool OverlaysEnabled { get; set; } = true;
        /// <summary>Demo mode: the overlays show over the screen with made-up racing while iRacing isn't in a session.</summary>
        public bool OverlayDemo { get; set; }

        public bool StandingsTowerEnabled { get; set; }
        /// <summary>
        /// Lines in the tower, 15 to 35: class headings and cars. With more cars than that, each other class's leaders,
        /// then your class's leaders and the cars around you.
        /// </summary>
        public int TowerRows { get; set; } = 20;
        /// <summary>Only your class, in a multiclass race; otherwise each other class's leaders above yours.</summary>
        public bool TowerClassOnly { get; set; }
        /// <summary>Leaders shown for each other class, 1 to 3.</summary>
        public int TowerOtherLeaders { get; set; } = 3;
        /// <summary>The tower's columns, in order, each on or off (StandingsColumns lists them all).</summary>
        public List<TowerColumn> TowerColumns { get; set; } = new List<TowerColumn>();
        /// <summary>"LAST" (SURNAME, as on TV), "F. Last", "First L." or "First Last".</summary>
        public string TowerNames { get; set; } = "LAST";
        /// <summary>Decimals on gaps and deltas, 1 or 2, and whether a + shows on a gap.</summary>
        public int TowerDecimals { get; set; } = 1;
        public bool TowerSign { get; set; } = true;
        /// <summary>How solid every overlay's rows are behind the text, 0 to 100 (the name is from when only the tower had it).</summary>
        public int TowerOpacity { get; set; } = 92;

        /// <summary>
        /// The lap time log: your laps, newest first, with the gap to your best before it, the track's temperature and
        /// laps with an incident or a stop marked. Off until it's turned on.
        /// </summary>
        public bool LapLogEnabled { get; set; }
        /// <summary>Laps it shows, 5 to 15.</summary>
        public int LapLogRows { get; set; } = 8;
        /// <summary>Whether the track's temperature at the end of each lap shows.</summary>
        public bool LapLogTemps { get; set; } = true;

        /// <summary>Data blocks: tiles of the numbers you pick (DataBlockCatalog lists them). Off until it's turned on.</summary>
        public bool DataBlocksEnabled { get; set; }
        /// <summary>The tiles, in order, each on or off.</summary>
        public List<TowerColumn> DataBlocks { get; set; } = new List<TowerColumn>();
        /// <summary>Tiles side by side before a new row, 1 to 8.</summary>
        public int DataBlocksPerRow { get; set; } = 4;

        /// <summary>
        /// Horizontal standings: the cars around you as a strip across the top of the screen. Off until it's turned on.
        /// </summary>
        public bool TickerEnabled { get; set; }
        /// <summary>Cars it shows, 5 to 13, with you in the middle when it can.</summary>
        public int TickerCars { get; set; } = 9;
        /// <summary>"Interval" (to the car ahead) or "You" (to you; + for a car ahead).</summary>
        public string TickerGap { get; set; } = "Interval";
        /// <summary>Only your class, in a multiclass race.</summary>
        public bool TickerClassOnly { get; set; } = true;

        /// <summary>The Overlays page's cards whose options are open (Tower, LapLog, DataBlocks, Ticker); the rest are folded away.</summary>
        public List<string> OverlaysOpen { get; set; } = new List<string>();

        /// <summary>
        /// The app launcher: other programs to start with iRacing (and close after it), from Settings › Launcher. Off
        /// until it's turned on. The running dashboard starts them when iRacing starts and closes the ones it started.
        /// </summary>
        public bool LauncherEnabled { get; set; }
        public List<LaunchApp> LauncherApps { get; set; } = new List<LaunchApp>();
        /// <summary>Start the apps when iRacing starts a session (the dashboard must be running).</summary>
        public bool LaunchWithIRacing { get; set; } = true;
        /// <summary>Close the apps the launcher started once iRacing has closed.</summary>
        public bool CloseWithIRacing { get; set; } = true;
        /// <summary>Programs to close when iRacing starts, to free the PC for it (by file name, such as chrome.exe).</summary>
        public List<CloseApp> CloseOnStart { get; set; } = new List<CloseApp>();
        /// <summary>Open the closed programs again once iRacing has closed.</summary>
        public bool ReopenClosedApps { get; set; } = true;

        public int ScreenBrightness { get; set; } = 100;

        /// <summary>The wheel screen is sent only the parts of each frame that changed (much less to send). Off sends every frame
        /// whole.</summary>
        public bool SendChangesOnly { get; set; } = true;

        /// <summary>Frames a second while racing, at most (drawn only when something changed): 60, or 30 to use less of the PC.</summary>
        public int FrameRate { get; set; } = 60;

        /// <summary>The display (Windows' name, such as \\.\DISPLAY2) the running dashboard is shown on full screen, when PcOutput is
        /// FullScreen.</summary>
        public string MonitorDevice { get; set; }

        /// <summary>
        /// Where on the PC the running dashboard is also shown: Off, Window, Overlay (over the game) or FullScreen (on
        /// MonitorDevice). Empty in settings from before it existed, where a chosen display meant full screen.
        /// </summary>
        public string PcOutput { get; set; }

        /// <summary>PcOutput as it applies: what was chosen, or for older settings full screen when a display was.</summary>
        public string EffectivePcOutput() =>
            PcOutputs.Contains(PcOutput) ? PcOutput : string.IsNullOrEmpty(MonitorDevice) ? "Off" : "FullScreen";

        public static readonly string[] PcOutputs = { "Off", "Window", "Overlay", "FullScreen" };

        /// <summary>How opaque the dashboard is over the game, 30 to 100 percent.</summary>
        public int OverlayOpacity { get; set; } = 100;

        /// <summary>Over the game, the dashboard shows only while iRacing is running (and while it's being placed or previewed).</summary>
        public bool OverlayOnlyWhileRacing { get; set; } = true;

        /// <summary>Where in iRacing the dashboard shows (Show when, at the top). Hidden elsewhere: the wheel screen black, the PC window
        /// away.</summary>
        public bool ShowInCar { get; set; } = true;
        public bool ShowOutOfCar { get; set; } = true;
        public bool ShowInGarage { get; set; } = true;
        public bool ShowSpectating { get; set; } = true;

        /// <summary>Whether the dashboard shows at this point in iRacing.</summary>
        public bool ShowsAt(CarState state)
        {
            switch (state)
            {
                case CarState.OutOfCar: return ShowOutOfCar;
                case CarState.Garage: return ShowInGarage;
                case CarState.Spectating: return ShowSpectating;
                default: return ShowInCar;
            }
        }
        public string SpeedUnit { get; set; } = "MPH";
        public string FuelUnit { get; set; } = "Liters";
        /// <summary>"Celsius" or "Fahrenheit"; empty follows the speed unit (km/h gives Celsius), as before it could be chosen.</summary>
        public string TemperatureUnit { get; set; }
        /// <summary>The sidebar page the window opens on: Dashboards, Overlays, Startup, Devices or Settings.</summary>
        public string StartPage { get; set; } = "Dashboards";
        /// <summary>Minimizing the window hides it to the notification area instead of the taskbar.</summary>
        public bool MinimizeToTray { get; set; }
        /// <summary>Asks GitHub for the latest release when the window opens. Off unless the user turns it on.</summary>
        public bool CheckForUpdates { get; set; }

        /// <summary>Extra laps of fuel counted into fuel to add (0, 0.5, 1 or 2): a margin for a slower or thirstier finish.</summary>
        public double FuelReserveLaps { get; set; }

        /// <summary>The screen size last chosen for a new dashboard when no wheel screen was found (0 until then).</summary>
        public int LastScreenWidth { get; set; }
        public int LastScreenHeight { get; set; }
        public bool AutoSwitchByDiscipline { get; set; } = true;
        public bool DiagnosticsEnabled { get; set; } = true;

        /// <summary>
        /// The Dashboards page shows the getting-started steps. Only a new install turns this on, so an upgrade never
        /// shows them; it goes off when the dashboard is first started or the card is dismissed.
        /// </summary>
        public bool ShowWelcome { get; set; }

        /// <summary>The thank-you note over the window on the very first start. Only a new install turns it on; it goes off
        /// for good when it's closed.</summary>
        public bool ShowThanks { get; set; }

        /// <summary>
        /// The version whose "What's new" card was last seen (major.minor). After an update the Dashboards page shows
        /// the card once; a new install starts at its own version, so it sees the welcome card instead.
        /// </summary>
        public string SeenVersion { get; set; } = "";

        /// <summary>
        /// Units for the region Windows is set to: mph, gallons and °F where those are the norm (the US), mph with
        /// liters and °C in the UK, and km/h, liters and °C everywhere else.
        /// </summary>
        public void UseRegionUnits(System.Globalization.RegionInfo region)
        {
            bool british = region.TwoLetterISORegionName == "GB";
            bool imperial = !region.IsMetric && !british;
            SpeedUnit = imperial || british ? "MPH" : "KPH";
            FuelUnit = imperial ? "Gallons" : "Liters";
            TemperatureUnit = imperial ? "Fahrenheit" : "Celsius";
        }

        // Before schema 6 the DV-5 and LB-10 were fixed settings. They are read once to
        // build Devices and then cleared; nothing else uses them.
        public string LedPort { get; set; }
        public bool BrowEnabled { get; set; } = true;
        public string BrowPort { get; set; }
        public int BrowLedCount { get; set; } = 20;
    }
}

namespace AlmostFastDash.Settings
{
    /// <summary>One program the launcher starts: Crew Chief, Garage 61, SimHub, a spotter, a stream tool.</summary>
    internal sealed class LaunchApp
    {
        public string Path { get; set; } = "";
        public string Arguments { get; set; } = "";
        /// <summary>Seconds to wait after the app before it, so slow starters don't fight over the disk.</summary>
        public int DelaySeconds { get; set; }
        public bool Minimized { get; set; }
        public bool Enabled { get; set; } = true;

        /// <summary>The program's name: its file name without .exe.</summary>
        public string Name => System.IO.Path.GetFileNameWithoutExtension(Path ?? "");
    }
}

namespace AlmostFastDash.Settings
{
    /// <summary>A program to close while iRacing runs: a browser, a launcher, a sync tool.</summary>
    internal sealed class CloseApp
    {
        /// <summary>Its file name (chrome.exe) or, when picked with Browse, its whole path.</summary>
        public string Path { get; set; } = "";
        public bool Enabled { get; set; } = true;
        /// <summary>End it at once rather than asking it to close (for apps that ignore a polite close or sit in the tray).</summary>
        public bool Force { get; set; }

        /// <summary>The process name: the file name without .exe.</summary>
        public string Name => System.IO.Path.GetFileNameWithoutExtension(Path ?? "");
    }
}

namespace AlmostFastDash.Settings
{
    /// <summary>One of the standings tower's columns, on or off, in the order the list keeps.</summary>
    internal sealed class TowerColumn
    {
        public string Id { get; set; } = "";
        public bool On { get; set; }
    }
}
