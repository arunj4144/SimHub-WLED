namespace Halcyon.WLED
{
    /// <summary>
    /// Settings class, make sure it can be correctly serialized using JSON.net
    /// </summary>
    public class WLEDSettings
    {
        public string stripUrl = "wled-table.local";
        public int stripPort = 21324;

        public int ledAmount = 60;
        public int offset = 0;

        public bool mirror = false;
        public bool center = false;

        // RPM display: LEDs only light up above this % of maxRpm (0-100)
        // Set to 0 to use adaptive mode (auto-calibrates to idle RPM)
        public int rpmMinPercent = 0;
        public bool adaptiveRpm = true; // auto-detect idle floor

        // 4-zone RPM colors: low → zone2 → zone3 → high
        public string colorZone1 = "#0000FF"; // Blue  (0-25% of active range)
        public string colorZone2 = "#00FF00"; // Green (25-50%)
        public string colorZone3 = "#FFFF00"; // Yellow(50-75%)
        public string colorZone4 = "#FF0000"; // Red   (75-100%)

        // Shift blinker color
        public string colorShift = "#FF0000";

        // Flag colors
        public string colorYellowFlag = "#FFFF00";
        public string colorBlueFlag   = "#0000FF";
        public string colorGreenFlag  = "#00FF00";
        public string colorRedFlag    = "#FF0000";

        // Shift trigger: "Percent" or "RPM"
        public string shiftTriggerMode    = "Percent";
        public int    shiftTriggerPercent = 90;
        public int    shiftTriggerRpm     = 7000;
        public bool   blinkOnShift        = true;

        // Flags: show on outer LEDs only, RPM bar unaffected
        public bool flagSideOnly    = true;
        public int  flagZonePercent = 15; // % of total LEDs on each end

        // Solid color mode: all lit LEDs share the same color derived from current RPM%
        // (instead of each LED having its own position-based zone color)
        public bool solidRpmColor = false;

        // Separator LEDs: insert 1 black pixel at each zone boundary in standard (L-to-R) mode
        // (useful for physical diffuser setups)
        public bool separatorLeds = false;
    }
}