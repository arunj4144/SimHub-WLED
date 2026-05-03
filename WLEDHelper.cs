using System;
using System.Collections.Generic;
using System.Net.Sockets;

namespace Halcyon.WLED
{
    public class WLEDHelper
    {
        private string host;
        private int port;
        public int LedAmount { get; set; }
        public int Offset    { get; set; }
        public bool Mirror   { get; set; }
        public bool Center   { get; set; }

        // 4-zone RPM colors
        public (int, int, int) Zone1Color { get; set; }
        public (int, int, int) Zone2Color { get; set; }
        public (int, int, int) Zone3Color { get; set; }
        public (int, int, int) Zone4Color { get; set; }
        public (int, int, int) ShiftColor { get; set; }

        // Flag colors
        public (int, int, int) YellowFlagColor { get; set; }
        public (int, int, int) BlueFlagColor   { get; set; }
        public (int, int, int) GreenFlagColor  { get; set; }
        public (int, int, int) RedFlagColor    { get; set; }

        // RPM range
        public int  RpmMinPercent { get; set; }
        public bool AdaptiveRpm   { get; set; }
        private double _adaptiveRpmFloor = -1; // learned idle RPM

        // Shift trigger
        public bool   BlinkOnShift        { get; set; }
        public string ShiftTriggerMode    { get; set; }
        public int    ShiftTriggerPercent { get; set; }
        public int    ShiftTriggerRpm     { get; set; }

        // Flag zones
        public bool FlagSideOnly    { get; set; }
        public int  FlagZonePercent { get; set; }

        // Solid color mode: all active LEDs share the same color from the current RPM%
        public bool SolidRpmColor { get; set; }

        // Separator LEDs: black pixel at each zone boundary (standard L-to-R mode only)
        public bool SeparatorLeds { get; set; }

        // --- Flag timing: reset blink phase when flag first appears ---
        private string _lastFlag      = "";
        private long   _flagStartTick = 0; // ms when current flag was first seen

        private UdpClient LedClient { get; set; }

        public WLEDHelper(string host, int port)
        {
            this.host = host;
            this.port = port;
            LedClient = new UdpClient(host, port);
        }

        public void UpdateSettings(WLEDSettings settings)
        {
            Zone1Color = ParseColor(settings.colorZone1);
            Zone2Color = ParseColor(settings.colorZone2);
            Zone3Color = ParseColor(settings.colorZone3);
            Zone4Color = ParseColor(settings.colorZone4);
            ShiftColor = ParseColor(settings.colorShift);

            YellowFlagColor = ParseColor(settings.colorYellowFlag);
            BlueFlagColor   = ParseColor(settings.colorBlueFlag);
            GreenFlagColor  = ParseColor(settings.colorGreenFlag);
            RedFlagColor    = ParseColor(settings.colorRedFlag);

            RpmMinPercent = settings.rpmMinPercent;
            AdaptiveRpm   = settings.adaptiveRpm;

            BlinkOnShift        = settings.blinkOnShift;
            ShiftTriggerMode    = settings.shiftTriggerMode;
            ShiftTriggerPercent = settings.shiftTriggerPercent;
            ShiftTriggerRpm     = settings.shiftTriggerRpm;

            FlagSideOnly    = settings.flagSideOnly;
            FlagZonePercent = settings.flagZonePercent;

            SolidRpmColor = settings.solidRpmColor;
            SeparatorLeds = settings.separatorLeds;
        }

        // ----------------------------------------------------------------
        // Returns the color for a LED at position [0..1] along the lit range
        // t = 0.0 → Zone1 color, t = 1.0 → Zone4 color, with smooth blending
        // ----------------------------------------------------------------
        private (int, int, int) GetZoneColor(double t)
        {
            t = Math.Max(0, Math.Min(1, t));

            // 4 control points at t = 0, 0.333, 0.667, 1.0
            // Interpolate smoothly between adjacent zones
            (int, int, int)[] colors = { Zone1Color, Zone2Color, Zone3Color, Zone4Color };
            double scaled = t * 3.0;           // maps [0,1] → [0,3]
            int    lo     = (int)scaled;
            double frac   = scaled - lo;

            if (lo >= 3) return colors[3];     // clamp at end
            return LerpColor(colors[lo], colors[lo + 1], frac);
        }

        // Returns a single solid color based on current RPM fraction [0..1]
        // Used when SolidRpmColor is enabled — ALL lit LEDs get this same color
        private (int, int, int) GetRpmColor(double rpmFraction)
        {
            return GetZoneColor(Math.Max(0, Math.Min(1, rpmFraction)));
        }

        // Linear interpolation between two RGB colors
        private (int, int, int) LerpColor((int, int, int) a, (int, int, int) b, double t)
        {
            return (
                (int)(a.Item1 + (b.Item1 - a.Item1) * t),
                (int)(a.Item2 + (b.Item2 - a.Item2) * t),
                (int)(a.Item3 + (b.Item3 - a.Item3) * t)
            );
        }

