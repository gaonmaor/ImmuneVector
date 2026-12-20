shader_type canvas_item;

uniform sampler2D mask_tex : filter_nearest;
uniform vec2 grid_size = vec2(120.0, 100.0);
uniform float time_sec = 0.0;
uniform float cryo_factor = 0.0;
uniform float witch_factor = 0.0;
uniform float heartbeat_amt = 0.0;
uniform float current_dir = 0.0;
uniform int biome_id = 0; // 0=Cardiac, 1=Vascular, 2=Pulmonary, 3=Neural, 4=Lymphatic, 5=Marrow, 6=Hepatic, 7=Renal
uniform vec2 player_uv = vec2(0.5, 0.95);
uniform float player_cutting = 0.0;
uniform vec2 cut_wave_origin = vec2(0.5, 0.5);
uniform float cut_wave_age = 9.0;
uniform float cut_wave_caut = 0.0;
uniform vec3 tissue_primary = vec3(0.08, 0.72, 0.68);
uniform vec3 tissue_secondary = vec3(0.95, 0.56, 0.24);
uniform vec3 infected_tint = vec3(0.24, 0.05, 0.28);
uniform vec3 void_tint = vec3(0.016, 0.018, 0.046);

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float hexPattern(vec2 uv) {
    vec2 r = vec2(1.0, 1.73205);
    vec2 h = r * 0.5;
    vec2 a = mod(uv, r) - h;
    vec2 b = mod(uv - h, r) - h;
    vec2 gv = dot(a, a) < dot(b, b) ? a : b;
    float edge = max(abs(gv.x), dot(abs(gv), normalize(r)));
    return smoothstep(0.42, 0.49, edge);
}

