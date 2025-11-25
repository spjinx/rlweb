extends CanvasLayer

@onready var stamina_bar: TextureProgressBar = $StaminaBar

func _ready():
	# Initialize the bar
	stamina_bar.max_value = 100
	stamina_bar.value = 100
	
	var player = null
	
	# STRATEGY 1: Try to find by Group (Best Practice)
	player = get_tree().get_first_node_in_group("Player")
	
	# STRATEGY 2: If group fails, check if the parent is the player (Works for your specific setup)
	if player == null:
		var parent = get_parent()
		if parent.name == "CharacterBody2D" or parent is CharacterBody2D:
			print("HUD: Found player via get_parent()!")
			player = parent

	if player:
		print("HUD: Player found! Connecting signal...")
		
		# Connect to the C# signal
		# FIX: We use 'has_signal' and 'connect' with the string name "StaminaChanged".
		# This is safer for C# signals that might not expose a snake_case property.
		if player.has_signal("StaminaChanged"):
			if !player.is_connected("StaminaChanged", _on_player_stamina_changed):
				player.connect("StaminaChanged", _on_player_stamina_changed)
				print("HUD: Successfully connected to StaminaChanged signal.")
		else:
			print("HUD ERROR: Signal 'StaminaChanged' not found! PLEASE CLICK THE BUILD (HAMMER) ICON IN THE TOP RIGHT.")
		
		# Sync immediately
		# We use player.GetStamina() because the C# variable is private
		if player.has_method("GetStamina"):
			_on_player_stamina_changed(player.GetStamina(), player.MaxStamina)
	else:
		print("HUD ERROR: Could not find Player! Make sure HUD is a child of Player OR Player is in group 'Player'")

func _on_player_stamina_changed(current_stamina, max_stamina):
	stamina_bar.max_value = max_stamina
	stamina_bar.value = current_stamina
