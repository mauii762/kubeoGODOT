shader_type sky;
render_mode use_half_res_pass;

group_uniforms clouds;

uniform bool isMobile = false;

uniform sampler2D cloud_shape_sampler : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D cloud_noise_sampler : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D cloud_curves;

uniform int clouds_samples : hint_range(8, 32, 8) = 16;
uniform int shadow_sample : hint_range(1, 4, 1) = 4;

uniform float clouds_density : hint_range(0.0, 1.0, 0.1) = 0.5;
uniform float clouds_scale : hint_range(0.5, 1.5, 0.1) = 1.0;
uniform float clouds_smoothness : hint_range(0.01, 0.1, 0.01) = 0.035;
uniform vec3 clouds_light_color : source_color;
uniform float clouds_shadow_intensity : hint_range(0.1, 10.0, 0.1) = 1.0;

group_uniforms high_clouds;

uniform sampler2D high_clouds_sampler;
uniform float high_clouds_density : hint_range(0.0, 1.0, 0.05) = 0.0;

group_uniforms sky;

uniform vec3 top_color : source_color = vec3(1.0);
uniform vec3 bottom_color : source_color = vec3(1.0);
uniform vec3 sun_scatter : source_color = vec3(1.0);

group_uniforms astro;

uniform vec3 astro_tint : source_color;
uniform sampler2D astro_sampler : repeat_disable, filter_linear_mipmap;
uniform float astro_scale : hint_range(0.1, 10.0, 0.1) = 1.0;
uniform float astro_intensity : hint_range(1.0, 3.0, 0.1) = 1.0;

group_uniforms stars;

uniform float stars_intensity : hint_range(0.0, 5.0, 0.1) = 0.0;

group_uniforms shooting_stars;

uniform float shooting_stars_intensity : hint_range(0.0, 10.0, 0.1) = 0.0;
uniform sampler2D shooting_star_sampler : filter_linear, repeat_disable;
uniform vec3 shooting_star_tint : source_color;

// Pre-computed constants
const float INV_43758 = 1.0 / 43758.5453123;
const vec3 HASH_MULT1 = vec3(127.1, 311.7, 74.7);
const vec3 HASH_MULT2 = vec3(269.5, 183.3, 246.1);
const vec3 HASH_MULT3 = vec3(113.5, 271.9, 124.6);
const vec3 VORONOI_ID = vec3(1.0, 57.0, 113.0);
const float CLOUD_TIME_SCALE = 0.001;
const float CLOUD_SMALL_TIME_SCALE = -0.005;

float rand(float n) {
    return fract(sin(n) * 43758.5453123);
}

// Optimized hash function with fewer operations
vec3 hash(vec3 x) {
    x = vec3(dot(x, HASH_MULT1), dot(x, HASH_MULT2), dot(x, HASH_MULT3));
    return fract(sin(x) * 43758.5453123);
}

// Optimized voronoi with early exit and reduced operations
vec3 voronoi(vec3 x) {
    vec3 p = floor(x);
    vec3 f = fract(x);

    float id = 0.0;
    vec2 res = vec2(100.0);

    // Unrolled loop for better performance
    for(int k = -1; k <= 1; k++) {
        for(int j = -1; j <= 1; j++) {
            for(int i = -1; i <= 1; i++) {
                vec3 b = vec3(float(i), float(j), float(k));
                vec3 r = b - f + hash(p + b);
                float d = dot(r, r);

                if(d < res.x) {
                    id = dot(p + b, VORONOI_ID);
                    res = vec2(d, res.x);
                } else if(d < res.y) {
                    res.y = d;
                }
            }
        }
    }
    return vec3(sqrt(res), abs(id));
}

// Optimized direction to matrix with fewer normalizations
mat3 direction_to_matrix(vec3 direction) {
    vec3 up = vec3(0.0, 1.0, 0.0);
    vec3 x_axis = cross(up, direction);
    float x_len = length(x_axis);
    x_axis = x_len > 0.0001 ? x_axis / x_len : vec3(1.0, 0.0, 0.0);
    vec3 y_axis = cross(direction, x_axis);
    return mat3(vec3(x_axis.x, y_axis.x, direction.x),
                vec3(x_axis.y, y_axis.y, direction.y),
                vec3(x_axis.z, y_axis.z, direction.z));
}

// Cache time calculations - mobile version uses static time for no animation
float cloud_density(vec3 p, float progress, float t_o, float t_o_small) {
    float noise = texture(cloud_noise_sampler, p.xy * 4.0 + t_o_small).x * 0.1 + 0.9;
    float clouds_shape = texture(cloud_shape_sampler, (p.xy + t_o) * clouds_scale).x;
    float height_curve = texture(cloud_curves, vec2(progress, 0.0)).x;
    float base_density = 1.0 - clouds_density;
    float density = smoothstep(base_density - clouds_smoothness,
                              base_density + clouds_smoothness,
                              clouds_shape * noise * height_curve);
    return density;
}

