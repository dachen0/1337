// Province map renderer.
// id_map holds the province index of every map pixel (R = low byte, G = high byte).
// Small lookup textures (256 provinces per row) hold per-province data, so changing the map mode
// or a province owner only rewrites a few kilobytes, whatever the map size.
shader_type canvas_item;

uniform sampler2D id_map : filter_nearest, repeat_disable;
uniform sampler2D palette : filter_nearest, repeat_disable;        // map-mode colour; alpha tints sea zones
uniform sampler2D owners : filter_nearest, repeat_disable;         // RG = owner + 1, BA = controller + 1
uniform sampler2D flags : filter_nearest, repeat_disable;          // R = sea, G = highlight
uniform sampler2D country_colors : filter_nearest, repeat_disable; // per country
uniform vec2 map_size = vec2(6144.0, 3072.0);
uniform float zoom = 1.0;            // screen pixels per map pixel
uniform int selected_id = -1;
uniform int hover_id = -1;
uniform float sea_level = 0.394;     // heightmap value of the coastline
uniform float time_s = 0.0;
uniform bool wrap_x = false;         // the map wraps east to west (the whole globe): the sprite spans -W..2W (MapView)

const vec2 DIRS[8] = vec2[8](
	vec2(1.0, 0.0), vec2(-1.0, 0.0), vec2(0.0, 1.0), vec2(0.0, -1.0),
	vec2(0.7071, 0.7071), vec2(-0.7071, 0.7071), vec2(0.7071, -0.7071), vec2(-0.7071, -0.7071));

int pid_at(vec2 p) {
	if (wrap_x) p.x = mod(p.x, map_size.x);
	ivec2 ip = clamp(ivec2(floor(p)), ivec2(0), ivec2(map_size) - ivec2(1));
	vec2 c = texelFetch(id_map, ip, 0).rg;
	return int(c.r * 255.0 + 0.5) + int(c.g * 255.0 + 0.5) * 256;
}

ivec2 lut(int id) { return ivec2(id % 256, id / 256); }
int decode16(float lo, float hi) { return int(lo * 255.0 + 0.5) + int(hi * 255.0 + 0.5) * 256; }
int owner_of(int id) { vec4 o = texelFetch(owners, lut(id), 0); return decode16(o.r, o.g) - 1; }
int controller_of(int id) { vec4 o = texelFetch(owners, lut(id), 0); return decode16(o.b, o.a) - 1; }
bool sea_of(int id) { return texelFetch(flags, lut(id), 0).r > 0.5; }

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	float a = hash21(i), b = hash21(i + vec2(1.0, 0.0)), c = hash21(i + vec2(0.0, 1.0)), d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

void fragment() {
	vec2 pos = UV * map_size;
	if (wrap_x) pos.x = mod(pos.x, map_size.x);
	int id = pid_at(pos);
	bool is_sea = sea_of(id);
	vec4 fl = texelFetch(flags, lut(id), 0);

	// Relief shading from the heightmap (the sprite's own texture).
	vec2 tx = 1.0 / vec2(textureSize(TEXTURE, 0));
	float h = texture(TEXTURE, UV).r;
	float hl = texture(TEXTURE, UV - vec2(tx.x, 0.0)).r, hr = texture(TEXTURE, UV + vec2(tx.x, 0.0)).r;
	float hu = texture(TEXTURE, UV - vec2(0.0, tx.y)).r, hd = texture(TEXTURE, UV + vec2(0.0, tx.y)).r;
	vec3 n = normalize(vec3((hl - hr) * 10.0, (hu - hd) * 10.0, 1.0));
	float light = clamp(dot(n, normalize(vec3(-0.6, -0.7, 0.9))), 0.0, 1.0);
	float paper = vnoise(pos * 0.045) * 0.5 + vnoise(pos * 0.19) * 0.3 + vnoise(pos * 0.8) * 0.2;

	vec4 pc = texelFetch(palette, lut(id), 0);
	int own = owner_of(id);
	vec3 col;
	if (is_sea) {
		float depth = clamp((sea_level - h) / sea_level, 0.0, 1.0);
		col = mix(vec3(0.62, 0.72, 0.72), vec3(0.28, 0.40, 0.49), smoothstep(0.0, 0.7, depth));
		col = mix(col, pc.rgb, pc.a);
		col *= 0.96 + 0.08 * paper;
	} else {
		col = pc.rgb;
		int ctl = controller_of(id);
		if (ctl != own && ctl >= 0) {
			// Occupied: stripes of the occupier's colour, constant width on screen.
			float stripe = fract((pos.x + pos.y) * zoom / 14.0);
			if (stripe < 0.45) col = texelFetch(country_colors, lut(ctl), 0).rgb;
		}
		col *= mix(0.78, 1.10, light);
		col *= 0.92 + 0.1 * paper;
	}

	// Borders: compare with neighbouring map pixels a fixed number of screen pixels away.
	float w = 1.0 / max(zoom, 0.0001);
	bool interior = pid_at(pos + vec2(2.4 * w, 0.0)) == id && pid_at(pos - vec2(2.4 * w, 0.0)) == id
		&& pid_at(pos + vec2(0.0, 2.4 * w)) == id && pid_at(pos - vec2(0.0, 2.4 * w)) == id;
	if (!interior) {
		float prov_edge = 0.0, country_edge = 0.0, coast_edge = 0.0;
		for (int i = 0; i < 8; i++) {
			int n1 = pid_at(pos + DIRS[i] * w * 1.1);
			if (n1 != id) {
				if (sea_of(n1) != is_sea) coast_edge += 1.0;
				else prov_edge += 1.0;
			}
			int n2 = pid_at(pos + DIRS[i] * w * 2.4);
			if (n2 != id && !is_sea && !sea_of(n2) && owner_of(n2) != own) country_edge += 1.0;
		}
		float prov_alpha = is_sea ? smoothstep(0.9, 2.0, zoom) * 0.18 : smoothstep(0.3, 0.8, zoom) * 0.38;
		col = mix(col, col * 0.45, min(1.0, prov_edge / 3.0) * prov_alpha);
		col = mix(col, vec3(0.13, 0.10, 0.08), min(1.0, country_edge / 3.0) * 0.82);
		col = mix(col, vec3(0.22, 0.20, 0.17), min(1.0, coast_edge / 2.0) * 0.8);
		if (id == selected_id && prov_edge + coast_edge > 0.0) col = mix(col, vec3(1.0, 0.95, 0.75), 0.85);
	}

	if (fl.g > 0.5) col = mix(col, vec3(1.0, 0.86, 0.36), 0.38);
	if (id == selected_id) col = mix(col, vec3(1.0), 0.16 + 0.06 * sin(time_s * 4.0));
	else if (id == hover_id) col = mix(col, vec3(1.0), 0.12);

	COLOR = vec4(col, 1.0);
}
