using NewWorldPP2.Entities;
using NewWorldPP2.Services.World;

// One AppData object contains the progress your game keeps between runs.
public class AppData
{
    // KEEP: This version describes the save format, not the player's level.
    internal const int SaveFormatVersion = 1;
    public int Version = SaveFormatVersion;

    public string AccountUsername = string.Empty;
    public string PasswordHash = string.Empty;
    public PlayerCharacter? Character;
    public WorldState? WorldState;
    public List<Quest>? Quests;
    public bool Deleted;
}