vec3 computeHealthyTissue(vec2 uv) {
    vec2 s = grid_size / 100.0;
    vec2 wuv = uv * s;
    vec3 col;
    if (biome_id == 0) {
        // 0: CARDIAC — Pulsing striated muscle fibers + warm arterial heartbeat!
        float beat = 0.5 + 0.5 * sin(time_sec * 4.4);
        float pulse = pow(beat, 3.0) + heartbeat_amt * 0.55;
        vec2 p = wuv * vec2(15.0, 14.0);
        float fiber = sin(p.x * 2.4 + sin(p.y * 1.1 + time_sec * 0.7) * 2.1);
        float striation = smoothstep(0.35, 0.92, abs(fiber));
        col = mix(tissue_primary * 0.28, tissue_primary * (0.72 + pulse * 0.28), striation);
        col += tissue_secondary * (pulse * 0.16 * smoothstep(0.65, 0.98, abs(fiber)));
    } else if (biome_id == 1) {
        // 1: VASCULAR — Branching capillary streams with directional corpuscle drift
        vec2 flowUv = wuv + vec2(-current_dir * time_sec * 0.08, 0.0);
        vec2 p = flowUv * vec2(10.0, 10.0);
        float w1 = sin(p.x * 1.5 + sin(p.y * 1.2 + time_sec * 0.9) * 1.9);
        float w2 = cos(p.y * 1.6 - cos(p.x * 1.3 - time_sec * 0.65) * 1.7);
        float vessel = smoothstep(0.42, 0.94, abs(w1 * w2));
        col = mix(tissue_primary * 0.25, mix(tissue_primary, tissue_secondary, 0.45), vessel * 0.80);
    } else if (biome_id == 2) {
        // 2: PULMONARY — Breathing translucent honeycomb alveoli sacs!
        float breath = 1.0 + 0.05 * sin(time_sec * 2.1);
        float alv = hexPattern(wuv * 16.0 * breath);
        float glow = 0.5 + 0.5 * sin((wuv.x + wuv.y) * 11.0 - time_sec * 1.5);
        col = mix(tissue_primary * 0.28, tissue_primary * 0.76, glow);
        col = mix(col, tissue_secondary * 1.08, alv * 0.56);
    } else if (biome_id == 3) {
        // 3: NEURAL — Firing synaptic axons with traveling golden-cyan action potentials!
        vec2 p = wuv * 12.0;
        float grid = abs(sin(p.x * 1.6 + sin(p.y * 1.5) * 1.4) * sin(p.y * 1.6 - cos(p.x * 1.3) * 1.4));
        float axon = smoothstep(0.18, 0.02, grid);
        float spark = smoothstep(0.84, 0.99, sin((wuv.x * 20.0 + wuv.y * 18.0) - time_sec * 6.5));
        col = tissue_primary * 0.30 + tissue_primary * axon * 0.75 + tissue_secondary * axon * spark * 1.15;
    } else if (biome_id == 4) {
        // 4: LYMPHATIC — Swirling bioluminescent germinal nodules
        vec2 p = wuv * 8.5;
        float swirl = sin(p.x * 1.8 + cos(p.y * 1.8 + time_sec * 0.85) * 1.8);
        float rings = smoothstep(0.30, 0.90, abs(swirl));
        col = mix(tissue_primary * 0.26, mix(tissue_primary, tissue_secondary, 0.52), rings * 0.78);
    } else if (biome_id == 5) {
        // 5: MARROW — Golden trabecular spongy bone lattice with glowing stem cells
        float mesh = hexPattern(wuv * 22.0);
        float wave = 0.5 + 0.5 * sin(wuv.x * 13.3 - wuv.y * 12.0 + time_sec * 1.6);
        col = mix(tissue_primary * 0.30, tissue_primary * 0.78, wave);
        col = mix(col, tissue_secondary * 1.12, mesh * 0.54);
    } else if (biome_id == 6) {
        // 6: HEPATIC — Polygonal liver lobules with glowing chartreuse-gold bile ducts
        float lob = hexPattern(wuv * 13.5);
        float wave = 0.5 + 0.5 * sin(wuv.x * 10.5 + sin(wuv.y * 8.0 + time_sec * 1.2) * 1.5);
        col = mix(tissue_primary * 0.28, tissue_primary * 0.76, wave);
        col = mix(col, tissue_secondary * 1.06, lob * 0.58);
    } else {
        // 7: RENAL — Concentric nephron filtration rings in sapphire & coral glow
        vec2 p = (wuv - vec2(0.5)) * 11.0;
        float ring = 0.5 + 0.5 * sin(length(p) * 3.1 - time_sec * 2.2);
        float mesh = hexPattern(wuv * 18.0);
        col = mix(tissue_primary * 0.26, tissue_primary * 0.78, ring);
        col = mix(col, tissue_secondary * 1.05, mesh * 0.48);
    }

    vec2 cellId = floor(wuv * 22.0);
    vec2 cellUv = fract(wuv * 22.0) - 0.5;
    float rnd = hash21(cellId);
    vec2 center = (vec2(rnd, fract(rnd * 17.3)) - 0.5) * 0.45;
    float dotMask = smoothstep(0.19, 0.04, length(cellUv - center));
    col += tissue_secondary * dotMask * (0.18 + 0.12 * sin(time_sec * 2.0 + rnd * 6.28));
    return col;
}

