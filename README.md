# Immune Vector `v0.10.0` — *Bioluminescent Roguelike Microscopic Volfied*

By **Wonky Wolf Games** — built in **Godot 4.7.2 (.NET 8 / C#)** for **PC, Controller/Handheld, and Phone Touch**.

Pilot a precision **Nanobot Scalpel** across 8 living dark-field microscope slides, carving infected organs back to life while managing persistent run health, drafting from 18 Mutations & 7 Apex Splices, climbing the persistent **Hall of Vectors Leaderboard**, and auto-saving checkpoints between every level.

---

## Key Features (`v0.10.0` — Red Trail-Chase & Calm Precision Touch)

- **Classic Volfied Red Trail-Chase Line:** When an enemy, boss, projectile, tripwire, or shock-ring touches your active cut line (away from your Nanobot body), instead of an instant hit a blazing **red chase line** ignites from the touch point and races toward you! Outrun it to the safe perimeter (slam Boost/Overdrive!) to complete the cut and score a **`NARROW ESCAPE! +500`** bonus — or get caught and hit! Direct hits on your Nanobot body still register immediately, and **Clot Shield** blocks the ignition cleanly.
- **Calm, De-sensitized Direct Finger-Follow Touch:** Larger adaptive deadzone (`28px`), dominant-axis hysteresis (filters ~45° thumb wobbles), perpendicular-safe anchor tracking, and a `95ms` turn debounce prevent tiny accidental jitters from making rapid unwanted micro-movements while keeping intentional swipes and 90° turns crisp.
- **Hall of Vectors Leaderboard (All-Time & Daily Outbreak Top 10):** Record your pilot callsign after every run on both **All-Time** and **Daily Outbreak** Top-10 boards, persisted across Desktop, Android, and WebAssembly (`localStorage` + `user://`!).
- **Automatic Between-Level Checkpoint Saves:** Every cleared stage and Mutation Lab pick automatically commits a checkpoint (`HP X/Y`, Score, Enzymes, Mutations, Splices, Mythic Cores, and timestamp). Click **SAVE & EXIT TO TITLE** on the Stage Clear modal or pause menu anytime, then resume right where you left off with **CONTINUE CHECKPOINT**!

- **Persistent Health Carry-Over:** Your HP (`HP X/5`) strictly persists from slide to slide — never freely reset to 5 after each level! Earn renewals through rare **Vital Cells** (`1` max per slide, or emergency at 1 HP), **Stem Repair** flawless clears, or the **Golden Symbiosis** Apex Splice.
- **18 Mutations, 7 Apex Splices & 4 Mythic Cores:** Added 6 new Mutations (*Stem Repair*, *Phase Dash*, *Chain Lysis*, *Bio-Decoy*, *Reaper Edge*, *Static Web*) with custom animated dark-field upgrade cards, 3 new Apex Splices (*Immortal Shell*, *Prism Overdrive*, *Cytokine Storm*), and the **Aegis Reactor** Mythic Core.
- **8 Virus Species & 8 Organ Bosses (18 Hand-Painted Sprites!):** Added **Carapace Coccus** (2 HP armored shock-ring), **Phase Lancer** (telegraphed warp dart), **Brood Carrier** (3 HP mite spawner), plus bosses **Hepatic Hydra** (5-bolt acid fan) and **Renal Colossus** (4-way prism tripwire cross).
- **8 Organ Sectors, Unique Gimmicks & Progressive Mutators:** Added **VII. Hepatic Bio-Filter** (`BILE TIDE` sweeping acid lanes & Bile Vents) and **VIII. Renal Core** (`OSMOTIC ZONES` slow wells), **Mid-Slide Reinforcement Waves** (Stage 6+), and **Cycle 2+ Stage Mutators** (Stage 9+) with smooth asymptotic difficulty scaling.

- **Multi-Boss Pathogen Rosters (1 to 3 Simultaneous Bosses!):** Stages now escalate from single-boss openings (**Cardiac Apex**, **Vascular Leech**) into **2-boss duels** (**Pulmonary**, **Neural**, tethered **Cytokine Twins**) and **3-boss finales** (**Marrow Citadel**). Cycle 2+ loops add even more bosses and Elite virus promotions! Isolate any smaller boss pocket during a slice to excise that boss for `+3,500` bonus and stun the survivors.
- **6 Distinct Organ Gimmicks & Biome-Specific Scenery:** Every organ sector now feels, looks, and sounds completely different with unique procedural tissue shaders, color palettes, organ-themed particle weather, adaptive music tempo/pitch, and a sleek **Sector Intro Banner**:
  - **I. Cardiac Chamber (`SYSTOLIC PULSE`):** Rhythmic heartbeat surges accelerate viruses — slice during the pulse for `+35%` score!
  - **II. Vascular Artery (`ARTERIAL CURRENT`):** Directional bloodstream currents drift spores and reverse every 9 seconds.
  - **III. Pulmonary Alveoli (`TOXIC MIASMA`):** Drifting green spore clouds drain shield on contact — enclose them to purify for jackpot Enzymes!
  - **IV. Neural Cortex (`SYNAPTIC RELAYS`):** Electric relay pylons fire arc tripwires — enclose them to hijack into permanent allied **Bio-Turrets**!
  - **V. Lymphatic Nexus (`MUTAGEN VORTEX`):** Central gravity vortex bends projectiles around **Volatile Cells** that detonate when enclosed.
  - **VI. Marrow Citadel (`MARROW CRYSTALS`):** Golden crystal formations — enclose one to upgrade even a small cut into permanent **Cauterized** armor!
- **Elite Virus Promotions:** Larger golden-crowned Elite viruses carry extra HP and drop `2x` Enzymes / `2.5x` score when excised.

- **Hand-Painted Bioluminescent Dark-Field Art (`living_sprite.gdshader`):** 13 bespoke painted sprites covering the **Nanobot Scalpel**, all **5 Virus Species**, **Wall Phage Saws**, and all **6 Signature Organ Bosses**, animated with organic sway, breathing swell, selective emissive cores, wounded heat-crack fissures, volumetric Gaussian glows, feathered altitude drop-shadows, and a beveled gold-bracketed microscope slide frame.

- **Between-Stage Mutation Lab Draft & Apex Splices:** Draft 1 of 3 holographic prism-foil Mutation cards (*Cryo-Wake*, *Micro-Cauterize*, *Witch-Time Graze*, *Volatile Seam*, *Arc Perimeter*, *Enzyme Siphon*, etc.) after every cleared slide; pair complementary mutations to awaken 4 golden **Apex Splices** (*Absolute Zero Shatter*, *Chrono Scalpel*, *Tesla Membrane*, *Golden Symbiosis*) and enclose rare **Mythic Bio-Cores** (*Phoenix Membrane*, *Mirror Nanobot*, *Singularity Pulse*).
- **Persistent Nanobot Bio-Lab & Daily Outbreak:** Bank Enzymes across runs to unlock 4 Nanobot Chassis (*Vector-01*, *Aegis-Cell*, *Volt-Needle*, *Reaper-Phage*), buy permanent Lab Upgrades, toggle 4 Bio-Hazard Pacts (+25%–100% multipliers), chase 8 Trophies, resume mid-run auto-saves, and compete in date-seeded **Daily Outbreak** (`+30%` Enzymes).
- **6 Organ Biomes & Signature Organ Bosses:** Custom procedural tissue shaders per sector (*Cardiac*, *Vascular*, *Pulmonary*, *Neural*, *Lymphatic*, *Marrow*), Selective HDR Bloom (`LOW/MED/HIGH/ULTRA`), Cauterize wavefront sweeps, 3-stage boss wind-up tells, wounded heat-crack fissures, and 6 distinct bosses including **Myelin Weaver** tripwires, **Cytokine Twins** tether-severing, and **Prion Crystal** phase-blinks.
- **Multi-Species Bio-Reactions:** Trapping 2+ distinct virus species in one slice triggers named Bio-Reactions (*Lytic Cascade*, *Antibody Nova*, *Thermal Purge*) with instant Fever and projectile blasts.

- **Signature Living Tug-of-War Volfied Gameplay:**
  - **Small Cuts (<15%)** create fragile **Healing Tissue** that pathogens can regrow if left unreinforced.
  - **Bold Cuts (≥15%)** permanently **Cauterize** territory into golden-cyan hexagonal armor, shatter nearby enemy spores, cancel boss regrowth, and stun the Apex Pathogen Boss!
- **5 Distinct Articulated Virus Species + Apex Pathogen Boss:**
  - **Flagella Mite** (fast magenta whip-tailed swimmers)
  - **T4 Phage Hunter** (6-legged bacteriophage that locks onto & lunges at your active cutting trail)
  - **Corona Spitter** (spiked lime coronavirus firing glowing viral bolts)
  - **Mitosis Amoeba** (translucent violet jelly cell that splits into 2 daughter cells!)
  - **Necro Worm** (5-segment slithering worm that gnaws un-cauterized Healing walls)
  - **Wall Phage Crawlers** (saw-toothed orange rim parasites) & **Viral Fuse** (anti-stall chaser)
- **Full 6 Bio-Node Power-Up Arsenal:** Enclose glowing capsules inside your cuts to activate **Cryo-Stasis**, **Antibody Wall-Laser**, **Hyper-Scalpel**, **Clot-Aegis**, **Lysosome Purge Bomb**, and permanent board-mounted **Bio-Turrets**.
- **Crystal-Clear Feedback:** 1.05s **Kill-Spotlight Freeze** highlighting the exact killer & sever point with counter tips, plus live pre-hit `! TRAIL DANGER !` warnings.
- **First-Class Controller, Keyboard & Direct Finger-Follow Touch:** Turn-Snap corner buffering, anti-180° self-reversal guard, Modern Push-to-Dive & Classic Hold-to-Dive modes, cardinal-gated analog stick, gamepad rumble, and Direct Finger-Follow Touch (drag anywhere to steer, tap/press the perimeter frame to auto-drive there, floating corner pills for Boost/Clot).
- **Crisp HiDPI Maximized Display:** Full-viewport `expand` layout with HiDPI WebAssembly rendering and instant `FULL` (`F11`) toggle across Desktop, Web, and Android.
- **Wonky Wolf Games Studio Opening:** Animated howling wolf & snowman opening splash + branded dark-field menus with Settings and Virus Field Guide.

---

## Quick Start

- **Play on Windows (Dev):** Run [`run.bat`](run.bat) (or `run.bat editor` to open in Godot 4.7.2).
- **Run Pure C# Core Unit Tests:** `dotnet run --project Tests/ImmuneVector.Tests.csproj`
- **Build Standalone Windows Release ZIP (itch.io ready):** Run [`build_windows_release.bat`](build_windows_release.bat) → `dist\ImmuneVector_v0.10.0_Win64.zip`.
- **Build Android APK (ARM64 sideload release):** Run [`build_android_apk.bat`](build_android_apk.bat) → `dist\ImmuneVector_v0.10.0.apk`.
- **Build WebAssembly HTML5 Release ZIP (itch.io browser playable):** Run [`build_web_release.bat`](build_web_release.bat) → `dist\ImmuneVector_v0.10.0_Web_HTML5.zip`.
- **Build All Platforms (+ optional Google Drive sync):** Run [`build_all_releases.bat`](build_all_releases.bat) (pass `--release` to upload all artifacts to Google Drive).
- **Push to GitHub:** Run [`push_to_github.bat`](push_to_github.bat).
