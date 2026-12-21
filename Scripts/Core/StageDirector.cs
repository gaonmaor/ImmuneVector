using System;
using System.Collections.Generic;

namespace ImmuneVector.Core
{
    public enum OrganGimmick : byte
    {
        HeartbeatPulse = 0,  // Sector I: Cardiac rhythmic surge (viruses surge, player overdrive + score x1.35!)
        ArterialCurrent = 1, // Sector II: Directional bloodstream current reversing every 9s
        ToxicMiasma = 2,     // Sector III: Drifting toxic spore clouds (enclose to purify for jackpot!)
        SynapticNodes = 3,   // Sector IV: Neural relay pylons firing arcs (enclose to convert into Bio-Turrets!)
        MutagenVortex = 4,   // Sector V: Gravity vortex curving bolts + Volatile Cells (enclose to blast!)
        MarrowCrystals = 5,  // Sector VI: Golden marrow crystals (enclose to shatter for instant Cauterize + jackpot!)
        BileTide = 6,        // Sector VII: Sweeping acid bile lanes + Bile Vents (cap vents for Enzymes + Fever!)
        OsmoticZones = 7     // Sector VIII: Drifting pressure wells slow threats 40% (enclose for Osmotic Surge freeze!)
    }

    public enum StageHazardKind : byte
    {
        MiasmaCloud = 0,
        SynapticPylon = 1,
        VolatileCell = 2,
        MarrowCrystal = 3,
        BileVent = 4,
        PressureWell = 5
    }

    public enum StageMutator : byte
    {
        None = 0,
        VolatileSpores = 1,
        TurboPhages = 2,
        ShieldSiphon = 3,
        OverclockBosses = 4,
        TwinHazards = 5,
        CrimsonChase = 6,
        PhantomSwarm = 7,
        BlightRegen = 8,
        HunterPack = 9
    }

    public sealed class StageBlueprint
    {
        public int StageNumber { get; init; }
        public int Cycle { get; init; }
        public int BiomeIndex { get; init; }
        public string SectorTitle { get; init; } = string.Empty;
        public OrganGimmick Gimmick { get; init; }
        public string GimmickTitle { get; init; } = string.Empty;
        public string GimmickHint { get; init; } = string.Empty;
        public float MusicPitch { get; init; } = 1.0f;
        public List<OrganBossKind> BossRoster { get; } = new List<OrganBossKind>(4);
        public bool TetherFirstTwoBosses { get; init; }
        public int Mites { get; init; }
        public int Hunters { get; init; }
        public int Spitters { get; init; }
        public int Mitosis { get; init; }
        public int Creepers { get; init; }
        public int Carapaces { get; init; }
        public int Lancers { get; init; }
        public int Broods { get; init; }
        public int Leeches { get; init; }
        public int Maws { get; init; }
        public int Stalkers { get; init; }
        public int Prisms { get; init; }
        public int EliteCount { get; init; }
        public int PhageCount { get; init; } = 2;
        public float DifficultyScale { get; init; } = 1.0f;
        public float ClearTargetPercent { get; init; } = 80f;
        public bool HasMidStageWave { get; init; }
        public int MidWaveCount { get; init; }
        public StageMutator Mutator { get; init; } = StageMutator.None;
        public string MutatorTitle { get; init; } = string.Empty;
        public string MutatorHint { get; init; } = string.Empty;
        public StageMutator SecondaryMutator { get; init; } = StageMutator.None;
        public string SecondaryMutatorTitle { get; init; } = string.Empty;
        public string SecondaryMutatorHint { get; init; } = string.Empty;

        public bool HasMutator(StageMutator m) => m != StageMutator.None && (Mutator == m || SecondaryMutator == m);

