extends CanvasLayer

@onready var stamina_bar: TextureProgressBar = $StaminaBar
@onready var health_bar: TextureProgressBar = $HealthBar

func _ready():
	# Initialize bars (defaults; will be synced from player)
	stamina_bar.max_value = 100
	stamina_bar.value = 100
	
	health_bar.max_value = 100
	health_bar.value = 100
	
	var player = null
	
	# STRATEGY 1: Try to find by group "player" (what GameManager uses)
	player = get_tree().get_first_node_in_group("player")
	
	# STRATEGY 2: Fall back to "Player" group if you added that manually
	if player == null:
		player = get_tree().get_first_node_in_group("Player")
	
	# STRATEGY 3: As a last resort, check parent
	if player == null:
		var parent = get_parent()
		if parent.name == "CharacterBody2D" or parent is CharacterBody2D:
			print("HUD: Found player via get_parent()!")
			player = parent

	if player:
		print("HUD: Player found! Connecting signals...")
		
		# ----- STAMINA SIGNAL -----
		if player.has_signal("StaminaChanged"):
			if not player.is_connected("StaminaChanged", _on_player_stamina_changed):
				player.connect("StaminaChanged", _on_player_stamina_changed)
				print("HUD: Connected to StaminaChanged.")
		else:
			print("HUD ERROR: Signal 'StaminaChanged' not found! Rebuild C# (hammer icon).")
		
		# ----- HEALTH SIGNAL -----
		if player.has_signal("HealthChanged"):
			if not player.is_connected("HealthChanged", _on_player_health_changed):
				player.connect("HealthChanged", _on_player_health_changed)
				print("HUD: Connected to HealthChanged.")
		else:
			print("HUD ERROR: Signal 'HealthChanged' not found! Rebuild C# (hammer icon).")
		
		# ----- IMMEDIATE SYNC -----
		# Stamina
		if player.has_method("GetStamina"):
			_on_player_stamina_changed(player.GetStamina(), player.GetMaxStamina())
		
		# Health
		if player.has_method("GetHealth"):
			_on_player_health_changed(player.GetHealth(), player.GetMaxHealth())
	else:
		print("HUD ERROR: Could not find Player! Make sure GameManager adds it to 'player' group or HUD is set up correctly.")


func _on_player_stamina_changed(current_stamina, max_stamina):
	stamina_bar.max_value = max_stamina
	stamina_bar.value = current_stamina


func _on_player_health_changed(current_health, max_health):
	health_bar.max_value = max_health
	health_bar.value = current_health
