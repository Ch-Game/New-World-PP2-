using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

// Any class in this game can use GameSave.Data. There is one AppData object
// per game process. Changing fields only changes memory until you call SaveAsync.
public static class GameSave
{
    private static readonly GamesSaveClient cloud = new GamesSaveClient();
    private static readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
    private static AppData? data;
    private static bool canSave;

    public static AppData Data => data ?? throw new InvalidOperationException("Initialize GameSave in Main first.");
    public static bool IsLocal { get; private set; }
    public static bool LoadedExistingSave { get; private set; }

    // KEEP: Call once at startup, before any code reads GameSave.Data.
    public static async Task InitializeAsync(string[] args)
    {
        await gate.WaitAsync();
        try
        {
            if (data != null)
                return;

            IsLocal = Array.IndexOf(args, "--local") >= 0 || !OperatingSystem.IsLinux();
            if (IsLocal)
                Console.WriteLine("Practice save: " + Path.GetFullPath(SaveGame.LocalFile));

            LoadGame.Result result = await LoadGame.ReadAsync(IsLocal, cloud);
            // Record the result before creating any temporary state. If the
            // load failed, players can play but cannot overwrite the save.
            canSave = result.State != LoadGame.Status.Failed;
            LoadedExistingSave = result.State == LoadGame.Status.Loaded;
            data = result.Data ?? new AppData();

            if (LoadedExistingSave && !data.Deleted)
                Console.WriteLine(IsLocal ? "Loaded local save." : "Loaded cloud save.");
            else if (!canSave)
                Console.WriteLine("Could not load a compatible save. Play without saving.");
        }
        finally
        {
            gate.Release();
        }
    }

    // Call from a menu action or checkpoint. The entire AppData is saved.
    public static async Task<string> SaveAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (data == null || !canSave)
                return "load required";
            if (!LoadGame.HasValidStats(data))
                return "invalid";

            // Keep using the same cloud client so it can check save revisions.
            string status = await SaveGame.WriteAsync(data, IsLocal, cloud);
            if (status == "conflict" || status == "unavailable")
                canSave = false;
            return status;
        }
        finally
        {
            gate.Release();
        }
    }
}