vec3 computeInfectedMass(vec2 uv) {
    vec2 s = grid_size / 100.0;
    vec2 wuv = uv * s;
    vec3 col = void_tint;

    if (biome_id == 0) {
        // 0: CARDIAC — Pulsing crimson muscle dark-vein network + radial systolic heartbeat wave!
        vec2 p = wuv * 9.0;
        float w1 = sin(p.x * 1.4 + p.y * 0.8 + time_sec * 0.8);
        float w2 = cos(p.y * 1.6 - p.x * 0.9 - time_sec * 0.6);
        float vein = smoothstep(0.66, 0.98, abs(w1 * 0.6 + w2 * 0.4));
        float dCenter = length((uv - vec2(0.5, 0.45)) * s);
        float beatWave = exp(-pow((dCenter - fract(time_sec * 0.42) * 0.95) * 9.0, 2.0)) * (0.28 + heartbeat_amt * 0.75);
        col = mix(void_tint, infected_tint * 0.56, vein * 0.58 + 0.18);
        col += vec3(0.85, 0.16, 0.30) * beatWave * 0.24;
    } else if (biome_id == 1) {
        // 1: VASCULAR — Fast horizontal arterial flow streaks scrolling with current_dir!
        float dirSign = abs(current_dir) > 0.1 ? current_dir : 1.0;
        vec2 flowUv = wuv * vec2(7.5, 20.0) - vec2(time_sec * 0.72 * dirSign, 0.0);
        float streak = smoothstep(0.58, 0.97, sin(flowUv.x * 2.2 + sin(flowUv.y * 1.9) * 1.4));
        float band = 0.5 + 0.5 * sin(wuv.y * 28.0 + sin(wuv.x * 5.0 - time_sec * 2.0 * dirSign));
        col = mix(void_tint, infected_tint * 0.62, 0.28 + band * 0.24);
        col += tissue_primary * streak * 0.18;
    } else if (biome_id == 2) {
        // 2: PULMONARY — Deep emerald breathing translucent honeycomb alveoli shadows!
        float breath = 1.0 + 0.045 * sin(time_sec * 2.0);
        float alv = hexPattern(wuv * 10.0 * breath);
        float fog = 0.5 + 0.5 * sin(wuv.x * 6.7 - time_sec * 0.5) * cos(wuv.y * 7.0 + time_sec * 0.4);
        col = mix(void_tint, infected_tint * 0.58, fog * 0.48 + 0.14);
        col += vec3(0.10, 0.56, 0.36) * alv * 0.22;
    } else if (biome_id == 3) {
        // 3: NEURAL — Dark sapphire neural grid with flashing cyan-gold synaptic filaments!
        vec2 p = wuv * 9.0;
        float web = abs(sin(p.x * 1.8 + sin(p.y * 1.7) * 1.3) * sin(p.y * 1.8 - cos(p.x * 1.5) * 1.3));
        float axon = smoothstep(0.14, 0.01, web);
        float impulse = smoothstep(0.88, 0.99, sin(wuv.x * 18.3 - wuv.y * 16.0 - time_sec * 5.2));
        col = mix(void_tint, infected_tint * 0.52, 0.28);
        col += vec3(0.16, 0.52, 0.96) * axon * 0.28;
        col += vec3(1.0, 0.86, 0.34) * axon * impulse * 0.48;
    } else if (biome_id == 4) {
        // 4: LYMPHATIC — Swirling ultraviolet cosmic spiral vortex around (0.5, 0.48)!
        vec2 rel = (uv - vec2(0.5, 0.48)) * s;
        float r = length(rel);
        float ang = atan(rel.y, rel.x);
        float spiral = 0.5 + 0.5 * sin(ang * 4.0 + r * 14.0 - time_sec * 1.45);
        float coreGlow = exp(-r * r * 12.0);
        col = mix(void_tint, infected_tint * 0.62, spiral * 0.46 + 0.12);
        col += vec3(0.58, 0.22, 0.92) * coreGlow * 0.28;
    } else if (biome_id == 5) {
        // 5: MARROW — Rich obsidian-amber trabecular bone caverns with drifting warm embers!
        float mesh = hexPattern(wuv * 12.5);
        float glow = 0.5 + 0.5 * sin(wuv.x * 7.5 + time_sec * 0.55) * cos(wuv.y * 8.0 - time_sec * 0.45);
        col = mix(void_tint, infected_tint * 0.62, glow * 0.42 + 0.18);
        col += vec3(0.86, 0.46, 0.12) * mesh * 0.22;
    } else if (biome_id == 6) {
        // 6: HEPATIC — Venomous emerald-chartreuse lobule lattice with flowing golden bile channels
        float lob = hexPattern(wuv * 9.5);
        float bileFlow = 0.5 + 0.5 * sin(wuv.y * 12.0 + sin(wuv.x * 7.0 + time_sec * 0.9) * 1.6 - time_sec * 1.2);
        col = mix(void_tint, infected_tint * 0.62, bileFlow * 0.44 + 0.16);
        col += vec3(0.46, 0.86, 0.14) * lob * 0.24;
    } else {
        // 7: RENAL — Deep sapphire filtration chambers with concentric coral hydrostatic pulses
        vec2 rel = (uv - vec2(0.5, 0.5)) * s;
        float r = length(rel);
        float filterRing = smoothstep(0.55, 0.96, 0.5 + 0.5 * sin(r * 24.0 - time_sec * 1.8));
        float lattice = hexPattern(wuv * 11.0);
        col = mix(void_tint, infected_tint * 0.62, 0.24 + filterRing * 0.22);
        col += vec3(0.18, 0.68, 0.98) * filterRing * 0.20;
        col += vec3(0.95, 0.48, 0.56) * lattice * 0.14;
    }

    // Subtle microscope dark-field bokeh dust
    vec2 dustUv = wuv * 15.0 + vec2(time_sec * 0.05, -time_sec * 0.03);
    vec2 dId = floor(dustUv);
    vec2 dF = fract(dustUv) - 0.5;
    float dRnd = hash21(dId);
    if (dRnd > 0.76) {
        float mote = smoothstep(0.22, 0.03, length(dF));
        col += mix(tissue_primary, tissue_secondary, fract(dRnd * 9.1)) * mote * 0.14;
    }

    // Dynamic bioluminescent rim-glow cast by Nanobot scalpel onto nearby cytoplasm!
    float pd = length((uv - player_uv) * s);
    float nanobotGlow = exp(-pd * pd * 34.0) * (0.20 + player_cutting * 0.28);
    col += mix(vec3(0.16, 0.85, 1.0), vec3(1.0, 0.84, 0.34), player_cutting * 0.45) * nanobotGlow;

    // Cryo-stasis frost + Witch-Time violet chrono sheen
    col = mix(col, vec3(0.08, 0.34, 0.48) + col * 0.5, cryo_factor * 0.65);
    col = mix(col, vec3(0.18, 0.08, 0.36) + col * 0.6, witch_factor * 0.45);
    return col;
}

