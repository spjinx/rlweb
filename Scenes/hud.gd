extends CanvasLayer

# Get a reference to the stamina bar node.
# Make sure you have a TextureProgressBar named "StaminaBar"
# as a child of this HUD node in your scene.
@onready var stamina_bar: TextureProgressBar = $StaminaBar

func _ready():
	# Initialize the bar with full stamina.
	# The max_value will be updated by the signal,
	# but it's good to set it here.
	stamina_bar.max_value = 100
	stamina_bar.value = 100

# This function will be connected to the player's "stamina_changed" signal.
# It receives the values from the signal and updates the progress bar.
func _on_player_stamina_changed(current_stamina, max_stamina):
	# Update the bar's max_value and current value
	stamina_bar.max_value = max_stamina
	stamina_bar.value = current_stamina
