extends CharacterBody2D

# Basic variables
var speed := 50
var health := 200  # Takes 4 hits to kill (50 damage each)
var dead := false
var player_in_area := false
var player

# Alert system variables
var alerted := false
var alert_radius := 200

# Flocking variables
var flock_group := "enemies"
var separation_radius := 50
var cohesion_radius := 150

@onready var alert_sound: AudioStreamPlayer2D = $Skeleton_Alert
@onready var death_sound: AudioStreamPlayer2D = $Skeleton_Death

func _ready():
	dead = false
	add_to_group("Enemy")
	add_to_group(flock_group)

func _physics_process(delta):
	if dead:
		$detection_area/CollisionShape2D.disabled = true
		return
	
	$detection_area/CollisionShape2D.disabled = false

	
	# Normal AI movement (your existing code)
	var direction := Vector2.ZERO
	
	# Chase if I see player OR if I'm alerted
	if (player_in_area or alerted) and player != null:
		direction = (player.global_position - global_position).normalized()
		
		# If I personally see the player, alert nearby enemies
		if player_in_area:
			alert_nearby_enemies()
	
	# Add flocking behaviors
	if direction.length() > 0:
		var separation := get_separation()
		var cohesion := get_cohesion()
		
		direction += separation * 1.5
		direction += cohesion * 0.8
		direction = direction.normalized()
	
	# Movement and animation
	if direction.length() > 0:
		velocity = direction * speed
		move_and_slide()
		$AnimatedSprite2D.play("move")
		
		if direction.x < 0:
			$AnimatedSprite2D.flip_h = true
		else:
			$AnimatedSprite2D.flip_h = false
	else:
		velocity = Vector2.ZERO
		$AnimatedSprite2D.play("idle")


# ---------------- ALERT / FLOCKING ----------------

# Alert nearby enemies when I spot the player
func alert_nearby_enemies():
	var enemies := get_tree().get_nodes_in_group(flock_group)
	for enemy in enemies:
		if enemy == self:
			continue
		var distance := global_position.distance_to(enemy.global_position)
		if distance < alert_radius:
			enemy.alerted = true
			enemy.player = player

# Flocking - avoid crowding
func get_separation() -> Vector2:
	var steer := Vector2.ZERO
	var neighbors := get_tree().get_nodes_in_group(flock_group)
	
	for neighbor in neighbors:
		if neighbor == self:
			continue
		var distance := global_position.distance_to(neighbor.global_position)
		if distance < separation_radius and distance > 0:
			var diff = global_position - neighbor.global_position
			steer += diff.normalized() / distance
	return steer

# Flocking - stay together
func get_cohesion() -> Vector2:
	var center := Vector2.ZERO
	var count := 0
	var neighbors := get_tree().get_nodes_in_group(flock_group)
	
	for neighbor in neighbors:
		if neighbor == self:
			continue
		if global_position.distance_to(neighbor.global_position) < cohesion_radius:
			center += neighbor.global_position
			count += 1
	
	if count > 0:
		center /= count
		return (center - global_position).normalized()
	return Vector2.ZERO


# ---------------- PLAYER DETECTION ----------------

func _on_detection_area_body_entered(body: Node2D) -> void:
	if body.is_in_group("player"):
		player_in_area = true
		player = body
		alert_sound.play()

func _on_detection_area_body_exited(body: Node2D) -> void:
	if body.is_in_group("player"):
		player_in_area = false
		if not alerted:
			player = null


# ---------------- DAMAGE & KNOCKBACK ----------------

# Called when the enemy's hitbox Area2D detects the player's AttackHitbox
func _on_hitbox_area_entered(area: Area2D) -> void:
	if area.is_in_group("player_attack"):
		var damage := 50
		take_damage(damage, area.global_position)

func take_damage(damage: int, source_position = null):
	health -= damage

	print("Enemy2 TOOK DAMAGE: %s | Health = %s" % [damage, health])

	if health <= 0 and not dead:
		death()


# ---------------- DEATH ----------------

func death():
	dead = true
	$AnimatedSprite2D.play("death")
	death_sound.play()
	await get_tree().create_timer(1.0).timeout
	queue_free()
