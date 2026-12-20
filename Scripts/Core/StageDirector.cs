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
        TwinHazards = 5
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
        public List<OrganBossKind> BossRoster { get; } = new List<OrganBossKind>(3);
        public bool TetherFirstTwoBosses { get; init; }
        public int Mites { get; init; }
        public int Hunters { get; init; }
        public int Spitters { get; init; }
        public int Mitosis { get; init; }
        public int Creepers { get; init; }
        public int Carapaces { get; init; }
        public int Lancers { get; init; }
        public int Broods { get; init; }
        public int EliteCount { get; init; }
        public int PhageCount { get; init; } = 2;
        public float DifficultyScale { get; init; } = 1.0f;
        public bool HasMidStageWave { get; init; }
        public StageMutator Mutator { get; init; } = StageMutator.None;
        public string MutatorTitle { get; init; } = string.Empty;
        public string MutatorHint { get; init; } = string.Empty;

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
    }

    /// <summary>
    /// Curates 8 distinct Organ Sectors, Multi-Boss rosters (1 to 3 bosses), environmental gimmicks,
    /// escalating pathogen species, mid-slide waves (Stage 6+), Cycle 2+ Mutators (Stage 9+),
    /// and smooth asymptotic difficulty scaling.
    /// </summary>
    public static class StageDirector
    {
        public static StageBlueprint BuildBlueprint(int stageNumber)
        {
            int stg = Math.Max(1, stageNumber);
            int biome = (stg - 1) % 8;
            int cycle = ((stg - 1) / 8) + 1;
            string cycleTag = cycle > 1 ? $" [C{cycle}]" : string.Empty;

            // Smooth monotonic ladder for Stages 1-8, then fair asymptotic logarithmic climb for Cycle 2+!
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
                _ => MathF.Min(1.52f, 1.22f + MathF.Log(1f + (stg - 8) * 0.45f) * 0.14f)
            };

            StageMutator mutator = StageMutator.None;
            string mutTitle = string.Empty;
            string mutHint = string.Empty;
            if (cycle >= 2)
            {
                mutator = (StageMutator)(1 + ((stg - 9) % 5));
                (mutTitle, mutHint) = mutator switch
                {
                    StageMutator.VolatileSpores => ("VOLATILE SPORES", "Faster enemy bolts!"),
                    StageMutator.TurboPhages => ("TURBO PHAGES", "Rim Phages move +25% faster!"),
                    StageMutator.ShieldSiphon => ("SHIELD SIPHON", "Cutting drains +25% shield!"),
                    StageMutator.OverclockBosses => ("OVERCLOCK APEX", "Boss specials recharge 20% faster!"),
                    StageMutator.TwinHazards => ("TWIN HAZARDS", "Extra organ hazard spawns!"),
                    _ => (string.Empty, string.Empty)
                };
            }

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
                    Mites = cycle == 1 ? 2 : 2,
                    Hunters = cycle == 1 ? 0 : 1,
                    Spitters = 1,
                    Mitosis = cycle == 1 ? 0 : 1,
                    Creepers = cycle == 1 ? 0 : 1,
                    Carapaces = cycle >= 2 ? 1 : 0,
                    Lancers = cycle >= 2 ? 1 : 0,
                    Broods = cycle >= 3 ? 1 : 0,
                    EliteCount = cycle >= 2 ? 2 : 0,
                    PhageCount = cycle == 1 ? 0 : Math.Min(4, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = stg >= 6,
                    TetherFirstTwoBosses = cycle >= 2,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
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
                    Hunters = cycle == 1 ? 1 : 1,
                    Spitters = cycle == 1 ? 0 : 1,
                    Mitosis = cycle == 1 ? 0 : 1,
                    Creepers = cycle == 1 ? 1 : 1,
                    Carapaces = cycle >= 2 ? 1 : 0,
                    Lancers = cycle >= 2 ? 1 : 0,
                    Broods = cycle >= 3 ? 1 : 0,
                    EliteCount = cycle == 1 ? 0 : 2 + (cycle - 2),
                    PhageCount = cycle == 1 ? 0 : Math.Min(4, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = stg >= 6,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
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
                    Hunters = cycle == 1 ? 0 : 1,
                    Spitters = cycle == 1 ? 1 : 2,
                    Mitosis = cycle == 1 ? 1 : 1,
                    Creepers = 1,
                    Carapaces = 1,
                    Lancers = cycle >= 2 ? 1 : 0,
                    Broods = cycle >= 3 ? 1 : 0,
                    EliteCount = cycle == 1 ? 0 : 2 + (cycle - 2),
                    PhageCount = cycle == 1 ? 0 : Math.Min(4, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = stg >= 6,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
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
                    Hunters = 1,
                    Spitters = 1,
                    Mitosis = cycle == 1 ? 1 : 1,
                    Creepers = cycle == 1 ? 0 : 1,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = cycle >= 2 ? 1 : 0,
                    EliteCount = cycle == 1 ? 1 : 2 + (cycle - 2),
                    PhageCount = cycle == 1 ? 0 : Math.Min(4, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = stg >= 6,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
                },
                4 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 4,
                    SectorTitle = $"V - LYMPHATIC NEXUS{cycleTag}",
                    Gimmick = OrganGimmick.MutagenVortex,
                    GimmickTitle = "GRAVITY VORTEX",
                    GimmickHint = "Rim Phages active! Slice Twin Bosses & blast Volatile Cells!",
                    MusicPitch = 1.03f,
                    Mites = 1,
                    Hunters = 2,
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = 1,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = cycle >= 2 ? 1 : 0,
                    EliteCount = 2 + (cycle - 1),
                    PhageCount = cycle == 1 ? 2 : Math.Min(4, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = stg >= 6,
                    TetherFirstTwoBosses = true,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
                },
                5 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 5,
                    SectorTitle = $"VI - MARROW CITADEL{cycleTag}",
                    Gimmick = OrganGimmick.MarrowCrystals,
                    GimmickTitle = "MARROW CRYSTALS",
                    GimmickHint = "3-Bosses + Brood Carrier! Enclose crystals for Cauterize!",
                    MusicPitch = 1.105f,
                    Mites = 1,
                    Hunters = 2,
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = 1,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = 1,
                    EliteCount = 3 + (cycle - 1),
                    PhageCount = cycle == 1 ? 3 : Math.Min(4, 3 + (cycle - 2)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = true,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
                },
                6 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 6,
                    SectorTitle = $"VII - HEPATIC BIO-FILTER{cycleTag}",
                    Gimmick = OrganGimmick.BileTide,
                    GimmickTitle = "BILE TIDE",
                    GimmickHint = "Dodge sweeping acid lanes! Enclose Bile Vents for Fever!",
                    MusicPitch = 0.925f,
                    Mites = 1,
                    Hunters = 1,
                    Spitters = 2,
                    Mitosis = 1,
                    Creepers = 2,
                    Carapaces = 1,
                    Lancers = 1,
                    Broods = 1,
                    EliteCount = 3 + (cycle - 1),
                    PhageCount = Math.Min(4, 3 + (cycle - 1)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = true,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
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
                    Hunters = 2,
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = 1,
                    Carapaces = 2,
                    Lancers = 1,
                    Broods = 1,
                    EliteCount = Math.Min(4, 3 + (cycle - 1)),
                    PhageCount = Math.Min(4, 3 + (cycle - 1)),
                    DifficultyScale = diffScale,
                    HasMidStageWave = true,
                    Mutator = mutator,
                    MutatorTitle = mutTitle,
                    MutatorHint = mutHint
                }
            };

            // Escalating Multi-Boss Rosters (1 boss early -> 2 bosses mid -> 3 bosses climax & endless, capped at 3!)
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
                    break;
            }

            return bp;
        }
    }
}
