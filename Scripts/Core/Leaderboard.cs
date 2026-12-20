using System;
using System.Collections.Generic;
using System.Text;

namespace ImmuneVector.Core
{
    public sealed class LeaderboardEntry
    {
        public string Name { get; set; } = "VECTOR";
        public int Score { get; set; }
        public int Stage { get; set; } = 1;
        public string Sector { get; set; } = "I - CARDIAC";
        public string Chassis { get; set; } = "VECTOR-01";
        public int Mutations { get; set; }
        public bool IsDaily { get; set; }
        public string Date { get; set; } = string.Empty;
    }

    public sealed class LeaderboardData
    {
        public List<LeaderboardEntry> AllTime { get; set; } = new List<LeaderboardEntry>();
        public List<LeaderboardEntry> Daily { get; set; } = new List<LeaderboardEntry>();
    }

    /// <summary>
    /// Pure-C# Top-10 Leaderboard ("Hall of Vectors") tracking All-Time and Daily Outbreak runs.
    /// Sanitizes all pilot callsigns and text fields strictly to safe ASCII for font & JSON safety.
    /// </summary>
    public sealed class LeaderboardTable
    {
        public const int MaxEntries = 10;
        public const int MaxScoreValue = 999_999_999;

        public List<LeaderboardEntry> AllTime { get; private set; } = new List<LeaderboardEntry>(MaxEntries);
        public List<LeaderboardEntry> Daily { get; private set; } = new List<LeaderboardEntry>(MaxEntries);

        public static string SanitizeName(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "VECTOR";

            var sb = new StringBuilder(12);
            bool prevSpace = true;
            for (int i = 0; i < raw.Length && sb.Length < 12; i++)
            {
                char c = char.ToUpperInvariant(raw[i]);
                bool allowed = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (allowed)
                {
                    sb.Append(c);
                    prevSpace = false;
                }
                else if (c == ' ' && !prevSpace)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
            }

            string clean = sb.ToString().Trim();
            return string.IsNullOrEmpty(clean) ? "VECTOR" : clean;
        }

        public static string SanitizeText(string? raw, int maxLen, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            var sb = new StringBuilder(Math.Min(raw.Length, maxLen));
            for (int i = 0; i < raw.Length && sb.Length < maxLen; i++)
            {
                char c = raw[i];
                if (c >= 32 && c <= 126)
                    sb.Append(c);
            }
            string clean = sb.ToString().Trim();
            return string.IsNullOrEmpty(clean) ? fallback : clean;
        }

        public void SeedDefaults()
        {
            if (AllTime.Count > 0) return;
            AllTime = new List<LeaderboardEntry>
            {
                new LeaderboardEntry { Name = "DR PASTEUR", Score = 45000, Stage = 6, Sector = "VI - MARROW", Chassis = "REAPER-PHAGE", Mutations = 5, IsDaily = false, Date = "2026-12-20" },
                new LeaderboardEntry { Name = "PHAGE-ZERO", Score = 32000, Stage = 5, Sector = "V - LYMPHATIC", Chassis = "VOLT-NEEDLE", Mutations = 4, IsDaily = false, Date = "2026-12-20" },
                new LeaderboardEntry { Name = "CYTOKINE",   Score = 21500, Stage = 4, Sector = "IV - NEURAL", Chassis = "AEGIS-CELL", Mutations = 3, IsDaily = false, Date = "2026-12-20" },
                new LeaderboardEntry { Name = "LYSOSOME",   Score = 13000, Stage = 3, Sector = "III - PULMONARY", Chassis = "VECTOR-01", Mutations = 2, IsDaily = false, Date = "2026-12-20" },
                new LeaderboardEntry { Name = "NANOBOT-01", Score = 6500,  Stage = 2, Sector = "II - VASCULAR", Chassis = "VECTOR-01", Mutations = 1, IsDaily = false, Date = "2026-12-20" }
            };
        }

