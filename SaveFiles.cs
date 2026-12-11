using System;
using System.IO;
using System.Text.Json;

namespace Ashvale;

/// <summary>
/// Reads and writes the game's save files in the player's own app data folder, so the game can
/// save wherever it is installed: %LOCALAPPDATA%\Ashvale on Windows, ~/Library/Application
/// Support/Ashvale on macOS and ~/.local/share/Ashvale on Linux. A file that can't be read or
/// written never crashes the game
/// </summary>
public static class SaveFiles
{
    private static readonly JsonSerializerOptions WRITE_OPTIONS = new() { WriteIndented = true };

    /// <summary>
    /// The folder the save files go in
    /// </summary>
    public static string Folder { get; } = FindFolder();

    /// <summary>
    /// Whether a save file exists
    /// </summary>
    /// <param name="fileName">The file's name, like "ashvale_save.json"</param>
    /// <returns>Whether it is there</returns>
    public static bool Exists(string fileName) => File.Exists(Path.Combine(Folder, fileName));

    /// <summary>
    /// Writes something out to a save file as JSON
    /// </summary>
    /// <param name="fileName">The file's name</param>
    /// <typeparam name="T">The type being saved</typeparam>
    /// <param name="data">What to save</param>
    /// <returns>Whether it was saved</returns>
    public static bool Write<T>(string fileName, T data)
    {
        string path = Path.Combine(Folder, fileName);
        string temporaryPath = path + ".tmp";

        try
        {
            Directory.CreateDirectory(Folder);

            // written to the side first, so a crash partway through can't leave a broken file
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(data, WRITE_OPTIONS));
            File.Move(temporaryPath, path, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads a save file
    /// </summary>
    /// <typeparam name="T">The type that was saved</typeparam>
    /// <param name="fileName">The file's name</param>
    /// <returns>What was saved, or null if there is no file or it can't be read</returns>
    public static T Read<T>(string fileName) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(Folder, fileName)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException
                                      or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Deletes a save file, if it is there
    /// </summary>
    /// <param name="fileName">The file's name</param>
    public static void Delete(string fileName)
    {
        try
        {
            File.Delete(Path.Combine(Folder, fileName));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // a file that can't be deleted is left where it is
        }
    }

    /// <summary>
    /// Finds the player's app data folder, or the game's own folder on a computer without one
    /// </summary>
    /// <returns>The folder</returns>
    private static string FindFolder()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return string.IsNullOrEmpty(appData) ? AppContext.BaseDirectory : Path.Combine(appData, "Ashvale");
    }
}
