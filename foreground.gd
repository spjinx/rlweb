extends CanvasLayer
@export var enable_floating_particles: bool = true
@export var enable_screen_overlay: bool = true
@export var enable_vignette: bool = true
@export var particle_count: int = 30
@export var drift_speed: Vector2 = Vector2(20, 10)
@export var overlay_color: Color = Color(0.1, 0.15, 0.2, 0.1)
@export var vignette_intensity: float = 0.3
var particles: Array[Sprite2D] = []
var overlay_rect: ColorRect
var animation_time: float = 0.0
func _ready():
	layer = 10
	if enable_floating_particles: create_particles()
	if enable_screen_overlay: create_overlay()
	if enable_vignette: create_vignette()
func create_particles():
	for i in range(particle_count):
		var particle = Sprite2D.new()
		particle.texture = create_circle_texture()
		var viewport_size = get_viewport().get_visible_rect().size
		particle.position = Vector2(randf() * viewport_size.x, randf() * viewport_size.y)
		particle.scale = Vector2.ONE * randf_range(0.5, 2.0)
		particle.modulate = Color(1, 1, 1, randf_range(0.2, 0.5))
		particle.set_meta("velocity", Vector2(randf_range(-drift_speed.x, drift_speed.x), randf_range(-drift_speed.y, drift_speed.y)))
		add_child(particle)
		particles.append(particle)
func create_circle_texture() -> ImageTexture:
	var size = 8
	var image = Image.create(size, size, false, Image.FORMAT_RGBA8)
	for x in range(size):
		for y in range(size):
			var dist = Vector2(x - size/2, y - size/2).length()
			var alpha = 1.0 if dist < size/2 else 0.0
			image.set_pixel(x, y, Color(1, 1, 1, alpha))
	return ImageTexture.create_from_image(image)
func create_overlay():
	overlay_rect = ColorRect.new()
	overlay_rect.color = overlay_color
	overlay_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	overlay_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(overlay_rect)
func create_vignette():
	var vignette_rect = ColorRect.new()
	vignette_rect.set_anchors_preset(Control.PRESET_FULL_RECT)
	vignette_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var shader_code = "shader_type canvas_item;uniform float intensity=0.3;void fragment(){vec2 center=vec2(0.5);float dist=distance(UV,center);float v=smoothstep(0.7,0.4,dist);COLOR=vec4(0,0,0,(1.0-v)*intensity);}"
	var shader = Shader.new()
	shader.code = shader_code
	var material = ShaderMaterial.new()
	material.shader = shader
	material.set_shader_parameter("intensity", vignette_intensity)
	vignette_rect.material = material
	add_child(vignette_rect)
func _process(delta):
	animation_time += delta
	update_particles(delta)
func update_particles(delta):
	var viewport_size = get_viewport().get_visible_rect().size
	for particle in particles:
		var velocity = particle.get_meta("velocity") as Vector2
		particle.position += velocity * delta
		if particle.position.x < -50: particle.position.x = viewport_size.x + 50
		elif particle.position.x > viewport_size.x + 50: particle.position.x = -50
		if particle.position.y < -50: particle.position.y = viewport_size.y + 50
		elif particle.position.y > viewport_size.y + 50: particle.position.y = -50
