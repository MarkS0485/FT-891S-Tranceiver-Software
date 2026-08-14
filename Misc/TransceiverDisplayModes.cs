using FT891S_CatControl;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using static YAESU_FT_891_Front_End.MyStructs;

namespace YAESU_FT_891_Front_End
{
    public struct TransceiverModes //are nothing to do with Tab Item
    {
        public const int BootUp = 0;
        public const int MainWaterfall = 1;
        public const int StationScope = 2;
        public const int NoiseFilters = 3;
        public const int MorseCode = 4;
        public const int FunctionMenu = 10;
        public const int CatCommandLog = 11;
        public const int Settings = 12;
    }
    public class TransceiverMode
    {
        public int ID;
        public String ShortName;
        public String LongName;
        public bool HasTabItem;
    }
    public class TransceiverDisplayModes
    {
        public TransceiverMode CurrentTransceiverMode;
        public TransceiverMode LastTransceiverMode;

        public static Dictionary<int, TransceiverMode> TransceiverModesDictionary = new Dictionary<int, TransceiverMode>();

        MainWindow mainWindow;
        public TransceiverDisplayModes(MainWindow mainWindow)
        {
            this.mainWindow = mainWindow;

            SetupTransceiverModes();
        }

        private void SetupTransceiverModes()
        {
            // The dictionary is static; guard so a second construction doesn't throw on
            // duplicate keys.
            if (TransceiverModesDictionary.Count > 0) return;

            TransceiverMode BootUp = new TransceiverMode { ID = TransceiverModes.BootUp, ShortName = "BOOT UP", LongName = "BOOT UP", HasTabItem = true };
            TransceiverModesDictionary.Add(TransceiverModes.BootUp, BootUp);

            TransceiverMode MainWaterfall = new TransceiverMode { ID = TransceiverModes.MainWaterfall, ShortName = "SPEC SCOPE", LongName = "SPECTRUM SCOPE", HasTabItem = true };
            TransceiverModesDictionary.Add(TransceiverModes.MainWaterfall, MainWaterfall);

            TransceiverMode StationScope = new TransceiverMode { ID = TransceiverModes.StationScope, ShortName = "STA SCOPE", LongName = "STATION SCOPE", HasTabItem = true };
            TransceiverModesDictionary.Add(TransceiverModes.StationScope, StationScope);

            TransceiverMode NoiseFilters = new TransceiverMode { ID = TransceiverModes.NoiseFilters, ShortName = "FILTERS", LongName = "NOISE FILTERS", HasTabItem = true };
            TransceiverModesDictionary.Add(TransceiverModes.NoiseFilters, NoiseFilters);

            TransceiverMode MorseCode = new TransceiverMode { ID = TransceiverModes.MorseCode, ShortName = "DECODER", LongName = "CW DECODER", HasTabItem = true };
            TransceiverModesDictionary.Add(TransceiverModes.MorseCode, MorseCode);

            TransceiverMode FunctionMenu = new TransceiverMode { ID = TransceiverModes.FunctionMenu, ShortName = "FUNCTION", LongName = "FUNCTION MENU", HasTabItem = false };
            TransceiverModesDictionary.Add(TransceiverModes.FunctionMenu, FunctionMenu);

            TransceiverMode CatCommandLog = new TransceiverMode { ID = TransceiverModes.CatCommandLog, ShortName = "EVENT LOG", LongName = "EVENT LOG", HasTabItem = false };
            TransceiverModesDictionary.Add(TransceiverModes.CatCommandLog, CatCommandLog);

            TransceiverMode Settings = new TransceiverMode { ID = TransceiverModes.Settings, ShortName = "SETTINGS", LongName = "SETTINGS", HasTabItem = false };
            TransceiverModesDictionary.Add(TransceiverModes.Settings, Settings);
        }

        public void SwitchToTransceiverMode(int tranceiverMode)
        {
            if (TransceiverModesDictionary.TryGetValue(tranceiverMode, out TransceiverMode GotTransceiverMode))
            {
                if (GotTransceiverMode.HasTabItem)
                {
                    mainWindow.TabControlTabControl.SelectedIndex = tranceiverMode;
                }

                CurrentTransceiverMode = GotTransceiverMode;
                mainWindow.TransceiverModeLabel.Content = GotTransceiverMode.ShortName;
                mainWindow.TabControlDescriptionLabel.Content = GotTransceiverMode.LongName;

                Log.Debug("SwitchToADisplayMode = ");
                Log.Debug(GotTransceiverMode.ID);
            }
            else
            {
                // GotTransceiverMode is null here — log the requested id, not the (null) result.
                Log.Debug("SwitchToADisplayMode = ");
                Log.Debug(tranceiverMode);
                Log.Debug(" Not found");
            }
        }
        public void ToggleTransceiverMode(int tranceiverMode)
        {

            if (tranceiverMode == TransceiverModes.BootUp)
            {
                tranceiverMode = TransceiverModes.MainWaterfall;
            }
            else if (tranceiverMode == TransceiverModes.MainWaterfall)
            {
                tranceiverMode = TransceiverModes.StationScope;
            }
            else if (tranceiverMode == TransceiverModes.StationScope)
            {
                tranceiverMode = TransceiverModes.NoiseFilters;
            }
            else if (tranceiverMode == TransceiverModes.NoiseFilters)
            {
                tranceiverMode = TransceiverModes.MorseCode;
            }
            else if (tranceiverMode == TransceiverModes.MorseCode)
            {
                tranceiverMode = TransceiverModes.MainWaterfall;
            }

            SwitchToTransceiverMode(tranceiverMode);
        }
    }
}