// Mobile optimized ray marching with reduced samples and early exits
vec2 cloud_ray_march(vec3 direction, vec3 sun_direction) {
    if (isMobile) {
        // Ultra-simplified mobile version - single sample
        float height = 0.06;
        vec3 sample_point = direction * height * 1.9;
        float density = cloud_density(sample_point, 0.5, 0.0, 0.0); // No time animation on mobile
        return vec2(clamp(density * 0.5, 0.0, 1.0), density * 0.3); // Reduced intensity
    }

    float density = 0.0;
    float light = 0.0;

    float height = 0.03;
    int loop_offset = clouds_samples * 3;
    float inv_samples = 1.0 / float(clouds_samples);
    float inv_shadow_samples = 1.0 / float(shadow_sample);

    // Cache time calculations outside loops
    float t_o = TIME * CLOUD_TIME_SCALE;
    float t_o_small = TIME * CLOUD_SMALL_TIME_SCALE;

    for(int i = loop_offset; i < clouds_samples + loop_offset; i++) {
        float progress = float(i) * inv_samples;
        vec3 sample_point = direction * height * progress;
        float point_density = cloud_density(sample_point, progress, t_o, t_o_small);
        density += point_density;

        float point_light = 0.0;
        for(int f = 0; f < shadow_sample; f++) {
            float shadow_progress = float(f) * inv_shadow_samples;
            vec3 shadow_offset = sun_direction * height * shadow_progress;
            point_light += cloud_density(sample_point + shadow_offset, progress, t_o, t_o_small);
        }
        light += point_light;
    }
    return vec2(clamp(density, 0.0, 1.0), light * inv_shadow_samples * inv_samples);
}

// Optimized random direction with fewer trig functions
vec3 random_direction(float seed) {
    float phi = rand(seed) * PI;
    float costheta = rand(seed + 100.0) * 2.0 - 1.0;
    float sintheta = sqrt(1.0 - costheta * costheta);
    float sinphi, cosphi;
    sinphi = sin(phi);
    cosphi = cos(phi);
    return vec3(sintheta * cosphi, sintheta * sinphi, costheta);
}

// Mobile optimized shooting star - disabled on mobile
float get_shooting_star(vec3 eyedir) {
    if (isMobile) {
        return 0.0; // Disable shooting stars on mobile
    }

    float shooting_star = 0.0;

    for(int i = 0; i < 4; i++) {
        float base_rand = rand(float(i));
        float time = TIME + base_rand * 2.0;
        float duration = 0.5 + base_rand;
        float seed = floor(time / duration) * duration + base_rand;
        float progress = mod(time, duration) / duration;
        float rand_value = rand(seed + 100.0);
        float rand_scale = base_rand * 10.0;
        float a = rand_value * 0.8;

        // Cache sin/cos
        float sina = sin(a);
        float cosa = cos(a);
        mat3 angle = mat3(vec3(cosa, -sina, 0.0), vec3(sina, cosa, 0.0), vec3(0.0, 0.0, 1.0));

        vec3 shooting_dir = direction_to_matrix(random_direction(seed)) * angle * eyedir;
        vec2 shooting_uv = (shooting_dir.xy + vec2(0.0, progress * 0.4)) * (8.0 + rand_scale) + vec2(0.5);

        // Optimized bounds check
        vec2 bounds_check = clamp(shooting_uv * (1.0 - shooting_uv), 0.0, 1.0);
        float shooting_mask = ceil(bounds_check.x * bounds_check.y) * ceil(shooting_dir.z);

        shooting_star = clamp(shooting_star + texture(shooting_star_sampler, shooting_uv).x
                             * sin(progress * PI) * shooting_mask * rand_value, 0.0, 1.0);
    }
    return shooting_star;
}

