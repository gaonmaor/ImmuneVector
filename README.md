# Immune Vector `v0.12.0` — *Bioluminescent Roguelike Microscopic Volfied*

By **Wonky Wolf Games** — built in **Godot 4.7.2 (.NET 8 / C#)** for **PC, Controller/Handheld, and Phone Touch**.

Pilot a precision **Nanobot Scalpel** across 8 living dark-field microscope slides, carving infected organs back to life while managing persistent run health, outrunning the blazing **red trail-chase line**, reading instant glowing **Nano Banana bonus icons**, drafting from 24 multi-rank Mutations & 11 Apex Splices (+ infinite Overclocks!), climbing the persistent **Hall of Vectors Leaderboard**, and auto-saving checkpoints between every level.

---

## Key Features (`v0.12.0` — Visual Bonus Icons & Mobile Clarity Update)

- **8 Hand-Painted Nano Banana Bioluminescent Bonus Icons:** Replaced tiny hard-to-read in-game text across the board, floating pickup callouts, top HUD chips, active buff bar, touch **BOOST** / **CLOT** pills, and Field Guide with crisp glowing transparent icons: **Heart** (`+1 Life` / HP), **Ice Crystal** (`Cryo-Stasis`), **Lightning Bolt** (`Hyper-Scalpel` / Boost), **Emerald Shield** (`Clot-Aegis` / Shield / Clot Pulse), **Plasma Crosshair** (`Antibody Laser`), **Bio-Bomb** (`Lysosome Purge`), **Micro-Turret** (`Bio-Turret`), and **Relic Crown** (`Mythic Bio-Core`)!
- **Mobile-First Glanceable HUD:** Larger high-contrast icons and crisp status values make every power-up, shield state, and active buff instantly readable on phone screens mid-run without squinting at small text.

## Previous Highlights (`v0.11.0` — Endless Evolution, 12 Virus Species & Zero-Plateau Escalation)

- **4 New Virus Species (12 Total, 22 Hand-Painted Sprites):** Added **Siphon Leech** (`LeechDrainer` — siphons shield & boosts red chase), **Gravity Maw** (`VortexMaw` — pulls viruses/bolts then fires radial bursts), **Scarab Slicer** (`TrailStalker` — steers into active trail for supercharged `1.22×` red chase), and **Mirror Prism** (`PrismWeaver` — links nearby viruses with live laser tripwires)!
- **24 Mutations (Lv.1–Lv.3 Ranks), 11 Apex Splices & Infinite Endless Overclocks:** Added 6 new mutations (*Backfire Fuse*, *Nano Swarm*, *Thermal Surge*, *Adaptive Plating*, *Pulse Nova*, *Bounty Genome*), 4 new Apex Splices (*Phantom Cauterize*, *Swarm Singularity*, *Solar Scalpel*, *Bastion Core*), multi-rank `LV.2` / `LV.3` upgrades (72 total mutation picks!), and infinite stackable **Endless Overclock Protocols** (*Velocity*, *Vitality*, *Arsenal*, *Aegis*) so the post-level draft NEVER runs out!
- **Zero-Plateau Endless Escalation:** Continuous logarithmic difficulty climb beyond Stage 8 (up to `2.15×`), **9 Stage Mutators** with **Dual Mutators** from Stage 13+, **4-boss Cycle 3+ climaxes**, dual mid-slide reinforcement waves, scaling clear targets (`80% → 86%`), and **`APEX OVERDRIVE`** at `70%` clearance on Stage 8+!
- **Solid, Always-On Sprite-Matched Collisions:** Eliminated telegraph/stun/Cryo-Stasis intangibility, ended perimeter spawn invulnerability the instant you launch a cut, blocked same-frame cut-completion tunneling through enemies, and calibrated per-species hitboxes & circular wall bounces to exact painted sprite dimensions.

- **True Size-Aware Enemy Collisions:** Bosses, all 8 virus species (including golden-crowned Elites and articulated **Necro Worm** body segments!), projectiles, and Wall Phages now collide and bounce circularly using their true visible body sizes rather than tiny center points.
- **Classic Volfied Red Trail-Chase Line:** When an enemy, boss, projectile, tripwire, or shock-ring touches your active cut line (away from your Nanobot body), a blazing **red chase line** ignites from the touch point and races toward you! Outrun it to the safe perimeter (slam Boost/Overdrive!) to complete the cut and score **`NARROW ESCAPE! +500`** — or get caught and hit! Direct hits on your Nanobot body still register immediately, **Clot Shield** blocks the ignition cleanly, and **Cryo-Stasis** freezes the chase.
- **Calm, De-sensitized Direct Finger-Follow Touch (Zero Feedback Vectors):** Larger adaptive deadzone (`46px`), deliberate turn threshold (`52px`), stronger dominant-axis hysteresis (`1.45×` start / `1.70×` turn), curved-thumb drift re-centering, `2.5px` micro-noise filter, and `160ms` turn cooldown eliminate accidental jitters — with a completely clean screen (no fingertip vector overlays!). Tap/press the perimeter frame to auto-drive to that point!
- **Hall of Vectors Leaderboard (All-Time & Daily Outbreak Top 10):** Record your pilot callsign after every run on both **All-Time** and **Daily Outbreak** Top-10 boards, persisted across Desktop, Android, and WebAssembly (`localStorage` + `user://`!).
- **Automatic Between-Level Checkpoint Saves:** Every cleared stage and Mutation Lab pick automatically commits a checkpoint (`HP X/Y`, Score, Enzymes, Mutations, Splices, Mythic Cores, and timestamp). Click **SAVE & EXIT TO TITLE** on the Stage Clear modal or pause menu anytime, then resume right where you left off with **CONTINUE CHECKPOINT**!
- **Persistent Health Carry-Over:** Your HP (`HP X/5`) strictly persists from slide to slide — never freely reset to 5 after each level! Earn renewals through rare **Vital Cells** (`1` max per slide, or emergency at 1 HP), **Stem Repair** flawless clears, or the **Golden Symbiosis** Apex Splice.
- **24 Mutations (`Lv.1–Lv.3`), 11 Apex Splices, Infinite Overclocks & 4 Mythic Cores:** Draft 1 of 3 holographic prism-foil cards after every cleared slide (*Cryo-Wake*, *Micro-Cauterize*, *Witch-Time Graze*, *Stem Repair*, *Phase Dash*, *Chain Lysis*, *Bio-Decoy*, *Reaper Edge*, *Static Web*, *Backfire Fuse*, *Nano Swarm*, *Thermal Surge*, *Adaptive Plating*, *Pulse Nova*, *Bounty Genome*, etc.), pair complementary mutations to awaken 11 golden **Apex Splices**, stack infinite **Endless Overclock Protocols**, and enclose rare **Mythic Bio-Cores** (*Phoenix Membrane*, *Mirror Nanobot*, *Singularity Pulse*, *Aegis Reactor*).
- **8 Living Organ Sectors, Unique Gimmicks & Multi-Boss Rosters (1 to 3 Bosses!):** Every sector features its own procedural tissue shader, color palette, organ-themed particle weather, adaptive music tempo/pitch, and sleek **Sector Intro Banner** — escalating from single-boss openings into **2-boss duels**, tethered **Cytokine Twins**, **3-boss finales**, **Mid-Slide Reinforcement Waves** (Stage 6+), and **Cycle 2+ Stage Mutators** (Stage 9+). Isolate any smaller boss pocket during a slice to excise that boss for `+3,500` bonus and stun the survivors!
  - **I. Cardiac Chamber (`SYSTOLIC PULSE`):** Rhythmic heartbeat surges accelerate viruses — slice during the pulse for `+35%` score!
  - **II. Vascular Artery (`ARTERIAL CURRENT`):** Directional bloodstream currents drift spores and reverse every 9 seconds.
  - **III. Pulmonary Alveoli (`TOXIC MIASMA`):** Drifting green spore clouds drain shield on contact — enclose them to purify for jackpot Enzymes!
  - **IV. Neural Cortex (`SYNAPTIC RELAYS`):** Electric relay pylons fire arc tripwires — enclose them to hijack into permanent allied **Bio-Turrets**!
  - **V. Lymphatic Nexus (`MUTAGEN VORTEX`):** Central gravity vortex bends projectiles around **Volatile Cells** that detonate when enclosed.
  - **VI. Marrow Citadel (`MARROW CRYSTALS`):** 3-Boss showdown! Golden crystal formations upgrade even a small cut into permanent **Cauterized** armor!
  - **VII. Hepatic Bio-Filter (`BILE TIDE`):** Sweeping acid lanes & **Bile Vents** led by the **Hepatic Hydra** (5-bolt acid fan).
  - **VIII. Renal Core (`OSMOTIC ZONES`):** Slow-field pressure wells guarded by the **Renal Colossus** (4-way prism tripwire cross).
- **12 Hand-Painted Virus Species & 8 Organ Bosses (22 Bespoke Sprites + 8 Bonus Icons!):** Animated with `living_sprite.gdshader` (organic sway, breathing swell, selective emissive cores, wounded heat-crack fissures, volumetric Gaussian glows, and feathered drop-shadows):
  - **Flagella Mite** (fast magenta whip-tailed swimmers)
  - **T4 Phage Hunter** (6-legged bacteriophage that locks onto & lunges at your active cutting trail)
  - **Corona Spitter** (spiked lime coronavirus firing glowing viral bolts)
  - **Mitosis Amoeba** (translucent violet jelly cell that splits into 2 daughter cells!)
  - **Necro Worm** (5-segment slithering worm that gnaws un-cauterized Healing walls)
  - **Carapace Coccus** (2 HP armored chitin coccus emitting telegraphed golden shock-rings)
  - **Phase Lancer** (electric-violet plasma dart that telegraphs & warps)
  - **Brood Carrier** (3 HP heavy mother-sac birthing Spore Mites)
  - Plus golden-crowned **Elite Promotions** (`2×` Enzymes / `2.5×` score), **Wall Phage Crawlers**, and the anti-stall **Viral Fuse**!
- **Signature Living Tug-of-War Volfied Gameplay:**
  - **Small Cuts (<15%)** create fragile **Healing Tissue** that pathogens can regrow if left unreinforced.
  - **Bold Cuts (≥15%)** permanently **Cauterize** territory into golden-cyan hexagonal armor, shatter nearby enemy spores, cancel boss regrowth, and stun bosses!
  - **Multi-Species Bio-Reactions:** Trapping 2+ distinct virus species in one slice triggers named Bio-Reactions (*Lytic Cascade*, *Antibody Nova*, *Thermal Purge*) with instant Fever and projectile blasts.
- **Persistent Nanobot Bio-Lab & Daily Outbreak:** Bank Enzymes across runs to unlock 4 Nanobot Chassis (*Vector-01*, *Aegis-Cell*, *Volt-Needle*, *Reaper-Phage*), buy permanent Lab Upgrades, toggle 4 Bio-Hazard Pacts (`+25%–100%` multipliers), chase 8 Trophies, and compete in date-seeded **Daily Outbreak** (`+30%` Enzymes).
- **Full 6 Bio-Node Power-Up Arsenal + Vital Cell:** Enclose glowing capsules inside your cuts to activate **Cryo-Stasis**, **Antibody Wall-Laser**, **Hyper-Scalpel**, **Clot-Aegis**, **Lysosome Purge Bomb**, permanent board-mounted **Bio-Turrets**, and rare **+1 HP Vital Cells**.
- **Crystal-Clear Feedback & Studio Polish:** 1.05s **Kill-Spotlight Freeze** highlighting the exact killer & sever point with counter tips, live pre-hit `! TRAIL DANGER !` warnings, Selective HDR Bloom, crisp HiDPI maximized display with `FULL` (`F11`) toggle, adaptive synthwave music & Web Audio bridge, and the **Wonky Wolf Games** animated howling wolf & snowman studio opening.

---

## Quick Start

- **Play on Windows (Dev):** Run [`run.bat`](run.bat) (or `run.bat editor` to open in Godot 4.7.2).
- **Run Pure C# Core Unit Tests:** `dotnet run --project Tests/ImmuneVector.Tests.csproj`
- **Build Standalone Windows Release ZIP (itch.io ready):** Run [`build_windows_release.bat`](build_windows_release.bat) → `dist\ImmuneVector_v0.12.0_Win64.zip`.
- **Build Android APK (ARM64 sideload release):** Run [`build_android_apk.bat`](build_android_apk.bat) → `dist\ImmuneVector_v0.12.0.apk`.
- **Build WebAssembly HTML5 Release ZIP (itch.io browser playable):** Run [`build_web_release.bat`](build_web_release.bat) → `dist\ImmuneVector_v0.12.0_Web_HTML5.zip`.
- **Build All Platforms (+ optional Google Drive sync):** Run [`build_all_releases.bat`](build_all_releases.bat) (pass `--release` to upload all artifacts to Google Drive).
- **Push to GitHub:** Run [`push_to_github.bat`](push_to_github.bat).
