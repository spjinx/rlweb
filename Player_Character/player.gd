extends CharacterBody2D

@onready var sprite: AnimatedSprite2D = $AnimatedSprite2D

var speed_walk := 100.0
var speed_run := 200.0
var is_running := false

# ------------------------------------------------------
# Stamina variables
# ------------------------------------------------------
var max_stamina := 100.0
var stamina := max_stamina
var stamina_drain_rate := 30.0   # points per second while sprinting
var stamina_recharge_rate := 20.0 # points per second when not sprinting

func _process(delta):
	handle_input()
	move_and_animate(delta)
	update_stamina(delta)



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

	var wants_to_run = Input.is_action_pressed("run")
	is_running = wants_to_run and stamina > 0
	velocity = velocity.normalized()


func move_and_animate(delta):
	var current_speed = speed_run if is_running else speed_walk
	velocity = velocity * current_speed
	move_and_slide()

	if velocity == Vector2.ZERO:
		play_idle_animation()
	else:
		play_movement_animation()

func update_stamina(delta):
	if is_running and velocity != Vector2.ZERO:
		stamina -= stamina_drain_rate * delta
		if stamina < 0:  
			stamina = 0
			is_running = false
	else:   
		stamina += stamina_recharge_rate * delta
		if stamina > max_stamina:
			stamina = max_stamina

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

# ------------------------------------------------------
# Marker function so enemies can identify this as Player
# ------------------------------------------------------
func player(): 
	pass
