using FT891S_CatControl;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using static YAESU_FT_891_Front_End.MyStructs;
using static YAESU_FT_891_Front_End.RigStateChanges;
using YAESU_FT_891_Front_End.Models;

namespace YAESU_FT_891_Front_End
{ 
    public class StationSeekClass
    {
        public Int32 ID;
        public long Frequency;
        public int NumTimesEmpty;
        public int SignalStrength;
    }

    public class StationSeek
    {
        public List<StationSeekClass> StationSeekActiveList = new List<StationSeekClass>();
        public int LastSMeterReading;
        public int LastSMeterRawReading;
        public bool IsScanning = false;
        public bool RequestToStopScanning = false;

        MainWindow mainWindow;
        public StationSeek(MainWindow mainWindow)
        {
            this.mainWindow = mainWindow;
        }
        public void AddActiveStation(StationSeekClass ssc)
        {
            StationSeekActiveList.Add(ssc);
        }

        public void RemoveInactiveStation(StationSeekClass ssc)
        {
            StationSeekActiveList.Remove(ssc);
        }

        public async Task SeekActiveStations(MainWindow mainWindow, long startFrequency, long endFrequency, int freqStep, int signalStrengthThreshold, Label FoundStationCountLabel)
        {
            if (IsScanning) return;

            IsScanning = true;

            var window = Application.Current.MainWindow as MainWindow;
            // try/finally so a fault mid-scan can't leave IsScanning stuck true, the blur
            // overlay up, and the poll loop stopped (which would block all future scans).
            try
            {
            window.RigBlurVFOCanvas.Visibility = Visibility.Visible;
            window.RigBlurVFOCanvasBlurEffect.Radius = 4;

            StationSeekActiveList.Clear();
            mainWindow.StationScopeListView.Items.Clear();

            mainWindow._catManager.StopOutgoingDataLoop();

            await Task.Delay(100);

            await mainWindow._catManager.SendCatCommandAsync("RG", new object[] { 0, 30 }, mainWindow._catManager.OutGoingDataLoopDelay);

            await mainWindow._catManager.SendCatCommandAsync("FA", new object[] { startFrequency }, mainWindow._catManager.OutGoingDataLoopDelay);

            await Task.Delay(100);

            if (mainWindow.TransceiverTXRXState == TransceiverStates.RadioTXOff)
            {
                await mainWindow._catManager.SendCatCommandAsync("RM", new object[] { (int)MeterTypes.DependsOnFrontPanelMETER }, mainWindow._catManager.OutGoingDataLoopDelay);
            }

            await Task.Delay(100);

            Int32 PositionInTheList = 1;

            for (long freq = startFrequency; freq <= endFrequency; freq += freqStep)
            {
                if (freq != startFrequency) await mainWindow._catManager.SendCatCommandAsync("FA", new object[] { freq }, 5);

                mainWindow.frequencyManagement.SetFrequencyUI(MemorySlot.MemorySlots.VFO_A, freq, mainWindow.MainFrequencyTextBlock);
                mainWindow.LargeFrequencyDisplay.Frequency = freq;

                if (mainWindow.TransceiverTXRXState == TransceiverStates.RadioTXOff)
                {
                    if (freq != startFrequency) await mainWindow._catManager.SendCatCommandAsync("RM", new object[] { (int)MeterTypes.DependsOnFrontPanelMETER }, 5);
                }

                window.RigBlurVFOCanvas.Visibility = Visibility.Visible;
                window.RigBlurVFOCanvasBlurEffect.Radius = 4;

                if (mainWindow.ConsoleDebugLevel == ConsoleDebugLevels.CurrentDebug)
                {
                    Log.Debug("FT891S_CatManager.currentRadioState.CurrentMeterReading is ");
                    Log.Debug(FT891S_CatManager.currentRadioState.CurrentMeterReading);
                    Log.Debug("signalStrengthThreshold is ");
                    Log.Debug(signalStrengthThreshold);
                }

                if (MainWindow.GetSMeterInteger(FT891S_CatManager.currentRadioState.CurrentMeterReading) >= signalStrengthThreshold)
                {
                    StationSeekClass station = new StationSeekClass { ID = PositionInTheList, Frequency = freq, NumTimesEmpty = 0, SignalStrength = FT891S_CatManager.currentRadioState.CurrentMeterReading };
                    AddActiveStation(station);
                    UpdateFoundStationCountLabel(FoundStationCountLabel, StationSeekActiveList.Count.ToString());
                    mainWindow.StationScopeListView.Items.Add(new StationScope(mainWindow, station, mainWindow.frequencyManagement));
                    PositionInTheList++;
                }

                if (RequestToStopScanning)
                {
                    await mainWindow._catManager.SendCatCommandAsync("RG", new object[] { 0, 0 }, mainWindow._catManager.OutGoingDataLoopDelay);
                    return; // finally restores flags/UI and restarts the poll loop
                }
            }

            if (RigMode != RadioMode.FM)
                await mainWindow._catManager.SendCatCommandAsync("RG", new object[] { 0, 0 }, mainWindow._catManager.OutGoingDataLoopDelay);
            else
                _ = mainWindow._catManager.SendRawAsync("SQ015");

            await Task.Delay(20);

            if (mainWindow.ConsoleDebugLevel == ConsoleDebugLevels.All)
            {
                Log.Debug("StationSeekActiveList Count is ");
                Log.Debug(StationSeekActiveList.Count);
            }
            await Task.Delay(20);

            if (mainWindow.StationScopeListView.Items.Count > 0)
            {
                mainWindow.StationScopeListView.SelectedItem = mainWindow.StationScopeListView.Items[0];
                mainWindow.StationScopeListView.ScrollIntoView(mainWindow.StationScopeListView.Items[0]);

                UpdateFoundStationCountLabel(FoundStationCountLabel, "1 of " + StationSeekActiveList.Count);
            }
            else
            {
                UpdateFoundStationCountLabel(FoundStationCountLabel, "No Stations Found!");
            }
            }
            catch (Exception ex)
            {
                Log.Warn($"Station seek failed: {ex.Message}");
            }
            finally
            {
                IsScanning = false;
                RequestToStopScanning = false;
                if (window != null) window.RigBlurVFOCanvas.Visibility = Visibility.Hidden;
                mainWindow._catManager.StartOutgoingDataLoop();
            }
        }

        public void UpdateFoundStationCountLabel(Label FoundStationCountLabel, string foundStationCountLabel)
        {
            FoundStationCountLabel.Content = foundStationCountLabel;
        }
    }
}