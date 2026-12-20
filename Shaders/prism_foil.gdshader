shader_type canvas_item;

// Immune Vector Holographic Bio-Prism Foil Shader (adapted from Wyrm-Morph, GLES3/WebGL2 safe)
// Adds an iridescent diffraction sweep across Mutation Draft cards, Apex Splice badges & Mythic Cores.

uniform mediump float u_time = 0.0;
uniform lowp float u_intensity = 0.45;
uniform lowp vec4 u_accent : source_color = vec4(0.32, 0.96, 1.0, 1.0);

void fragment() {
    mediump vec2 uv = UV;
    mediump float diag = uv.x * 1.35 + uv.y * 0.78;
    mediump float sweep = fract(diag * 0.65 - u_time * 0.30);
    mediump float sw_d = (sweep - 0.5) * 7.5;
    mediump float band = exp(-(sw_d * sw_d));
    mediump float shimmer = 0.5 + 0.5 * sin(diag * 18.0 - u_time * 3.4 + sin(uv.y * 10.0));

    mediump float phase = diag * 4.5 + u_time * 0.95;
    lowp vec3 prism = vec3(
        0.55 + 0.45 * sin(phase),
        0.55 + 0.45 * sin(phase + 2.094),
        0.55 + 0.45 * sin(phase + 4.188)
    );

    mediump float edge_x = sin(uv.x * 3.14159);
    mediump float edge_y = sin(uv.y * 3.14159);
    mediump float edge_mask = clamp(edge_x * edge_y * 1.6, 0.0, 1.0);

    lowp vec3 foil = mix(u_accent.rgb, prism, 0.58) * (band * 0.85 + shimmer * 0.16);
    lowp float alpha = (band * 0.65 + shimmer * 0.12) * u_intensity * edge_mask;
    COLOR = vec4(foil, alpha);
}
