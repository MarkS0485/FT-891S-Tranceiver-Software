using FT891S_CatControl;
using System;
using System.IO;
using System.Text.Json;
using YAESU_FT_891_Front_End;

public static class RadioStateManager
{
    private static readonly string FolderPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FT891Controller"
    );

    private static readonly string FilePath = Path.Combine(FolderPath, "radiostate.json");

    /// <summary>
    /// Saves the current RadioState instance to a JSON file in AppData.
    /// </summary>
    public static void SaveState(RadioState state)
    {
        try
        {
            if (!Directory.Exists(FolderPath))
            {
                Directory.CreateDirectory(FolderPath);
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            string jsonString = JsonSerializer.Serialize(state, options);

            // Write atomically: a crash/power-loss mid-write must not leave a half-written
            // radiostate.json that fails to parse on next launch (losing all settings).
            string tempPath = FilePath + ".tmp";
            File.WriteAllText(tempPath, jsonString);
            if (File.Exists(FilePath))
                File.Replace(tempPath, FilePath, null);
            else
                File.Move(tempPath, FilePath);
        }
        catch (Exception ex)
        {
            Log.Warn($"Failed to save radio state: {ex.Message}");
        }
    }

    /// <summary>
    /// Loads the RadioState from AppData. Returns a new default instance if the file doesn't exist.
    /// </summary>
    public static RadioState LoadState()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string jsonString = File.ReadAllText(FilePath);
                var state = JsonSerializer.Deserialize<RadioState>(jsonString);
                if (state != null)
                {
                    return state;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"Failed to load radio state: {ex.Message}");
        }

        // Return a fresh state with default values if loading fails or file is missing
        return new RadioState();
    }
}