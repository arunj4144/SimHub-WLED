using System.Windows;
using System.Windows.Controls;

namespace Halcyon.WLED
{
    public partial class SettingsControl : UserControl
    {
        public WLED Plugin { get; }

        public SettingsControl()
        {
            InitializeComponent();
        }

        public SettingsControl(WLED plugin) : this()
        {
            this.Plugin = plugin;

            // Strip
            UrlInput.Text  = Plugin.Settings.stripUrl;
            PortInput.Text = Plugin.Settings.stripPort.ToString();
            LedAmout.Text  = Plugin.Settings.ledAmount.ToString();
            LedOffset.Text = Plugin.Settings.offset.ToString();
            Mirror.IsChecked = Plugin.Settings.mirror;
            Center.IsChecked = Plugin.Settings.center;

            // RPM
            AdaptiveRpm.IsChecked  = Plugin.Settings.adaptiveRpm;
            RpmMinPercent.Text     = Plugin.Settings.rpmMinPercent.ToString();
            SolidRpmColor.IsChecked = Plugin.Settings.solidRpmColor;

            // Zone colors
            ColorZone1.Text = Plugin.Settings.colorZone1;
            ColorZone2.Text = Plugin.Settings.colorZone2;
            ColorZone3.Text = Plugin.Settings.colorZone3;
            ColorZone4.Text = Plugin.Settings.colorZone4;
            SeparatorLeds.IsChecked = Plugin.Settings.separatorLeds;

            // Shift
            BlinkOnShift.IsChecked   = Plugin.Settings.blinkOnShift;
            bool isByRpm             = Plugin.Settings.shiftTriggerMode == "RPM";
            ShiftTriggerMode.SelectedIndex = isByRpm ? 1 : 0;
            ShiftTriggerValue.Text   = isByRpm
                ? Plugin.Settings.shiftTriggerRpm.ToString()
                : Plugin.Settings.shiftTriggerPercent.ToString();
            ShiftTriggerLabel.Text   = isByRpm ? "Shift at (absolute RPM)" : "Shift at (% of maxRPM)";
            ColorShift.Text          = Plugin.Settings.colorShift;

            // Flags
            FlagSideOnly.IsChecked  = Plugin.Settings.flagSideOnly;
            FlagZonePercent.Text    = Plugin.Settings.flagZonePercent.ToString();
            ColorYellowFlag.Text    = Plugin.Settings.colorYellowFlag;
            ColorBlueFlag.Text      = Plugin.Settings.colorBlueFlag;
            ColorGreenFlag.Text     = Plugin.Settings.colorGreenFlag;
            ColorRedFlag.Text       = Plugin.Settings.colorRedFlag;
        }

        private void ShiftTriggerMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ShiftTriggerLabel == null) return;
            bool isByRpm = (ShiftTriggerMode.SelectedIndex == 1);
            ShiftTriggerLabel.Text = isByRpm ? "Shift at (absolute RPM)" : "Shift at (% of maxRPM)";
        }

        private void Apply(object sender, RoutedEventArgs e)
        {
            SimHub.Logging.Current.Info("Apply Settings");

            // Strip
            Plugin.Settings.stripUrl  = UrlInput.Text;
            Plugin.Settings.stripPort = int.Parse(PortInput.Text);
            Plugin.Settings.ledAmount = int.Parse(LedAmout.Text);
            Plugin.Settings.offset    = int.Parse(LedOffset.Text);
            Plugin.Settings.mirror    = (bool)Mirror.IsChecked;
            Plugin.Settings.center    = (bool)Center.IsChecked;

            // RPM
            Plugin.Settings.adaptiveRpm   = (bool)AdaptiveRpm.IsChecked;
            Plugin.Settings.rpmMinPercent = int.Parse(RpmMinPercent.Text);
            Plugin.Settings.solidRpmColor = (bool)SolidRpmColor.IsChecked;

            // Zone colors
            Plugin.Settings.colorZone1 = ColorZone1.Text;
            Plugin.Settings.colorZone2 = ColorZone2.Text;
            Plugin.Settings.colorZone3 = ColorZone3.Text;
            Plugin.Settings.colorZone4 = ColorZone4.Text;
            Plugin.Settings.separatorLeds = (bool)SeparatorLeds.IsChecked;

            // Shift
            Plugin.Settings.blinkOnShift = (bool)BlinkOnShift.IsChecked;
            bool isByRpm = (ShiftTriggerMode.SelectedIndex == 1);
            Plugin.Settings.shiftTriggerMode = isByRpm ? "RPM" : "Percent";
            int triggerValue = int.Parse(ShiftTriggerValue.Text);
            if (isByRpm) Plugin.Settings.shiftTriggerRpm     = triggerValue;
            else         Plugin.Settings.shiftTriggerPercent = triggerValue;
            Plugin.Settings.colorShift = ColorShift.Text;

            // Flags
            Plugin.Settings.flagSideOnly    = (bool)FlagSideOnly.IsChecked;
            Plugin.Settings.flagZonePercent = int.Parse(FlagZonePercent.Text);
            Plugin.Settings.colorYellowFlag = ColorYellowFlag.Text;
            Plugin.Settings.colorBlueFlag   = ColorBlueFlag.Text;
            Plugin.Settings.colorGreenFlag  = ColorGreenFlag.Text;
            Plugin.Settings.colorRedFlag    = ColorRedFlag.Text;

            Plugin.LedHelper.UpdateSettings(Plugin.Settings);
        }

        private void ColorInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!(sender is TextBox textBox)) return;
            var rect = this.FindName(textBox.Name + "Preview") as System.Windows.Shapes.Rectangle;
            if (rect == null) return;
            try
            {
                var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(textBox.Text);
                rect.Fill = new System.Windows.Media.SolidColorBrush(color);
            }
            catch { }
        }
    }
}
