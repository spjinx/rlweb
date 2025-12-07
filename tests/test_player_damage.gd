extends "res://tests/base_test.gd"

func run_tests() -> Dictionary:
	var total := 0
	var passed := 0

	var r

	# 1) basic damage test
	r = await test_player_takes_damage()
	total += 1
	if r: passed += 1

	# 2) i-frame / damage cooldown test
	r = await test_player_iframes()
	total += 1
	if r: passed += 1

	return {"total": total, "passed": passed}


func _spawn_player():
	# TODO: make sure this is your actual player scene path
	var player_scene := load("res://Player_Character/character_body_2d.tscn")
	var player = player_scene.instantiate()
	add_child(player)
	await get_tree().process_frame  # let _Ready run
	return player


func test_player_takes_damage() -> bool:
	print("--- test_player_takes_damage ---")
	
	var player = await _spawn_player()

	var start_health = player.MaxHealth
	player.TakeDamage(30.0)

	var res := assert_equal(
		player.GetHealth2(),
		start_health - 30.0,
		"Player should lose 30 HP from one hit"
	)

	player.queue_free()
	return res["ok"]


func test_player_iframes() -> bool:
	print("--- test_player_iframes (i-frames) ---")
	
	var player = await _spawn_player()

	var start_health = player.MaxHealth
	
	# First hit should apply
	player.TakeDamage(30.0)

	# Second hit immediately after should be ignored because canTakeDamage is false
	player.TakeDamage(30.0)

	var expected = start_health - 30.0
	var actual = player.GetHealth2()

	var res := assert_equal(
		actual,
		expected,
		"Player should NOT take second damage during i-frames"
	)

	player.queue_free()
	return res["ok"]
