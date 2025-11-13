extends CanvasLayer
class_name SimpleForeground

# Simpler foreground system using CanvasLayer
# Creates animated overlay without ParallaxBackground complexity

@export_group("Effects")
@export var enable_floating_particles: bool = true
@export var enable_screen_overlay: bool = true
@export var enable_vignette: bool = true

@export_group("Particle Settings")
@export var particle_count: int = 30
@export var particle_texture: Texture2D  # Assign a small sprite (4x4 px white circle)
@export var particle_colors: Array[Color] = [Color.WHITE, Color(0.9, 0.9, 1.0)]
@export var drift_speed: Vector2 = Vector2(20, 10)

@export_group("Overlay Settings")
@export var overlay_color: Color = Color(0.1, 0.15, 0.2, 0.1)  # Subtle blue tint
@export var overlay_animate: bool = true
@export var animation_speed: float = 2.0

@export_group("Vignette Settings")
@export var vignette_intensity: float = 0.3
@export var vignette_size: float = 0.7

var particles: Array[Sprite2D] = []
var overlay_rect: ColorRect
var vignette_rect: ColorRect
var animation_time: float = 0.0

func _ready():
	# Set layer to appear in front
	layer = 10
	
	if enable_floating_particles:
		create_particles()
	
	if enable_screen_overlay:
		create_overlay()
	
	if enable_vignette:
		create_vignette()

func create_particles():
	# Create floating particle sprites
	for i in range(particle_count):
		var particle = Sprite2D.new()
		
		# Use texture or create simple colored rect
		if particle_texture:
			particle.texture = particle_texture
		else:
			# Create simple circle texture
			particle.texture = create_circle_texture()
		
		# Random starting position
		var viewport_size = get_viewport().get_visible_rect().size
		particle.position = Vector2(
			randf() * viewport_size.x,
			randf() * viewport_size.y
		)
		
		# Random size
		particle.scale = Vector2.ONE * randf_range(0.5, 2.0)
		
		# Random color from palette
		particle.modulate = particle_colors[randi() % particle_colors.size()]
		particle.modulate.a = randf_range(0.2, 0.5)
		
		# Store velocity in metadata
		particle.set_meta("velocity", Vector2(
			randf_range(-drift_speed.x, drift_speed.x),
			randf_range(-drift_speed.y, drift_speed.y)
		))
		
		add_child(particle)
		particles.append(particle)

func create_circle_texture() -> ImageTexture:
	# Create simple 8x8 circle sprite
	var size = 8
	var image = Image.create(size, size, false, Image.FORMAT_RGBA8)
	
	for x in range(size):
		for y in range(size):
			var dist = Vector2(x - size/2, y - size/2).length()
			var alpha = 1.0 if dist < size/2 else 0.0
			image.set_pixel(x, y, Color(1, 1, 1, alpha))
	
	return ImageTexture.create_from_image(image)

func create_overlay():
	# Full screen color overlay
	overlay_rect = ColorRect.new()
	overlay_rect.color = overlay_color
	overlay_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	overlay_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(overlay_rect)

func create_vignette():
	# Vignette effect around screen edges
	vignette_rect = ColorRect.new()
	vignette_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	vignette_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	
	# Create vignette shader material
	var shader_code = """
shader_type canvas_item;

uniform float intensity = 0.3;
uniform float size = 0.7;

void fragment() {
	vec2 uv = UV;
	vec2 center = vec2(0.5, 0.5);
	float dist = distance(uv, center);
	float vignette = smoothstep(size, size - 0.3, dist);
	COLOR = vec4(0.0, 0.0, 0.0, (1.0 - vignette) * intensity);
}
"""
	
	var shader = Shader.new()
	shader.code = shader_code
	
	var material = ShaderMaterial.new()
	material.shader = shader
	material.set_shader_parameter("intensity", vignette_intensity)
	material.set_shader_parameter("size", vignette_size)
	
	vignette_rect.material = material
	add_child(vignette_rect)

func _process(delta):
	animation_time += delta
	
	# Update particles
	update_particles(delta)
	
	# Animate overlay
	if enable_screen_overlay and overlay_animate and overlay_rect:
		animate_overlay(delta)

func update_particles(delta):
	var viewport_size = get_viewport().get_visible_rect().size
	
	for particle in particles:
		var velocity = particle.get_meta("velocity") as Vector2
		
		# Move particle
		particle.position += velocity * delta
		
		# Wrap around screen edges
		if particle.position.x < -50:
			particle.position.x = viewport_size.x + 50
		elif particle.position.x > viewport_size.x + 50:
			particle.position.x = -50
		
		if particle.position.y < -50:
			particle.position.y = viewport_size.y + 50
		elif particle.position.y > viewport_size.y + 50:
			particle.position.y = -50
		
		# Subtle pulsing
		var pulse = sin(animation_time * 2.0 + particle.position.x * 0.01) * 0.1 + 1.0
		particle.scale = Vector2.ONE * particle.get_meta("base_scale", 1.0) * pulse

func animate_overlay(delta):
	# Pulse overlay slightly
	var pulse = sin(animation_time * animation_speed) * 0.05
	overlay_rect.modulate.a = overlay_color.a + pulse

# Public API
func set_particle_speed(speed: Vector2):
	drift_speed = speed
	for particle in particles:
		particle.set_meta("velocity", Vector2(
			randf_range(-speed.x, speed.x),
			randf_range(-speed.y, speed.y)
		))

func set_overlay_intensity(intensity: float):
	if overlay_rect:
		var new_color = overlay_color
		new_color.a = intensity
		overlay_rect.color = new_color

func set_vignette_intensity(intensity: float):
	if vignette_rect and vignette_rect.material:
		vignette_rect.material.set_shader_parameter("intensity", intensity)
