# scripts/StartScreen.gd
extends Control

@onready var start_button: Button = $CenterContainer/Menu/StartButton
@onready var quit_button: Button = $CenterContainer/Menu/QuitButton

const GAME_SCENE := "res://Player_Character/character_body_2d.tscn"
# If you add settings later, point to it here:
const SETTINGS_SCENE := ""  # e.g., "res://scenes/Settings.tscn"

func _ready() -> void:
	# connect button signals
	start_button.pressed.connect(_start_game)
	quit_button.pressed.connect(_quit_game)
	# ensure mouse is visible on menu
	Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE)
	# focus the Start button so Enter will trigger it
	start_button.grab_focus()

func _process(_delta: float) -> void:
	# Enter/Space → start (uses default ui_accept)
	if Input.is_action_just_pressed("ui_accept"):
		_start_game()

func _start_game() -> void:
	if ResourceLoader.exists(GAME_SCENE):
		get_tree().change_scene_to_file(GAME_SCENE)
	else:
		push_warning("Game scene not found at: " + GAME_SCENE)


func _quit_game() -> void:
	# NOTE: In Godot 4.x, this is get_tree().quit()
	get_tree().quit()
