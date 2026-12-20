shader_type canvas_item;

// Immune Vector Living-Organism 2D Shader (Forward+ Vulkan & Android/Web GLES3 safe!)
// Organic tentacle/membrane UV sway, breathing swell, selective emissive core glow,
// directional cyan/gold rim-light, crisp hit-flash, wounded heat-crack fissures, and cryo frost tint.

uniform float u_time = 0.0;
uniform float u_sway_amp = 0.020;
uniform float u_sway_speed = 4.2;
uniform float u_breath_amp = 0.022;
uniform vec4 u_emissive_col : source_color = vec4(0.35, 0.96, 1.0, 1.0);
uniform float u_emissive_boost = 0.65;
uniform vec4 u_rim_col : source_color = vec4(0.35, 0.95, 1.0, 1.0);
uniform float u_rim_strength = 0.35;
uniform float u_hit_flash = 0.0;
uniform float u_wound_amt = 0.0;
uniform float u_cryo_amt = 0.0;

varying vec4 v_mod;

void vertex() {
    v_mod = COLOR;
}

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void fragment() {
    vec2 uv = UV;
    vec2 dc = uv - vec2(0.5);
    float radial = clamp(length(dc) * 2.0, 0.0, 1.0);
    float edge_mask = radial * radial;

    if (u_sway_amp > 0.0005) {
        float wave = sin(u_time * u_sway_speed + uv.y * 5.6 + radial * 2.8);
        uv.y += wave * u_sway_amp * edge_mask;
        uv.x += cos(u_time * (u_sway_speed * 0.78) + uv.x * 4.8) * (u_sway_amp * 0.55) * edge_mask;
    }
    if (u_breath_amp > 0.0005) {
        float br = sin(u_time * 3.4) * u_breath_amp;
        uv = (uv - vec2(0.5)) * (1.0 - br * (1.0 - edge_mask * 0.45)) + vec2(0.5);
    }

    vec4 tex = texture(TEXTURE, clamp(uv, vec2(0.002), vec2(0.998)));
    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) {
        tex.a = 0.0;
    }

    if (tex.a <= 0.01) {
        COLOR = vec4(0.0);
    } else {
        vec3 rgb = tex.rgb * v_mod.rgb;
        float alpha = tex.a * v_mod.a;

        float raw_lum = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
        if (u_emissive_boost > 0.01 && raw_lum > 0.65) {
            float pulse = 0.80 + 0.20 * sin(u_time * 5.8);
            float em = smoothstep(0.65, 0.98, raw_lum) * u_emissive_boost * pulse;
            rgb += mix(tex.rgb, u_emissive_col.rgb, 0.45) * (em * 0.72);
        }

        if (u_rim_strength > 0.01) {
            float near_a = texture(TEXTURE, clamp(uv + vec2(0.0, 0.024), vec2(0.002), vec2(0.998))).a;
            float rim_edge = clamp((tex.a - near_a) * 2.4, 0.0, 1.0);
            rgb += u_rim_col.rgb * (rim_edge * u_rim_strength * 0.80);
        }

        if (u_wound_amt > 0.02) {
            float n1 = vnoise(uv * 11.0 + vec2(0.0, u_time * 0.22));
            float n2 = vnoise(uv * 22.0 - vec2(u_time * 0.14, 0.0));
            float ridge = 1.0 - abs(n1 * 2.0 - 1.0);
            float crack = smoothstep(0.84 - u_wound_amt * 0.12, 0.97, ridge * (0.65 + 0.35 * n2));
            float crack_pulse = 0.75 + 0.25 * sin(u_time * 10.0 + n1 * 6.0);
            vec3 crack_col = mix(u_emissive_col.rgb, vec3(1.0, 0.94, 0.52), 0.60);
            rgb = mix(rgb, crack_col * 1.30, crack * u_wound_amt * crack_pulse * 0.85);
        }

        if (u_cryo_amt > 0.01) {
            vec3 ice_col = vec3(0.45, 0.94, 1.0);
            rgb = mix(rgb, ice_col * (0.65 + raw_lum * 0.65), u_cryo_amt * 0.62);
        }

        if (u_hit_flash > 0.01) {
            float fk = clamp(u_hit_flash, 0.0, 1.0);
            rgb = mix(rgb, vec3(1.22, 1.15, 0.96), fk * 0.35);
            rgb += vec3(0.45, 0.40, 0.28) * (fk * (0.22 + 0.50 * radial));
        }

        COLOR = vec4(rgb, alpha);
    }
}