        public string BossBannerSummary()
        {
            if (BossRoster.Count == 0) return "APEX PATHOGEN";
            if (BossRoster.Count == 1) return RoguelikeCatalog.BossName(BossRoster[0]);
            if (BossRoster.Count == 2 && BossRoster[0] == OrganBossKind.CytokineTwins && BossRoster[1] == OrganBossKind.CytokineTwins)
                return "CYTOKINE TWINS (x2)";
            if (BossRoster.Count == 3 && BossRoster[0] == OrganBossKind.PrionCrystal && BossRoster[1] == OrganBossKind.PrionCrystal)
                return "PRION TRIUMVIRATE (x3)";
            int extra = BossRoster.Count - 1;
            return $"{RoguelikeCatalog.BossName(BossRoster[0])} + {extra} {(extra == 1 ? "BOSS" : "BOSSES")}";
        }

        public string CombinedMutatorLabel()
        {
            if (Mutator == StageMutator.None) return string.Empty;
            if (SecondaryMutator == StageMutator.None) return MutatorTitle;
            return $"{MutatorTitle} + {SecondaryMutatorTitle}";
        }
    }

    /// <summary>
    /// Curates 8 distinct Organ Sectors, Multi-Boss rosters (1 to 4 bosses), environmental gimmicks,
    /// 12 escalating pathogen species, Dual Mutators (Stage 13+), dual mid-slide waves, scaling clear
    /// targets (80%->86%), and zero-plateau logarithmic endless escalation.
    /// </summary>
    public static class StageDirector
    {
        public static StageBlueprint BuildBlueprint(int stageNumber)
        {
            int stg = Math.Max(1, stageNumber);
            int biome = (stg - 1) % 8;
            int cycle = ((stg - 1) / 8) + 1;
            string cycleTag = cycle > 1 ? $" [C{cycle}]" : string.Empty;

            // Smooth onboarding ladder (Stages 1-8), then continuous logarithmic climb with no early plateau!
            float diffScale = stg switch
            {
                1 => 0.72f,
                2 => 0.81f,
                3 => 0.89f,
                4 => 0.96f,
                5 => 1.03f,
                6 => 1.09f,
                7 => 1.15f,
                8 => 1.22f,
                _ => MathF.Min(2.15f, 1.22f + MathF.Log(1f + (stg - 8) * 0.52f) * 0.28f)
            };

            float clearTarget = cycle switch
            {
                1 => 80f,
                2 => 80f,
                3 => 82f,
                4 => 84f,
                _ => 86f
            };

            StageMutator mutator = StageMutator.None;
            string mutTitle = string.Empty;
            string mutHint = string.Empty;
            StageMutator secMutator = StageMutator.None;
            string secTitle = string.Empty;
            string secHint = string.Empty;

            if (cycle >= 2)
            {
                mutator = (StageMutator)(1 + ((stg - 9) % 9));
                (mutTitle, mutHint) = DescribeMutator(mutator);
            }
            if (stg >= 13)
            {
                int secIdx = 1 + (((stg - 9) + 4) % 9);
                if (secIdx == (int)mutator) secIdx = 1 + (secIdx % 9);
                secMutator = (StageMutator)secIdx;
                (secTitle, secHint) = DescribeMutator(secMutator);
            }

            int baseMidWaves = stg <= 3 ? 0 : (stg >= 17 ? 2 : 1);
            if (mutator == StageMutator.PhantomSwarm || secMutator == StageMutator.PhantomSwarm)
                baseMidWaves = Math.Max(baseMidWaves, 2);

            int phageCap = cycle >= 3 ? Math.Min(6, 4 + (cycle - 2)) : 4;
            int hunterExtra = (mutator == StageMutator.HunterPack || secMutator == StageMutator.HunterPack) ? 1 : 0;
            int stalkerExtra = (mutator == StageMutator.HunterPack || secMutator == StageMutator.HunterPack) ? 1 : 0;

            StageBlueprint bp = biome switch
            {
                0 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 0,
                    SectorTitle = $"I - CARDIAC CHAMBER{cycleTag}",
                    Gimmick = OrganGimmick.HeartbeatPulse,
                    GimmickTitle = "SYSTOLIC PULSE",
                    GimmickHint = cycle == 1
                        ? "Safe edge! Pulse surges score +35% - slice on the beat!"
                        : "Pulse surges viruses - slice on the beat for +35% score!",
                    MusicPitch = 1.00f,
                    Mites = 2,
                    Hunters = (cycle == 1 ? 0 : 1) + hunterExtra,
                    Spitters = 1,
                    Mitosis = cycle == 1 ? 0 : 1,
                    Creepers = cycle == 1 ? 0 : 1,
                    Carapaces = cycle >= 2 ? 1 : 0,
                    Lancers = cycle >= 2 ? 1 : 0,
                    Broods = cycle >= 3 ? 1 : 0,
                    Leeches = cycle >= 2 ? 1 : 0,
                    Maws = cycle >= 3 ? 1 : 0,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 3 ? 1 : 0,
                    EliteCount = cycle >= 2 ? Math.Min(6, 2 + (cycle - 2)) : 0,
                    PhageCount = cycle == 1 ? 0 : Math.Min(phageCap, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = baseMidWaves > 0,
                    MidWaveCount = baseMidWaves,
                    TetherFirstTwoBosses = cycle >= 2,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                },
                1 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 1,
                    SectorTitle = $"II - VASCULAR ARTERY{cycleTag}",
                    Gimmick = OrganGimmick.ArterialCurrent,
                    GimmickTitle = "ARTERIAL CURRENT",
                    GimmickHint = cycle == 1
                        ? "Safe edge! Bloodstream pushes spores - slice downstream!"
                        : "Bloodstream pushes spores - slice downstream for speed boost!",
                    MusicPitch = 1.045f,
                    Mites = cycle == 1 ? 2 : 3,
                    Hunters = 1 + hunterExtra,
                    Spitters = cycle == 1 ? 0 : 1,
                    Mitosis = cycle == 1 ? 0 : 1,
                    Creepers = 1,
                    Carapaces = cycle >= 2 ? 1 : 0,
                    Lancers = cycle >= 2 ? 1 : 0,
                    Broods = cycle >= 3 ? 1 : 0,
                    Leeches = cycle >= 2 ? 1 : 0,
                    Maws = cycle >= 2 ? 1 : 0,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 3 ? 1 : 0,
                    EliteCount = cycle == 1 ? 0 : Math.Min(6, 2 + (cycle - 2)),
                    PhageCount = cycle == 1 ? 0 : Math.Min(phageCap, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = baseMidWaves > 0,
                    MidWaveCount = baseMidWaves,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                },
                2 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 2,
                    SectorTitle = $"III - PULMONARY ALVEOLI{cycleTag}",
                    Gimmick = OrganGimmick.ToxicMiasma,
                    GimmickTitle = "TOXIC MIASMA",
                    GimmickHint = "New: Carapace Coccus! Enclose green clouds for Enzymes!",
                    MusicPitch = 0.955f,
                    Mites = cycle == 1 ? 1 : 2,
                    Hunters = (cycle == 1 ? 0 : 1) + hunterExtra,
                    Spitters = cycle == 1 ? 1 : 2,
                    Mitosis = 1,
                    Creepers = 1,
                    Carapaces = 1,
                    Lancers = cycle >= 2 ? 1 : 0,
                    Broods = cycle >= 3 ? 1 : 0,
                    Leeches = cycle >= 2 ? 1 : 0,
                    Maws = cycle >= 2 ? 1 : 0,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 2 ? 1 : 0,
                    EliteCount = cycle == 1 ? 0 : Math.Min(6, 2 + (cycle - 2)),
                    PhageCount = cycle == 1 ? 0 : Math.Min(phageCap, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = baseMidWaves > 0,
                    MidWaveCount = baseMidWaves,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                },
                3 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 3,
                    SectorTitle = $"IV - NEURAL SYNAPSE{cycleTag}",
                    Gimmick = OrganGimmick.SynapticNodes,
                    GimmickTitle = "SYNAPTIC RELAYS",
                    GimmickHint = "New: Phase Lancer! Enclose relay pylons to build Turrets!",
                    MusicPitch = 1.075f,
                    Mites = 1,
                    Hunters = 1 + hunterExtra,
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = cycle == 1 ? 0 : 1,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = cycle >= 2 ? 1 : 0,
                    Leeches = cycle >= 2 ? 1 : 0,
                    Maws = cycle >= 3 ? 1 : 0,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 2 ? 1 : 0,
                    EliteCount = cycle == 1 ? 1 : Math.Min(6, 2 + (cycle - 2)),
                    PhageCount = cycle == 1 ? 0 : Math.Min(phageCap, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = baseMidWaves > 0,
                    MidWaveCount = baseMidWaves,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                },
                4 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 4,
                    SectorTitle = $"V - LYMPHATIC NEXUS{cycleTag}",
                    Gimmick = OrganGimmick.MutagenVortex,
                    GimmickTitle = "GRAVITY VORTEX",
                    GimmickHint = "New: Siphon Leech! Slice Twin Bosses & blast Volatile Cells!",
                    MusicPitch = 1.03f,
                    Mites = 1,
                    Hunters = 2 + hunterExtra,
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = 1,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = cycle >= 2 ? 1 : 0,
                    Leeches = cycle >= 1 ? 1 : 0,
                    Maws = cycle >= 2 ? 1 : 0,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 2 ? 1 : 0,
                    EliteCount = Math.Min(6, 2 + (cycle - 1)),
                    PhageCount = cycle == 1 ? 2 : Math.Min(phageCap, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = baseMidWaves > 0,
                    MidWaveCount = baseMidWaves,
                    TetherFirstTwoBosses = true,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                },
                5 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 5,
                    SectorTitle = $"VI - MARROW CITADEL{cycleTag}",
                    Gimmick = OrganGimmick.MarrowCrystals,
                    GimmickTitle = "MARROW CRYSTALS",
                    GimmickHint = "3-Bosses + Brood & Leech! Enclose crystals for Cauterize!",
                    MusicPitch = 1.105f,
                    Mites = 1,
                    Hunters = 2 + hunterExtra,
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = 1,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = 1,
                    Leeches = 1,
                    Maws = cycle >= 2 ? 1 : 0,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 2 ? 1 : 0,
                    EliteCount = Math.Min(6, 3 + (cycle - 1)),
                    PhageCount = cycle == 1 ? 3 : Math.Min(phageCap, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = true,
                    MidWaveCount = Math.Max(1, baseMidWaves),
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                },
                6 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 6,
                    SectorTitle = $"VII - HEPATIC BIO-FILTER{cycleTag}",
                    Gimmick = OrganGimmick.BileTide,
                    GimmickTitle = "BILE TIDE",
                    GimmickHint = "New: Gravity Maw! Dodge acid lanes & cap Bile Vents!",
                    MusicPitch = 0.925f,
                    Mites = 1,
                    Hunters = 1 + hunterExtra,
                    Spitters = 2,
                    Mitosis = 1,
                    Creepers = 2,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = 1,
                    Leeches = 1,
                    Maws = 1,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 2 ? 1 : 0,
                    EliteCount = Math.Min(6, 3 + (cycle - 1)),
                    PhageCount = Math.Min(phageCap, 3 + (cycle - 1)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = true,
                    MidWaveCount = Math.Max(1, baseMidWaves),
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                },
                _ => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 7,
                    SectorTitle = $"VIII - RENAL CORE{cycleTag}",
                    Gimmick = OrganGimmick.OsmoticZones,
                    GimmickTitle = "OSMOTIC ZONES",
                    GimmickHint = "Pressure Wells slow threats! Enclose for Osmotic Freeze!",
                    MusicPitch = 1.125f,
                    Mites = 1,
                    Hunters = 2 + hunterExtra,
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = 1,
                    Carapaces = 2,
                    Lancers = 1,
                    Broods = 1,
                    Leeches = 1,
                    Maws = 1,
                    Stalkers = (cycle >= 2 ? 1 : 0) + stalkerExtra,
                    Prisms = cycle >= 2 ? 1 : 0,
                    EliteCount = Math.Min(6, 3 + (cycle - 1)),
                    PhageCount = Math.Min(phageCap, 3 + (cycle - 1)),
                    DifficultyScale = diffScale,
                    ClearTargetPercent = clearTarget,
                    HasMidStageWave = true,
                    MidWaveCount = Math.Max(1, baseMidWaves),
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint,
                    SecondaryMutator = secMutator,
                    SecondaryMutatorTitle = secTitle,
                    SecondaryMutatorHint = secHint
                }
            };

