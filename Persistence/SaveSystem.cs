using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NewWorldPP2.Entities;
using NewWorldPP2.Services.World;

namespace NewWorldPP2.Persistence
{
    public static class SaveSystem
    {
        private const string SaveFolder = "Saves";

        public sealed class LoadedGame
        {
            public PlayerCharacter Character { get; init; } = new();
            public WorldState WorldState { get; init; } = new();
            public List<Quest> Quests { get; init; } = new();
        }

        private sealed class LegacySaveData
        {
            public string Username { get; set; } = string.Empty;
            public string PasswordHash { get; set; } = string.Empty;
            public PlayerCharacter? Character { get; set; }
            public WorldState? WorldState { get; set; }
            public List<Quest>? Quests { get; set; }
        }

        public static bool SaveCharacter(PlayerCharacter pc, string username, string password)
        {
            return pc != null && SaveGame(pc, username, password, new WorldState(), new List<Quest>());
        }

        public static bool SaveGame(PlayerCharacter character, string username, string password,
            WorldState worldState, List<Quest> quests)
        {
            return WriteGame(character, username, password, worldState, quests, overwrite: false);
        }

        public static bool UpdateGame(PlayerCharacter character, string username, string password,
            WorldState worldState, List<Quest> quests)
        {
            return WriteGame(character, username, password, worldState, quests, overwrite: true);
        }

        public static bool SaveExists(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;
            if (!GameSave.Data.Deleted && string.Equals(GameSave.Data.AccountUsername, username, StringComparison.OrdinalIgnoreCase))
                return true;
            return GameSave.IsLocal && File.Exists(GetLegacyFile(username));
        }

        public static PlayerCharacter? LoadCharacter(string username, string password)
        {
            return LoadGame(username, password)?.Character;
        }

        public static LoadedGame? LoadGame(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;

            var data = GameSave.Data;
            if (!data.Deleted && string.Equals(data.AccountUsername, username, StringComparison.OrdinalIgnoreCase))
            {
                if (!PasswordsMatch(data.AccountUsername, data.PasswordHash, username, password) || data.Character == null)
                    return null;
                return ToLoadedGame(data.Character, data.WorldState, data.Quests);
            }

            if (!GameSave.IsLocal || GameSave.LoadedExistingSave)
                return null;

            var legacy = ReadLegacySave(GetLegacyFile(username));
            if (legacy?.Character == null || !PasswordsMatch(legacy.Username, legacy.PasswordHash, username, password))
                return null;

            SetData(legacy.Username, legacy.PasswordHash, legacy.Character,
                legacy.WorldState ?? new WorldState(), legacy.Quests ?? new List<Quest>());
            GameSave.SaveAsync().GetAwaiter().GetResult();
            return ToLoadedGame(legacy.Character, legacy.WorldState, legacy.Quests);
        }

        public static bool DeleteSave(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;

            var data = GameSave.Data;
            if (!data.Deleted && string.Equals(data.AccountUsername, username, StringComparison.OrdinalIgnoreCase))
            {
                if (!PasswordsMatch(data.AccountUsername, data.PasswordHash, username, password)) return false;
            }
            else
            {
                if (!GameSave.IsLocal) return false;
                var legacy = ReadLegacySave(GetLegacyFile(username));
                if (legacy == null || !PasswordsMatch(legacy.Username, legacy.PasswordHash, username, password)) return false;
                SetData(legacy.Username, legacy.PasswordHash, legacy.Character,
                    legacy.WorldState ?? new WorldState(), legacy.Quests ?? new List<Quest>());
            }

            data = GameSave.Data;
            var oldUsername = data.AccountUsername;
            var oldHash = data.PasswordHash;
            var oldCharacter = data.Character;
            var oldWorldState = data.WorldState;
            var oldQuests = data.Quests;
            var oldDeleted = data.Deleted;
            data.AccountUsername = string.Empty;
            data.PasswordHash = string.Empty;
            data.Character = null;
            data.WorldState = null;
            data.Quests = null;
            data.Deleted = true;
            if (GameSave.SaveAsync().GetAwaiter().GetResult() != "saved")
            {
                data.AccountUsername = oldUsername;
                data.PasswordHash = oldHash;
                data.Character = oldCharacter;
                data.WorldState = oldWorldState;
                data.Quests = oldQuests;
                data.Deleted = oldDeleted;
                return false;
            }

            if (GameSave.IsLocal)
            {
                var legacyFile = GetLegacyFile(username);
                if (File.Exists(legacyFile)) File.Delete(legacyFile);
            }
            return true;
        }

