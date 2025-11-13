extends Node2D
class_name DynamicForeground

# Dynamic foreground system - creates animated overlay effects
# that parallax with camera movement and add atmosphere

@export_group("Foreground Layers")
@export var num_layers: int = 3  # How many parallax layers
@export var enable_particles: bool = true  # Floating particles (dust, leaves, etc.)
@export var enable_fog: bool = true  # Moving fog/mist layers
@export var enable_grass_sway: bool = true  # Animated grass tufts

@export_group("Parallax Settings")
@export var parallax_strength: float = 0.3  # How much layers move (0-1)
@export var layer_speed_multiplier: float = 1.5  # Speed difference between layers

@export_group("Particle Settings")
@export var particle_density: int = 50  # Number of particles per layer
@export var particle_speed: Vector2 = Vector2(10, 5)  # Drift speed
@export var particle_size: Vector2 = Vector2(2, 4)  # Min/max size

@export_group("Fog Settings")
@export var fog_color: Color = Color(1, 1, 1, 0.1)  # Semi-transparent white
@export var fog_speed: float = 20.0
@export var fog_scale: Vector2 = Vector2(2, 2)

@export_group("Visual")
@export var foreground_tint: Color = Color(1, 1, 1, 0.8)  # Slight transparency

var camera: Camera2D
var layers: Array[ParallaxLayer] = []
var particle_systems: Array = []

func _ready():
	# Find camera
	find_camera()
	
	# Setup parallax background structure
	setup_parallax_layers()
	
	# Add effects
	if enable_particles:
		create_particle_layers()
	
	if enable_fog:
		create_fog_layers()
	
	if enable_grass_sway:
		setup_grass_animation()

func find_camera():
	# Try to find camera in scene
	camera = get_viewport().get_camera_2d()
	
	if not camera:
		# Try to find player with camera
		var player = get_tree().get_first_node_in_group("player")
		if player:
			camera = player.get_node_or_null("Camera2D")

func setup_parallax_layers():
	# Create parallax background node structure
	var parallax_bg = ParallaxBackground.new()
	parallax_bg.name = "ForegroundParallax"
	parallax_bg.scroll_ignore_camera_zoom = false
	add_child(parallax_bg)
	
	# Create multiple layers at different depths
	for i in range(num_layers):
		var layer = ParallaxLayer.new()
		layer.name = "ForegroundLayer" + str(i)
		
		# Each layer moves at different speed (farther = slower)
		var speed_factor = 1.0 + (i * 0.2 * parallax_strength)
		layer.motion_scale = Vector2(speed_factor, speed_factor)
		layer.motion_offset = Vector2(randf_range(-100, 100), randf_range(-100, 100))
		
		# Z-index to appear in front
		layer.z_index = 10 + i
		
		parallax_bg.add_child(layer)
		layers.append(layer)

func create_particle_layers():
	# Add floating particles to each layer
	for i in range(layers.size()):
		var particles = CPUParticles2D.new()
		particles.name = "Particles" + str(i)
		
		# Particle appearance
		particles.emitting = true
		particles.amount = particle_density
		particles.lifetime = randf_range(3, 6)
		particles.preprocess = 2.0
		particles.explosiveness = 0.0
		particles.randomness = 0.5
		
		# Emission shape - large rectangle covering screen
		particles.emission_shape = CPUParticles2D.EMISSION_SHAPE_RECTANGLE
		particles.emission_rect_extents = Vector2(1000, 600)
		
		# Movement
		particles.direction = Vector2(1, 0.2)
		particles.spread = 30
		particles.gravity = Vector2(0, 0)
		particles.initial_velocity_min = particle_speed.x * (1 + i * 0.3)
		particles.initial_velocity_max = particle_speed.y * (1 + i * 0.3)
		
		# Visual
		particles.scale_amount_min = particle_size.x
		particles.scale_amount_max = particle_size.y
		particles.color = Color(1, 1, 1, 0.3 - i * 0.1)  # Fade with distance
		
		# Add to parallax layer
		layers[i].add_child(particles)
		particle_systems.append(particles)

func create_fog_layers():
	# Create moving fog/mist overlays
	for i in range(layers.size()):
		var fog_sprite = Sprite2D.new()
		fog_sprite.name = "Fog" + str(i)
		
		# Create simple fog texture
		var fog_texture = create_fog_texture(i)
		fog_sprite.texture = fog_texture
		fog_sprite.modulate = fog_color
		fog_sprite.scale = fog_scale
		fog_sprite.centered = true
		
		# Offset each fog layer
		fog_sprite.position = Vector2(randf_range(-200, 200), randf_range(-100, 100))
		
		layers[i].add_child(fog_sprite)
		
		# Animate fog movement
		animate_fog(fog_sprite, i)

func create_fog_texture(layer_index: int) -> ImageTexture:
	# Generate simple fog/cloud texture
	var size = 512
	var image = Image.create(size, size, false, Image.FORMAT_RGBA8)
	
	# Simple gradient circle for fog effect
	for x in range(size):
		for y in range(size):
			var dist = Vector2(x - size/2, y - size/2).length()
			var normalized_dist = dist / (size / 2)
			var alpha = max(0, 1.0 - normalized_dist) * 0.5
			
			# Add some noise
			alpha *= randf_range(0.7, 1.0)
			
			image.set_pixel(x, y, Color(1, 1, 1, alpha))
	
	return ImageTexture.create_from_image(image)

func animate_fog(fog_sprite: Sprite2D, layer_index: int):
	# Create infinite drifting animation
	var tween = create_tween()
	tween.set_loops()
	
	var speed_mult = 1.0 + layer_index * 0.2
	var distance = Vector2(300, 100) * speed_mult
	
	tween.tween_property(fog_sprite, "position", 
		fog_sprite.position + distance, 
		fog_speed / speed_mult)
	tween.tween_property(fog_sprite, "position", 
		fog_sprite.position, 
		fog_speed / speed_mult)

func setup_grass_animation():
	# This would animate grass tiles if you have them
	# For now, just set up the system
	pass

func _process(delta):
	# Update parallax based on camera position
	if camera:
		update_parallax_offset()

func update_parallax_offset():
	# Smooth parallax movement following camera
	var cam_pos = camera.get_screen_center_position()
	
	for i in range(layers.size()):
		var layer_speed = 1.0 + (i * 0.1)
		# Layers move at different speeds based on depth
		layers[i].motion_offset = -cam_pos * parallax_strength * layer_speed

# Utility: Add custom foreground element
func add_foreground_element(element: Node2D, layer_index: int = 0):
	if layer_index < layers.size():
		layers[layer_index].add_child(element)

# Utility: Change effect intensity
func set_intensity(intensity: float):
	parallax_strength = clamp(intensity, 0.0, 1.0)
	
	for i in range(particle_systems.size()):
		var particles = particle_systems[i]
		particles.modulate.a = 0.3 * intensity

# Utility: Enable/disable effects
func toggle_particles(enabled: bool):
	for particles in particle_systems:
		particles.emitting = enabled

func toggle_fog(enabled: bool):
	for layer in layers:
		var fog = layer.get_node_or_null("Fog" + str(layers.find(layer)))
		if fog:
			fog.visible = enabled
