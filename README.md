# Immune Vector `v0.6.0` — *Bioluminescent Roguelike Microscopic Volfied*

By **Wonky Wolf Games** — built in **Godot 4.7.2 (.NET 8 / C#)** for **PC, Controller/Handheld, and Phone Touch**.

Pilot a precision **Nanobot Scalpel** across living dark-field microscope slides, carving infected organs back to life while outsmarting 5 distinct virus archetypes and an Apex Pathogen Boss.

---

## Key Features (`v0.6.0` — Hand-Painted Dark-Field Art & Roguelike Bio-Evolution)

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
- **Build Standalone Windows Release ZIP (itch.io ready):** Run [`build_windows_release.bat`](build_windows_release.bat) → `dist\ImmuneVector_v0.6.0_Win64.zip`.
- **Build Android APK (ARM64 sideload release):** Run [`build_android_apk.bat`](build_android_apk.bat) → `dist\ImmuneVector_v0.6.0.apk`.
- **Build WebAssembly HTML5 Release ZIP (itch.io browser playable):** Run [`build_web_release.bat`](build_web_release.bat) → `dist\ImmuneVector_v0.6.0_Web_HTML5.zip`.
- **Build All Platforms (+ optional Google Drive sync):** Run [`build_all_releases.bat`](build_all_releases.bat) (pass `--release` to upload all artifacts to Google Drive).
- **Push to GitHub:** Run [`push_to_github.bat`](push_to_github.bat).