        private static bool WriteGame(PlayerCharacter character, string username, string password,
            WorldState worldState, List<Quest> quests, bool overwrite)
        {
            if (character == null || string.IsNullOrWhiteSpace(character.Name) || string.IsNullOrWhiteSpace(username)
                || worldState == null || quests == null)
                return false;

            var data = GameSave.Data;
            var matchingAccount = !data.Deleted && string.Equals(data.AccountUsername, username, StringComparison.OrdinalIgnoreCase);
            if (overwrite)
            {
                if (matchingAccount)
                {
                    if (!PasswordsMatch(data.AccountUsername, data.PasswordHash, username, password)) return false;
                }
                else
                {
                    if (!GameSave.IsLocal || GameSave.LoadedExistingSave)
                        return false;
                    var legacy = ReadLegacySave(GetLegacyFile(username));
                    if (legacy == null || !PasswordsMatch(legacy.Username, legacy.PasswordHash, username, password)) return false;
                }
            }
            else if (SaveExists(username) || (GameSave.LoadedExistingSave && !data.Deleted && !string.IsNullOrEmpty(data.AccountUsername)))
            {
                return false;
            }

            if (!matchingAccount && !data.Deleted && !string.IsNullOrEmpty(data.AccountUsername))
            {
                return false;
            }

            var previousUsername = data.AccountUsername;
            var previousHash = data.PasswordHash;
            var previousCharacter = data.Character;
            var previousWorldState = data.WorldState;
            var previousQuests = data.Quests;
            var previousDeleted = data.Deleted;
            SetData(username, matchingAccount ? data.PasswordHash : ComputeHash(username, password), character, worldState, quests);
            var status = GameSave.SaveAsync().GetAwaiter().GetResult();
            if (status == "saved") return true;

            data.AccountUsername = previousUsername;
            data.PasswordHash = previousHash;
            data.Character = previousCharacter;
            data.WorldState = previousWorldState;
            data.Quests = previousQuests;
            data.Deleted = previousDeleted;
            return false;
        }

        private static void SetData(string username, string passwordHash, PlayerCharacter? character,
            WorldState worldState, List<Quest> quests)
        {
            var data = GameSave.Data;
            data.AccountUsername = username;
            data.PasswordHash = passwordHash;
            data.Character = character;
            data.WorldState = worldState;
            data.Quests = quests;
            data.Deleted = false;
        }

        private static LoadedGame ToLoadedGame(PlayerCharacter character, WorldState? worldState, List<Quest>? quests)
        {
            character.NormalizeProgression();
            character.RecalculateDerivedStats();
            return new LoadedGame
            {
                Character = character,
                WorldState = worldState ?? new WorldState(),
                Quests = quests ?? new List<Quest>()
            };
        }

        private static LegacySaveData? ReadLegacySave(string file)
        {
            try
            {
                if (!File.Exists(file)) return null;
                return JsonSerializer.Deserialize<LegacySaveData>(File.ReadAllText(file, Encoding.UTF8), CreateOptions());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                return null;
            }
        }

        private static bool PasswordsMatch(string storedUsername, string storedHash, string username, string password)
        {
            return string.Equals(storedUsername, username, StringComparison.OrdinalIgnoreCase)
                && string.Equals(ComputeHash(storedUsername, password), storedHash, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetLegacyFile(string username) => Path.Combine(SaveFolder, Sanitize(username) + ".json");

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions();
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        private static string Sanitize(string username)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(username.Length);
            foreach (var c in username)
                sb.Append(Array.IndexOf(invalid, c) >= 0 ? '_' : c);
            return sb.ToString().ToLowerInvariant();
        }

        private static string ComputeHash(string username, string password)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes((username ?? string.Empty) + ":" + (password ?? string.Empty)));
            return Convert.ToHexStringLower(hash);
        }
    }
}
