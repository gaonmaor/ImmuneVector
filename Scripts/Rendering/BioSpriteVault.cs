using Godot;
using ImmuneVector.Core;

namespace ImmuneVector.Rendering
{
    /// <summary>
    /// Zero-GC registry of Immune Vector's 22 hand-painted bioluminescent dark-field sprites
    /// plus 8 Nano Banana bonus/HUD icons (modeled after Wyrm-Morph's SpriteVault) paired with living_sprite.gdshader.
    /// </summary>
    public static class BioSpriteVault
    {
        private static bool _loaded;

        public static Texture2D? NanobotScalpel { get; private set; }
        public static Texture2D? WallPhageSaw { get; private set; }

        public static Texture2D? VirusSporeMite { get; private set; }
        public static Texture2D? VirusPhageHunter { get; private set; }
        public static Texture2D? VirusSpitter { get; private set; }
        public static Texture2D? VirusMitosisBlob { get; private set; }
        public static Texture2D? VirusNecroWorm { get; private set; }
        public static Texture2D? VirusCarapaceCoccus { get; private set; }
        public static Texture2D? VirusPhaseLancer { get; private set; }
        public static Texture2D? VirusBroodCarrier { get; private set; }
        public static Texture2D? VirusLeechDrainer { get; private set; }
        public static Texture2D? VirusVortexMaw { get; private set; }
        public static Texture2D? VirusTrailStalker { get; private set; }
        public static Texture2D? VirusPrismWeaver { get; private set; }

        public static Texture2D? BossCardiacApex { get; private set; }
        public static Texture2D? BossVascularLeech { get; private set; }
        public static Texture2D? BossAlveolarSpore { get; private set; }
        public static Texture2D? BossMyelinWeaver { get; private set; }
        public static Texture2D? BossCytokineTwin { get; private set; }
        public static Texture2D? BossPrionCrystal { get; private set; }
        public static Texture2D? BossHepaticHydra { get; private set; }
        public static Texture2D? BossRenalColossus { get; private set; }

        // Nano Banana Bioluminescent Bonus & HUD Icons
        public static Texture2D? IconVitalHeart { get; private set; }
        public static Texture2D? IconCryoFreeze { get; private set; }
        public static Texture2D? IconHyperBolt { get; private set; }
        public static Texture2D? IconClotShield { get; private set; }
        public static Texture2D? IconLaserBeam { get; private set; }
        public static Texture2D? IconLysosomeBomb { get; private set; }
        public static Texture2D? IconBioTurret { get; private set; }
        public static Texture2D? IconMythicCore { get; private set; }

        public static Shader? LivingSpriteShader { get; private set; }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            NanobotScalpel   = LoadTex("res://Assets/Sprites/entities/nanobot_scalpel.png");
            WallPhageSaw     = LoadTex("res://Assets/Sprites/entities/wall_phage_saw.png");

            VirusSporeMite   = LoadTex("res://Assets/Sprites/entities/virus_flagella_mite.png");
            VirusPhageHunter = LoadTex("res://Assets/Sprites/entities/virus_phage_hunter.png");
            VirusSpitter     = LoadTex("res://Assets/Sprites/entities/virus_corona_spitter.png");
            VirusMitosisBlob = LoadTex("res://Assets/Sprites/entities/virus_mitosis_amoeba.png");
            VirusNecroWorm   = LoadTex("res://Assets/Sprites/entities/virus_necro_worm.png");
            VirusCarapaceCoccus = LoadTex("res://Assets/Sprites/entities/virus_carapace_coccus.png");
            VirusPhaseLancer    = LoadTex("res://Assets/Sprites/entities/virus_phase_lancer.png");
            VirusBroodCarrier   = LoadTex("res://Assets/Sprites/entities/virus_brood_carrier.png");
            VirusLeechDrainer   = LoadTex("res://Assets/Sprites/entities/virus_siphon_leech.png");
            VirusVortexMaw      = LoadTex("res://Assets/Sprites/entities/virus_gravity_maw.png");
            VirusTrailStalker   = LoadTex("res://Assets/Sprites/entities/virus_scarab_slicer.png");
            VirusPrismWeaver    = LoadTex("res://Assets/Sprites/entities/virus_mirror_prism.png");

