shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D studs_normal : hint_roughness_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D brick_normal : hint_roughness_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D concrete_normal : hint_roughness_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D diamond_plate_normal : hint_roughness_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D fabric_normal : hint_roughness_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D grass_normal : hint_roughness_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D wood_normal : hint_roughness_normal, filter_linear_mipmap, repeat_enable;


uniform float normal_scale : hint_range(-16.0, 16.0);
varying vec3 uv1_triplanar_pos;

uniform float uv1_blend_sharpness : hint_range(0.0, 150.0, 0.001);
varying vec3 uv1_power_normal;

// 0 => Studs
// 1 => Brick
// 2 => Grass
// 3 => Fabric
// 4 => Wood
// 5 => Concrete
// 6 => DiamondPlate
varying flat int using_texture;

uniform vec3 uv1_scale;
uniform vec3 uv1_offset;
uniform sampler2D texture_albedo : source_color, filter_linear_mipmap, repeat_enable;

vec4 triplanar_texture(sampler2D p_sampler, vec3 p_weights, vec3 p_triplanar_pos) {
	vec4 samp = vec4(0.0);
	samp += texture(p_sampler, p_triplanar_pos.xy) * p_weights.z;
	samp += texture(p_sampler, p_triplanar_pos.xz) * p_weights.y;
	samp += texture(p_sampler, p_triplanar_pos.zy * vec2(-1.0, 1.0)) * p_weights.x;
	return samp;
}

vec3 get_corresponding_texture(vec3 p_weights, vec3 p_triplanar_pos) {
	switch(using_texture)
	{
		case 0: return triplanar_texture(studs_normal, p_weights, p_triplanar_pos).rgb;
		case 1: return triplanar_texture(brick_normal, p_weights, p_triplanar_pos).rgb;
		case 2: return triplanar_texture(grass_normal, p_weights, p_triplanar_pos).rgb;
		case 3: return triplanar_texture(fabric_normal, p_weights, p_triplanar_pos).rgb;
		case 4: return triplanar_texture(wood_normal, p_weights, p_triplanar_pos).rgb;
		case 5: return triplanar_texture(concrete_normal, p_weights, p_triplanar_pos).rgb;
		case 6: return triplanar_texture(diamond_plate_normal, p_weights, p_triplanar_pos).rgb;

		default: return vec3(0, 0, 0);
	}
}

void fragment() {
	ALBEDO = COLOR.rgb;

	//\ALPHA = COLOR.a;

	NORMAL_MAP = get_corresponding_texture(uv1_power_normal, uv1_triplanar_pos);
	NORMAL_MAP_DEPTH = normal_scale;
}

vec3 scale_from_world_matrix(mat4 m) {
    return vec3(
        length(m[0].xyz), // X scale
        length(m[1].xyz), // Y scale
        length(m[2].xyz)  // Z scale
    );
}

void vertex() {
    vec3 normal = NORMAL;
    vec3 vef = scale_from_world_matrix(MODEL_MATRIX);

    TANGENT = vec3(0.0, 0.0, -1.0) * abs(normal.x);
    TANGENT += vec3(1.0, 0.0, 0.0) * abs(normal.y);
    TANGENT += vec3(1.0, 0.0, 0.0) * abs(normal.z);
    TANGENT = normalize(TANGENT);

    BINORMAL = vec3(0.0, 1.0, 0.0) * abs(normal.x);
    BINORMAL += vec3(0.0, 0.0, -1.0) * abs(normal.y);
    BINORMAL += vec3(0.0, 1.0, 0.0) * abs(normal.z);
    BINORMAL = normalize(BINORMAL);

	using_texture = int(floor(INSTANCE_CUSTOM.x * 6.0 + 0.5));

    vec3 local_uv1_scale = (using_texture > 0) ? vec3(0.6, 0.6, 0.6) : uv1_scale;

    // UV1 Triplanar: Enabled
    uv1_power_normal = pow(abs(NORMAL), vec3(uv1_blend_sharpness));
    uv1_triplanar_pos = VERTEX * (local_uv1_scale * vef) + uv1_offset;
    uv1_power_normal /= dot(uv1_power_normal, vec3(1.0));
    uv1_triplanar_pos *= vec3(1.0, -1.0, 1.0);


}
