extends CharacterBody2D

@onready var sprite: AnimatedSprite2D = $AnimatedSprite2D
@onready var walk_sound: AudioStreamPlayer2D = $WalkSound
@onready var run_sound: AudioStreamPlayer2D = $RunSound

var speed_walk := 100.0
var speed_run := 200.0
var is_running := false

var step_timer := 0.0
var walk_step_delay := 0.35
var run_step_delay  := 0.20


func _process(delta):
	handle_input()
	move_and_animate(delta)
	handle_footsteps(delta)


func handle_input():
	velocity = Vector2.ZERO

	if Input.is_action_pressed("ui_left"):
		velocity.x -= 1
	if Input.is_action_pressed("ui_right"):
		velocity.x += 1
	if Input.is_action_pressed("ui_up"):
		velocity.y -= 1
	if Input.is_action_pressed("ui_down"):
		velocity.y += 1

	is_running = Input.is_action_pressed("run")
	velocity = velocity.normalized()


func move_and_animate(delta):
	var current_speed = speed_run if is_running else speed_walk
	velocity = velocity * current_speed
	move_and_slide()

	if velocity == Vector2.ZERO:
		play_idle_animation()
	else:
		play_movement_animation()


func play_idle_animation():
	match get_direction_name():
		"up":
			sprite.play("idle_up")
		"down":
			sprite.play("idle_down")
		"side":
			sprite.play("idle_side")
			# Keeps facing the same way as before
			sprite.flip_h = sprite.flip_h


func play_movement_animation():
	var prefix = "run" if is_running else "walk"
	var dir = get_direction_name()
	sprite.play(prefix + "_" + dir)

	if dir == "side":
		sprite.flip_h = velocity.x < 0


func get_direction_name() -> String:
	if abs(velocity.x) > abs(velocity.y):
		return "side"
	elif velocity.y < 0:
		return "up"
	else:
		return "down"
		
		
func handle_footsteps(delta):
	step_timer -= delta

	# No movement → stop sounds
	if velocity == Vector2.ZERO:
		walk_sound.stop()
		run_sound.stop()
		step_timer = 0.0
		return

	# Running footsteps
	if is_running:
		if step_timer <= 0:
			run_sound.play()
			step_timer = run_step_delay
		return

	# Walking footsteps
	if step_timer <= 0:
		walk_sound.play()
		step_timer = walk_step_delay
