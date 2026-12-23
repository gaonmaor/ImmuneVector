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
            Run("Stage 6 spawns 3 bosses and isolating 1 excises it & stuns survivors", TestMultiBossThreeBossIsolation);
            Run("Organ gimmicks: Cardiac HeartbeatPulse & Vascular ArterialCurrent work", TestOrganGimmicksHeartbeatAndCurrent);
            Run("Stage 3 purifies MiasmaCloud & Stage 4 hijacks SynapticPylon into turret", TestHazardPurifyMiasmaAndSynapseHijack);
            Run("MarrowCrystal forces Cauterized cut & Stage 9 enters Cycle 2 escalation", TestMarrowCrystalCauterizeAndCycleEscalation);
            Run("Responsive board dimensions adapt on Title, defer in Playing, and cut accurately", TestResponsiveBoardDimensions);
            Run("Perimeter edge is safe on Stages 1-4 and active on Stage 5+", TestSafePerimeterUntilStageFive);
            Run("Self-trap prevention blocks closed pockets and cut undo returns safely", TestSelfTrapPreventionAndCutUndo);
            Run("Starts with 5 lives, VitalCell renews lives or grants bonus, no auto-refill at 4 HP", TestFiveLivesAndVitalCellRenewal);
            Run("Opening levels start easy and ramp difficulty smoothly", TestGradualDifficultyCurve);
            Run("Health strictly persists across levels without resetting to 5", TestHealthPersistsAcrossLevelsWithoutReset);
            Run("Mutations (24) & Apex Splices (11) trigger properly", TestNewMutationsAndApexSplices);
            Run("New Virus Species (CarapaceCoccus, PhaseLancer, BroodCarrier) behave cleanly", TestNewVirusSpeciesBehaviors);
            Run("Stage 7 Hepatic (BileTide) & Stage 8 Renal (OsmoticZones) bosses and hazards work", TestHepaticAndRenalSectorsAndBosses);
            Run("Progressive escalation Ladder & Cycle 2+ Mutators stay fair and bounded", TestProgressiveEscalationAndCycle2Mutators);
            Run("AegisReactor Mythic Core grants ClotAegis and allied BioTurret on stage start", TestAegisReactorMythicCore);
            Run("Leaderboard ranking, sanitization, tie-breaks & Daily board work", TestLeaderboardRankingSanitizationAndDaily);
            Run("Between-level checkpoint save & restore preserves draft, stage, HP & build", TestBetweenLevelCheckpointSaveAndRestore);
            Run("Leaderboard JSON serialization round-trip clamps corrupt entries cleanly", TestLeaderboardSerializationRoundTrip);
            Run("Red trail-chase escape completes cut and awards Narrow Escape bonus", TestTrailChaseEscapeCompletesCut);
            Run("Direct body hit hits immediately; Clot Shield blocks trail chase; cancel disabled while chased", TestTrailChaseDirectBodyHitClotAndNoCancel);
            Run("TouchSteerFilter suppresses small jitters, diagonal wobble, and curved thumb drift", TestTouchSteerFilterDesensitized);
            Run("Enemy collision and wall bounce account for true enemy sizes & worm segments", TestSizeAwareEnemyCollision);
            Run("No ghosting during telegraph, stun, Cryo-Stasis, fresh dive, or same-frame tunneling", TestNoGhostingDuringTelegraphStunCryoOrFreshDive);
            Run("New v0.11.0 virus species (Siphon Leech, Gravity Maw, Scarab Slicer, Mirror Prism) work", TestNewV011VirusSpeciesBehaviors);
            Run("Multi-rank mutations (Lv.1-3), 4 new Apex Splices & Endless Overclocks never run out", TestMultiRankMutationsNewSplicesAndEndlessOverclock);
            Run("Zero-plateau endless escalation, Dual Mutators, 4-boss Cycle 3 & Apex Overdrive", TestEndlessEscalationDualMutatorsAndApexOverdrive);
            Run("Bio-Node collection emits matching BioNodeType icon value", TestBioNodeIconEventValues);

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

            // Drop a T4 Phage Hunter directly onto the middle of the active trail -> ignites Red Trail-Chase!
            var mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            var hunter = sim.SpawnVirus(VirusKind.PhageHunter, new Vec2(mid.X + 0.5f, mid.Y + 0.5f));
            hunter.Velocity = new Vec2(0f, 0f);
            sim.Update(0.02f, new InputSnapshot());

            Assert(!sim.IsInHitFreeze, "Touching the cut trail away from player must start Red Trail-Chase instead of instant HitFreeze");
            Assert(sim.TrailChase.Active && sim.TrailChase.KillerName == "T4 PHAGE HUNTER",
                $"Trail touch must start Red Trail-Chase naming T4 PHAGE HUNTER, got active={sim.TrailChase.Active}, killer={sim.TrailChase.KillerName}");

            // Stand still so the Red Trail-Chase catches the player and enters HitFreeze Kill-Spotlight
            for (int i = 0; i < 40 && !sim.IsInHitFreeze; i++)
                sim.Update(0.025f, new InputSnapshot());

            Assert(sim.IsInHitFreeze, "Red Trail-Chase catching player must trigger HitFreeze Kill-Spotlight");
            Assert(sim.ActiveKillSpotlight != null && sim.ActiveKillSpotlight.KillerName == "T4 PHAGE HUNTER",
                $"Expected killer T4 PHAGE HUNTER, got {sim.ActiveKillSpotlight?.KillerName}");
            Assert(sim.ActiveKillSpotlight!.FrozenTrailSnapshot.Count > 2, "Frozen trail snapshot must remain visible during spotlight");

            // Advance past HitFreezeDurationSec and verify clean respawn
            for (int i = 0; i < 15; i++)
                sim.Update(0.04f, new InputSnapshot());

            Assert(!sim.IsInHitFreeze && !sim.TrailChase.Active, "HitFreeze & TrailChase must conclude after duration");
            Assert(!sim.Player.IsCutting && sim.Lives == 4, "Player must respawn safely on perimeter with 4 lives left (from 5)");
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
            var cfg = new GameConfig { GridWidth = 100, GridHeight = 40, ClearTargetPercent = 80f };
            var sim = new GameSimulation(cfg, seed: 11);
            sim.StartNewRun();

            sim.Boss.Position = new Vec2(91.5f, 20f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();
            sim.Hazards.Clear();

            for (int i = 0; i < 120 && sim.Player.GridPos.X < 81; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Right });

            for (int i = 0; i < 120 && sim.Phase == SimPhase.Playing; i++)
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

        private static void TestMultiBossThreeBossIsolation()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 48, GridHeight = 40 }, seed: 202);
            sim.StartNewRun();
            sim.SetupStage(6, resetRun: false); // Stage 6 = Marrow Citadel (3 bosses!)

            Assert(sim.Bosses.Count == 3, $"Stage 6 must spawn 3 bosses, got {sim.Bosses.Count}");
            sim.Viruses.Clear();
            sim.Phages.Clear();
            sim.Hazards.Clear();

            // Place 1 boss on the left (smaller pocket) and 2 bosses on the right (larger pocket), clear of slice column 16
            sim.Bosses[0].Position = new Vec2(8f, 20f);
            sim.Bosses[0].Velocity = new Vec2(0f, 0f);
            sim.Bosses[1].Position = new Vec2(38f, 12f);
            sim.Bosses[1].Velocity = new Vec2(0f, 0f);
            sim.Bosses[2].Position = new Vec2(38f, 28f);
            sim.Bosses[2].Velocity = new Vec2(0f, 0f);

            // Walk left to column 16 so the left side is clearly smaller than right, then slice straight up
            for (int i = 0; i < 40 && sim.Player.GridPos.X > 16; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Left });

            int scoreBefore = sim.Score;
            for (int step = 0; step < 140 && sim.Bosses.Count == 3; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.Bosses.Count == 2, $"Slicing smaller pocket around 1 boss should leave 2 bosses, got {sim.Bosses.Count}");
            Assert(sim.Score >= scoreBefore + 3500, $"Expected +3500 bonus for boss isolation, gained {sim.Score - scoreBefore}");
            Assert(sim.Bosses[0].StunTimer > 0f && sim.Bosses[1].StunTimer > 0f, "Excising a boss must stun surviving bosses");
        }

        private static void TestOrganGimmicksHeartbeatAndCurrent()
        {
            // Stage 1: Cardiac HeartbeatPulse
            var cardiac = new GameSimulation(new GameConfig { GridWidth = 32, GridHeight = 32 }, seed: 41);
            cardiac.StartNewRun();
            cardiac.SetupStage(1, resetRun: false);
            Assert(cardiac.ActiveBlueprint.Gimmick == OrganGimmick.HeartbeatPulse, "Stage 1 must use HeartbeatPulse gimmick");

            bool sawSurge = false;
            for (int i = 0; i < 120; i++)
            {
                cardiac.Update(0.05f, new InputSnapshot());
                if (cardiac.IsHeartbeatSurge) { sawSurge = true; break; }
            }
            Assert(sawSurge, "Cardiac HeartbeatPulse should trigger a systolic surge within ~6s");

            // Stage 2: Vascular ArterialCurrent
            var vascular = new GameSimulation(new GameConfig { GridWidth = 32, GridHeight = 32 }, seed: 42);
            vascular.StartNewRun();
            vascular.SetupStage(2, resetRun: false);
            Assert(vascular.ActiveBlueprint.Gimmick == OrganGimmick.ArterialCurrent, "Stage 2 must use ArterialCurrent gimmick");
            int dirBefore = vascular.CurrentDirX;

            vascular.Boss.Position = new Vec2(28f, 6f);
            vascular.Boss.Velocity = new Vec2(0f, 0f);
            vascular.Phages.Clear();
            vascular.Viruses.Clear();
            var drifter = vascular.SpawnVirus(VirusKind.SporeMite, new Vec2(16f, 16f));
            drifter.Velocity = new Vec2(0f, 0f);
            float startX = drifter.Position.X;

            bool reversed = false;
            for (int i = 0; i < 200; i++)
            {
                vascular.Update(0.05f, new InputSnapshot());
                if (vascular.CurrentDirX == -dirBefore) { reversed = true; break; }
            }
            Assert(reversed, "ArterialCurrent must reverse CurrentDirX after ~9s");
            Assert(MathF.Abs(drifter.Position.X - startX) > 0.1f, "ArterialCurrent must drift spores horizontally");
        }

        private static void TestHazardPurifyMiasmaAndSynapseHijack()
        {
            // Stage 3: Enclose MiasmaCloud -> purifies & grants Enzymes
            var pulm = new GameSimulation(new GameConfig { GridWidth = 32, GridHeight = 32 }, seed: 63);
            pulm.StartNewRun();
            pulm.SetupStage(3, resetRun: false);
            pulm.Bosses.RemoveRange(1, pulm.Bosses.Count - 1);
            pulm.Boss.Position = new Vec2(26f, 16f);
            pulm.Boss.Velocity = new Vec2(0f, 0f);
            pulm.Viruses.Clear();
            pulm.Phages.Clear();
            pulm.Hazards.Clear();
            pulm.Hazards.Add(new StageHazardEntity { Kind = StageHazardKind.MiasmaCloud, Position = new Vec2(6f, 16f), Velocity = new Vec2(0f, 0f), Radius = 3.5f });

            int enzBefore = pulm.Enzymes;
            for (int step = 0; step < 120 && pulm.Hazards.Count > 0; step++)
                pulm.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(pulm.Hazards.Count == 0, "Enclosing a MiasmaCloud must purify/remove it");
            Assert(pulm.Enzymes > enzBefore || pulm.EnzymeGems.Count > 0, "Purifying MiasmaCloud must reward Enzymes");

            // Stage 4: Enclose SynapticPylon -> hijacks into allied BioTurretEntity
            var neural = new GameSimulation(new GameConfig { GridWidth = 32, GridHeight = 32 }, seed: 64);
            neural.StartNewRun();
            neural.SetupStage(4, resetRun: false);
            neural.Bosses.RemoveRange(1, neural.Bosses.Count - 1);
            neural.Boss.Position = new Vec2(26f, 16f);
            neural.Boss.Velocity = new Vec2(0f, 0f);
            neural.Viruses.Clear();
            neural.Phages.Clear();
            neural.Hazards.Clear();
            neural.BioNodes.Clear();
            neural.Turrets.Clear();
            neural.Hazards.Add(new StageHazardEntity { Kind = StageHazardKind.SynapticPylon, Position = new Vec2(6f, 16f), Velocity = new Vec2(0f, 0f), Radius = 2.8f });

            for (int step = 0; step < 120 && neural.Hazards.Count > 0; step++)
                neural.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(neural.Hazards.Count == 0, "Enclosing a SynapticPylon must remove the hazard");
            Assert(neural.Turrets.Count == 1, $"Hijacking SynapticPylon must convert it into an allied BioTurret (got {neural.Turrets.Count})");
        }

        private static void TestMarrowCrystalCauterizeAndCycleEscalation()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 32, GridHeight = 32 }, seed: 76);
            sim.StartNewRun();
            sim.SetupStage(6, resetRun: false);
            sim.Bosses.RemoveRange(1, sim.Bosses.Count - 1);
            sim.Boss.Position = new Vec2(26f, 16f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();
            sim.Hazards.Clear();
            sim.Hazards.Add(new StageHazardEntity { Kind = StageHazardKind.MarrowCrystal, Position = new Vec2(4f, 27f), Velocity = new Vec2(0f, 0f), Radius = 2.2f });

            // Carve a tiny (<15%) bottom-left pocket containing the MarrowCrystal
            for (int i = 0; i < 40 && sim.Player.GridPos.X > 6; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Left });
            for (int i = 0; i < 16 && sim.Player.GridPos.Y > 25; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            for (int i = 0; i < 30 && sim.Hazards.Count > 0; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true });

            Assert(sim.Hazards.Count == 0, "MarrowCrystal should be enclosed and shattered");
            Assert(sim.LastCut != null && sim.LastCut.IsCauterized, "Enclosing a MarrowCrystal must force permanent Cauterized tissue even on a small cut");

            // Verify Cycle 2 escalation on Stage 9 (8 unique organ sectors in Cycle 1!)
            sim.SetupStage(9, resetRun: false);
            Assert(sim.ActiveBlueprint.Cycle == 2, $"Stage 9 must be Cycle 2, got {sim.ActiveBlueprint.Cycle}");
            Assert(sim.ActiveBlueprint.Mutator != StageMutator.None, "Cycle 2 Stage 9 must activate a deterministic StageMutator");
            Assert(sim.Bosses.Count >= 2, $"Cycle 2 Stage 9 must escalate to 2+ bosses, got {sim.Bosses.Count}");
            Assert(sim.Viruses.Exists(v => v.IsElite), "Cycle 2 Stage 9 must spawn Elite viruses");
        }

        private static void TestResponsiveBoardDimensions()
        {
            var (wideW, wideH) = GameSimulation.ComputeResponsiveGridSize(2.0f);
            var (hdW, hdH) = GameSimulation.ComputeResponsiveGridSize(1.9f);
            var (portW, portH) = GameSimulation.ComputeResponsiveGridSize(0.48f);

            Assert(wideW > wideH && wideW % 2 == 0 && wideH % 2 == 0, $"Widescreen grid must be even and landscape, got {wideW}x{wideH}");
            Assert(Math.Abs(wideW * wideH - 12000) <= 2200, $"Widescreen cell area drifted too far: {wideW * wideH}");
            Assert(hdW > hdH && Math.Abs((float)hdW / hdH - 1.9f) < 0.15f, $"16:9 grid aspect mismatch: {hdW}x{hdH}");
            Assert(portH > portW && portW % 2 == 0 && portH % 2 == 0, $"Portrait grid must be even and taller than wide, got {portW}x{portH}");
            Assert(Math.Abs(portW * portH - 12000) <= 2200, $"Portrait cell area drifted too far: {portW * portH}");

            // On Title, SetPreferredBoardSize resizes immediately
            var sim = new GameSimulation(new GameConfig(), seed: 123);
            Assert(sim.Phase == SimPhase.Title, "New simulation must start in Title phase");
            bool resizedNow = sim.SetPreferredBoardSize(wideW, wideH);
            Assert(resizedNow && sim.Board.Width == wideW && sim.Board.Height == wideH,
                $"Expected immediate Title resize to {wideW}x{wideH}, got {sim.Board.Width}x{sim.Board.Height}");

            // Verify cutting & flood-fill work accurately on the widescreen board
            sim.StartNewRun();
            sim.Bosses.RemoveRange(1, sim.Bosses.Count - 1);
            sim.Boss.Position = new Vec2(wideW * 0.78f, wideH * 0.5f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();
            sim.Hazards.Clear();
            for (int step = 0; step < 120 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            Assert(sim.Board.ClearedPercent > 40f && sim.Board.ClearedPercent < 60f,
                $"Expected ~50% center slice on widescreen board {wideW}x{wideH}, got {sim.Board.ClearedPercent:0.1}%");

            // During Playing, resizing must defer until NextStage()
            bool deferred = sim.SetPreferredBoardSize(portW, portH);
            Assert(!deferred && sim.Board.Width == wideW && sim.Board.Height == wideH,
                "Preferred size change during Playing must not disrupt active board");

            sim.NextStage();
            Assert(sim.Board.Width == portW && sim.Board.Height == portH,
                $"NextStage must apply deferred portrait size {portW}x{portH}, got {sim.Board.Width}x{sim.Board.Height}");

            // Verify cutting & flood-fill work accurately on the portrait board
            sim.Bosses.RemoveRange(1, sim.Bosses.Count - 1);
            sim.Boss.Position = new Vec2(portW * 0.78f, portH * 0.5f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();
            sim.Hazards.Clear();
            for (int step = 0; step < 240 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            Assert(sim.Board.ClearedPercent > 40f && sim.Board.ClearedPercent < 60f,
                $"Expected ~50% center slice on portrait board {portW}x{portH}, got {sim.Board.ClearedPercent:0.1}%");
        }

        private static void TestSafePerimeterUntilStageFive()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 36, GridHeight = 36 }, seed: 301);
            sim.StartNewRun();

            for (int stg = 1; stg <= 4; stg++)
            {
                sim.SetupStage(stg, resetRun: false);
                Assert(sim.IsPerimeterSafe, $"Stage {stg} must have safe perimeter");
                Assert(sim.Phages.Count == 0, $"Stage {stg} must spawn 0 Wall Phages, got {sim.Phages.Count}");
            }

            // Stay on Stage 4 edge with a projectile aimed directly at player
            sim.SetupStage(4, resetRun: false);
            sim.Bosses.RemoveRange(1, sim.Bosses.Count - 1);
            sim.Boss.Position = new Vec2(18f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Hazards.Clear();
            sim.Tripwires.Clear();
            for (int i = 0; i < 60; i++)
                sim.Update(0.04f, new InputSnapshot());
            Assert(sim.Player.Shield >= 99.9f, $"Safe edge must prevent passive shield drain, got {sim.Player.Shield}");

            sim.Projectiles.Add(new VirusProjectile
            {
                Position = sim.Player.VisualPos,
                Velocity = new Vec2(0f, 0f),
                Radius = 1.0f,
                FromBoss = false
            });
            sim.Update(0.02f, new InputSnapshot());
            Assert(sim.Projectiles.Count == 0 && sim.Player.Shield >= 99.9f && sim.Lives == 5,
                "Projectile hitting player on safe edge must be deflected harmlessly");

            // Stage 5 enables Wall Phages & shield drain
            sim.SetupStage(5, resetRun: false);
            Assert(!sim.IsPerimeterSafe, "Stage 5 must disable safe perimeter");
            Assert(sim.Phages.Count >= 2, $"Stage 5 must spawn Wall Phages, got {sim.Phages.Count}");
            float startShield = sim.Player.Shield;
            for (int i = 0; i < 30; i++)
                sim.Update(0.04f, new InputSnapshot());
            Assert(sim.Player.Shield < startShield, "Stage 5 edge must drain shield normally");
        }

        private static void TestSelfTrapPreventionAndCutUndo()
        {
            var board = new BoardGrid(20, 20);
            // Build a trail box with a single entrance at (6, 9)
            for (int x = 6; x <= 12; x++) { board.SetRaw(x, 8, CellState.Trail); board.SetRaw(x, 14, CellState.Trail); }
            for (int y = 8; y <= 14; y++) board.SetRaw(12, y, CellState.Trail);
            for (int y = 9; y <= 14; y++) board.SetRaw(6, y, CellState.Trail);

            var current = new GridPoint(6, 9);
            Assert(!board.CanReachSafeAfterStepping(current, new GridPoint(7, 9)),
                "Stepping into a closed trail pocket must be blocked");
            Assert(board.CanReachSafeAfterStepping(current, new GridPoint(5, 9)),
                "Stepping back out toward the safe outer perimeter must be allowed");

            // Test CancelCutPressed undo in GameSimulation
            var sim = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 }, seed: 302);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(24f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Hazards.Clear();

            GridPoint launchOrigin = sim.Player.GridPos;
            for (int i = 0; i < 12; i++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
            Assert(sim.Player.IsCutting && sim.Player.TrailCells.Count > 2, "Player should have an active cut trail");
            GridPoint sampleTrail = sim.Player.TrailCells[1];
            int livesBefore = sim.Lives;

            sim.Update(0.02f, new InputSnapshot { CancelCutPressed = true });
            Assert(!sim.Player.IsCutting, "CancelCutPressed must exit cutting mode");
            Assert(sim.Player.TrailCells.Count == 0, "CancelCutPressed must clear trail cells");
            Assert(sim.Player.GridPos == launchOrigin, $"CancelCutPressed must return player to {launchOrigin}, got {sim.Player.GridPos}");
            Assert(sim.Board.Get(sampleTrail) == CellState.Infected, "Undone trail cells must revert to Infected");
            Assert(sim.Lives == livesBefore, "Undoing a cut must not cost a life");
            Assert(!sim.Fuse.Active, "Undoing a cut must extinguish any Viral Fuse");
        }

        private static void TestFiveLivesAndVitalCellRenewal()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 }, seed: 303);
            sim.StartNewRun();
            Assert(sim.Lives == 5, $"New run should start with 5 lives, got {sim.Lives}");

            sim.Boss.Position = new Vec2(25f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Hazards.Clear();
            for (int i = 0; i < 50; i++)
                sim.Update(0.04f, new InputSnapshot());
            for (int i = 0; i < 10; i++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
            var killer = sim.SpawnVirus(VirusKind.PhageHunter, sim.Player.VisualPos);
            killer.Velocity = new Vec2(0f, 0f);
            sim.Update(0.02f, new InputSnapshot());
            for (int i = 0; i < 35; i++)
                sim.Update(0.04f, new InputSnapshot());
            Assert(sim.Lives == 4, $"Expected 4 lives after 1 hit, got {sim.Lives}");

            // Damaged player at 4 HP does NOT get a free automatic VitalCell on next stage (only emergency 1 HP!)
            sim.SetupStage(2, resetRun: false);
            Assert(sim.Lives == 4, $"Health must stay at 4 across stage transition, got {sim.Lives}");
            Assert(!sim.BioNodes.Exists(n => n.Type == BioNodeType.VitalCell), "4 HP player must not receive a free stage-start VitalCell");

            // Enclose a VitalCell to renew from 4 -> 5 lives
            sim.Boss.Position = new Vec2(24f, 15f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Hazards.Clear();
            sim.BioNodes.Clear();
            sim.BioNodes.Add(new BioNodeEntity { Type = BioNodeType.VitalCell, Cell = new GridPoint(5, 15), Position = new Vec2(5.5f, 15.5f) });
            for (int step = 0; step < 120 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            Assert(sim.Lives == 5, $"Enclosing VitalCell should restore lives from 4 to 5, got {sim.Lives}");

            // Enclosing a VitalCell at max lives grants score & enzymes bonus
            sim.SetupStage(2, resetRun: false);
            sim.Boss.Position = new Vec2(24f, 15f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Hazards.Clear();
            sim.BioNodes.Clear();
            sim.BioNodes.Add(new BioNodeEntity { Type = BioNodeType.VitalCell, Cell = new GridPoint(5, 15), Position = new Vec2(5.5f, 15.5f) });
            int scoreBefore = sim.Score;
            int enzBefore = sim.Enzymes;
            for (int step = 0; step < 120 && sim.Board.ClearedPercent < 1f; step++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            Assert(sim.Lives == 5, "VitalCell at max lives must stay capped at 5");
            Assert(sim.Score >= scoreBefore + 1000 && sim.Enzymes >= enzBefore + 10, "VitalCell at max lives must award bonus score & enzymes");
        }

        private static void TestGradualDifficultyCurve()
        {
            var s1 = StageDirector.BuildBlueprint(1);
            var s2 = StageDirector.BuildBlueprint(2);
            var s3 = StageDirector.BuildBlueprint(3);
            var s4 = StageDirector.BuildBlueprint(4);
            var s5 = StageDirector.BuildBlueprint(5);
            var s6 = StageDirector.BuildBlueprint(6);

            int s1Viruses = s1.Mites + s1.Hunters + s1.Spitters + s1.Mitosis + s1.Creepers;
            Assert(s1.BossRoster.Count == 1, $"Stage 1 must have 1 boss, got {s1.BossRoster.Count}");
            Assert(s1Viruses <= 3, $"Stage 1 must start gentle (<=3 viruses), got {s1Viruses}");
            Assert(s1.EliteCount == 0 && s1.PhageCount == 0, "Stage 1 must have 0 elites and 0 phages");
            Assert(s1.DifficultyScale < 0.80f, $"Stage 1 DifficultyScale must be <0.80, got {s1.DifficultyScale}");

            Assert(s1.DifficultyScale < s2.DifficultyScale &&
                   s2.DifficultyScale < s3.DifficultyScale &&
                   s3.DifficultyScale < s4.DifficultyScale &&
                   s4.DifficultyScale < s5.DifficultyScale &&
                   s5.DifficultyScale < s6.DifficultyScale,
                "DifficultyScale must strictly increase from Stage 1 through Stage 6");

            Assert(s6.BossRoster.Count == 3 && s6.PhageCount >= 3 && s6.EliteCount >= 3,
                "Stage 6 climax must retain 3 bosses, >=3 phages, and >=3 elites");
        }

        private static void TestHealthPersistsAcrossLevelsWithoutReset()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 }, seed: 401);
            sim.StartNewRun();
            Assert(sim.Lives == 5 && sim.RunMaxLives == 5, "New run must start at 5/5 HP");

            // Take 2 hits -> drop to 3 HP
            for (int hit = 0; hit < 2; hit++)
            {
                sim.Boss.Position = new Vec2(25f, 6f);
                sim.Boss.Velocity = new Vec2(0f, 0f);
                sim.Phages.Clear();
                sim.Viruses.Clear();
                for (int i = 0; i < 90 && sim.Player.InvulnerableTimer > 0f; i++) sim.Update(0.03f, new InputSnapshot());
                for (int i = 0; i < 6; i++) sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
                var killer = sim.SpawnVirus(VirusKind.SporeMite, sim.Player.VisualPos);
                killer.Velocity = new Vec2(0f, 0f);
                sim.Update(0.02f, new InputSnapshot());
                for (int i = 0; i < 40 && sim.IsInHitFreeze; i++) sim.Update(0.04f, new InputSnapshot());
            }
            Assert(sim.Lives == 3, $"Expected 3 HP after 2 hits, got {sim.Lives}");

            // Advance through NextStage, MutationDraft, and Session Restore -> HP MUST stay 3!
            sim.NextStage();
            Assert(sim.Lives == 3 && sim.StageNumber == 2, $"NextStage must keep 3 HP, got {sim.Lives}");
            sim.BeginMutationDraft();
            sim.PickMutation(0);
            Assert(sim.Lives == 3 && sim.StageNumber == 3, $"PickMutation must keep 3 HP, got {sim.Lives}");

            var snap = sim.ExportSession();
            var restored = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 });
            restored.RestoreSession(snap);
            Assert(restored.Lives == 3 && restored.RunMaxLives == 5, $"RestoreSession must keep 3/5 HP, got {restored.Lives}/{restored.RunMaxLives}");

            // Drop to 1 HP -> verify emergency VitalCell spawns on next stage
            sim.Boss.Position = new Vec2(25f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Hazards.Clear();
            for (int hit = 0; hit < 2; hit++)
            {
                sim.Viruses.Clear();
                sim.Phages.Clear();
                sim.Projectiles.Clear();
                for (int i = 0; i < 90 && sim.Player.InvulnerableTimer > 0f; i++) sim.Update(0.03f, new InputSnapshot());
                for (int i = 0; i < 6; i++) sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
                Assert(sim.Player.IsCutting, $"Expected cutting state on hit {hit}");
                var killer = sim.SpawnVirus(VirusKind.SporeMite, sim.Player.VisualPos);
                killer.Velocity = new Vec2(0f, 0f);
                sim.Update(0.02f, new InputSnapshot());
                if (sim.Player.IsFilamentShielded || !sim.IsInHitFreeze)
                {
                    sim.Update(0.02f, new InputSnapshot());
                }
                for (int i = 0; i < 40 && sim.IsInHitFreeze; i++) sim.Update(0.04f, new InputSnapshot());
            }
            Assert(sim.Lives == 1, $"Expected 1 HP, got {sim.Lives} (ActiveMut: {string.Join(",", sim.ActiveMutations)})");
            sim.NextStage();
            Assert(sim.BioNodes.Exists(n => n.Type == BioNodeType.VitalCell), "Critical 1 HP stage entry must spawn emergency VitalCell");
        }

        private static void TestNewMutationsAndApexSplices()
        {
            Assert(RoguelikeCatalog.MutationCount == 24, "Must have 24 Mutations");
            Assert(RoguelikeCatalog.ApexSpliceCount == 11, "Must have 11 Apex Splices");
            Assert(RoguelikeCatalog.MythicCoreCount == 4, "Must have 4 Mythic Cores");

            var sim = new GameSimulation(new GameConfig { GridWidth = 32, GridHeight = 32 }, seed: 402);
            sim.StartNewRun();
            sim.GrantMutationDirectly(MutationId.StemRepair);
            Assert(sim.GrantMutationDirectly(MutationId.MicroCauterize) == ApexSpliceId.ImmortalShell, "StemRepair + MicroCauterize must awaken ImmortalShell");
            sim.GrantMutationDirectly(MutationId.PhaseDash);
            Assert(sim.GrantMutationDirectly(MutationId.LaserMatrix) == ApexSpliceId.PrismOverdrive, "PhaseDash + LaserMatrix must awaken PrismOverdrive");
            sim.GrantMutationDirectly(MutationId.ChainLysis);
            Assert(sim.GrantMutationDirectly(MutationId.TurretAmplifier) == ApexSpliceId.CytokineStorm, "ChainLysis + TurretAmplifier must awaken CytokineStorm");

            // Test PhaseDash + PrismOverdrive firing 8 bolts on Clot Pulse (step into arena so downward bolts stay in bounds)
            sim.Boss.Position = new Vec2(26f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();
            for (int i = 0; i < 10; i++) sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
            sim.PlayerBolts.Clear();
            sim.Update(0.02f, new InputSnapshot { AbilityPressed = true });
            Assert(sim.IsPhaseDashing, "PhaseDash mutation must activate PhaseDashTimer on Clot Pulse");
            Assert(sim.PlayerBolts.Count >= 8, $"PrismOverdrive must fire 8-way bolt nova on Clot Pulse, got {sim.PlayerBolts.Count}");

            // Test BioDecoy drops on dive launch (step 1 idle frame after CancelCutToSafety so launch edge triggers)
            sim.GrantMutationDirectly(MutationId.BioDecoy);
            sim.Player.CancelCutToSafety(sim.Board);
            sim.Update(0.02f, new InputSnapshot());
            sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            Assert(sim.ActiveDecoy != null, "BioDecoy must deploy when launching a cut");
        }

        private static void TestNewVirusSpeciesBehaviors()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 34, GridHeight = 34 }, seed: 403);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(30f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();

            var coccus = sim.SpawnVirus(VirusKind.CarapaceCoccus, new Vec2(16f, 16f));
            var lancer = sim.SpawnVirus(VirusKind.PhaseLancer, new Vec2(18f, 10f));
            var brood = sim.SpawnVirus(VirusKind.BroodCarrier, new Vec2(22f, 20f));
            Assert(coccus.Hp == 2 && brood.Hp == 3, "CarapaceCoccus must have 2 HP and BroodCarrier 3 HP");

            // Trigger PhaseLancer warp telegraph and verify warp completes safely
            lancer.ActionTimer = 0.05f;
            Vec2 startLancerPos = lancer.Position;
            bool sawTelegraph = false;
            for (int i = 0; i < 40; i++)
            {
                sim.Update(0.04f, new InputSnapshot());
                if (lancer.TelegraphTimer > 0f) sawTelegraph = true;
            }
            Assert(sawTelegraph, "PhaseLancer must telegraph warp target before teleporting");
            Assert(Vec2.DistanceSquared(lancer.Position, startLancerPos) > 4f, "PhaseLancer must warp to a new position after telegraph");

            // Trigger BroodCarrier spawn
            brood.ActionTimer = 0.05f;
            int beforeCount = sim.Viruses.Count;
            for (int i = 0; i < 35; i++) sim.Update(0.04f, new InputSnapshot());
            Assert(sim.Viruses.Count > beforeCount, "BroodCarrier must spawn a SporeMite after telegraph");

            // Trigger CarapaceCoccus shock-ring telegraph while cutting
            sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            coccus.ActionTimer = 0.05f;
            coccus.Position = new Vec2(24f, 12f);
            coccus.Velocity = new Vec2(0f, 0f);
            bool sawRing = false;
            for (int i = 0; i < 35; i++)
            {
                sim.Update(0.04f, new InputSnapshot());
                if (coccus.ShockRingTimer > 0f) sawRing = true;
            }
            Assert(sawRing, "CarapaceCoccus must emit a Shock-Ring after telegraphing");
        }

        private static void TestHepaticAndRenalSectorsAndBosses()
        {
            // Stage 7: Hepatic Bio-Filter + BileTide + HepaticHydra
            var sim = new GameSimulation(new GameConfig { GridWidth = 34, GridHeight = 34 }, seed: 404);
            sim.StartNewRun();
            sim.SetupStage(7, resetRun: false);
            Assert(sim.ActiveBlueprint.Gimmick == OrganGimmick.BileTide, "Stage 7 must use BileTide gimmick");
            Assert(sim.Boss.Kind == OrganBossKind.HepaticHydra, "Stage 7 primary boss must be HepaticHydra");
            Assert(sim.Bosses.Count == 2, $"Stage 7 must spawn 2 bosses, got {sim.Bosses.Count}");
            Assert(sim.Hazards.Exists(h => h.Kind == StageHazardKind.BileVent), "Stage 7 must spawn BileVents");

            // Enclose a BileVent -> Fever + Enzymes bonus!
            sim.Bosses.RemoveRange(1, sim.Bosses.Count - 1);
            sim.Boss.Position = new Vec2(28f, 17f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Viruses.Clear();
            sim.Phages.Clear();
            sim.Hazards.Clear();
            sim.Hazards.Add(new StageHazardEntity { Kind = StageHazardKind.BileVent, Position = new Vec2(6f, 17f), Radius = 3.5f });
            for (int s = 0; s < 120 && sim.Hazards.Count > 0; s++)
                sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            Assert(sim.Hazards.Count == 0 && sim.IsFeverActive, "Enclosing BileVent must cap it and ignite Fever");

            // Stage 8: Renal Core + OsmoticZones + RenalColossus (3 bosses!)
            sim.SetupStage(8, resetRun: false);
            Assert(sim.ActiveBlueprint.Gimmick == OrganGimmick.OsmoticZones, "Stage 8 must use OsmoticZones gimmick");
            Assert(sim.Boss.Kind == OrganBossKind.RenalColossus, "Stage 8 primary boss must be RenalColossus");
            Assert(sim.Bosses.Count == 3, $"Stage 8 must spawn 3 bosses, got {sim.Bosses.Count}");
            Assert(sim.Hazards.Exists(h => h.Kind == StageHazardKind.PressureWell), "Stage 8 must spawn PressureWells");

            // Verify RenalColossus fires 4-way cross tripwires
            sim.Boss.SpecialCooldown = 0.05f;
            sim.Update(0.10f, new InputSnapshot());
            Assert(sim.Tripwires.Count >= 2, "RenalColossus must project cross tripwires");
        }

        private static void TestProgressiveEscalationAndCycle2Mutators()
        {
            float prev = 0f;
            for (int stg = 1; stg <= 8; stg++)
            {
                var bp = StageDirector.BuildBlueprint(stg);
                Assert(bp.DifficultyScale > prev, $"DifficultyScale must strictly climb on Stage {stg}");
                prev = bp.DifficultyScale;
            }
            var s9 = StageDirector.BuildBlueprint(9);
            var s16 = StageDirector.BuildBlueprint(16);
            var s24 = StageDirector.BuildBlueprint(24);
            Assert(s9.Cycle == 2 && s9.Mutator != StageMutator.None, "Stage 9 must enter Cycle 2 with a StageMutator");
            Assert(s16.DifficultyScale > s9.DifficultyScale && s24.DifficultyScale > s16.DifficultyScale,
                "Endless escalation must keep climbing continuously beyond Stage 9 (no early plateau)");
            Assert(s24.DifficultyScale <= 2.15f && s24.BossRoster.Count <= 4 && s24.PhageCount <= 6,
                "High-cycle difficulty must stay fairly bounded within render slot caps");
        }

        private static void TestAegisReactorMythicCore()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 }, seed: 405);
            sim.StartNewRun();
            sim.ActiveMythicCores.Add(MythicCoreId.AegisReactor);
            sim.SetupStage(2, resetRun: false);
            Assert(sim.Player.HasClotAegis, "AegisReactor must grant ClotAegis on stage start");
            Assert(sim.Turrets.Count >= 1, "AegisReactor must deploy an allied BioTurret on stage start");
        }

        private static void TestLeaderboardRankingSanitizationAndDaily()
        {
            var lb = new LeaderboardTable();
            lb.LoadFromData(null);
            Assert(lb.AllTime.Count == 5, $"Expected 5 seeded default entries, got {lb.AllTime.Count}");
            Assert(LeaderboardTable.SanitizeName("  bad!! pilot_99 extra ") == "BAD PILOT_99", "SanitizeName must strip invalid chars, uppercase & trim to 12 chars");
            Assert(LeaderboardTable.SanitizeName("   ") == "VECTOR", "SanitizeName must fall back to VECTOR");

            int rankTop = lb.Record("ace*1", 99999, 8, "VIII - RENAL", "VOLT-NEEDLE", 7, isDaily: true, utcNow: new DateTime(2026, 12, 20));
            Assert(rankTop == 0 && lb.AllTime[0].Name == "ACE1" && lb.AllTime[0].Score == 99999, "New top score must rank #1 in AllTime");
            Assert(lb.Daily.Count == 1 && lb.Daily[0].Name == "ACE1", "Daily run must also appear in Daily leaderboard");

            // Tie-break by higher Stage
            lb.Record("TIE-LOW", 50000, 3, "III - PULMONARY", "VECTOR-01", 2, isDaily: false);
            lb.Record("TIE-HIGH", 50000, 6, "VI - MARROW", "VECTOR-01", 4, isDaily: false);
            int idxHigh = lb.AllTime.FindIndex(e => e.Name == "TIE-HIGH");
            int idxLow = lb.AllTime.FindIndex(e => e.Name == "TIE-LOW");
            Assert(idxHigh >= 0 && idxLow == idxHigh + 1, "Equal scores must tie-break by higher Stage");

            // Cap to Top 10
            for (int i = 0; i < 12; i++)
                lb.Record($"BOT{i}", 1000 + i * 2500, 2, "II - VASCULAR", "VECTOR-01", 1, isDaily: false);
            Assert(lb.AllTime.Count == LeaderboardTable.MaxEntries, $"AllTime must cap at {LeaderboardTable.MaxEntries}");
            Assert(lb.QualifiesRank(0) == -1, "Zero score must never qualify for leaderboard");
        }

        private static void TestBetweenLevelCheckpointSaveAndRestore()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 }, seed: 505);
            sim.StartNewRun();

            // Simulate losing 2 HP (5 -> 3) and clearing Stage 1 into MutationDraft
            sim.Boss.Position = new Vec2(25f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            for (int hit = 0; hit < 2; hit++)
            {
                sim.Viruses.Clear();
                sim.Phages.Clear();
                for (int i = 0; i < 90 && sim.Player.InvulnerableTimer > 0f; i++) sim.Update(0.03f, new InputSnapshot());
                for (int i = 0; i < 6; i++) sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
                var killer = sim.SpawnVirus(VirusKind.SporeMite, sim.Player.VisualPos);
                killer.Velocity = new Vec2(0f, 0f);
                sim.Update(0.02f, new InputSnapshot());
                for (int i = 0; i < 40 && sim.IsInHitFreeze; i++) sim.Update(0.04f, new InputSnapshot());
            }
            Assert(sim.Lives == 3, $"Expected 3 HP before checkpoint, got {sim.Lives}");

            sim.BeginMutationDraft();
            var draftSnap = sim.ExportSession();
            Assert(draftSnap.PendingDraft, "Draft checkpoint must mark PendingDraft=true");
            Assert(draftSnap.ClearedStages == 1 && !string.IsNullOrEmpty(draftSnap.SavedAtUtc), "Draft checkpoint must record ClearedStages=1 and SavedAtUtc");
            Assert(draftSnap.Lives == 3 && draftSnap.RunMaxLives == 5, "Draft checkpoint must store exact 3/5 HP");

            var restoredDraft = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 });
            restoredDraft.RestoreSession(draftSnap);
            Assert(restoredDraft.Phase == SimPhase.MutationDraft && restoredDraft.Lives == 3 && restoredDraft.RunMaxLives == 5,
                "Restoring draft checkpoint must re-open MutationDraft with exact 3/5 HP");

            // Pick a mutation -> enters Stage 2 Playing -> save start-of-stage checkpoint
            restoredDraft.PickMutation(0);
            Assert(restoredDraft.Phase == SimPhase.Playing && restoredDraft.StageNumber == 2 && restoredDraft.Lives == 3,
                "Picking mutation must advance to Stage 2 Playing keeping 3 HP");

            var stage2Snap = restoredDraft.ExportSession();
            Assert(!stage2Snap.PendingDraft && stage2Snap.StageNumber == 2 && stage2Snap.ClearedStages == 1,
                "Stage 2 start checkpoint must mark PendingDraft=false, StageNumber=2, ClearedStages=1");

            var restoredStage2 = new GameSimulation(new GameConfig { GridWidth = 30, GridHeight = 30 });
            restoredStage2.RestoreSession(stage2Snap);
            Assert(restoredStage2.Phase == SimPhase.Playing && restoredStage2.StageNumber == 2 && restoredStage2.Lives == 3,
                "Restoring Stage 2 checkpoint must enter Stage 2 Playing with exact 3 HP");
            Assert(restoredStage2.ActiveMutations.Count == restoredDraft.ActiveMutations.Count,
                "Restoring Stage 2 checkpoint must preserve drafted mutations");
        }

        private static void TestLeaderboardSerializationRoundTrip()
        {
            var raw = new LeaderboardData
            {
                AllTime = new List<LeaderboardEntry>
                {
                    new LeaderboardEntry { Name = "  <bad>  ", Score = -50, Stage = 1 },
                    new LeaderboardEntry { Name = "hero-1", Score = int.MaxValue, Stage = 1000, Chassis = "VOLT-NEEDLE", Mutations = 150 },
                    new LeaderboardEntry { Name = "second", Score = 12345, Stage = 3, Chassis = "VECTOR-01", Mutations = 2 }
                }
            };
            string json = System.Text.Json.JsonSerializer.Serialize(raw);
            var parsed = System.Text.Json.JsonSerializer.Deserialize<LeaderboardData>(json);
            var lb = new LeaderboardTable();
            lb.LoadFromData(parsed);

            Assert(lb.AllTime.Count == 2, $"Negative score entry must be dropped, got {lb.AllTime.Count}");
            Assert(lb.AllTime[0].Name == "HERO-1" && lb.AllTime[0].Score == LeaderboardTable.MaxScoreValue && lb.AllTime[0].Stage == 999 && lb.AllTime[0].Mutations == 99,
                "Corrupt/oversized leaderboard values must be safely clamped and sanitized");
            Assert(lb.AllTime[1].Name == "SECOND" && lb.AllTime[1].Score == 12345,
                "Valid leaderboard entries must round-trip intact");
        }

        private static void TestTrailChaseEscapeCompletesCut()
        {
            var cfg = new GameConfig { GridWidth = 36, GridHeight = 36 };
            var sim = new GameSimulation(cfg, seed: 808);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(28f, 10f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();
            sim.Hazards.Clear();

            // Wait out spawn invulnerability, move near top-left edge, cut right, and touch trail origin!
            for (int i = 0; i < 50 && sim.Player.InvulnerableTimer > 0f; i++)
                sim.Update(0.04f, new InputSnapshot());
            for (int i = 0; i < 30 && sim.Player.GridPos.X > 6; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Left });
            // Cut upward 24 cells (leaving ~11 cells to top edge at y=0)
            for (int i = 0; i < 30 && sim.Player.GridPos.Y > 11; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            Assert(sim.Player.IsCutting && sim.Player.TrailCells.Count >= 16, "Expected a long active cut trail");

            // Enemy touches near the bottom of the trail (far behind the player) -> starts Red Trail-Chase!
            var touchCell = sim.Player.TrailCells[3];
            var mite = sim.SpawnVirus(VirusKind.SporeMite, new Vec2(touchCell.X + 0.5f, touchCell.Y + 0.5f));
            mite.Velocity = new Vec2(0f, 0f);
            sim.Update(0.02f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });

            Assert(sim.TrailChase.Active && !sim.IsInHitFreeze, "Enemy touching trail behind player must start Red Trail-Chase without instant hit");

            // Sprint upward with Overdrive to the safe top edge BEFORE the red chase catches up!
            bool sawNarrowEscape = false;
            for (int i = 0; i < 40 && sim.Player.IsCutting; i++)
            {
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
                foreach (var ev in sim.FrameEvents)
                    if (ev.Kind == "narrow_escape") sawNarrowEscape = true;
            }

            Assert(!sim.Player.IsCutting && sim.Board.ClearedPercent > 0f, "Player reaching safety before red chase must complete the cut");
            Assert(sim.Lives == 5, $"Escaping Red Trail-Chase must keep 5 lives, got {sim.Lives}");
            Assert(!sim.TrailChase.Active, "Red Trail-Chase must extinguish when cut completes");
            Assert(sawNarrowEscape, "Escaping Red Trail-Chase must emit narrow_escape bonus event");
        }

        private static void TestTrailChaseDirectBodyHitClotAndNoCancel()
        {
            var cfg = new GameConfig { GridWidth = 32, GridHeight = 32, HitFreezeDurationSec = 0.25f };
            var sim = new GameSimulation(cfg, seed: 909);
            sim.StartNewRun();
            sim.Boss.Position = new Vec2(26f, 6f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            sim.Phages.Clear();
            sim.Viruses.Clear();
            sim.Hazards.Clear();

            for (int i = 0; i < 50 && sim.Player.InvulnerableTimer > 0f; i++)
                sim.Update(0.04f, new InputSnapshot());
            for (int i = 0; i < 16; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            Assert(sim.Player.IsCutting && sim.Player.TrailCells.Count >= 6, "Expected active trail for Clot Shield test");

            var mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            var hunter = sim.SpawnVirus(VirusKind.PhageHunter, new Vec2(mid.X + 0.5f, mid.Y + 0.5f));
            hunter.Velocity = new Vec2(0f, 0f);

            // 1) 1-charge ClotAegis absorbs trail touch once without starting Red Trail-Chase or HitFreeze
            sim.Player.GrantClotAegis();
            Assert(sim.Player.HasClotAegis && sim.Player.IsFilamentShielded, "ClotAegis must be active");
            sim.Update(0.02f, new InputSnapshot());
            Assert(!sim.TrailChase.Active && !sim.IsInHitFreeze && !sim.Player.HasClotAegis,
                "ClotAegis must absorb trail touch once and extinguish without starting Red Trail-Chase");

            // 2) Wait out brief ClotAegis invulnerability on perimeter (fresh cut so ViralFuse never stalls)
            sim.Player.CancelCutToSafety(sim.Board);
            sim.Viruses.Clear();
            for (int i = 0; i < 35 && sim.Player.InvulnerableTimer > 0f; i++)
                sim.Update(0.03f, new InputSnapshot());
            for (int i = 0; i < 16; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });

            // 3) Unshielded trail touch starts Red Chase, and CancelCutPressed MUST be blocked
            mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            hunter = sim.SpawnVirus(VirusKind.PhageHunter, new Vec2(mid.X + 0.5f, mid.Y + 0.5f));
            hunter.Velocity = new Vec2(0f, 0f);
            sim.Update(0.02f, new InputSnapshot());
            Assert(sim.TrailChase.Active, "Unshielded trail touch must ignite Red Trail-Chase");
            sim.Update(0.02f, new InputSnapshot { CancelCutPressed = true });
            Assert(sim.Player.IsCutting && sim.TrailChase.Active,
                "CancelCutPressed must be blocked while Red Trail-Chase is active");

            // 4) Direct hit on Player.VisualPos triggers immediate HitFreeze (no waiting for chase)
            hunter.Position = sim.Player.VisualPos;
            sim.Update(0.02f, new InputSnapshot());
            Assert(sim.IsInHitFreeze && !sim.TrailChase.Active,
                "Direct contact with player body must trigger immediate HitFreeze and clear TrailChase");
        }

        private static void TestTouchSteerFilterDesensitized()
        {
            var filter = new TouchSteerFilter();
            filter.BeginTouch(new Vec2(200f, 200f), viewportMinDim: 680f);

            // Tiny jitters & sub-46px movements must NOT activate steering
            Assert(!filter.UpdateDrag(new Vec2(201.5f, 200f), out _), "Sub-2.5px digitizer noise must be ignored");
            Assert(!filter.UpdateDrag(new Vec2(218f, 200f), out _), "18px jitter must stay inside initial deadzone");
            Assert(!filter.UpdateDrag(new Vec2(240f, 208f), out _), "40px slight shift must stay inside initial deadzone");
            Assert(filter.CurrentDir == CardinalDir.None, "Direction must remain None inside deadzone");

            // Ambiguous ~45-degree wobble right at threshold must NOT trigger twitchy axis guess
            Assert(!filter.UpdateDrag(new Vec2(236f, 236f), out _), "Ambiguous 45-degree wobble must be ignored");

            // Deliberate rightward swipe past deadzone (52px) activates cleanly
            Assert(filter.UpdateDrag(new Vec2(252f, 200f), out CardinalDir firstDir) && firstDir == CardinalDir.Right,
                $"Deliberate 52px right swipe must turn Right, got {firstDir}");

            // Natural curved thumb drift across 240px forward with 40px gentle vertical arc -> ZERO accidental turns!
            filter.Tick(0.25f);
            bool anyCurvedTurn = false;
            for (int i = 1; i <= 12; i++)
            {
                float x = 252f + i * 20f;
                float y = 200f + i * 3.3f;
                if (filter.UpdateDrag(new Vec2(x, y), out _))
                    anyCurvedTurn = true;
                filter.Tick(0.05f);
            }
            Assert(!anyCurvedTurn && filter.CurrentDir == CardinalDir.Right,
                $"Gentle curved thumb drift must NOT trigger accidental turn, got {filter.CurrentDir}");

            // Rapid 90-degree jump inside cooldown (0.06s < 0.16s) must be debounced
            filter.BeginTouch(new Vec2(200f, 200f), viewportMinDim: 680f);
            Assert(filter.UpdateDrag(new Vec2(254f, 200f), out _) && filter.CurrentDir == CardinalDir.Right, "Start Right");
            filter.Tick(0.06f);
            Assert(!filter.UpdateDrag(new Vec2(254f, 260f), out _), "Turn inside 160ms cooldown must be debounced");

            // After cooldown clears (another 0.12s = 0.18s total), deliberate downward swipe fires cleanly
            filter.Tick(0.12f);
            Assert(filter.UpdateDrag(new Vec2(254f, 264f), out CardinalDir turnDir) && turnDir == CardinalDir.Down,
                $"Deliberate downward swipe after cooldown must turn Down, got {turnDir}");
        }

        private static void TestSizeAwareEnemyCollision()
        {
            var cfg = new GameConfig { GridWidth = 40, GridHeight = 40 };
            var sim = new GameSimulation(cfg, seed: 707);
            sim.StartNewRun();
            sim.Phages.Clear();
            sim.Viruses.Clear();
            sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(30f, 10f);
            sim.Boss.Velocity = new Vec2(0f, 0f);

            for (int i = 0; i < 50 && sim.Player.InvulnerableTimer > 0f; i++)
                sim.Update(0.04f, new InputSnapshot());
            for (int i = 0; i < 20; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            Assert(sim.Player.IsCutting && sim.Player.TrailCells.Count >= 10, "Expected active trail");

            var mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            Vec2 midPos = new Vec2(mid.X + 0.5f, mid.Y + 0.5f);

            // 1) Large boss (CardiacApex, radius 4.8 -> collision ~5.66) stays clear at 8.5, hits at 5.0!
            sim.Boss.Position = midPos + new Vec2(8.5f, 0f);
            sim.Update(0.016f, new InputSnapshot());
            Assert(!sim.TrailChase.Active && !sim.IsInHitFreeze, "Boss 8.5 cells away must not touch trail");

            sim.Boss.Position = midPos + new Vec2(5.0f, 0f);
            sim.Update(0.016f, new InputSnapshot());
            Assert(sim.TrailChase.Active && sim.TrailChase.KillerName == "CARDIAC APEX",
                "Boss outer visible body (5.0 cells away) must ignite Red Trail-Chase");

            // 2) Size scaling: BroodCarrier (r=3.35, coll ~3.75) hits at 3.6 cells, smaller SporeMite (r=2.15, coll ~2.41) does NOT!
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(32f, 8f); sim.Boss.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 50 && sim.Player.InvulnerableTimer > 0f; i++)
                sim.Update(0.04f, new InputSnapshot());
            for (int i = 0; i < 20; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            midPos = new Vec2(mid.X + 0.5f, mid.Y + 0.5f);

            var mite = sim.SpawnVirus(VirusKind.SporeMite, midPos + new Vec2(3.6f, 0f));
            mite.Velocity = new Vec2(0f, 0f);
            sim.Update(0.016f, new InputSnapshot());
            Assert(!sim.TrailChase.Active, "Small SporeMite 3.6 cells away must NOT hit trail");

            sim.Viruses.Clear();
            var brood = sim.SpawnVirus(VirusKind.BroodCarrier, midPos + new Vec2(3.6f, 0f));
            brood.Velocity = new Vec2(0f, 0f);
            sim.Update(0.016f, new InputSnapshot());
            Assert(sim.TrailChase.Active && sim.TrailChase.KillerName == "BROOD CARRIER",
                "Larger BroodCarrier 3.6 cells away MUST hit trail using its full size");

            // 3) NecroCreeper trailing body segments collide even when the worm head is far from the trail!
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(32f, 8f); sim.Boss.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 50 && sim.Player.InvulnerableTimer > 0f; i++)
                sim.Update(0.04f, new InputSnapshot());
            for (int i = 0; i < 20; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            midPos = new Vec2(mid.X + 0.5f, mid.Y + 0.5f);

            var worm = sim.SpawnVirus(VirusKind.NecroCreeper, midPos + new Vec2(6.0f, 0f));
            worm.Velocity = new Vec2(0f, 0f);
            worm.BodySegments[0] = worm.Position;
            worm.BodySegments[1] = midPos + new Vec2(4.35f, 0f);
            worm.BodySegments[2] = midPos + new Vec2(2.70f, 0f);
            worm.BodySegments[3] = midPos + new Vec2(1.05f, 0f); // trailing segment reaching the trail!
            worm.BodySegments[4] = midPos + new Vec2(-0.60f, 0f);
            sim.Update(0.016f, new InputSnapshot());
            Assert(sim.TrailChase.Active && sim.TrailChase.KillerName == "NECRO WORM",
                "NecroCreeper trailing segment touching trail MUST ignite Red Trail-Chase");

            // 4) Circular wall bounce keeps boss from pushing deep into safe walls
            sim.Boss.Position = new Vec2(9.0f, 20f);
            sim.Boss.Velocity = new Vec2(-20f, 0f);
            for (int i = 0; i < 12; i++)
                sim.Update(0.016f, new InputSnapshot());
            Assert(sim.Boss.Velocity.X > 0f, "Boss moving left toward safe perimeter wall must bounce cleanly based on full body radius");
        }

        private static void TestNoGhostingDuringTelegraphStunCryoOrFreshDive()
        {
            var cfg = new GameConfig { GridWidth = 36, GridHeight = 36, HitFreezeDurationSec = 0.2f };

            // 1) Fresh dive immediately after StartNewRun clears spawn invulnerability -> instant collision!
            var sim = new GameSimulation(cfg, seed: 1001);
            sim.StartNewRun();
            sim.Phages.Clear();
            sim.Viruses.Clear();
            sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(28f, 10f);
            sim.Boss.Velocity = new Vec2(0f, 0f);
            Assert(sim.Player.InvulnerableTimer > 0f, "Expected spawn invulnerability on perimeter");
            var diveBlocker = sim.SpawnVirus(VirusKind.SporeMite, new Vec2(sim.Player.GridPos.X + 0.5f, sim.Player.GridPos.Y - 1.5f));
            diveBlocker.Velocity = new Vec2(0f, 0f);
            sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
            Assert(sim.IsInHitFreeze || sim.TrailChase.Active,
                $"Fresh dive into virus must NOT be ignored by spawn invulnerability (invuln={sim.Player.InvulnerableTimer}, cutting={sim.Player.IsCutting})");

            // 2) Telegraphing PhageHunter touching trail STILL ignites Red Trail-Chase!
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(28f, 8f); sim.Boss.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 18; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            var mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            var hunter = sim.SpawnVirus(VirusKind.PhageHunter, new Vec2(mid.X + 0.5f, mid.Y + 0.5f));
            hunter.Velocity = new Vec2(0f, 0f);
            hunter.TelegraphTimer = 0.6f;
            sim.Update(0.016f, new InputSnapshot());
            Assert(sim.TrailChase.Active && sim.TrailChase.KillerName == "T4 PHAGE HUNTER",
                "Telegraphing PhageHunter touching trail MUST ignite Red Trail-Chase (no ghosting)");

            // 3) Stunned boss touching trail STILL ignites Red Trail-Chase!
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(28f, 8f); sim.Boss.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 18; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            sim.Boss.Position = new Vec2(mid.X + 0.5f + 4.5f, mid.Y + 0.5f);
            sim.Boss.StunTimer = 2.0f;
            sim.Update(0.016f, new InputSnapshot());
            Assert(sim.TrailChase.Active && sim.TrailChase.KillerName == "CARDIAC APEX",
                "Stunned boss touching trail MUST ignite Red Trail-Chase (no ghosting)");

            // 4) Cryo-frozen virus touching player body STILL hits immediately!
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(28f, 8f); sim.Boss.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 10; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            sim.BioNodes.Add(new BioNodeEntity { Type = BioNodeType.CryoStasis, Cell = new GridPoint(5, 5), Position = new Vec2(5.5f, 5.5f) });
            var frozenField = typeof(GameSimulation).GetProperty("CryoStasisTimer")!;
            frozenField.SetValue(sim, 2.0f);
            var iceMite = sim.SpawnVirus(VirusKind.SporeMite, sim.Player.VisualPos);
            iceMite.Velocity = new Vec2(0f, 0f);
            sim.Update(0.016f, new InputSnapshot());
            Assert(sim.IsInHitFreeze, "Cryo-frozen virus overlapping player body MUST trigger HitFreeze (no ghosting)");

            // 5) Same-frame wall tunneling check: stepping through a virus straight into safe wall triggers collision!
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(28f, 8f); sim.Boss.Velocity = new Vec2(0f, 0f);
            // Move left near bottom-left corner, step up 1 cell into infected (x=1, y=34), then cut left straight into safe wall (x=0)!
            for (int i = 0; i < 60 && sim.Player.GridPos.X > 2; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Left });
            sim.Update(0.03f, new InputSnapshot { MoveDir = CardinalDir.Up });
            Assert(sim.Player.IsCutting && sim.Player.GridPos.X == 2, "Player should be cutting at x=2");
            var wallGuard = sim.SpawnVirus(VirusKind.SporeMite, new Vec2(1.5f, sim.Player.GridPos.Y + 0.5f));
            wallGuard.Velocity = new Vec2(0f, 0f);
            sim.Update(0.05f, new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true });
            Assert(sim.IsInHitFreeze, "Cutting straight through a virus into a safe wall must NOT tunnel past the virus");
        }

        private static void TestNewV011VirusSpeciesBehaviors()
        {
            var cfg = new GameConfig { GridWidth = 48, GridHeight = 40 };
            var sim = new GameSimulation(cfg, seed: 1101);
            sim.StartNewRun();
            sim.Phages.Clear();
            sim.Viruses.Clear();
            sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(38f, 10f);
            sim.Boss.Velocity = new Vec2(0f, 0f);

            // 1) LeechDrainer siphons player shield while cutting within 20 cells
            var leech = sim.SpawnVirus(VirusKind.LeechDrainer, new Vec2(24f, 30f));
            leech.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 6; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            sim.Update(0.02f, new InputSnapshot());
            Assert(leech.IsSiphoning, "LeechDrainer within 20 cells of cutting player must siphon");

            // 2) VortexMaw enters GravityPulseTimer after telegraph
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(38f, 10f); sim.Boss.Velocity = new Vec2(0f, 0f);
            var maw = sim.SpawnVirus(VirusKind.VortexMaw, new Vec2(20f, 20f));
            maw.ActionTimer = 0.05f;
            bool sawPulse = false;
            for (int i = 0; i < 40; i++)
            {
                sim.Update(0.04f, new InputSnapshot());
                if (maw.GravityPulseTimer > 0f) { sawPulse = true; break; }
            }
            Assert(sawPulse, "VortexMaw must activate GravityPulseTimer after telegraph");

            // 3) TrailStalker ignites faster 1.22x Red Trail-Chase than baseline SporeMite
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(38f, 10f); sim.Boss.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 16; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
            var mid = sim.Player.TrailCells[sim.Player.TrailCells.Count / 2];
            var stalker = sim.SpawnVirus(VirusKind.TrailStalker, new Vec2(mid.X + 0.5f, mid.Y + 0.5f));
            stalker.Velocity = new Vec2(0f, 0f);
            sim.Update(0.016f, new InputSnapshot());
            Assert(sim.TrailChase.Active && sim.TrailChase.KillerName == "SCARAB SLICER",
                $"TrailStalker must ignite Red Trail-Chase naming SCARAB SLICER, got {sim.TrailChase.KillerName}");
            float stalkerChaseSpeed = sim.TrailChase.SpeedCellsPerSec;
            float baseStage1Speed = sim.Config.CutSpeedCellsPerSec * 1.22f;
            Assert(stalkerChaseSpeed > baseStage1Speed * 1.15f,
                $"TrailStalker chase speed ({stalkerChaseSpeed:F1}) must exceed baseline ({baseStage1Speed:F1})");

            // 4) PrismWeaver telegraphs and spawns a live tripwire linking to a nearby virus
            sim.SetupStage(1, resetRun: true);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            sim.Boss.Position = new Vec2(38f, 10f); sim.Boss.Velocity = new Vec2(0f, 0f);
            var prism = sim.SpawnVirus(VirusKind.PrismWeaver, new Vec2(16f, 20f));
            prism.Velocity = new Vec2(0f, 0f);
            prism.ActionTimer = 0.05f;
            var partner = sim.SpawnVirus(VirusKind.SporeMite, new Vec2(28f, 20f));
            partner.Velocity = new Vec2(0f, 0f);
            for (int i = 0; i < 50 && sim.Tripwires.Count == 0; i++)
                sim.Update(0.04f, new InputSnapshot());
            Assert(sim.Tripwires.Count >= 1, "PrismWeaver must link nearby viruses with a live tripwire");
        }

        private static void TestMultiRankMutationsNewSplicesAndEndlessOverclock()
        {
            var sim = new GameSimulation(new GameConfig { GridWidth = 36, GridHeight = 36 }, seed: 1102);
            sim.StartNewRun();

            // Verify all 4 new Apex Splices awaken from their mutation pairs!
            Assert(sim.GrantMutationDirectly(MutationId.BioDecoy) == null &&
                   sim.GrantMutationDirectly(MutationId.BackfireFuse) == ApexSpliceId.PhantomCauterize,
                "BioDecoy + BackfireFuse must awaken PhantomCauterize");
            Assert(sim.GrantMutationDirectly(MutationId.BioMagnet) == null &&
                   sim.GrantMutationDirectly(MutationId.NanoSwarm) == ApexSpliceId.SwarmSingularity,
                "BioMagnet + NanoSwarm must awaken SwarmSingularity");
            Assert(sim.GrantMutationDirectly(MutationId.ReaperEdge) == null &&
                   sim.GrantMutationDirectly(MutationId.ThermalSurge) == ApexSpliceId.SolarScalpel,
                "ReaperEdge + ThermalSurge must awaken SolarScalpel");
            Assert(sim.GrantMutationDirectly(MutationId.StaticWeb) == null &&
                   sim.GrantMutationDirectly(MutationId.AdaptivePlating) == ApexSpliceId.BastionCore,
                "StaticWeb + AdaptivePlating must awaken BastionCore");
            Assert(sim.RunMaxLives == 6, "AdaptivePlating must grant +1 Max HP");

            // Upgrade every single one of the 24 mutations to MAX RANK (Lv.3)
            for (int i = 0; i < RoguelikeCatalog.MutationCount; i++)
            {
                var id = (MutationId)i;
                while (sim.GetMutationRank(id) < RoguelikeCatalog.MaxMutationRank)
                    sim.GrantMutationDirectly(id);
            }

            // Even with all 24 mutations at Lv.3, BeginMutationDraft must NEVER run dry!
            sim.BeginMutationDraft();
            Assert(sim.Phase == SimPhase.MutationDraft && sim.PendingDraftOptions.Count == 3,
                "Draft must always provide 3 Endless Overclock Protocols once all mutations are maxed");
            Assert(sim.PendingDraftOptions[0].OverclockKind != OverclockProtocolKind.None,
                "Maxed draft cards must be Endless Overclock Protocols");

            int ocMaxHpBefore = sim.RunMaxLives;
            int velBefore = sim.OverclockVelocity;
            int arsBefore = sim.OverclockArsenal;
            int aegBefore = sim.OverclockAegis;
            sim.PickMutation(0);
            Assert(sim.RunMaxLives > ocMaxHpBefore || sim.OverclockVelocity > velBefore ||
                   sim.OverclockArsenal > arsBefore || sim.OverclockAegis > aegBefore,
                "Picking an Endless Overclock Protocol must apply a permanent stackable bonus");

            // Checkpoint save & restore must preserve MutationRanks and Overclock stacks!
            var snap = sim.ExportSession();
            var restored = new GameSimulation(new GameConfig { GridWidth = 36, GridHeight = 36 });
            restored.RestoreSession(snap);
            Assert(restored.GetMutationRank(MutationId.BackfireFuse) == 3, "RestoreSession must preserve Lv.3 mutation rank");
            Assert(restored.OverclockVelocity == sim.OverclockVelocity &&
                   restored.OverclockArsenal == sim.OverclockArsenal &&
                   restored.OverclockAegis == sim.OverclockAegis,
                "RestoreSession must preserve Endless Overclock stacks");
        }

        private static void TestEndlessEscalationDualMutatorsAndApexOverdrive()
        {
            var s13 = StageDirector.BuildBlueprint(13);
            Assert(s13.Mutator != StageMutator.None && s13.SecondaryMutator != StageMutator.None && s13.Mutator != s13.SecondaryMutator,
                $"Stage 13 must roll 2 distinct Dual Mutators, got {s13.Mutator} + {s13.SecondaryMutator}");

            var s22 = StageDirector.BuildBlueprint(22); // Cycle 3 Marrow Citadel (biome 5)
            Assert(s22.Cycle == 3 && s22.BossRoster.Count == 4,
                $"Stage 22 (Cycle 3 Marrow Citadel) must spawn 4 bosses, got {s22.BossRoster.Count}");
            Assert(s22.MidWaveCount == 2 && s22.ClearTargetPercent >= 82f,
                $"Stage 22 must have 2 mid-slide waves and >=82% clear target, got waves={s22.MidWaveCount}, target={s22.ClearTargetPercent}");

            // Trigger Apex Overdrive on Stage 8 at >=70% clearance
            var sim = new GameSimulation(new GameConfig { GridWidth = 80, GridHeight = 40 }, seed: 1103);
            sim.StartNewRun();
            sim.SetupStage(8, resetRun: false);
            sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear();
            for (int b = 0; b < sim.Bosses.Count; b++)
            {
                sim.Bosses[b].Position = new Vec2(72f, 12f + b * 8f);
                sim.Bosses[b].Velocity = new Vec2(0f, 0f);
            }
            for (int i = 0; i < 100 && sim.Player.GridPos.X < 58; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Right });
            for (int i = 0; i < 120 && sim.Board.ClearedPercent < 70f; i++)
                sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up, OverdriveHeld = true });
            sim.Update(0.02f, new InputSnapshot());
            Assert(sim.Board.ClearedPercent >= 70f && sim.IsApexOverdriveActive,
                $"Stage 8 >=70% clearance must trigger Apex Overdrive (cleared={sim.Board.ClearedPercent:0.1}%, active={sim.IsApexOverdriveActive})");
        }

        private static void TestBioNodeIconEventValues()
        {
            foreach (BioNodeType type in Enum.GetValues(typeof(BioNodeType)))
            {
                var sim = new GameSimulation(new GameConfig { GridWidth = 40, GridHeight = 40 }, seed: 1201 + (int)type);
                sim.StartNewRun();
                sim.Phages.Clear(); sim.Viruses.Clear(); sim.Hazards.Clear(); sim.BioNodes.Clear();
                sim.Boss.Position = new Vec2(32f, 20f);
                sim.Boss.Velocity = new Vec2(0f, 0f);
                sim.BioNodes.Add(new BioNodeEntity
                {
                    Type = type,
                    Cell = new GridPoint(6, 12),
                    Position = new Vec2(6.5f, 12.5f)
                });
                // Slice a clean left-side rectangle from the left perimeter (X=0) enclosing (6, 12)
                for (int i = 0; i < 80 && sim.Player.GridPos.X > 0; i++)
                    sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Left });
                for (int i = 0; i < 80 && sim.Player.GridPos.Y > 8; i++)
                    sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Up });
                for (int i = 0; i < 80 && sim.Player.GridPos.X < 14; i++)
                    sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Right, OverdriveHeld = true });
                for (int i = 0; i < 80 && sim.Player.GridPos.Y < 20; i++)
                    sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Down, OverdriveHeld = true });
                string expectedKind = type == BioNodeType.LysosomeBomb
                    ? "lysosome_bomb"
                    : type == BioNodeType.VitalCell
                        ? "life_up"
                        : "bionode_pickup";
                SimEvent? matched = null;
                for (int i = 0; i < 80 && sim.Player.IsCutting; i++)
                {
                    sim.Update(0.025f, new InputSnapshot { MoveDir = CardinalDir.Left, OverdriveHeld = true });
                    foreach (var ev in sim.FrameEvents)
                    {
                        if (ev.Kind == expectedKind)
                            matched = ev;
                    }
                }
                Assert(sim.BioNodes.Count == 0, $"Expected BioNode {type} to be captured by cut (remaining={sim.BioNodes.Count})");
                Assert(matched != null && (int)matched.Value == (int)type + 1,
                    $"Expected event {expectedKind} with Value={(int)type + 1}, got {matched?.Kind} / {matched?.Value}");
            }
        }
    }
}