void sky() {
    // Cache commonly used values
    float eyedir_y = EYEDIR.y;
    float horizon_mask = abs(eyedir_y);
    float bottom_mask = smoothstep(0.5, 0.45, SKY_COORDS.y);

    // Mobile optimizations - simplified sky
    if (isMobile) {
        // Simple gradient sky only
        vec3 sky_color = mix(bottom_color.rgb, top_color.rgb, clamp(eyedir_y, 0.0, 1.0));
        
        // Basic sun scatter effect (no animation)
        sky_color += sun_scatter * (1.0 - horizon_mask) * 0.5;
        
        // Simple astro (sun/moon) without complex calculations
        vec3 dir = direction_to_matrix(LIGHT0_DIRECTION) * EYEDIR;
        if(dir.z > 0.0) {
            vec2 astro_uv = (-dir.xy / dir.z) * astro_scale + vec2(0.5);
            if(astro_uv.x >= 0.0 && astro_uv.x <= 1.0 && astro_uv.y >= 0.0 && astro_uv.y <= 1.0) {
                vec4 astro_color = texture(astro_sampler, astro_uv);
                sky_color = mix(sky_color, astro_color.rgb * astro_intensity * astro_tint,
                               astro_color.a * bottom_mask);
            }
        }
        
        

        // Mobile clouds - ultra simplified
        if (AT_HALF_RES_PASS) {
            if(eyedir_y > 0.0) {
                vec3 clouds_direction = vec3(EYEDIR.xz / eyedir_y, 1.0);
                // Single sample cloud density
                float cloud_simple = cloud_density(clouds_direction * 0.015, 0.5, 0.0, 0.0);
                
                COLOR = mix(bottom_color, clouds_light_color, 0.8);
                ALPHA = clamp(cloud_simple * horizon_mask * bottom_mask * 5.0, 0.0, 1.0);
            } else {
                COLOR = bottom_color;
                ALPHA = 0.0;
            }
        } else {
            COLOR.rgb = mix(sky_color, HALF_RES_COLOR.rgb, HALF_RES_COLOR.a);
        }
    }

    // Desktop version - full quality with animations
    // Astro calculations - early exit if behind viewer
    vec3 dir = direction_to_matrix(LIGHT0_DIRECTION) * EYEDIR;
    vec4 astro_color = vec4(0.0);
    float astro_mask = 0.0;

    if(dir.z > 0.0) {
        vec2 astro_uv = (-dir.xy / dir.z) * astro_scale + vec2(0.5);
        vec2 astro_bounds = clamp(astro_uv * (1.0 - astro_uv), 0.0, 1.0);
        astro_mask = ceil(astro_bounds.x * astro_bounds.y);
        if(astro_mask > 0.0) {
            astro_color = texture(astro_sampler, astro_uv);
        }
    }

    // Sky color calculation
    vec3 sky_gradient = mix(bottom_color.rgb, top_color.rgb, clamp(eyedir_y, 0.0, 1.0));
    vec3 sunset_color = sun_scatter * (1.0 - horizon_mask);
    vec3 sky_color = clamp(sky_gradient + sunset_color, 0.0, 1.0);

    // Stars - only calculate if intensity > 0
    if(stars_intensity > 0.0) {
        vec2 stars = voronoi(EYEDIR * 25.0).xz;
        float star_twinkle = (1.0 + sin(TIME + stars.y)) * 0.025 + 0.025;
        sky_color += smoothstep(star_twinkle, 0.0, stars.x) * stars_intensity;
    }

    // Shooting stars - only calculate if intensity > 0
    if(shooting_stars_intensity > 0.0) {
        sky_color += get_shooting_star(EYEDIR) * shooting_stars_intensity * shooting_star_tint;
    }

    // Add astro - only if mask is active
    if(astro_mask > 0.0) {
        sky_color = mix(sky_color, astro_color.rgb * astro_intensity * astro_tint,
                       astro_color.a * astro_mask * bottom_mask);
    }

    // High clouds - only calculate if density > 0
    if(high_clouds_density > 0.0) {
        vec2 high_clouds_uv = (EYEDIR.xz / clamp(eyedir_y, 0.001, 1.0)) * 0.25 + TIME * CLOUD_TIME_SCALE;
        float high_clouds_mask = texture(high_clouds_sampler, high_clouds_uv).x;
        sky_color = mix(sky_color, clouds_light_color,
                       smoothstep(0.0, 1.0, high_clouds_mask) * horizon_mask * bottom_mask * high_clouds_density);
    }

    // Clouds rendering
    if (AT_HALF_RES_PASS) {
        if(eyedir_y > 0.0) {
            vec3 clouds_direction = vec3(EYEDIR.xz / eyedir_y, 1.0);
            vec2 clouds = cloud_ray_march(clouds_direction, LIGHT0_DIRECTION);

            COLOR = mix(bottom_color, clouds_light_color, exp(-clouds.y * clouds_shadow_intensity));
            ALPHA = 1.0 - exp(-clouds.x * horizon_mask * bottom_mask * 10.0);
        } else {
            COLOR = bottom_color;
            ALPHA = 0.0;
        }
    } else {
        COLOR.rgb = mix(sky_color, HALF_RES_COLOR.rgb, HALF_RES_COLOR.a);
    }
}