            BossCardiacApex   = LoadTex("res://Assets/Sprites/entities/boss_cardiac_apex.png");
            BossVascularLeech = LoadTex("res://Assets/Sprites/entities/boss_vascular_leech.png");
            BossAlveolarSpore = LoadTex("res://Assets/Sprites/entities/boss_alveolar_spore.png");
            BossMyelinWeaver  = LoadTex("res://Assets/Sprites/entities/boss_myelin_weaver.png");
            BossCytokineTwin  = LoadTex("res://Assets/Sprites/entities/boss_cytokine_twin.png");
            BossPrionCrystal  = LoadTex("res://Assets/Sprites/entities/boss_prion_crystal.png");
            BossHepaticHydra  = LoadTex("res://Assets/Sprites/entities/boss_hepatic_hydra.png");
            BossRenalColossus = LoadTex("res://Assets/Sprites/entities/boss_renal_colossus.png");

            IconVitalHeart   = LoadTex("res://Assets/Sprites/icons/icon_vital_heart.png");
            IconCryoFreeze   = LoadTex("res://Assets/Sprites/icons/icon_cryo_freeze.png");
            IconHyperBolt    = LoadTex("res://Assets/Sprites/icons/icon_hyper_bolt.png");
            IconClotShield   = LoadTex("res://Assets/Sprites/icons/icon_clot_shield.png");
            IconLaserBeam    = LoadTex("res://Assets/Sprites/icons/icon_laser_beam.png");
            IconLysosomeBomb = LoadTex("res://Assets/Sprites/icons/icon_lysosome_bomb.png");
            IconBioTurret    = LoadTex("res://Assets/Sprites/icons/icon_bio_turret.png");
            IconMythicCore   = LoadTex("res://Assets/Sprites/icons/icon_mythic_core.png");

            LivingSpriteShader = GD.Load<Shader>("res://Shaders/living_sprite.gdshader");
        }

        public static Texture2D? ForBioNode(BioNodeType type)
        {
            EnsureLoaded();
            return type switch
            {
                BioNodeType.CryoStasis    => IconCryoFreeze,
                BioNodeType.HyperScalpel  => IconHyperBolt,
                BioNodeType.ClotAegis     => IconClotShield,
                BioNodeType.AntibodyLaser => IconLaserBeam,
                BioNodeType.LysosomeBomb  => IconLysosomeBomb,
                BioNodeType.BioTurret     => IconBioTurret,
                BioNodeType.VitalCell     => IconVitalHeart,
                _ => null
            };
        }

        public static Texture2D? ForVirus(VirusKind kind)
        {
            EnsureLoaded();
            return kind switch
            {
                VirusKind.SporeMite    => VirusSporeMite,
                VirusKind.PhageHunter  => VirusPhageHunter,
                VirusKind.Spitter      => VirusSpitter,
                VirusKind.MitosisBlob    => VirusMitosisBlob,
                VirusKind.NecroCreeper   => VirusNecroWorm,
                VirusKind.CarapaceCoccus => VirusCarapaceCoccus,
                VirusKind.PhaseLancer    => VirusPhaseLancer,
                VirusKind.BroodCarrier   => VirusBroodCarrier,
                VirusKind.LeechDrainer   => VirusLeechDrainer,
                VirusKind.VortexMaw      => VirusVortexMaw,
                VirusKind.TrailStalker   => VirusTrailStalker,
                VirusKind.PrismWeaver    => VirusPrismWeaver,
                _ => VirusSporeMite
            };
        }

        public static Texture2D? ForBoss(OrganBossKind kind)
        {
            EnsureLoaded();
            return kind switch
            {
                OrganBossKind.CardiacApex   => BossCardiacApex,
                OrganBossKind.VascularLeech => BossVascularLeech,
                OrganBossKind.AlveolarSpore => BossAlveolarSpore,
                OrganBossKind.MyelinWeaver  => BossMyelinWeaver,
                OrganBossKind.CytokineTwins => BossCytokineTwin,
                OrganBossKind.PrionCrystal  => BossPrionCrystal,
                OrganBossKind.HepaticHydra  => BossHepaticHydra,
                OrganBossKind.RenalColossus => BossRenalColossus,
                _ => BossCardiacApex
            };
        }

        private static Texture2D? LoadTex(string path) =>
            ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
