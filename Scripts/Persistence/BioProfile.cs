using System;
using System.IO;
using System.Text;
using System.Text.Json;
using Godot;
using ImmuneVector.Core;

namespace ImmuneVector.Persistence
{
    public enum GraphicsQuality : byte
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    public sealed class BioProfileData
    {
        public int BankedEnzymes { get; set; }
        public int HighScore { get; set; }
        public int BestStage { get; set; } = 1;
        public int DailyBestDate { get; set; }
        public int DailyBestScore { get; set; }
        public int UnlockedChassisMask { get; set; } = 1; // Vector-01 unlocked by default
        public int SelectedChassis { get; set; }
        public int UpgradeSpeedLv { get; set; }
        public int UpgradeClotLv { get; set; }
        public int UpgradeFeverLv { get; set; }
        public int UpgradeNodeLuckLv { get; set; }
        public int ActivePactMask { get; set; }
        public int UnlockedAchievementMask { get; set; }
        public int GraphicsQuality { get; set; } = -1; // -1 = auto platform default
        public bool MusicMuted { get; set; }
        public bool SfxMuted { get; set; }
        public bool HapticsEnabled { get; set; } = true;
        public int DiveMode { get; set; }
        public int TouchVisibility { get; set; }
        public string PilotName { get; set; } = "VECTOR";
    }

    /// <summary>
    /// Atomic JSON persistence for meta-progression (user://bio_profile.json) and mid-run session saves
    /// (user://active_session.json), with safe .bak recovery and WebAssembly compatibility.
    /// </summary>
    public sealed class BioProfileStore
    {
        private const string ProfilePath = "user://bio_profile.json";
        private const string SessionPath = "user://active_session.json";
        private const string LeaderboardPath = "user://leaderboard.json";
        private const int MaxFileBytes = 256 * 1024;

        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
        {
            WriteIndented = true,
            MaxDepth = 8
        };

        public BioProfileData Data { get; private set; } = new BioProfileData();
        public RunSessionSnapshot? SavedSession { get; private set; }
        public LeaderboardTable Leaderboard { get; } = new LeaderboardTable();

        public bool HasSavedSession => SavedSession != null;

        public void Load()
        {
            Data = LoadJson<BioProfileData>(ProfilePath) ?? new BioProfileData();
            SanitizeProfile(Data);
            SavedSession = LoadJson<RunSessionSnapshot>(SessionPath);
            if (SavedSession != null && (SavedSession.StageNumber < 1 || SavedSession.Lives < 1))
                SavedSession = null;
            var lbData = LoadJson<LeaderboardData>(LeaderboardPath);
            Leaderboard.LoadFromData(lbData);
            if (lbData == null)
                SaveLeaderboard();
        }

        public void SaveLeaderboard()
        {
            SaveJsonAtomic(LeaderboardPath, Leaderboard.ExportData());
        }

        public int RecordLeaderboardRun(
            string? pilotName,
            int score,
            int stage,
            string sector,
            string chassis,
            int mutations,
            bool isDaily)
        {
            string cleanName = LeaderboardTable.SanitizeName(string.IsNullOrWhiteSpace(pilotName) ? Data.PilotName : pilotName);
            Data.PilotName = cleanName;
            int rank = Leaderboard.Record(cleanName, score, stage, sector, chassis, mutations, isDaily);
            SaveLeaderboard();
            SaveProfile();
            return rank;
        }

        public void SaveProfile()
        {
            SanitizeProfile(Data);
            SaveJsonAtomic(ProfilePath, Data);
        }

        public void SaveSession(RunSessionSnapshot snapshot)
        {
            SavedSession = snapshot;
            SaveJsonAtomic(SessionPath, snapshot);
        }

        public void ClearSession()
        {
            SavedSession = null;
            DeleteFileSafe(SessionPath);
        }

        public GraphicsQuality EffectiveQuality
        {
            get
            {
                if (Data.GraphicsQuality >= 0 && Data.GraphicsQuality <= 3)
                    return (GraphicsQuality)Data.GraphicsQuality;
                bool isMobileOrWeb = OperatingSystem.IsAndroid() || OperatingSystem.IsBrowser() || OS.HasFeature("web") || OS.HasFeature("mobile");
                return isMobileOrWeb ? GraphicsQuality.Medium : GraphicsQuality.High;
            }
            set => Data.GraphicsQuality = (int)value;
        }

        public bool IsChassisUnlocked(NanobotChassisId id) => (Data.UnlockedChassisMask & (1 << (int)id)) != 0;

        public bool TryUnlockOrSelectChassis(NanobotChassisId id)
        {
            if (IsChassisUnlocked(id))
            {
                Data.SelectedChassis = (int)id;
                SaveProfile();
                return true;
            }
            int cost = RoguelikeCatalog.GetChassis(id).UnlockCost;
            if (Data.BankedEnzymes < cost) return false;
            Data.BankedEnzymes -= cost;
            Data.UnlockedChassisMask |= (1 << (int)id);
            Data.SelectedChassis = (int)id;
            SaveProfile();
            return true;
        }

