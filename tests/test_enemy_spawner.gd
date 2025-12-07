extends "res://tests/base_test.gd"

func run_tests() -> Dictionary:
	var total := 0
	var passed := 0

	var r

	r = await test_enemy_spawns()
	total += 1
	if r: passed += 1

	r = await test_alive_count_updates()
	total += 1
	if r: passed += 1

	return {"total": total, "passed": passed}


func _spawn_level_root():
	# TODO: replace with the scene that contains your EnemySpawner
	var test_scene := load("res://Scene/WebRogue.tscn")
	var root = test_scene.instantiate()
	add_child(root)

	# Let _Ready + CallDeferred(SpawnEnemies) run
	await get_tree().process_frame
	await get_tree().process_frame

	return root


func test_enemy_spawns() -> bool:
	print("--- test_enemy_spawns ---")

	var root = await _spawn_level_root()

	var spawner = root.get_node_or_null("EnemySpawner")
	if spawner == null:
		push_error("EnemySpawner not found in test scene")
		root.queue_free()
		return false

	var alive = spawner.GetAliveEnemyCount()
	var res := assert_equal(alive > 0, true, "Spawner should create at least 1 enemy")

	root.queue_free()
	return res["ok"]


func test_alive_count_updates() -> bool:
	print("--- test_alive_count_updates ---")

	var root = await _spawn_level_root()

	var spawner = root.get_node_or_null("EnemySpawner")
	if spawner == null:
		push_error("EnemySpawner not found in test scene")
		root.queue_free()
		return false

	var alive_before = spawner.GetAliveEnemyCount()

	# Find an enemy from the group and free it
	var enemies := get_tree().get_nodes_in_group("Enemy")
	if enemies.size() == 0:
		push_error("No enemies in 'Enemy' group to test alive count")
		root.queue_free()
		return false

	var victim = enemies[0]
	victim.queue_free()

	await get_tree().process_frame

	var alive_after = spawner.GetAliveEnemyCount()

	var res := assert_equal(
		alive_after,
		alive_before - 1,
		"Alive enemy count should decrease when an enemy is freed"
	)

	root.queue_free()
	return res["ok"]
