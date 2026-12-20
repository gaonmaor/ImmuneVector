using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public enum MutationId : byte
    {
        CryoWake = 0,
        MicroCauterize = 1,
        WitchTimeGraze = 2,
        VolatileSeam = 3,
        ArcPerimeter = 4,
        EnzymeSiphon = 5,
        HyperFilament = 6,
        OverclockClot = 7,
        TurretAmplifier = 8,
        LeechShield = 9,
        LaserMatrix = 10,
        BioMagnet = 11,
        StemRepair = 12,
        PhaseDash = 13,
        ChainLysis = 14,
        BioDecoy = 15,
        ReaperEdge = 16,
        StaticWeb = 17
    }

    public enum ApexSpliceId : byte
    {
        AbsoluteZeroShatter = 0, // CryoWake + VolatileSeam
        ChronoScalpel = 1,       // WitchTimeGraze + HyperFilament
        TeslaMembrane = 2,       // ArcPerimeter + OverclockClot
        GoldenSymbiosis = 3,     // EnzymeSiphon + LeechShield
        ImmortalShell = 4,       // StemRepair + MicroCauterize
        PrismOverdrive = 5,      // PhaseDash + LaserMatrix
        CytokineStorm = 6        // ChainLysis + TurretAmplifier
    }

    public enum MythicCoreId : byte
    {
        PhoenixMembrane = 0,
        MirrorNanobot = 1,
        SingularityPulse = 2,
        AegisReactor = 3
    }

    public enum NanobotChassisId : byte
    {
        Vector01 = 0,
        AegisCell = 1,
        VoltNeedle = 2,
        ReaperPhage = 3
    }

    [Flags]
    public enum BioHazardPact : byte
    {
        None = 0,
        HyperRegrowth = 1 << 0,
        DoublePhages = 1 << 1,
        EnragedStart = 1 << 2,
        FragileFilament = 1 << 3
    }

    public enum OrganBossKind : byte
    {
        CardiacApex = 0,
        VascularLeech = 1,
        AlveolarSpore = 2,
        MyelinWeaver = 3,
        CytokineTwins = 4,
        PrionCrystal = 5,
        HepaticHydra = 6,
        RenalColossus = 7
    }

    public enum AchievementId : byte
    {
        FirstPurify = 0,
        Surgical40 = 1,
        UntouchedOrgan = 2,
        BioReactionMaster = 3,
        ApexSpliceAwakened = 4,
        MythicCoreClaimed = 5,
        TwinSever = 6,
        DailyChampion = 7
    }

    public readonly struct MutationDef
    {
        public readonly MutationId Id;
        public readonly string Title;
        public readonly string Tag;
        public readonly string Desc;
        public readonly MutationId? SplicePartner;
        public readonly ApexSpliceId? SpliceResult;

        public MutationDef(
            MutationId id,
            string title,
            string tag,
            string desc,
            MutationId? splicePartner = null,
            ApexSpliceId? spliceResult = null)
        {
            Id = id;
            Title = title;
            Tag = tag;
            Desc = desc;
            SplicePartner = splicePartner;
            SpliceResult = spliceResult;
        }
    }

    public readonly struct ChassisDef
    {
        public readonly NanobotChassisId Id;
        public readonly string Name;
        public readonly string Tagline;
        public readonly int UnlockCost;
        public readonly int BaseLives;
        public readonly float SpeedMult;
        public readonly float ShieldDrainMult;
        public readonly float RewardMult;
        public readonly bool StartsWithClotAegis;
        public readonly MutationId? StarterMutation;

        public ChassisDef(
            NanobotChassisId id,
            string name,
            string tagline,
            int unlockCost,
            int baseLives,
            float speedMult,
            float shieldDrainMult,
            float rewardMult,
            bool startsWithClotAegis,
            MutationId? starterMutation)
        {
            Id = id;
            Name = name;
            Tagline = tagline;
            UnlockCost = unlockCost;
            BaseLives = baseLives;
            SpeedMult = speedMult;
            ShieldDrainMult = shieldDrainMult;
            RewardMult = rewardMult;
            StartsWithClotAegis = startsWithClotAegis;
            StarterMutation = starterMutation;
        }
    }

    public sealed class RunSetup
    {
        public NanobotChassisId Chassis { get; set; } = NanobotChassisId.Vector01;
        public BioHazardPact Pacts { get; set; } = BioHazardPact.None;
        public int UpgradeSpeedLv { get; set; }
        public int UpgradeClotLv { get; set; }
        public int UpgradeFeverLv { get; set; }
        public int UpgradeNodeLuckLv { get; set; }
        public bool IsDailyOutbreak { get; set; }
        public int DailySeed { get; set; }
        public string DailyLabel { get; set; } = string.Empty;
        public MutationId? DailyStarterMutation { get; set; }
    }

    public sealed class RunSessionSnapshot
    {
        public int StageNumber { get; set; } = 1;
        public int Score { get; set; }
        public int Enzymes { get; set; }
        public int Lives { get; set; } = 5;
        public int RunMaxLives { get; set; } = 5;
        public int Chassis { get; set; }
        public int Pacts { get; set; }
        public int UpgradeSpeedLv { get; set; }
        public int UpgradeClotLv { get; set; }
        public int UpgradeFeverLv { get; set; }
        public int UpgradeNodeLuckLv { get; set; }
        public bool IsDailyOutbreak { get; set; }
        public int DailySeed { get; set; }
        public string DailyLabel { get; set; } = string.Empty;
        public List<int> Mutations { get; set; } = new List<int>();
        public List<int> ApexSplices { get; set; } = new List<int>();
        public List<int> MythicCores { get; set; } = new List<int>();
        public bool PhoenixUsed { get; set; }
        public bool PendingDraft { get; set; }
        public string SavedAtUtc { get; set; } = string.Empty;
        public int ClearedStages { get; set; }
    }

    public sealed class DraftOption
    {
        public MutationId Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Tag { get; init; } = string.Empty;
        public string Desc { get; init; } = string.Empty;
        public ApexSpliceId? CompletesSplice { get; init; }
        public string SpliceHint { get; init; } = string.Empty;
    }

    public static class RoguelikeCatalog
    {
        public const int MutationCount = 18;
        public const int ApexSpliceCount = 7;
        public const int MythicCoreCount = 4;
        public const int ChassisCount = 4;
        public const int AchievementCount = 8;

        public static readonly MutationDef[] Mutations =
        {
            new MutationDef(MutationId.CryoWake, "CRYO-WAKE", "CHILL",
                "Cutting trail chills nearby viruses by 42%.",
                MutationId.VolatileSeam, ApexSpliceId.AbsoluteZeroShatter),
            new MutationDef(MutationId.MicroCauterize, "MICRO-CAUTERIZE", "ARMOR",
                "Lower permanent Cauterize threshold to 11%.",
                MutationId.StemRepair, ApexSpliceId.ImmortalShell),
            new MutationDef(MutationId.WitchTimeGraze, "WITCH-TIME GRAZE", "CHRONO",
                "Near-miss grazes slow viruses for 1.3s.",
                MutationId.HyperFilament, ApexSpliceId.ChronoScalpel),
            new MutationDef(MutationId.VolatileSeam, "VOLATILE SEAM", "BLAST",
                "Closing cuts blast nearby enemy bolts.",
                MutationId.CryoWake, ApexSpliceId.AbsoluteZeroShatter),
            new MutationDef(MutationId.ArcPerimeter, "ARC PERIMETER", "VOLT",
                "Wall movement zaps nearby Phage crawlers.",
                MutationId.OverclockClot, ApexSpliceId.TeslaMembrane),
            new MutationDef(MutationId.EnzymeSiphon, "ENZYME SIPHON", "FEVER",
                "+45% Enzymes and faster Fever trigger.",
                MutationId.LeechShield, ApexSpliceId.GoldenSymbiosis),
            new MutationDef(MutationId.HyperFilament, "HYPER-FILAMENT", "SPEED",
                "+18% cutting speed and crisp corner boost.",
                MutationId.WitchTimeGraze, ApexSpliceId.ChronoScalpel),
            new MutationDef(MutationId.OverclockClot, "OVERCLOCK CLOT", "SHIELD",
                "-35% Clot cooldown and +0.4s shield.",
                MutationId.ArcPerimeter, ApexSpliceId.TeslaMembrane),
            new MutationDef(MutationId.TurretAmplifier, "TURRET AMP", "TURRET",
                "Bio-Turrets fire 40% faster twin bolts.",
                MutationId.ChainLysis, ApexSpliceId.CytokineStorm),
            new MutationDef(MutationId.LeechShield, "LEECH SHIELD", "SUSTAIN",
                "Popping viruses restores +25 Shield.",
                MutationId.EnzymeSiphon, ApexSpliceId.GoldenSymbiosis),
            new MutationDef(MutationId.LaserMatrix, "LASER MATRIX", "LASER",
                "Start every slide with Antibody Laser.",
                MutationId.PhaseDash, ApexSpliceId.PrismOverdrive),
            new MutationDef(MutationId.BioMagnet, "BIO-MAGNET", "LOOT",
                "Extra Bio-Node spawns and +30% trap score."),
            new MutationDef(MutationId.StemRepair, "STEM REPAIR", "RENEW",
                "Flawless clear restores +1 HP; bold cuts +30 SHD.",
                MutationId.MicroCauterize, ApexSpliceId.ImmortalShell),
            new MutationDef(MutationId.PhaseDash, "PHASE DASH", "PHASE",
                "Clot Pulse phases through bolts, Bile & Miasma.",
                MutationId.LaserMatrix, ApexSpliceId.PrismOverdrive),
            new MutationDef(MutationId.ChainLysis, "CHAIN LYSIS", "LYSIS",
                "Virus pops chill & crack nearby pathogens.",
                MutationId.TurretAmplifier, ApexSpliceId.CytokineStorm),
            new MutationDef(MutationId.BioDecoy, "BIO-DECOY", "DECOY",
                "Diving drops a decoy luring Hunters & Boss lunges."),
            new MutationDef(MutationId.ReaperEdge, "REAPER EDGE", "REAPER",
                ">=22% cuts deal 2x boss damage & +40% Enzymes."),
            new MutationDef(MutationId.StaticWeb, "STATIC WEB", "STATIC",
                "Trail slows bolts by 45% & blocks 1 hit per cut.")
        };

        public static readonly ChassisDef[] ChassisList =
        {
            new ChassisDef(NanobotChassisId.Vector01, "VECTOR-01", "Balanced surgical scalpel (5 Lives).",
                unlockCost: 0, baseLives: 5, speedMult: 1.0f, shieldDrainMult: 1.0f, rewardMult: 1.0f,
                startsWithClotAegis: false, starterMutation: null),
            new ChassisDef(NanobotChassisId.AegisCell, "AEGIS-CELL", "Starts with Clot-Aegis & -25% shield drain.",
                unlockCost: 80, baseLives: 5, speedMult: 0.96f, shieldDrainMult: 0.75f, rewardMult: 1.05f,
                startsWithClotAegis: true, starterMutation: null),
            new ChassisDef(NanobotChassisId.VoltNeedle, "VOLT-NEEDLE", "+18% speed & Hyper-Filament (4 Lives).",
                unlockCost: 140, baseLives: 4, speedMult: 1.16f, shieldDrainMult: 1.0f, rewardMult: 1.25f,
                startsWithClotAegis: false, starterMutation: MutationId.HyperFilament),
            new ChassisDef(NanobotChassisId.ReaperPhage, "REAPER-PHAGE", "+45% trap score & Enzyme Siphon.",
                unlockCost: 220, baseLives: 5, speedMult: 1.04f, shieldDrainMult: 1.05f, rewardMult: 1.45f,
                startsWithClotAegis: false, starterMutation: MutationId.EnzymeSiphon)
        };

        public static MutationDef GetMutation(MutationId id) => Mutations[(int)id];
        public static ChassisDef GetChassis(NanobotChassisId id) => ChassisList[(int)id];

        public static string SpliceTitle(ApexSpliceId id) => id switch
        {
            ApexSpliceId.AbsoluteZeroShatter => "ABSOLUTE ZERO SHATTER",
            ApexSpliceId.ChronoScalpel => "CHRONO SCALPEL",
            ApexSpliceId.TeslaMembrane => "TESLA MEMBRANE",
            ApexSpliceId.GoldenSymbiosis => "GOLDEN SYMBIOSIS",
            ApexSpliceId.ImmortalShell => "IMMORTAL SHELL",
            ApexSpliceId.PrismOverdrive => "PRISM OVERDRIVE",
            ApexSpliceId.CytokineStorm => "CYTOKINE STORM",
            _ => "APEX SPLICE"
        };

        public static string SpliceDesc(ApexSpliceId id) => id switch
        {
            ApexSpliceId.AbsoluteZeroShatter => "Cauterized cuts shatter all chilled viruses.",
            ApexSpliceId.ChronoScalpel => "Witch-Time grants instant Hyper-Scalpel burst.",
            ApexSpliceId.TeslaMembrane => "Clot Pulse blasts rim Phages with lightning.",
            ApexSpliceId.GoldenSymbiosis => "Fever lasts +4s; +1 Life per 450 Enzymes.",
            ApexSpliceId.ImmortalShell => "Every 2nd Cauterized cut grants Clot-Aegis +20 SHD.",
            ApexSpliceId.PrismOverdrive => "Clot Pulse fires 8-way bolt nova & stuns bosses.",
            ApexSpliceId.CytokineStorm => "Chain Lysis launches 2 homing bolts at threats.",
            _ => ""
        };

        public static string MythicTitle(MythicCoreId id) => id switch
        {
            MythicCoreId.PhoenixMembrane => "PHOENIX MEMBRANE",
            MythicCoreId.MirrorNanobot => "MIRROR NANOBOT",
            MythicCoreId.SingularityPulse => "SINGULARITY PULSE",
            MythicCoreId.AegisReactor => "AEGIS REACTOR",
            _ => "MYTHIC CORE"
        };

        public static string MythicDesc(MythicCoreId id) => id switch
        {
            MythicCoreId.PhoenixMembrane => "1 fatal sever converts into a Cauterize nova.",
            MythicCoreId.MirrorNanobot => "Spectral twin fires bolts from opposite wall.",
            MythicCoreId.SingularityPulse => "Bold cuts pull nearby viruses inward & stun.",
            MythicCoreId.AegisReactor => "Start each slide with Clot-Aegis & allied turret.",
            _ => ""
        };

        public static OrganBossKind GetOrganBoss(int stageNumber)
        {
            int idx = Math.Max(0, stageNumber - 1) % 8;
            return (OrganBossKind)idx;
        }

        public static string OrganSectorName(int stageNumber) => GetOrganBoss(stageNumber) switch
        {
            OrganBossKind.CardiacApex => "I - CARDIAC",
            OrganBossKind.VascularLeech => "II - VASCULAR",
            OrganBossKind.AlveolarSpore => "III - PULMONARY",
            OrganBossKind.MyelinWeaver => "IV - NEURAL",
            OrganBossKind.CytokineTwins => "V - LYMPHATIC",
            OrganBossKind.PrionCrystal => "VI - MARROW",
            OrganBossKind.HepaticHydra => "VII - HEPATIC",
            OrganBossKind.RenalColossus => "VIII - RENAL",
            _ => "I - CARDIAC"
        };

        public static string BossName(OrganBossKind kind) => kind switch
        {
            OrganBossKind.CardiacApex => "CARDIAC APEX",
            OrganBossKind.VascularLeech => "VASCULAR LEECH",
            OrganBossKind.AlveolarSpore => "ALVEOLAR SPORE",
            OrganBossKind.MyelinWeaver => "MYELIN WEAVER",
            OrganBossKind.CytokineTwins => "CYTOKINE TWINS",
            OrganBossKind.PrionCrystal => "PRION CRYSTAL",
            OrganBossKind.HepaticHydra => "HEPATIC HYDRA",
            OrganBossKind.RenalColossus => "RENAL COLOSSUS",
            _ => "APEX PATHOGEN"
        };

        public static string BossShortHint(OrganBossKind kind) => kind switch
        {
            OrganBossKind.CardiacApex => "Coils then lunges at active trails.",
            OrganBossKind.VascularLeech => "Hunts Healing walls & accelerates regrowth.",
            OrganBossKind.AlveolarSpore => "Fires 8-way spore rings & spawns Mites.",
            OrganBossKind.MyelinWeaver => "Projects crackling neural laser tripwires.",
            OrganBossKind.CytokineTwins => "Split the linked pair with a slice to sever tether!",
            OrganBossKind.PrionCrystal => "Phase-blinks unless chilled by Cryo!",
            OrganBossKind.HepaticHydra => "Fires 5-bolt acid fans & corrodes Healing edges.",
            OrganBossKind.RenalColossus => "Projects 4-way prism tripwire crosses.",
            _ => ""
        };

        public static string PactName(BioHazardPact p) => p switch
        {
            BioHazardPact.HyperRegrowth => "HYPER REGROWTH (+25%)",
            BioHazardPact.DoublePhages => "DOUBLE PHAGES (+25%)",
            BioHazardPact.EnragedStart => "ENRAGED APEX (+25%)",
            BioHazardPact.FragileFilament => "FRAGILE FILAMENT (+25%)",
            _ => "NONE"
        };

        public static float PactMultiplier(BioHazardPact pacts)
        {
            int count = 0;
            if ((pacts & BioHazardPact.HyperRegrowth) != 0) count++;
            if ((pacts & BioHazardPact.DoublePhages) != 0) count++;
            if ((pacts & BioHazardPact.EnragedStart) != 0) count++;
            if ((pacts & BioHazardPact.FragileFilament) != 0) count++;
            return 1.0f + count * 0.25f;
        }

        public static string AchievementTitle(AchievementId id) => id switch
        {
            AchievementId.FirstPurify => "CLEAN SLIDE",
            AchievementId.Surgical40 => "SURGICAL 40%",
            AchievementId.UntouchedOrgan => "STERILE HANDS",
            AchievementId.BioReactionMaster => "BIO-REACTOR",
            AchievementId.ApexSpliceAwakened => "APEX SPLICE",
            AchievementId.MythicCoreClaimed => "MYTHIC CORE",
            AchievementId.TwinSever => "TWIN SEVER",
            AchievementId.DailyChampion => "DAILY OUTBREAK",
            _ => "TROPHY"
        };

        public static RunSetup CreateDailyOutbreak(DateTime utcNow)
        {
            int seed = utcNow.Year * 10000 + utcNow.Month * 100 + utcNow.Day;
            var rng = new Random(seed ^ 0x5A17C3);
            var chassis = (NanobotChassisId)rng.Next(ChassisCount);
            var mut = (MutationId)rng.Next(MutationCount);
            string mmdd = $"{utcNow.Month:00}{utcNow.Day:00}";
            return new RunSetup
            {
                Chassis = chassis,
                Pacts = BioHazardPact.None,
                IsDailyOutbreak = true,
                DailySeed = seed,
                DailyStarterMutation = mut,
                DailyLabel = $"SEED #{mmdd} - {GetChassis(chassis).Name} + {GetMutation(mut).Title} (+30% ENZ)"
            };
        }
    }
}
