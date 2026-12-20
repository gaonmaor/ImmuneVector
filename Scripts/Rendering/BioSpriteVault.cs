using Godot;
using ImmuneVector.Core;

namespace ImmuneVector.Rendering
{
    /// <summary>
    /// Zero-GC registry of Immune Vector's 13 hand-painted bioluminescent dark-field sprites
    /// (modeled after Wyrm-Morph's SpriteVault) paired with living_sprite.gdshader.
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

        public static Texture2D? BossCardiacApex { get; private set; }
        public static Texture2D? BossVascularLeech { get; private set; }
        public static Texture2D? BossAlveolarSpore { get; private set; }
        public static Texture2D? BossMyelinWeaver { get; private set; }
        public static Texture2D? BossCytokineTwin { get; private set; }
        public static Texture2D? BossPrionCrystal { get; private set; }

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

            BossCardiacApex   = LoadTex("res://Assets/Sprites/entities/boss_cardiac_apex.png");
            BossVascularLeech = LoadTex("res://Assets/Sprites/entities/boss_vascular_leech.png");
            BossAlveolarSpore = LoadTex("res://Assets/Sprites/entities/boss_alveolar_spore.png");
            BossMyelinWeaver  = LoadTex("res://Assets/Sprites/entities/boss_myelin_weaver.png");
            BossCytokineTwin  = LoadTex("res://Assets/Sprites/entities/boss_cytokine_twin.png");
            BossPrionCrystal  = LoadTex("res://Assets/Sprites/entities/boss_prion_crystal.png");

            LivingSpriteShader = GD.Load<Shader>("res://Shaders/living_sprite.gdshader");
        }

        public static Texture2D? ForVirus(VirusKind kind)
        {
            EnsureLoaded();
            return kind switch
            {
                VirusKind.SporeMite    => VirusSporeMite,
                VirusKind.PhageHunter  => VirusPhageHunter,
                VirusKind.Spitter      => VirusSpitter,
                VirusKind.MitosisBlob  => VirusMitosisBlob,
                VirusKind.NecroCreeper => VirusNecroWorm,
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
                _ => BossCardiacApex
            };
        }

        private static Texture2D? LoadTex(string path) =>
            ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