void fragment() {
    vec2 s = grid_size / 100.0;
    vec2 wuv = UV * s;
    vec4 mask = texture(mask_tex, UV);
    float stateVal = mask.r;
    float isPerimeter = mask.g;
    float isRegrowthWarn = mask.b;

    vec3 col;
    if (stateVal < 0.12) {
        col = vec3(0.04, 0.12, 0.19);
    } else if (stateVal < 0.37) {
        col = computeInfectedMass(UV);
    } else if (stateVal < 0.62) {
        float flow = 0.5 + 0.5 * sin((wuv.x + wuv.y) * 80.0 - time_sec * 14.0);
        col = mix(vec3(0.22, 0.95, 1.0), vec3(1.0, 0.88, 0.35), flow * 0.65);
    } else if (stateVal < 0.87) {
        col = computeHealthyTissue(UV) * 0.90;
        if (isRegrowthWarn > 0.5) {
            float alarm = 0.5 + 0.5 * sin(time_sec * 16.0);
            col = mix(col, vec3(1.0, 0.18, 0.48), 0.35 + alarm * 0.48);
        }
    } else {
        col = computeHealthyTissue(UV) * 1.14;
        float hex = hexPattern(wuv * 28.0);
        float shimmer = 0.65 + 0.35 * sin((wuv.x * 11.7 - wuv.y * 10.0) + time_sec * 2.2);
        vec3 armorCol = mix(vec3(0.28, 0.94, 0.92), vec3(1.0, 0.84, 0.36), shimmer * 0.55);
        col = mix(col, armorCol, hex * 0.50);
    }

    // Luminous Cauterize / Cut Wavefront sweeping across newly reclaimed territory!
    if (cut_wave_age < 0.85 && stateVal >= 0.62) {
        float dist = length((UV - cut_wave_origin) * s);
        float waveR = cut_wave_age * 1.35;
        float band = exp(-pow((dist - waveR) * 16.0, 2.0)) * (1.0 - cut_wave_age / 0.85);
        vec3 waveCol = mix(vec3(0.32, 0.98, 1.0), vec3(1.0, 0.90, 0.42), cut_wave_caut);
        col += waveCol * band * (0.55 + cut_wave_caut * 0.45);
    }

    // Crisp luminous dark-field membrane edge on active walkable perimeter
    if (isPerimeter > 0.5) {
        float breath = 0.82 + 0.18 * sin(time_sec * 4.5 + (wuv.x + wuv.y) * 12.0);
        vec3 rimColor = stateVal > 0.87
            ? vec3(1.05, 0.92, 0.46)
            : vec3(0.34, 1.02, 1.06);
        col = mix(col, rimColor, 0.74 * breath);
    }

    // Subtle microscope vignette on slide borders
    vec2 centered = UV - 0.5;
    float vig = 1.0 - dot(centered, centered) * 0.40;
    col *= vig;

    COLOR = vec4(col, 1.0);
}