        public static int UpgradeCost(int currentLevel) => 45 + currentLevel * 55;

        public bool TryBuyUpgrade(int slotIndex)
        {
            int cur = slotIndex switch
            {
                0 => Data.UpgradeSpeedLv,
                1 => Data.UpgradeClotLv,
                2 => Data.UpgradeFeverLv,
                3 => Data.UpgradeNodeLuckLv,
                _ => 4
            };
            if (cur >= 4) return false;
            int cost = UpgradeCost(cur);
            if (Data.BankedEnzymes < cost) return false;

            Data.BankedEnzymes -= cost;
            switch (slotIndex)
            {
                case 0: Data.UpgradeSpeedLv++; break;
                case 1: Data.UpgradeClotLv++; break;
                case 2: Data.UpgradeFeverLv++; break;
                case 3: Data.UpgradeNodeLuckLv++; break;
            }
            SaveProfile();
            return true;
        }

        public void TogglePact(BioHazardPact pact)
        {
            Data.ActivePactMask ^= (int)pact;
            SaveProfile();
        }

        public bool IsAchievementUnlocked(AchievementId id) => (Data.UnlockedAchievementMask & (1 << (int)id)) != 0;

        public bool UnlockAchievement(AchievementId id)
        {
            if (IsAchievementUnlocked(id)) return false;
            Data.UnlockedAchievementMask |= (1 << (int)id);
            SaveProfile();
            return true;
        }

        public int UnlockedAchievementCount()
        {
            int count = 0;
            for (int i = 0; i < RoguelikeCatalog.AchievementCount; i++)
            {
                if ((Data.UnlockedAchievementMask & (1 << i)) != 0) count++;
            }
            return count;
        }

        public RunSetup BuildStandardRunSetup()
        {
            return new RunSetup
            {
                Chassis = (NanobotChassisId)Math.Clamp(Data.SelectedChassis, 0, RoguelikeCatalog.ChassisCount - 1),
                Pacts = (BioHazardPact)Data.ActivePactMask,
                UpgradeSpeedLv = Data.UpgradeSpeedLv,
                UpgradeClotLv = Data.UpgradeClotLv,
                UpgradeFeverLv = Data.UpgradeFeverLv,
                UpgradeNodeLuckLv = Data.UpgradeNodeLuckLv,
                IsDailyOutbreak = false
            };
        }

        public RunSetup BuildDailyRunSetup()
        {
            var setup = RoguelikeCatalog.CreateDailyOutbreak(DateTime.UtcNow);
            setup.UpgradeSpeedLv = Data.UpgradeSpeedLv;
            setup.UpgradeClotLv = Data.UpgradeClotLv;
            setup.UpgradeFeverLv = Data.UpgradeFeverLv;
            setup.UpgradeNodeLuckLv = Data.UpgradeNodeLuckLv;
            return setup;
        }

        public void RecordRunRewards(int runScore, int runEnzymesDelta, int stageReached, bool isDaily, int dailySeed)
        {
            if (runEnzymesDelta > 0)
                Data.BankedEnzymes = Math.Clamp(Data.BankedEnzymes + runEnzymesDelta, 0, 999999);
            if (runScore > Data.HighScore)
                Data.HighScore = runScore;
            if (stageReached > Data.BestStage)
                Data.BestStage = stageReached;
            if (isDaily)
            {
                if (dailySeed != Data.DailyBestDate || runScore > Data.DailyBestScore)
                {
                    Data.DailyBestDate = dailySeed;
                    Data.DailyBestScore = runScore;
                }
            }
            SaveProfile();
        }

        private static void SanitizeProfile(BioProfileData d)
        {
            d.BankedEnzymes = Math.Clamp(d.BankedEnzymes, 0, 999999);
            d.HighScore = Math.Clamp(d.HighScore, 0, 99999999);
            d.BestStage = Math.Clamp(d.BestStage, 1, 999);
            d.UnlockedChassisMask = (d.UnlockedChassisMask | 1) & 0x0F;
            d.SelectedChassis = Math.Clamp(d.SelectedChassis, 0, RoguelikeCatalog.ChassisCount - 1);
            if ((d.UnlockedChassisMask & (1 << d.SelectedChassis)) == 0)
                d.SelectedChassis = 0;
            d.UpgradeSpeedLv = Math.Clamp(d.UpgradeSpeedLv, 0, 4);
            d.UpgradeClotLv = Math.Clamp(d.UpgradeClotLv, 0, 4);
            d.UpgradeFeverLv = Math.Clamp(d.UpgradeFeverLv, 0, 4);
            d.UpgradeNodeLuckLv = Math.Clamp(d.UpgradeNodeLuckLv, 0, 4);
            d.ActivePactMask &= 0x0F;
            d.UnlockedAchievementMask &= 0xFF;
            d.DiveMode = Math.Clamp(d.DiveMode, 0, 1);
            d.TouchVisibility = Math.Clamp(d.TouchVisibility, 0, 2);
            d.PilotName = LeaderboardTable.SanitizeName(d.PilotName);
        }

