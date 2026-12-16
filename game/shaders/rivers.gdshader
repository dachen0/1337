// River strips (RiverLayer.cs). Each river point is two vertices at the centre line; COLOR.rg holds the miter
// normal (scaled to 0..1), COLOR.b the width in map pixels / 8, UV.x the side (-1 or 1) and UV.y the river class.
// The vertex shader pushes the two vertices apart by the width for the current zoom, so lines stay crisp at any zoom.
shader_type canvas_item;

uniform float zoom = 1.0;   // screen pixels per map pixel
uniform vec3 river_color = vec3(0.21, 0.44, 0.76);

varying float v_dist;    // signed distance from the centre line, screen pixels
varying float v_half;    // half the line width, screen pixels
varying float v_alpha;

void vertex() {
	vec2 n = (COLOR.rg - 0.5) * 4.0;
	float width_map = COLOR.b * 8.0;
	float cls = UV.y;
	// Minimum width on screen by class, so great rivers stay visible on the world view.
	float min_px = cls > 2.5 ? 2.0 : (cls > 1.5 ? 1.3 : 0.9);
	float w = max(width_map * zoom, min_px);
	float half_w = 0.5 * w;
	float pad = half_w + 1.0;             // one extra pixel for anti-aliasing
	VERTEX += n * (pad / zoom) * UV.x;
	v_dist = UV.x * pad;
	v_half = half_w;
	// Minor rivers appear as you zoom in; navigable ones a little earlier; great rivers always.
	float fade = cls > 2.5 ? 1.0 : (cls > 1.5 ? smoothstep(0.17, 0.3, zoom) : smoothstep(0.35, 0.6, zoom));
	v_alpha = fade;
}

void fragment() {
	float d = abs(v_dist);
	float a = clamp(v_half + 0.5 - d, 0.0, 1.0);
	COLOR = vec4(river_color, a * v_alpha * 0.95);
}