            // Escalating Multi-Boss Rosters (1 early -> 2 mid -> 3 climax -> 4 Cycle 3+ finales!)
            switch (biome)
            {
                case 0:
                    bp.BossRoster.Add(OrganBossKind.CardiacApex);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.VascularLeech);
                    if (cycle >= 3) bp.BossRoster.Add(OrganBossKind.PrionCrystal);
                    break;
                case 1:
                    bp.BossRoster.Add(OrganBossKind.VascularLeech);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.CardiacApex);
                    if (cycle >= 3) bp.BossRoster.Add(OrganBossKind.HepaticHydra);
                    break;
                case 2:
                    bp.BossRoster.Add(OrganBossKind.AlveolarSpore);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.VascularLeech);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.AlveolarSpore);
                    break;
                case 3:
                    bp.BossRoster.Add(OrganBossKind.MyelinWeaver);
                    bp.BossRoster.Add(OrganBossKind.CardiacApex);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.RenalColossus);
                    break;
                case 4:
                    bp.BossRoster.Add(OrganBossKind.CytokineTwins);
                    bp.BossRoster.Add(OrganBossKind.CytokineTwins);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.PrionCrystal);
                    break;
                case 5:
                    bp.BossRoster.Add(OrganBossKind.PrionCrystal);
                    bp.BossRoster.Add(OrganBossKind.MyelinWeaver);
                    bp.BossRoster.Add(OrganBossKind.CardiacApex);
                    if (cycle >= 3) bp.BossRoster.Add(OrganBossKind.RenalColossus);
                    break;
                case 6:
                    bp.BossRoster.Add(OrganBossKind.HepaticHydra);
                    bp.BossRoster.Add(OrganBossKind.VascularLeech);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.AlveolarSpore);
                    break;
                default:
                    bp.BossRoster.Add(OrganBossKind.RenalColossus);
                    bp.BossRoster.Add(OrganBossKind.PrionCrystal);
                    bp.BossRoster.Add(OrganBossKind.MyelinWeaver);
                    if (cycle >= 3) bp.BossRoster.Add(OrganBossKind.HepaticHydra);
                    break;
            }

            return bp;
        }

        private static (string Title, string Hint) DescribeMutator(StageMutator m) => m switch
        {
            StageMutator.VolatileSpores => ("VOLATILE SPORES", "Faster enemy bolts!"),
            StageMutator.TurboPhages => ("TURBO PHAGES", "Rim Phages move +25% faster!"),
            StageMutator.ShieldSiphon => ("SHIELD SIPHON", "Cutting drains +25% shield!"),
            StageMutator.OverclockBosses => ("OVERCLOCK APEX", "Boss specials recharge 20% faster!"),
            StageMutator.TwinHazards => ("TWIN HAZARDS", "Extra organ hazard spawns!"),
            StageMutator.CrimsonChase => ("CRIMSON CHASE", "Red trail-chase races +20% faster!"),
            StageMutator.PhantomSwarm => ("PHANTOM SWARM", "Dual mid-slide reinforcement waves!"),
            StageMutator.BlightRegen => ("BLIGHT REGEN", "Boss tissue regrowth +30% faster!"),
            StageMutator.HunterPack => ("HUNTER PACK", "+1 Hunter & +1 Scarab Slicer!"),
            _ => (string.Empty, string.Empty)
        };
    }
}