        private static T? LoadJson<T>(string resPath) where T : class
        {
            string? text = ReadTextSafe(resPath) ?? ReadTextSafe(resPath + ".bak");
            if (string.IsNullOrWhiteSpace(text)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(text, JsonOpts);
            }
            catch
            {
                string? bak = ReadTextSafe(resPath + ".bak");
                if (string.IsNullOrWhiteSpace(bak)) return null;
                try { return JsonSerializer.Deserialize<T>(bak, JsonOpts); }
                catch { return null; }
            }
        }

        private static string WebStorageKey(string resPath) => resPath switch
        {
            ProfilePath => "profile",
            SessionPath => "session",
            LeaderboardPath => "leaderboard",
            _ => resPath.Replace("user://", string.Empty).Replace(".json", string.Empty)
        };

        private static string? ReadTextSafe(string resPath)
        {
            try
            {
                if (OperatingSystem.IsBrowser() || OS.HasFeature("web"))
                {
                    string key = WebStorageKey(resPath);
                    var v = JavaScriptBridge.Eval($"window.__ivStorageGet ? window.__ivStorageGet('{key}') : '';");
                    if (v.VariantType == Variant.Type.String)
                    {
                        string b64 = v.AsString();
                        if (!string.IsNullOrWhiteSpace(b64))
                        {
                            try
                            {
                                byte[] bytes = Convert.FromBase64String(b64);
                                if (bytes.Length > 0 && bytes.Length <= MaxFileBytes)
                                    return Encoding.UTF8.GetString(bytes);
                            }
                            catch { }
                        }
                    }
                }

                if (!Godot.FileAccess.FileExists(resPath)) return null;
                using var fa = Godot.FileAccess.Open(resPath, Godot.FileAccess.ModeFlags.Read);
                if (fa == null || fa.GetLength() > MaxFileBytes) return null;
                return fa.GetAsText();
            }
            catch
            {
                return null;
            }
        }

        private static void SaveJsonAtomic<T>(string resPath, T value)
        {
            try
            {
                string json = JsonSerializer.Serialize(value, JsonOpts);
                string globalPath = ProjectSettings.GlobalizePath(resPath);
                if (!OperatingSystem.IsBrowser() && !OS.HasFeature("web") && !string.IsNullOrEmpty(globalPath))
                {
                    string? dir = Path.GetDirectoryName(globalPath);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    string tmp = globalPath + ".tmp";
                    string bak = globalPath + ".bak";
                    byte[] utf8 = Encoding.UTF8.GetBytes(json);
                    using (var fs = new FileStream(tmp, FileMode.Create, System.IO.FileAccess.Write, FileShare.None))
                    {
                        fs.Write(utf8, 0, utf8.Length);
                        fs.Flush(flushToDisk: true);
                    }
                    if (File.Exists(globalPath))
                        File.Copy(globalPath, bak, true);
                    File.Move(tmp, globalPath, true);
                    return;
                }

                // WebAssembly: synchronous base64 localStorage commit (survives itch.io reloads!) + FileAccess mirror
                if (OperatingSystem.IsBrowser() || OS.HasFeature("web"))
                {
                    try
                    {
                        string key = WebStorageKey(resPath);
                        string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
                        JavaScriptBridge.Eval($"window.__ivStorageSet && window.__ivStorageSet('{key}','{b64}');");
                    }
                    catch { }
                }

                using var fa = Godot.FileAccess.Open(resPath, Godot.FileAccess.ModeFlags.Write);
                fa?.StoreString(json);
                fa?.Flush();
            }
            catch
            {
                // Ignore storage quota / sandbox write errors safely
            }
        }

        private static void DeleteFileSafe(string resPath)
        {
            try
            {
                if (OperatingSystem.IsBrowser() || OS.HasFeature("web"))
                {
                    try
                    {
                        string key = WebStorageKey(resPath);
                        JavaScriptBridge.Eval($"window.__ivStorageDel && window.__ivStorageDel('{key}');");
                    }
                    catch { }
                }

                string globalPath = ProjectSettings.GlobalizePath(resPath);
                if (!OperatingSystem.IsBrowser() && !OS.HasFeature("web") && !string.IsNullOrEmpty(globalPath))
                {
                    if (File.Exists(globalPath)) File.Delete(globalPath);
                    if (File.Exists(globalPath + ".bak")) File.Delete(globalPath + ".bak");
                    if (File.Exists(globalPath + ".tmp")) File.Delete(globalPath + ".tmp");
                    return;
                }
                if (Godot.FileAccess.FileExists(resPath))
                {
                    DirAccess.RemoveAbsolute(resPath);
                }
            }
            catch
            {
                // Non-fatal
            }
        }
    }
}