        private (int, int, int) ParseColor(string hex)
        {
            try
            {
                var c = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
                return (c.R, c.G, c.B);
            }
            catch { return (0, 0, 0); }
        }

        public bool ShouldShift(double rpm, double maxRpm)
        {
            if (ShiftTriggerMode == "RPM")
                return rpm >= ShiftTriggerRpm;
            else
                return maxRpm > 0 && (rpm / maxRpm * 100.0) >= ShiftTriggerPercent;
        }

        // ----------------------------------------------------------------
        // Main render call
        // ----------------------------------------------------------------
        public void ShowRpm(double rpm, double maxRpm, string activeFlag, long currentTicks)
        {
            // --- Adaptive RPM floor ---
            // Learn the lowest non-zero RPM seen (idle floor) while game is running
            if (AdaptiveRpm && rpm > 0)
            {
                if (_adaptiveRpmFloor < 0)
                    _adaptiveRpmFloor = rpm;
                else
                    _adaptiveRpmFloor = Math.Min(_adaptiveRpmFloor, rpm);
            }

            // Effective RPM floor as a fraction of maxRpm
            double rpmFloor = 0;
            if (AdaptiveRpm && _adaptiveRpmFloor > 0 && maxRpm > 0)
                rpmFloor = _adaptiveRpmFloor / maxRpm; // e.g. 0.10 for 10% idle
            else if (maxRpm > 0)
                rpmFloor = RpmMinPercent / 100.0;

            // --- Flag blink: reset phase each time a new flag appears ---
            if (activeFlag != _lastFlag)
            {
                _lastFlag      = activeFlag;
                _flagStartTick = currentTicks; // phase 0 = ON
            }

            int left     = Offset;
            int right    = LedAmount + Offset;
            int totalLeds = LedAmount;

            int flagZoneLeds = (int)(totalLeds * (FlagZonePercent / 100.0));
            flagZoneLeds = Math.Max(1, Math.Min(flagZoneLeds, totalLeds / 2));

            // RPM zone shrinks when flags occupy the ends (side-only mode)
            bool flagActive = !string.IsNullOrEmpty(activeFlag);
            int rpmLeft  = left  + (FlagSideOnly && flagActive ? flagZoneLeds : 0);
            int rpmRight = right - (FlagSideOnly && flagActive ? flagZoneLeds : 0);
            int rpmZoneSize = rpmRight - rpmLeft;

            bool shouldShift = ShouldShift(rpm, maxRpm);

            // How many LEDs light up (above idle floor)
            double rpmFraction = maxRpm > 0 ? rpm / maxRpm : 0;
            int scaledAmount = 0;
            if (rpmFraction > rpmFloor && rpmZoneSize > 0)
            {
                double effective = (rpmFraction - rpmFloor) / (1.0 - rpmFloor);
                effective = Math.Max(0, Math.Min(1, effective));
                scaledAmount = (int)(effective * rpmZoneSize);
            }

            var data = new List<byte>();
            data.Add(0x01); // WARLS mode
            data.Add(0x01); // 1s timeout

            // ---- Shift blinker or RPM bar ----
            if (shouldShift)
            {
                bool on = !BlinkOnShift || (currentTicks % 200) < 100;
                var c = on ? ShiftColor : (0, 0, 0);
                for (int i = rpmLeft; i < rpmRight; i++)
                {
                    data.Add(BitConverter.GetBytes(i)[0]);
                    data.AddRange(ColorToByteList(c));
                }
            }
            else
            {
                if (Center)
                {
                    // Grow from center outward.
                    // Color is based on how far each LED is from the center
                    // as a fraction of the *half-zone* — so t tracks RPM%, not position.
                    int mid        = (rpmLeft + rpmRight) / 2;
                    int halfZone   = rpmZoneSize / 2;          // max LEDs each side
                    int halfLit    = scaledAmount / 2;         // lit LEDs each side
                    int leftBorder = mid - halfLit;
                    int rightBorder= mid + halfLit;

                    // In solid mode, ALL lit LEDs share the same color from current RPM%
                    double rpmEffective = halfZone > 0 ? (double)halfLit / halfZone : 0;
                    var solidColor = GetRpmColor(rpmEffective);

                    for (int i = rpmLeft; i < rpmRight; i++)
                    {
                        bool lit = (i >= leftBorder && i < rightBorder);
                        (int, int, int) ledColor;
                        if (!lit)
                        {
                            ledColor = (0, 0, 0);
                        }
                        else if (SolidRpmColor)
                        {
                            ledColor = solidColor;
                        }
                        else
                        {
                            // Distance from center, normalised to [0,1] over the half-zone
                            double distFromCenter = Math.Abs(i - mid);
                            double t = halfZone > 0 ? distFromCenter / halfZone : 0;
                            ledColor = GetZoneColor(t);
                        }
                        data.Add(BitConverter.GetBytes(i)[0]);
                        data.AddRange(ColorToByteList(ledColor));
                    }
                }
                else if (Mirror)
                {
                    // Grow from right edge; color based on distance from right edge
                    int border = rpmRight - scaledAmount;

                    // In solid mode, all lit LEDs share the same color from current RPM%
                    double rpmEffective = rpmZoneSize > 0 ? (double)scaledAmount / rpmZoneSize : 0;
                    var solidColor = GetRpmColor(rpmEffective);

                    for (int i = rpmLeft; i < rpmRight; i++)
                    {
                        bool lit = (i >= border);
                        (int, int, int) ledColor;
                        if (!lit)
                        {
                            ledColor = (0, 0, 0);
                        }
                        else if (SolidRpmColor)
                        {
                            ledColor = solidColor;
                        }
                        else
                        {
                            // t = 0 at far right edge, 1 at left — invert so brightest is outermost
                            double t = rpmZoneSize > 0
                                ? (double)(rpmRight - 1 - i) / rpmZoneSize
                                : 0;
                            ledColor = GetZoneColor(1.0 - t);
                        }
                        data.Add(BitConverter.GetBytes(i)[0]);
                        data.AddRange(ColorToByteList(ledColor));
                    }
                }
                else
                {
                    // Standard left-to-right fill
                    int border = rpmLeft + scaledAmount;

                    // In solid mode, all lit LEDs share the same color from current RPM%
                    double rpmEffective = rpmZoneSize > 0 ? (double)scaledAmount / rpmZoneSize : 0;
                    var solidColor = GetRpmColor(rpmEffective);

                    // Separator positions: black LEDs at 25%, 50%, 75% of the total zone
                    // (absolute indices, independent of how many LEDs are lit)
                    var separatorSet = new System.Collections.Generic.HashSet<int>();
                    if (SeparatorLeds && rpmZoneSize > 3)
                    {
                        separatorSet.Add(rpmLeft + rpmZoneSize / 4);
                        separatorSet.Add(rpmLeft + rpmZoneSize / 2);
                        separatorSet.Add(rpmLeft + 3 * rpmZoneSize / 4);
                    }

                    for (int i = rpmLeft; i < rpmRight; i++)
                    {
                        bool lit = (i < border);
                        bool isSeparator = separatorSet.Contains(i);

                        (int, int, int) ledColor;
                        if (!lit || isSeparator)
                        {
                            ledColor = (0, 0, 0);
                        }
                        else if (SolidRpmColor)
                        {
                            ledColor = solidColor;
                        }
                        else
                        {
                            // t: position within the full zone so the color spectrum is stable
                            double t = rpmZoneSize > 0
                                ? (double)(i - rpmLeft) / rpmZoneSize
                                : 0;
                            ledColor = GetZoneColor(t);
                        }
                        data.Add(BitConverter.GetBytes(i)[0]);
                        data.AddRange(ColorToByteList(ledColor));
                    }
                }
            }

            // ---- Flag side LEDs ----
            if (flagActive)
            {
                // Phase is relative to when the flag first appeared → always starts ON
                long elapsed = currentTicks - _flagStartTick;
                bool isBlinkOn = (elapsed % 600) < 300;

                (int, int, int) flagColor = (0, 0, 0);
                if (isBlinkOn)
                {
                    switch (activeFlag)
                    {
                        case "Yellow": flagColor = YellowFlagColor; break;
                        case "Blue":   flagColor = BlueFlagColor;   break;
                        case "Green":  flagColor = GreenFlagColor;  break;
                        case "Red":    flagColor = RedFlagColor;    break;
                    }
                }

                if (FlagSideOnly)
                {
                    for (int i = left; i < left + flagZoneLeds; i++)
                    {
                        data.Add(BitConverter.GetBytes(i)[0]);
                        data.AddRange(ColorToByteList(flagColor));
                    }
                    for (int i = right - flagZoneLeds; i < right; i++)
                    {
                        data.Add(BitConverter.GetBytes(i)[0]);
                        data.AddRange(ColorToByteList(flagColor));
                    }
                }
                else
                {
                    for (int i = left; i < right; i++)
                    {
                        data.Add(BitConverter.GetBytes(i)[0]);
                        data.AddRange(ColorToByteList(flagColor));
                    }
                }
            }

            var dataArray = data.ToArray();
            LedClient.Send(dataArray, dataArray.Length);
        }

        private List<byte> ColorToByteList((int, int, int) color)
        {
            return new List<byte>
            {
                BitConverter.GetBytes(color.Item1)[0],
                BitConverter.GetBytes(color.Item2)[0],
                BitConverter.GetBytes(color.Item3)[0]
            };
        }
    }
}
