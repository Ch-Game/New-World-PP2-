#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

// One client per game instance. No packages, credentials, or network access.
public sealed class GamesSaveClient
{
    private const string Folder = "/tmp/oc-game-saves/";
    private const int MaxBytes = 20 * 1024;
    private readonly Dictionary<string, string?> revisions = new();
    private readonly SemaphoreSlim gate = new(1);
    private FileStream? writer;
    private FileStream? reader;
    private bool disabled;

    public sealed record Reply(string Status, JsonElement? Data = null, string? Revision = null);

    private static bool ValidSlot(string slot) => slot is "progress" or "slot2" or "slot3";

    public async Task<Reply> LoadAsync(string slot = "progress")
    {
        if (!ValidSlot(slot)) return new("invalid");
        await gate.WaitAsync();
        try
        {
            var result = await SendAsync(new { op = "load", slot });
            if (result.Status is "found" or "missing") revisions[slot] = result.Revision;
            else revisions.Remove(slot);
            return result;
        }
        finally { gate.Release(); }
    }

    public async Task<Reply> SaveAsync(string slot, string json)
    {
        if (!ValidSlot(slot) || Encoding.UTF8.GetByteCount(json) > 16 * 1024) return new("invalid");
        await gate.WaitAsync();
        try
        {
            if (!revisions.TryGetValue(slot, out var revision)) return new("invalid");
            using var payload = JsonDocument.Parse(json);
            var result = await SendAsync(new { op = "save", slot, revision, requestId = Guid.NewGuid().ToString(), data = payload.RootElement });
            if (result.Status == "saved") revisions[slot] = result.Revision;
            if (result.Status is "conflict" or "unavailable") revisions.Remove(slot);
            return result;
        }
        catch (JsonException) { return new("invalid"); }
        finally { gate.Release(); }
    }

    private async Task<Reply> SendAsync(object request)
    {
        if (disabled || !OperatingSystem.IsLinux() || !File.Exists(Folder + "request") || !File.Exists(Folder + "reply")) return new("unavailable");
        var message = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(request, new JsonSerializerOptions {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }) + "\n");
        if (message.Length > MaxBytes + 1) return new("invalid");
        try
        {
            // O_RDWR opens a Linux FIFO without blocking for the other end.
            writer ??= new FileStream(Folder + "request", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, 4096, true);
            reader ??= new FileStream(Folder + "reply", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, 4096, true);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(14));
            return await ExchangeAsync(message, timeout.Token).WaitAsync(timeout.Token);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or OperationCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            // An indeterminate write is never reported as saved or silently retried
            // with a different revision. Reopen the game to reconnect and reload.
            disabled = true;
            return new("unavailable");
        }
    }

    private async Task<Reply> ExchangeAsync(byte[] message, CancellationToken token)
    {
        await writer!.WriteAsync(message, token);
        await writer.FlushAsync(token);
        var one = new byte[1];
        using var line = new MemoryStream();
        while (await reader!.ReadAsync(one, token) == 1 && one[0] != 10)
        {
            if (line.Length >= MaxBytes) return new("unavailable");
            line.WriteByte(one[0]);
        }
        using var response = JsonDocument.Parse(line.ToArray());
        var root = response.RootElement;
        return new(root.GetProperty("status").GetString() ?? "unavailable",
            root.TryGetProperty("data", out var data) ? data.Clone() : null,
            root.TryGetProperty("revision", out var revision) ? revision.GetString() : null);
    }
}
