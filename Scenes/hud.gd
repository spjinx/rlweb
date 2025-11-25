extends CanvasLayer

@onready var stamina_bar: TextureProgressBar = $StaminaBar

func _ready():
	# Initialize the bar
	stamina_bar.max_value = 100
	stamina_bar.value = 100
	
	# Find the player using a Group (See Step 3 instructions below)
	var player = get_tree().get_first_node_in_group("Player")
	
	if player:
		# Connect to the C# signal. 
		# Even though it's PascalCase in C#, Godot converts it to snake_case in GDScript
		player.stamina_changed.connect(_on_player_stamina_changed)
		
		# Optional: Force an update immediately so it syncs on load
		_on_player_stamina_changed(player.stamina, player.MaxStamina)
	else:
		print("HUD Warning: Player node not found in group 'Player'")

func _on_player_stamina_changed(current_stamina, max_stamina):
	stamina_bar.max_value = max_stamina
	stamina_bar.value = current_stamina
