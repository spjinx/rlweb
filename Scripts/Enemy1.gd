extends CharacterBody2D

var speed = 50
var health = 100 # we might need later on
var dead = false
var player_in_area = false
var player

func _ready():
	dead = false

func _physics_process(delta):
	if dead:
		$Detection_area/CollisionShape2D.disabled = true
		return
	
	$Detection_area/CollisionShape2D.disabled = false
	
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

func _on_detection_area_body_entered(body: Node2D) -> void:
	if body.has_method('player'): # must include "player" function on player script
		player_in_area = true
		player = body

func _on_detection_area_body_exited(body: Node2D) -> void:
	if body.has_method('player'):
		player_in_area = false
		player = null
