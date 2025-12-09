shader_type canvas_item;

// Screen texture for Godot 4
uniform sampler2D SCREEN_TEXTURE : hint_screen_texture, filter_linear_mipmap;

// Vignette settings
uniform float vignette_intensity : hint_range(0.0, 1.0) = 0.5;
uniform float vignette_smoothness : hint_range(0.0, 1.0) = 0.5;

// Color grading
uniform float contrast : hint_range(0.5, 2.0) = 1.2;
uniform float saturation : hint_range(0.0, 2.0) = 0.85;
uniform float brightness : hint_range(-0.3, 0.3) = -0.1;

// Atmospheric effects
uniform float fog_intensity : hint_range(0.0, 0.5) = 0.15;
uniform vec3 fog_color : source_color = vec3(0.1, 0.12, 0.15);

// Grain/noise
uniform float grain_amount : hint_range(0.0, 0.2) = 0.03;
uniform float grain_speed : hint_range(0.0, 10.0) = 1.0;

// Chromatic aberration (optional, subtle)
uniform float aberration_amount : hint_range(0.0, 0.01) = 0.002;

// Random function for grain
float random(vec2 uv) {
    return fract(sin(dot(uv, vec2(12.9898, 78.233))) * 43758.5453);
}

// Apply contrast
vec3 apply_contrast(vec3 color, float contrast_amount) {
    return ((color - 0.5) * contrast_amount) + 0.5;
}

// Apply saturation
vec3 apply_saturation(vec3 color, float sat) {
    float gray = dot(color, vec3(0.299, 0.587, 0.114));
    return mix(vec3(gray), color, sat);
}

void fragment() {
    vec2 uv = SCREEN_UV;
    vec2 center_uv = uv - 0.5;
    
    // Chromatic aberration (subtle RGB split)
    float r = texture(SCREEN_TEXTURE, uv + vec2(aberration_amount, 0.0)).r;
    float g = texture(SCREEN_TEXTURE, uv).g;
    float b = texture(SCREEN_TEXTURE, uv - vec2(aberration_amount, 0.0)).b;
    vec3 color = vec3(r, g, b);
    
    // Apply brightness
    color += brightness;
    
    // Apply contrast
    color = apply_contrast(color, contrast);
    
    // Apply saturation (desaturate for darker mood)
    color = apply_saturation(color, saturation);
    
    // Vignette effect
    float dist = length(center_uv);
    float vignette = smoothstep(vignette_intensity, vignette_intensity - vignette_smoothness, dist);
    color *= vignette;
    
    // Atmospheric fog overlay
    float fog = fog_intensity * (1.0 - vignette);
    color = mix(color, fog_color, fog);
    
    // Film grain
    float grain = random(uv + TIME * grain_speed) * grain_amount;
    color += grain - (grain_amount * 0.5);
    
    // Ensure we don't go out of bounds
    color = clamp(color, 0.0, 1.0);
    
    COLOR = vec4(color, 1.0);
}
