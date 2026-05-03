using GameReaderCommon;
using SimHub.Plugins;
using System;
using System.Windows.Media;

namespace Halcyon.WLED
{
    [PluginDescription("WLED things")]
    [PluginAuthor("Halcyon")]
    [PluginName("WLED")]
    public class WLED : IPlugin, IDataPlugin, IWPFSettingsV2
    {
        public WLEDSettings Settings;

        public WLEDHelper LedHelper { get; set; }

        /// <summary>
        /// Instance of the current plugin manager
        /// </summary>
        public PluginManager PluginManager { get; set; }

        /// <summary>
        /// Gets the left menu icon. Icon must be 24x24 and compatible with black and white display.
        /// </summary>
        public ImageSource PictureIcon => this.ToIcon(Properties.Resources.sdkmenuicon);

        /// <summary>
        /// Gets a short plugin title to show in left menu. Return null if you want to use the title as defined in PluginName attribute.
        /// </summary>
        public string LeftMenuTitle => "WLED";

        /// <summary>
        /// Called one time per game data update, contains all normalized game data,
        /// raw data are intentionnally "hidden" under a generic object type (A plugin SHOULD NOT USE IT)
        ///
        /// This method is on the critical path, it must execute as fast as possible and avoid throwing any error
        ///
        /// </summary>
        /// <param name="pluginManager"></param>
        /// <param name="data">Current game data, including current and previous data frame.</param>
        public void DataUpdate(PluginManager pluginManager, ref GameData data)
        { 
            LedHelper.LedAmount = Settings.ledAmount;
            LedHelper.Offset = Settings.offset;
            LedHelper.Mirror = Settings.mirror;
            LedHelper.Center = Settings.center;

            if (!data.GameRunning)
            {
                return;
            }

            var rpm = Convert.ToDouble(data.NewData.Rpms);
            var maxRpm = Convert.ToDouble(data.NewData.MaxRpm);

            string activeFlag = "";
            try {
                if (Convert.ToDouble(pluginManager.GetPropertyValue("DataCorePlugin.GameData.Flag_Yellow") ?? 0) > 0) activeFlag = "Yellow";
                else if (Convert.ToDouble(pluginManager.GetPropertyValue("DataCorePlugin.GameData.Flag_Red") ?? 0) > 0) activeFlag = "Red";
                else if (Convert.ToDouble(pluginManager.GetPropertyValue("DataCorePlugin.GameData.Flag_Blue") ?? 0) > 0) activeFlag = "Blue";
                else if (Convert.ToDouble(pluginManager.GetPropertyValue("DataCorePlugin.GameData.Flag_Green") ?? 0) > 0) activeFlag = "Green";
            } catch {
                // Ignore if flags are not supported by the current game
            }

            long currentTicks = DateTime.Now.Ticks / TimeSpan.TicksPerMillisecond;

            LedHelper.ShowRpm(rpm, maxRpm, activeFlag, currentTicks);
        }

        /// <summary>
        /// Called at plugin manager stop, close/dispose anything needed here !
        /// Plugins are rebuilt at game change
        /// </summary>
        /// <param name="pluginManager"></param>
        public void End(PluginManager pluginManager)
        {
            // Save settings
            this.SaveCommonSettings("GeneralSettings", Settings);
        }

        /// <summary>
        /// Returns the settings control, return null if no settings control is required
        /// </summary>
        /// <param name="pluginManager"></param>
        /// <returns></returns>
        public System.Windows.Controls.Control GetWPFSettingsControl(PluginManager pluginManager)
        {
            return new SettingsControl(this);
        }

        /// <summary>
        /// Called once after plugins startup
        /// Plugins are rebuilt at game change
        /// </summary>
        /// <param name="pluginManager"></param>
        public void Init(PluginManager pluginManager)
        {
            SimHub.Logging.Current.Info("Starting plugin");

            // Load settings
            Settings = this.ReadCommonSettings<WLEDSettings>("GeneralSettings", () => new WLEDSettings());

            LedHelper = new WLEDHelper(Settings.stripUrl, Settings.stripPort);
            LedHelper.LedAmount = Settings.ledAmount;
            LedHelper.UpdateSettings(Settings);
        }
    }
}