        public void LoadFromData(LeaderboardData? data)
        {
            AllTime = SanitizeList(data?.AllTime);
            Daily = SanitizeList(data?.Daily);
            if (AllTime.Count == 0)
                SeedDefaults();
        }

        public LeaderboardData ExportData()
        {
            return new LeaderboardData
            {
                AllTime = SanitizeList(AllTime),
                Daily = SanitizeList(Daily)
            };
        }

        public int QualifiesRank(int score, bool daily = false)
        {
            if (score <= 0) return -1;
            int clamped = Math.Clamp(score, 0, MaxScoreValue);
            var list = daily ? Daily : AllTime;
            for (int i = 0; i < list.Count; i++)
            {
                if (clamped >= list[i].Score)
                    return i;
            }
            return list.Count < MaxEntries ? list.Count : -1;
        }

        public int Record(
            string? name,
            int score,
            int stage,
            string? sector,
            string? chassis,
            int mutations,
            bool isDaily,
            DateTime? utcNow = null)
        {
            int clampedScore = Math.Clamp(score, 0, MaxScoreValue);
            if (clampedScore <= 0) return -1;

            var entry = new LeaderboardEntry
            {
                Name = SanitizeName(name),
                Score = clampedScore,
                Stage = Math.Clamp(stage, 1, 999),
                Sector = SanitizeText(sector, 20, "I - CARDIAC"),
                Chassis = SanitizeText(chassis, 16, "VECTOR-01"),
                Mutations = Math.Clamp(mutations, 0, 99),
                IsDaily = isDaily,
                Date = (utcNow ?? DateTime.UtcNow).ToString("yyyy-MM-dd")
            };

            int allTimeRank = InsertSorted(AllTime, entry);
            int dailyRank = -1;
            if (isDaily)
                dailyRank = InsertSorted(Daily, CloneEntry(entry));

            if (allTimeRank >= 0) return allTimeRank;
            return isDaily ? dailyRank : -1;
        }

        private static int InsertSorted(List<LeaderboardEntry> list, LeaderboardEntry entry)
        {
            list.Add(entry);
            SortAndTrim(list);
            return list.IndexOf(entry);
        }

        private static List<LeaderboardEntry> SanitizeList(List<LeaderboardEntry>? raw)
        {
            var result = new List<LeaderboardEntry>(MaxEntries);
            if (raw == null) return result;
            for (int i = 0; i < raw.Count; i++)
            {
                var item = raw[i];
                if (item == null || item.Score <= 0) continue;
                result.Add(new LeaderboardEntry
                {
                    Name = SanitizeName(item.Name),
                    Score = Math.Clamp(item.Score, 0, MaxScoreValue),
                    Stage = Math.Clamp(item.Stage, 1, 999),
                    Sector = SanitizeText(item.Sector, 20, "I - CARDIAC"),
                    Chassis = SanitizeText(item.Chassis, 16, "VECTOR-01"),
                    Mutations = Math.Clamp(item.Mutations, 0, 99),
                    IsDaily = item.IsDaily,
                    Date = SanitizeText(item.Date, 16, string.Empty)
                });
            }
            SortAndTrim(result);
            return result;
        }

        private static void SortAndTrim(List<LeaderboardEntry> list)
        {
            list.Sort((a, b) =>
            {
                int cmp = b.Score.CompareTo(a.Score);
                return cmp != 0 ? cmp : b.Stage.CompareTo(a.Stage);
            });
            if (list.Count > MaxEntries)
                list.RemoveRange(MaxEntries, list.Count - MaxEntries);
        }

        private static LeaderboardEntry CloneEntry(LeaderboardEntry e) => new LeaderboardEntry
        {
            Name = e.Name,
            Score = e.Score,
            Stage = e.Stage,
            Sector = e.Sector,
            Chassis = e.Chassis,
            Mutations = e.Mutations,
            IsDaily = e.IsDaily,
            Date = e.Date
        };
    }
}
