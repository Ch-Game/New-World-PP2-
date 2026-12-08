using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

internal static class SaveGame
{
    // OPTIONAL CHANGE: Give this file a different name for your Windows
    // practice project. LoadGame uses this same name. Renaming it won't move
    // any existing local saves or change anything on OC Games.
    internal const string LocalFile = "game-data.local.json";

    // KEEP: LoadGame uses this same slot and these same JSON options. They
    // make C# fields like Strength appear as strength in the saved JSON.
    internal const string Slot = "progress";
    internal static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        IncludeFields = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    static SaveGame()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    private const int MaxSaveBytes = 16 * 1024; // The OC Games limit.

    // KEEP THIS METHOD: It saves the entire object. Add stats to AppData.cs;
    // you don't need to list or copy those fields here.
    internal static async Task<string> WriteAsync(AppData data, bool local, GamesSaveClient cloud)
    {
        string json = JsonSerializer.Serialize(data, JsonOptions);
        if (Encoding.UTF8.GetByteCount(json) > MaxSaveBytes)
            return "save too large";

        // On OC Games the helper saves to the signed-in player's slot.
        // Wait for the reply so the game can tell if the write succeeded.
        if (!local)
            return (await cloud.SaveAsync(Slot, json)).Status;

        try
        {
            // On Windows, finish writing the temporary file before replacing
            // the previous save so a failed write doesn't leave partial JSON.
            await File.WriteAllTextAsync(LocalFile + ".tmp", json);
            File.Move(LocalFile + ".tmp", LocalFile, overwrite: true);
            return "saved";
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return "file error";
        }
    }
}
