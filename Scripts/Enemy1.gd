extends CharacterBody2D

var speed = 50
var health = 100 
var dead = false
var player_in_area = false
var player

@onready var alert_sound: AudioStreamPlayer2D = $Goblin_Alert
@onready var death_sound: AudioStreamPlayer2D = $Goblin_Death

func _ready():
	add_to_group("Enemy") 
	dead = false


func _physics_process(delta):
	
	# Detection area - turn on/off
	if dead:
		$Detection_area/CollisionShape2D.disabled = true
		return
	$Detection_area/CollisionShape2D.disabled = false
	
	# Player found on detection area
	if player_in_area and player != null:
		var direction = (player.global_position - global_position).normalized()
		velocity = direction * speed
		move_and_slide()
		$AnimatedSprite2D.play('move')
		if direction.x < 0:
			$AnimatedSprite2D.flip_h = true
		else:
			$AnimatedSprite2D.flip_h = false
	else:
		velocity = Vector2.ZERO
		$AnimatedSprite2D.play('idle')
		
		
# Finding player in detection area
func _on_detection_area_body_entered(body: Node2D) -> void:
	if body.is_in_group('player'): # must include "player" function on player script
		player_in_area = true
		player = body
		alert_sound.play()

func _on_detection_area_body_exited(body: Node2D) -> void:
	if body.is_in_group('player'):
		player_in_area = false
		player = null


# Hit-box and killing enemy
func _on_hitbox_to_kill_enemy_area_entered(area: Area2D) -> void:
	if area.is_in_group("player_attack"):
		var damage := 50
		take_damage(damage)
		
func take_damage(damage):
	health = health - damage
	print("Enemy1 TOOK DAMAGE: %s | Health = %s" % [damage, health])
	if health <= 0 and !dead:
		death()
		
func death():
	dead = true
	$AnimatedSprite2D.play("death")
	death_sound.play()
	await get_tree().create_timer(1).timeout
	queue_free()
		
