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
var stamina_drain_rate := 30.0
var stamina_recharge_rate := 20.0
var run_to_walk_timer := 0.0
var run_to_walk_delay := 0.2

var can_run := true
var stamina_recharge_threshold := 25.0 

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

	velocity = velocity.normalized()

	if Input.is_action_pressed("run") and stamina > 0 and can_run:  
		is_running = true
	else:
		is_running = false


func move_and_animate(_delta):
	# This logic is simpler now. If is_running is true, use speed_run.
	# If is_running is false (by choice OR force), it uses speed_walk.
	var current_speed = speed_run if is_running else speed_walk
	velocity = velocity * current_speed
	move_and_slide()

	if velocity == Vector2.ZERO:
		play_idle_animation()
	else:
		play_movement_animation()

func update_stamina(delta):
	# Check if we are running and moving
	if is_running and velocity != Vector2.ZERO:
		can_run = true 
		stamina -= stamina_drain_rate * delta
		
		if stamina <= 0:  
			stamina = 0
			is_running = false # Force stop running
			can_run = false    # <--- CRITICAL: Prevent running until stamina recovers
	else:   
		# This 'else' block now handles recharging
		stamina += stamina_recharge_rate * delta
		if stamina > max_stamina:
			stamina = max_stamina
			
		if !can_run and stamina > stamina_recharge_threshold:
			can_run = true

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
	var prefix = "walk"
	if is_running or run_to_walk_timer > 0:
		prefix = "run"
	else:
		prefix = "walk"
		
	var dir = get_direction_name()
	sprite.play(prefix + "_" + dir)

	if dir == "side":
		sprite.flip_h = velocity.x < 0


func get_direction_name() -> String:
	# Check for movement first
	if velocity.length_squared() == 0:
		# If no movement, try to use the last known direction from sprite
		if sprite.animation.contains("up"): return "up"
		if sprite.animation.contains("down"): return "down"
		if sprite.animation.contains("side"): return "side"
		return "down" # Default idle direction

	# If moving, calculate direction
	if abs(velocity.x) > abs(velocity.y):
		return "side"
	elif velocity.y < 0:
		return "up"
	else:
		# This now correctly defaults to "down" if y is > 0
		return "down"

# ------------------------------------------------------
# Marker function so enemies can identify this as Player
# ------------------------------------------------------
func player():  
	pass
