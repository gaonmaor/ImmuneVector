using System;
using System.Collections.Generic;
using ImmuneVector.Core;

namespace ImmuneVector.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Run("Board initialization & perimeter mask", TestBoardInit);
            Run("Small cut (<15%) creates Healing tissue & keeps boss side Infected", TestSmallHealingCut);
            Run("Bold cut (>=15%) creates permanent Cauterized tissue", TestBoldCauterizeCut);
            Run("Regrowth targets Healing edges and never infects Cauterized tissue", TestRegrowthRespectsCauterize);
            Run("Player Turn-Snap, DiveMode & anti-180 reversal guard", TestPlayerControlsAndGuards);
            Run("GameSimulation excises trapped viruses & collects Cryo Bio-Node", TestVirusExcisionAndBioNodes);
            Run("Retrovirus Spitter fires projectiles & MitosisBlob splits", TestVirusBehaviors);
            Run("AntibodyLaser, LysosomeBomb, and BioTurret Bio-Nodes work", TestNewBioNodes);
            Run("Trail hit enters HitFreeze Kill-Spotlight naming exact killer", TestHitFreezeKillSpotlight);
            Run("Mega cut triggers Fever x2 and spawns magnetic Enzyme gems", TestFeverAndEnzymeGems);
            Run("Frame-tap waypoint drives Nanobot around perimeter corners and yields to manual input", TestFrameTapAutopilot);
            Run("Reclaiming >=80% triggers StageClear", TestStageClearThreshold);
            Run("Mutation Draft prioritizes & awakens Apex Splice evolutions", TestMutationDraftAndApexSplice);
            Run("Trapping 2+ distinct virus species triggers named Bio-Reaction", TestMultiSpeciesBioReaction);
            Run("Stage 5 Cytokine Twins spawns TwinBoss and slicing severs tether", TestCytokineTwinsTetherSever);
            Run("Daily Outbreak seed & Session Export/Restore round-trip cleanly", TestDailyOutbreakAndSessionRestore);
            Run("Witch-Time Graze & Phoenix Membrane Mythic Core rescue work", TestWitchTimeAndPhoenixCore);

            Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void Assert(bool cond, string message)
        {
            if (!cond) throw new Exception(message);
        }

        private static void TestBoardInit()
        {
            var board = new BoardGrid(120, 100);
            Assert(board.InitialInfectedCells == 118 * 98, "Expected 11,564 initial infected cells");
            Assert(board.RemainingInfectedCells == 118 * 98, "Expected all interior cells infected");
            Assert(board.IsPerimeter(0, 0), "Corner (0,0) must be walkable perimeter");
            Assert(board.IsPerimeter(60, 99), "Bottom-center must be walkable perimeter");
            Assert(!board.IsPerimeter(60, 50), "Center must not be perimeter");
        }

        private static void TestSmallHealingCut()
        {
            var board = new BoardGrid(40, 40);
            var solver = new FloodFillSolver(40, 40);

            var trail = new List<GridPoint>();
            for (int y = 1; y <= 6; y++) trail.Add(new GridPoint(6, y));
            for (int x = 5; x >= 1; x--) trail.Add(new GridPoint(x, 6));
            foreach (var p in trail) board.SetRaw(p, CellState.Trail);

            var result = solver.ResolveCut(
                board,
                trail,
                new[] { new GridPoint(25, 25) },
                cauterizeThresholdPercent: 15f,
                forceCauterize: false);

            Assert(!result.IsCauterized, "Small cut should NOT cauterize");
            Assert(result.CellsClaimed == 36, $"Expected 36 cells claimed (6x6), got {result.CellsClaimed}");
            Assert(board.Get(2, 2) == CellState.Healing, "Enclosed corner cell should be Healing");
            Assert(board.Get(25, 25) == CellState.Infected, "Boss side must stay Infected");
            Assert(board.IsPerimeter(6, 6), "New inner corner must be walkable perimeter");
            Assert(!board.IsPerimeter(1, 1), "Interior reclaimed cell must not be perimeter");
        }

        private static void TestBoldCauterizeCut()
        {
            var board = new BoardGrid(40, 40);
            var solver = new FloodFillSolver(40, 40);

            var trail = new List<GridPoint>();
            for (int y = 1; y <= 38; y++)
            {
                var p = new GridPoint(15, y);
                trail.Add(p);
                board.SetRaw(p, CellState.Trail);
            }

            var result = solver.ResolveCut(
                board,
                trail,
                new[] { new GridPoint(30, 20) },
                cauterizeThresholdPercent: 15f,
                forceCauterize: false);

            Assert(result.IsCauterized, $"Expected cauterize on {result.PercentClaimed:0.1}% cut");
            Assert(board.Get(5, 10) == CellState.Cauterized, "Left side must be Cauterized");
            Assert(board.Get(30, 20) == CellState.Infected, "Boss side must remain Infected");
            Assert(MathF.Abs(board.CauterizedPercent - board.ClearedPercent) < 0.01f, "All claimed cells should be Cauterized");
        }

        private static void TestRegrowthRespectsCauterize()
        {
            var cfg = new GameConfig { GridWidth = 30, GridHeight = 30, RegrowthIntervalSec = 0.5f, RegrowthTelegraphSec = 0.5f, RegrowthMaxCells = 12 };
            var board = new BoardGrid(30, 30);
            var boss = new BossEntity { Position = new Vec2(18f, 15f) };
            var regrowth = new RegrowthController();
            regrowth.Reset(cfg);
            var events = new List<SimEvent>();

            for (int y = 1; y < 29; y++) board.SetRaw(1, y, CellState.Cauterized);
            board.RecountAndRebuildPerimeter();
            regrowth.Update(1.0f, board, boss, cfg, events, frozen: false);
            Assert(!regrowth.IsTelegraphing, "Regrowth must not target Cauterized cells");

            for (int y = 10; y <= 15; y++)
                for (int x = 10; x <= 12; x++)
                    board.SetRaw(x, y, CellState.Healing);
            board.RecountAndRebuildPerimeter();

            regrowth.CooldownTimer = 0f;
            regrowth.Update(0.1f, board, boss, cfg, events, frozen: false);
            Assert(regrowth.IsTelegraphing, "Regrowth should telegraph on exposed Healing cells");

            bool executed = regrowth.Update(0.6f, board, boss, cfg, events, frozen: false);
            Assert(executed, "Regrowth should execute after telegraph timer expires");
            Assert(board.Get(12, 12) == CellState.Infected, "Exposed Healing cell should revert to Infected");
            Assert(board.Get(1, 12) == CellState.Cauterized, "Cauterized cell must stay untouched");
        }

        private static void TestPlayerControlsAndGuards()
        {
            var cfg = new GameConfig { GridWidth = 30, GridHeight = 30, DiveMode = DiveMode.ClassicHoldToDive };
            var board = new BoardGrid(30, 30);
            var player = new PlayerController();
            player.Reset(board, cfg);

            player.Step(0.05f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = false }, board, cfg, out _, out _, out _);
            Assert(!player.IsCutting, "Classic Hold-to-Dive must block diving without holding Cut button");

            player.Step(0.05f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true }, board, cfg, out _, out _, out _);
            Assert(player.IsCutting, "Holding Cut button must launch cut into infected zone");

            GridPoint posAfterUp = player.GridPos;
            player.Step(0.05f, new InputSnapshot { MoveDir = CardinalDir.Down, OverdriveHeld = true }, board, cfg, out _, out _, out _);
            Assert(player.GridPos == posAfterUp, "Anti-180 guard must prevent stepping backwards into own trail");
        }

        private static void TestVirusExcisionAndBioNodes()
        {
            var cfg = new GameConfig { GridWidth = 30, GridHeight = 30 };
            var sim = new GameSimulation(cfg, seed: 7);
            sim.StartNewRun();

            sim.Boss.Position = new Vec2(24f, 15f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.SpawnVirus(VirusKind.PhageHunter, new Vec2(5f, 15f));
            sim.Viruses[0].Velocity = new Vec2(0f, 0f);
            sim.BioNodes.Clear();
            sim.BioNodes.Add(new BioNodeEntity { Type = BioNodeType.CryoStasis, Cell = new GridPoint(6, 15), Position = new Vec2(6.5f, 15.5f) });

            for (int step = 0; step < 120 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.Board.ClearedPercent > 40f, $"Expected >40% cleared, got {sim.Board.ClearedPercent:0.1}%");
            Assert(sim.Viruses.Count == 0, "Trapped PhageHunter virus should have been excised");
            Assert(sim.BioNodes.Count == 0, "Trapped Cryo BioNode should have been collected");
            Assert(sim.IsCryoFrozen, "Collecting Cryo BioNode must activate CryoStasis");
        }

        private static void TestVirusBehaviors()
        {
            var cfg = new GameConfig { GridWidth = 40, GridHeight = 40 };
            var sim = new GameSimulation(cfg, seed: 99);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(32f, 8f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();

            var spitter = sim.SpawnVirus(VirusKind.Spitter, new Vec2(20f, 15f));
            spitter.ActionTimer = 0.05f;
            var mitosis = sim.SpawnVirus(VirusKind.MitosisBlob, new Vec2(12f, 15f), generation: 0);
            mitosis.ActionTimer = 0.1f;

            bool sawProjectile = false;
            for (int i = 0; i < 40; i++)
            {
                sim.Update(0.04f, new InputSnapshot());
                if (sim.Projectiles.Count > 0) sawProjectile = true;
            }

            Assert(sawProjectile, "Retrovirus Spitter must fire at least one projectile");
            Assert(sim.Viruses.Count >= 3, $"MitosisBlob must split into 2 daughter cells (total viruses: {sim.Viruses.Count})");
        }

        private static void TestNewBioNodes()
        {
            var cfg = new GameConfig { GridWidth = 30, GridHeight = 30 };
            var sim = new GameSimulation(cfg, seed: 19);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(24f, 15f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();
            sim.SpawnVirus(VirusKind.SporeMite, new Vec2(23f, 20f));
            sim.SpawnVirus(VirusKind.Spitter, new Vec2(22f, 10f));
            sim.BioNodes.Clear();
            sim.BioNodes.Add(new BioNodeEntity { Type = BioNodeType.LysosomeBomb, Cell = new GridPoint(5, 15), Position = new Vec2(5.5f, 15.5f) });
            sim.BioNodes.Add(new BioNodeEntity { Type = BioNodeType.BioTurret, Cell = new GridPoint(6, 12), Position = new Vec2(6.5f, 12.5f) });
            sim.BioNodes.Add(new BioNodeEntity { Type = BioNodeType.AntibodyLaser, Cell = new GridPoint(6, 18), Position = new Vec2(6.5f, 18.5f) });

            for (int step = 0; step < 120 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.Viruses.Count == 0, "LysosomeBomb should vaporize all viruses on the board");
            Assert(sim.Turrets.Count == 1, "BioTurret node should deploy 1 permanent turret");
            Assert(sim.Player.AntibodyLaserTimer > 0f, "AntibodyLaser node should activate Wall-Laser timer");

            // Step a little on the wall and confirm AntibodyLaser / Turret fires PlayerBolts!
            for (int step = 0; step < 30; step++)
                sim.Update(0.04f, new InputSnapshot());

            Assert(sim.PlayerBolts.Count > 0 || sim.Boss.Integrity < 100f, "AntibodyLaser and BioTurret must fire bolts at threats");
        }

        private static void TestHitFreezeKillSpotlight()
        {
            var cfg = new GameConfig { GridWidth = 30, GridHeight = 30, HitFreezeDurationSec = 0.4f };
            var sim = new GameSimulation(cfg, seed: 31);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(25f, 5f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();

            // Wait out initial spawn invulnerability and extend trail upward
            for (int i = 0; i < 45; i++)
                sim.Update(0.04f, new InputSnapshot());
            for (int i = 0; i < 12; i++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });

            Assert(sim.Player.IsCutting && sim.Player.TrailCells.Count > 2, "Player should have active trail");

            // Drop a T4 Phage Hunter directly onto the active trail
            var mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            var hunter = sim.SpawnVirus(VirusKind.PhageHunter, new Vec2(mid.X + 0.5f, mid.Y + 0.5f));
            hunter.Velocity = new Vec2(0f, 0f);
            sim.Update(0.02f, new InputSnapshot());

            Assert(sim.IsInHitFreeze, "Trail hit must trigger HitFreeze Kill-Spotlight");
            Assert(sim.ActiveKillSpotlight != null && sim.ActiveKillSpotlight.KillerName == "T4 PHAGE HUNTER",
                $"Expected killer T4 PHAGE HUNTER, got {sim.ActiveKillSpotlight?.KillerName}");
            Assert(sim.ActiveKillSpotlight!.FrozenTrailSnapshot.Count > 2, "Frozen trail snapshot must remain visible during spotlight");

            // Advance past HitFreezeDurationSec and verify clean respawn
            for (int i = 0; i < 15; i++)
                sim.Update(0.04f, new InputSnapshot());

            Assert(!sim.IsInHitFreeze, "HitFreeze must conclude after duration");
            Assert(!sim.Player.IsCutting && sim.Lives == 2, "Player must respawn safely on perimeter with 2 lives left");
        }

        private static void TestFeverAndEnzymeGems()
        {
            var cfg = new GameConfig { GridWidth = 30, GridHeight = 30 };
            var sim = new GameSimulation(cfg, seed: 55);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(24f, 15f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();

            // Slice cleanly up column 15 -> >=40% Mega Cut -> triggers FEVER x2 & bursts golden Enzyme Gems!
            for (int step = 0; step < 120 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.IsFeverActive, "Mega cut (>=20%) must trigger Fever x2 mode");
            Assert(sim.EnzymeGems.Count > 0, "Cauterized Mega cut must burst magnetic Enzyme Gems");

            int startEnzymes = sim.Enzymes;
            for (int i = 0; i < 60 && sim.EnzymeGems.Count > 0; i++)
                sim.Update(0.04f, new InputSnapshot());

            Assert(sim.EnzymeGems.Count == 0, "Magnetic Enzyme Gems should fly into the Nanobot and be collected");
            Assert(sim.Enzymes > startEnzymes, "Collecting magnetic Enzyme Gems must increase Enzymes");
        }

        private static void TestFrameTapAutopilot()
        {
            var cfg = new GameConfig { GridWidth = 24, GridHeight = 24 };
            var board = new BoardGrid(24, 24);
            var player = new PlayerController();
            player.Reset(board, cfg); // starts at (12, 23)

            // Tap the right frame at (23, 10) -> must drive right to corner (23, 23) then up to (23, 10)
            var target = new GridPoint(23, 10);
            player.SetFrameTarget(target, board);
            Assert(player.FrameTarget == target, "FrameTarget should snap cleanly to perimeter cell");

            for (int i = 0; i < 80 && player.GridPos != target; i++)
                player.Step(0.025f, new InputSnapshot(), board, cfg, out _, out _, out _);

            Assert(player.GridPos == target, $"Expected Nanobot to reach tapped frame cell {target}, reached {player.GridPos}");
            Assert(player.FrameTarget == null, "FrameTarget must clear upon arrival");

            // Set another frame target, then verify manual input cancels it immediately!
            player.SetFrameTarget(new GridPoint(0, 0), board);
            Assert(player.FrameTarget.HasValue, "New FrameTarget should be active");
            player.Step(0.025f, new InputSnapshot { MoveDir = CardinalDir.Down }, board, cfg, out _, out _, out _);
            Assert(player.FrameTarget == null, "Manual finger/key input must immediately override FrameTarget");
        }

        private static void TestStageClearThreshold()
        {
            var cfg = new GameConfig { GridWidth = 24, GridHeight = 24, ClearTargetPercent = 80f };
            var sim = new GameSimulation(cfg, seed: 11);
            sim.StartNewRun();

            sim.Boss.Position = new Vec2(21.5f, 12f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();

            for (int i = 0; i < 40 && sim.Player.GridPos.X < 19; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Right });

            for (int i = 0; i < 90 && sim.Phase == SimPhase.Playing; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.Phase == SimPhase.StageClear, $"Expected StageClear after >=80% cut, phase was {sim.Phase} ({sim.Board.ClearedPercent:0.1}%)");
        }

        private static void TestMutationDraftAndApexSplice()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 28, GridHeight = 28 }, seed: 77);
            sim.StartNewRun();
            sim.GrantMutationDirectly(MutationId.CryoWake);
            sim.BeginMutationDraft();

            Assert(sim.Phase == SimPhase.MutationDraft, "BeginMutationDraft should enter MutationDraft phase");
            Assert(sim.PendingDraftOptions.Count == 3, "Draft should offer 3 evolution cards");
            Assert(sim.PendingDraftOptions[0].Id == MutationId.VolatileSeam,
                "Draft should prioritize VolatileSeam to complete Absolute Zero Shatter splice");
            Assert(sim.PendingDraftOptions[0].CompletesSplice == ApexSpliceId.AbsoluteZeroShatter,
                "Draft option 0 should advertise AbsoluteZeroShatter completion");

            ApexSpliceId? awakened = sim.PickMutation(0);
            Assert(awakened == ApexSpliceId.AbsoluteZeroShatter, "Picking VolatileSeam should awaken AbsoluteZeroShatter");
            Assert(sim.HasSplice(ApexSpliceId.AbsoluteZeroShatter), "Sim must retain active Apex Splice");
            Assert(sim.Phase == SimPhase.Playing && sim.StageNumber == 2, "Picking mutation must advance to Stage 2 Playing");
        }

        private static void TestMultiSpeciesBioReaction()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 }, seed: 88);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(24f, 15f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();

            // Place 2 distinct virus species on the left side of the cut
            var v1 = sim.SpawnVirus(VirusKind.Spitter, new Vec2(7f, 12f));
            var v2 = sim.SpawnVirus(VirusKind.SporeMite, new Vec2(9f, 18f));
            v1.Velocity = new Vec2(0f, 0f);
            v2.Velocity = new Vec2(0f, 0f);

            for (int step = 0; step < 120 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.LastCut != null && !string.IsNullOrEmpty(sim.LastCut.BioReactionName),
                "Excising 2+ distinct virus species in one cut must trigger a named Bio-Reaction");
            Assert(sim.IsFeverActive, "Bio-Reaction must trigger Fever x2");
        }

        private static void TestCytokineTwinsTetherSever()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 32, GridHeight = 32 }, seed: 99);
            sim.StartNewRun();
            sim.SetupStage(5, resetRun: false); // Stage 5 = OrganBossKind.CytokineTwins

            Assert(sim.Boss.Kind == OrganBossKind.CytokineTwins, "Stage 5 must spawn CytokineTwins");
            Assert(sim.TwinBoss != null, "CytokineTwins must spawn linked TwinBoss");

            // Keep main Boss on right, place TwinBoss on left, slice straight up the middle!
            sim.Boss.Position = new Vec2(25f, 16f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.TwinBoss!.Position = new Vec2(8f, 16f);
            sim.TwinBoss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();

            for (int step = 0; step < 130 && sim.TwinBoss != null; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.TwinBoss == null && sim.TwinTetherBroken, "Slicing around TwinBoss must sever tether and destroy TwinBoss");
            Assert(sim.Boss.StunTimer > 0f, "Severing TwinBoss must stun primary Boss");
        }

        private static void TestDailyOutbreakAndSessionRestore()
        {
            var date = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
            var dailyA = RoguelikeCatalog.CreateDailyOutbreak(date);
            var dailyB = RoguelikeCatalog.CreateDailyOutbreak(date);
            Assert(dailyA.DailySeed == dailyB.DailySeed && dailyA.Chassis == dailyB.Chassis && dailyA.DailyStarterMutation == dailyB.DailyStarterMutation,
                "Daily Outbreak seed must be deterministic per UTC date");

            var sim = new GameSimulation(new GameConfig { GridWidth = 28, GridHeight = 28 });
            sim.StartNewRun(dailyA);
            sim.GrantMutationDirectly(MutationId.CryoWake);
            sim.GrantMutationDirectly(MutationId.VolatileSeam);
            sim.SetupStage(3, resetRun: false);
            var snap = sim.ExportSession();

            var restored = new GameSimulation(new GameConfig { GridWidth = 28, GridHeight = 28 });
            restored.RestoreSession(snap);
            Assert(restored.StageNumber == 3, "Restored session must preserve StageNumber");
            Assert(restored.HasMutation(MutationId.CryoWake) && restored.HasSplice(ApexSpliceId.AbsoluteZeroShatter),
                "Restored session must preserve Mutations and Apex Splices");
            Assert(restored.ActiveSetup.IsDailyOutbreak && restored.ActiveSetup.DailySeed == dailyA.DailySeed,
                "Restored session must preserve Daily Outbreak metadata");
        }

        private static void TestWitchTimeAndPhoenixCore()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 }, seed: 55);
            sim.StartNewRun();
            sim.GrantMutationDirectly(MutationId.WitchTimeGraze);
            sim.ActiveMythicCores.Add(MythicCoreId.PhoenixMembrane);
            sim.Boss.Position = new Vec2(26f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();

            // Drain initial 1.5s spawn invulnerability safely before cutting
            for (int i = 0; i < 60 && sim.Player.InvulnerableTimer > 0f; i++)
                sim.Update(0.03f, new InputSnapshot());

            // Enter cutting state
            for (int i = 0; i < 6; i++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
            Assert(sim.Player.IsCutting, "Player must be cutting");

            // Spawn a virus at graze distance (3.8 cells away) -> triggers Witch-Time!
            var grazer = sim.SpawnVirus(VirusKind.SporeMite, sim.Player.VisualPos + new Vec2(3.8f, 0f));
            grazer.Velocity = new Vec2(0f, 0f);
            sim.Update(0.02f, new InputSnapshot { MoveDir = CardinalDir.Up });
            Assert(sim.IsWitchTimeActive, "Near-miss graze with WitchTimeGraze must trigger Witch-Time slow-mo");

            // Now move virus directly onto active trail -> PhoenixMembrane must save without losing a life!
            int livesBefore = sim.Lives;
            grazer.Position = sim.Player.VisualPos;
            sim.Update(0.02f, new InputSnapshot());
            Assert(sim.PhoenixUsed && sim.Lives == livesBefore, "PhoenixMembrane must absorb 1 fatal trail sever without losing a life");
        }
    }
}
