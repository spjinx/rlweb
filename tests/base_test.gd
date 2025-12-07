# res://tests/base_test.gd
extends Node

func assert_equal(actual, expected, msg := "") -> Dictionary:
	var ok = actual == expected
	if ok:
		print("✅ PASS:", msg)
	else:
		push_error("❌ FAIL: %s | expected: %s, got: %s" % [msg, str(expected), str(actual)])
	return {"ok": ok}
