using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

internal static class LoadGame
{
    internal enum Status { Missing, Loaded, Failed }
    internal sealed record Result(Status State, AppData? Data = null);

    // KEEP: A missing save is safe to start from. A failed load must not
    // be treated as missing, or the game could overwrite existing progress.
    internal static async Task<Result> ReadAsync(bool local, GamesSaveClient cloud)
    {
        try
        {
            string json;
            if (local)
            {
                json = await File.ReadAllTextAsync(SaveGame.LocalFile);
            }
            else
            {
                // Use the same cloud client to read and write. It remembers
                // which save we loaded so we don't overwrite a newer one.
                GamesSaveClient.Reply reply = await cloud.LoadAsync(SaveGame.Slot);
                if (reply.Status == "missing")
                    return new Result(Status.Missing);
                if (reply.Status != "found" || !reply.Data.HasValue)
                    return new Result(Status.Failed);
                json = reply.Data.Value.GetRawText();
            }

            AppData? data = JsonSerializer.Deserialize<AppData>(json, SaveGame.JsonOptions);
            if (data == null || !HasValidStats(data))
                return new Result(Status.Failed);

            if (data.Deleted)
                return new Result(Status.Loaded, data);

            return new Result(Status.Loaded, data);
        }
        catch (FileNotFoundException) when (local)
        {
            return new Result(Status.Missing);
        }
        catch (Exception error) when (error is IOException || error is JsonException || error is UnauthorizedAccessException)
        {
            return new Result(Status.Failed);
        }
    }

    // CHANGE FOR YOUR GAME: Check rules that matter for your own stats.
    // Use these same checks before writing, so we can reload what we save.
    internal static bool HasValidStats(AppData data)
    {
        return data.Version == AppData.SaveFormatVersion &&
                (data.Deleted ||
                (!string.IsNullOrWhiteSpace(data.AccountUsername) &&
                 data.PasswordHash?.Length == 64 &&
                 data.Character != null && !string.IsNullOrWhiteSpace(data.Character.Name) &&
                 data.Character.Level >= 1 && data.Character.Gold >= 0 &&
                 data.WorldState != null && data.Quests != null));
    }
}
