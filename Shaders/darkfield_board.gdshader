shader_type canvas_item;

uniform sampler2D mask_tex : filter_nearest;
uniform vec2 grid_size = vec2(120.0, 100.0);
uniform float time_sec = 0.0;
uniform float cryo_factor = 0.0;
uniform vec3 tissue_primary = vec3(0.08, 0.72, 0.68);
uniform vec3 tissue_secondary = vec3(0.95, 0.56, 0.24);
uniform vec3 infected_tint = vec3(0.24, 0.05, 0.28);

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
    vec2 p = uv * vec2(12.0, 10.0);
    float w1 = sin(p.x * 1.4 + sin(p.y * 1.1 + time_sec * 0.6) * 1.8);
    float w2 = cos(p.y * 1.6 - cos(p.x * 1.2 - time_sec * 0.45) * 1.6);
    float vessel = smoothstep(0.45, 0.92, abs(w1 * w2));
    float microGlow = 0.5 + 0.5 * sin((p.x + p.y) * 2.2 - time_sec * 1.2);

    vec3 baseCol = mix(tissue_primary * 0.24, tissue_primary * 0.62, microGlow);
    vec3 veinCol = mix(tissue_primary * 1.1, tissue_secondary * 1.15, 0.55);
    vec3 col = mix(baseCol, veinCol, vessel * 0.72);

    // Subtle organic cellular nuclei dots
    vec2 cellId = floor(uv * vec2(26.0, 22.0));
    vec2 cellUv = fract(uv * vec2(26.0, 22.0)) - 0.5;
    float rnd = hash21(cellId);
    vec2 center = (vec2(rnd, fract(rnd * 17.3)) - 0.5) * 0.45;
    float dotMask = smoothstep(0.19, 0.04, length(cellUv - center));
    col += tissue_secondary * dotMask * (0.18 + 0.12 * sin(time_sec * 2.0 + rnd * 6.28));
    return col;
}

vec3 computeInfectedMass(vec2 uv) {
    vec2 p = uv * vec2(11.0, 9.0);
    // Multi-angle organic dark-field cytoplasm waves (not uniform stripes)
    float w1 = sin(p.x * 1.3 + p.y * 0.9 + time_sec * 0.7);
    float w2 = cos(p.y * 1.5 - p.x * 0.8 - time_sec * 0.55);
    float w3 = sin((p.x - p.y) * 1.1 + sin(p.x * 0.7 + p.y * 0.6 + time_sec * 0.4) * 1.7);
    float organic = 0.5 + 0.5 * (w1 * w2 * 0.65 + w3 * 0.35);
    float web = smoothstep(0.76, 0.98, abs(w1 + w2) * 0.5);

    vec3 darkVoid = vec3(0.018, 0.020, 0.048);
    vec3 col = mix(darkVoid, infected_tint * 0.44, organic * 0.52);
    col += infected_tint * web * 0.22;

    // Subtle microscope dark-field bokeh dust
    vec2 dustUv = uv * vec2(18.0, 15.0) + vec2(time_sec * 0.05, -time_sec * 0.03);
    vec2 dId = floor(dustUv);
    vec2 dF = fract(dustUv) - 0.5;
    float dRnd = hash21(dId);
    if (dRnd > 0.78) {
        float mote = smoothstep(0.22, 0.03, length(dF));
        col += vec3(0.32, 0.18, 0.48) * mote * 0.20;
    }

    // Cryo-stasis frosty overlay
    col = mix(col, vec3(0.08, 0.32, 0.46) + col * 0.5, cryo_factor * 0.65);
    return col;
}

void fragment() {
    vec4 mask = texture(mask_tex, UV);
    float stateVal = mask.r;
    float isPerimeter = mask.g;
    float isRegrowthWarn = mask.b;

    vec3 col;
    if (stateVal < 0.12) {
        // OuterMembrane
        col = vec3(0.04, 0.12, 0.19);
    } else if (stateVal < 0.37) {
        // Infected
        col = computeInfectedMass(UV);
    } else if (stateVal < 0.62) {
        // Active cutting trail filament
        float flow = 0.5 + 0.5 * sin((UV.x + UV.y) * 90.0 - time_sec * 14.0);
        col = mix(vec3(0.22, 0.95, 1.0), vec3(1.0, 0.88, 0.35), flow * 0.65);
    } else if (stateVal < 0.87) {
        // Healing tissue (revealed healthy organ, softer luminance)
        col = computeHealthyTissue(UV) * 0.88;
        if (isRegrowthWarn > 0.5) {
            float alarm = 0.5 + 0.5 * sin(time_sec * 16.0);
            col = mix(col, vec3(1.0, 0.18, 0.48), 0.35 + alarm * 0.48);
        }
    } else {
        // Cauterized permanent armored lattice
        col = computeHealthyTissue(UV) * 1.12;
        float hex = hexPattern(UV * vec2(34.0, 28.0));
        float shimmer = 0.65 + 0.35 * sin((UV.x * 14.0 - UV.y * 10.0) + time_sec * 2.2);
        vec3 armorCol = mix(vec3(0.28, 0.94, 0.92), vec3(1.0, 0.84, 0.36), shimmer * 0.55);
        col = mix(col, armorCol, hex * 0.48);
    }

    // Crisp luminous dark-field membrane edge on active walkable perimeter
    if (isPerimeter > 0.5) {
        float breath = 0.82 + 0.18 * sin(time_sec * 4.5 + (UV.x + UV.y) * 14.0);
        vec3 rimColor = stateVal > 0.87
            ? vec3(0.98, 0.88, 0.44)
            : vec3(0.32, 0.96, 1.0);
        col = mix(col, rimColor, 0.72 * breath);
    }

    // Subtle microscope vignette on slide borders
    vec2 centered = UV - 0.5;
    float vig = 1.0 - dot(centered, centered) * 0.42;
    col *= vig;

    COLOR = vec4(col, 1.0);
}
