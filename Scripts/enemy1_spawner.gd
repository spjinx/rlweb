extends Node





var enemy_scene = preload("res://World/enemy_1.tscn")

func _ready():
	# Spawn enemies at specific positions when the level loads
	spawn_enemies_at_positions()

# Spawn enemies at predefined specific positions
func spawn_enemies_at_positions():
	# Define your specific spawn positions here
	var spawn_positions = [
		Vector2(200, 150),   # Top-left area
		Vector2(600, 150),   # Top-right area
		Vector2(400, 300),   # Center
		Vector2(200, 450),   # Bottom-left area
		Vector2(600, 450),   # Bottom-right area
	]
	
	# Spawn an enemy at each position
	for pos in spawn_positions:
		spawn_enemy_at(pos)

# Spawn a single enemy at a specific position
func spawn_enemy_at(pos: Vector2):
	var enemy = enemy_scene.instantiate()
	enemy.position = pos
	add_child(enemy)
	return enemy
