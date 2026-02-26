shader_type canvas_item;

uniform float speed : hint_range(0.0, 5.0) = 1.6;
uniform vec2 direction = vec2(-1.0, -1.0);
uniform float scale : hint_range(0.1, 10.0) = 1.8;
uniform float transparency : hint_range(0.0, 1.0) = 0.3;
uniform float shiver_intensity : hint_range(0.0, 1.0) = 0.2;
uniform float shiver_speed : hint_range(0.1, 10.0) = 7.0;

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(12.9898,78.233))) * 43758.5453);
}

void fragment() {
    vec2 offset = direction * TIME * speed * 0.1;
    vec2 scaled_uv = UV * scale + offset;

    vec2 tile_id = floor(scaled_uv);
    vec2 tile_uv = fract(scaled_uv);

    float tile_seed = hash(tile_id);

    vec2 shiver = vec2(
        sin(TIME * shiver_speed + tile_seed * 6.28),
        cos(TIME * shiver_speed + tile_seed * 6.28)
    ) * shiver_intensity * 0.5;

    vec2 final_uv = tile_id + tile_uv + shiver;

    COLOR = texture(TEXTURE, final_uv);
    COLOR.a *= transparency;
}
