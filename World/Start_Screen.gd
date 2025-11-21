sdaw# scripts/StartScreen.gd
# Main menu scene - transitions to game scene when Start is clicked

extends Control

@onready var start_button: Button = $CenterContainer/Menu/StartButton
@onready var quit_button: Button = $CenterContainer/Menu/QuitButton

const GAME_SCENE := "res://Scene/WebRogue.tscn"

func _ready() -> void:
	# Connect button signals
	start_button.pressed.connect(_start_game)
	quit_button.pressed.connect(_quit_game)
	
	# Ensure mouse is visible on menu
	Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE)
	
	# Focus the Start button so Enter will trigger it
	start_button.grab_focus()
	
	print("StartScreen: Ready")

func _process(_delta: float) -> void:
	# Enter/Space → start (uses default ui_accept)
	if Input.is_action_just_pressed("ui_accept"):
		_start_game()

func _start_game() -> void:
	print("=== START GAME - Loading WebRogue scene ===")
	
	if ResourceLoader.exists(GAME_SCENE):
		get_tree().change_scene_to_file(GAME_SCENE)
	else:
		push_error("Game scene not found at: " + GAME_SCENE)

func _quit_game() -> void:
	get_tree().quit()
