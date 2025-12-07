# res://tests/TestRunner.gd
extends Node

func _ready():
	print("=== RUNNING TESTS ===")

	var total := 0
	var passed := 0

	# Add each test file you want to run:
	var tests := [
		load("res://tests/test_enemy_spawner.gd").new(),
		load("res://tests/test_player_damage.gd").new()
	]

	for t in tests:
		add_child(t)  # so they can instantiate scenes if needed
		var result = await t.run_tests()
		total += result["total"]
		passed += result["passed"]
		remove_child(t)
		t.queue_free()

	print("=== TEST SUMMARY ===")
	print("Passed %d / %d tests" % [passed, total])
