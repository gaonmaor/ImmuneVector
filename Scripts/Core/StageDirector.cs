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
        MarrowCrystals = 5   // Sector VI: Golden marrow crystals (enclose to shatter for instant Cauterize + jackpot!)
    }

    public enum StageHazardKind : byte
    {
        MiasmaCloud = 0,
        SynapticPylon = 1,
        VolatileCell = 2,
        MarrowCrystal = 3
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
        public int EliteCount { get; init; }
        public int PhageCount { get; init; } = 2;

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
    /// Curates distinct Organ Sectors, Multi-Boss rosters (1 to 3 bosses!), environmental gimmicks,
    /// virus ecosystems, elite scaling, and audio tempo feel for every level.
    /// </summary>
    public static class StageDirector
    {
        public static StageBlueprint BuildBlueprint(int stageNumber)
        {
            int stg = Math.Max(1, stageNumber);
            int biome = (stg - 1) % 6;
            int cycle = ((stg - 1) / 6) + 1;
            string cycleTag = cycle > 1 ? $" [C{cycle}]" : string.Empty;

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
                    GimmickHint = "Pulse surges viruses - slice on the beat for +35% score!",
                    MusicPitch = 1.00f,
                    Mites = 2 + Math.Min(cycle, 2),
                    Hunters = 1 + (cycle >= 2 ? 1 : 0),
                    Spitters = 1,
                    Mitosis = 1,
                    Creepers = 1,
                    EliteCount = cycle >= 2 ? 2 : 0,
                    PhageCount = cycle >= 2 ? 3 : 2,
                    TetherFirstTwoBosses = cycle >= 2
                },
                1 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 1,
                    SectorTitle = $"II - VASCULAR ARTERY{cycleTag}",
                    Gimmick = OrganGimmick.ArterialCurrent,
                    GimmickTitle = "ARTERIAL CURRENT",
                    GimmickHint = "Bloodstream pushes spores - slice downstream for speed boost!",
                    MusicPitch = 1.045f,
                    Mites = 4 + Math.Min(cycle - 1, 2),
                    Hunters = 1,
                    Spitters = 1,
                    Mitosis = cycle >= 2 ? 1 : 0,
                    Creepers = 2 + (cycle >= 2 ? 1 : 0),
                    EliteCount = 1 + (cycle - 1),
                    PhageCount = 2 + (cycle >= 2 ? 1 : 0)
                },
                2 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 2,
                    SectorTitle = $"III - PULMONARY ALVEOLI{cycleTag}",
                    Gimmick = OrganGimmick.ToxicMiasma,
                    GimmickTitle = "TOXIC MIASMA",
                    GimmickHint = "Avoid green spore clouds - enclose them to purify for Enzymes!",
                    MusicPitch = 0.955f,
                    Mites = 2,
                    Hunters = 1,
                    Spitters = 2 + Math.Min(cycle - 1, 2),
                    Mitosis = 2,
                    Creepers = 1,
                    EliteCount = 1 + cycle,
                    PhageCount = 2 + (cycle >= 2 ? 1 : 0)
                },
                3 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 3,
                    SectorTitle = $"IV - NEURAL SYNAPSE{cycleTag}",
                    Gimmick = OrganGimmick.SynapticNodes,
                    GimmickTitle = "SYNAPTIC RELAYS",
                    GimmickHint = "Enclose glowing relay pylons to hijack them into Bio-Turrets!",
                    MusicPitch = 1.075f,
                    Mites = 1,
                    Hunters = 3 + Math.Min(cycle - 1, 2),
                    Spitters = 1,
                    Mitosis = 2,
                    Creepers = 1,
                    EliteCount = 2 + (cycle - 1),
                    PhageCount = 3
                },
                4 => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 4,
                    SectorTitle = $"V - LYMPHATIC NEXUS{cycleTag}",
                    Gimmick = OrganGimmick.MutagenVortex,
                    GimmickTitle = "GRAVITY VORTEX",
                    GimmickHint = "Slice between Twin Bosses & enclose amber Volatile Cells to blast!",
                    MusicPitch = 1.03f,
                    Mites = 2,
                    Hunters = 2,
                    Spitters = 2,
                    Mitosis = 2,
                    Creepers = 1,
                    EliteCount = 2 + (cycle - 1),
                    PhageCount = 3,
                    TetherFirstTwoBosses = true
                },
                _ => new StageBlueprint
                {
                    StageNumber = stg,
                    Cycle = cycle,
                    BiomeIndex = 5,
                    SectorTitle = $"VI - MARROW CITADEL{cycleTag}",
                    Gimmick = OrganGimmick.MarrowCrystals,
                    GimmickTitle = "MARROW CRYSTALS",
                    GimmickHint = "3-Boss Gauntlet! Enclose golden crystals for instant Cauterize!",
                    MusicPitch = 1.105f,
                    Mites = 2,
                    Hunters = 2,
                    Spitters = 2,
                    Mitosis = 2,
                    Creepers = 2,
                    EliteCount = 3 + (cycle - 1),
                    PhageCount = 4
                }
            };

            // Escalating Multi-Boss Rosters (1 boss early -> 2 bosses mid -> 3 bosses climax & endless!)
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
                    break;
                case 2:
                    bp.BossRoster.Add(OrganBossKind.AlveolarSpore);
                    bp.BossRoster.Add(OrganBossKind.VascularLeech);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.AlveolarSpore);
                    break;
                case 3:
                    bp.BossRoster.Add(OrganBossKind.MyelinWeaver);
                    bp.BossRoster.Add(OrganBossKind.CardiacApex);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.MyelinWeaver);
                    break;
                case 4:
                    bp.BossRoster.Add(OrganBossKind.CytokineTwins);
                    bp.BossRoster.Add(OrganBossKind.CytokineTwins);
                    if (cycle >= 2) bp.BossRoster.Add(OrganBossKind.PrionCrystal);
                    break;
                default:
                    bp.BossRoster.Add(OrganBossKind.PrionCrystal);
                    bp.BossRoster.Add(OrganBossKind.MyelinWeaver);
                    bp.BossRoster.Add(OrganBossKind.CardiacApex);
                    break;
            }

            return bp;
        }
    }
}
