// EnemySpawner.cs
// Spawns enemies in procedurally generated dungeon rooms

using Godot;
using System;
using System.Collections.Generic;

public partial class EnemySpawner : Node2D
{
	// Persistent level counter across reloads
	public static int CurrentLevel = 1;

	[ExportGroup("References")]
	[Export] public NodePath DungeonPath { get; set; }
	[Export] public NodePath EnemiesContainerPath { get; set; }
	
	[ExportGroup("Enemy Scenes")]
	[Export] public PackedScene Enemy1Scene { get; set; }
	[Export] public PackedScene Enemy2Scene { get; set; }
	
	[ExportGroup("Spawn Settings (Base Values)")]
	[Export] public int MinEnemiesPerRoom { get; set; } = 1;
	[Export] public int MaxEnemiesPerRoom { get; set; } = 3;
	[Export] public int SpawnPadding { get; set; } = 3;
	[Export] public int[] SkipRoomIndices { get; set; } = { 0 }; // Skip room 0 (player spawn)

	// Base max total enemies. Will scale with level.
	[ExportGroup("Global Spawn Cap (Base)")]
	[Export] public int MaxTotalEnemies { get; set; } = 1;
	
	[ExportGroup("Enemy Distribution")]
	[Export] public float Enemy1SpawnChance { get; set; } = 0.6f; // 60% Enemy1, 40% Enemy2
	
	private RoomDungeon dungeon;
	private Node2D enemiesContainer;
	private Random rng = new Random();
	private List<Node2D> spawnedEnemies = new List<Node2D>();

	// Tracks whether any enemies were spawned so we don't trigger next-level early
	private bool _hasSpawnedEnemies = false;
	
	public override void _Ready()
	{
		GD.Print($"EnemySpawner: CurrentLevel = {CurrentLevel}");

		// Get dungeon reference
		if (DungeonPath == null || string.IsNullOrEmpty(DungeonPath.ToString()))
		{
			GD.PushError("EnemySpawner: DungeonPath not set!");
			return;
		}
		
		dungeon = GetNode<RoomDungeon>(DungeonPath);
		if (dungeon == null)
		{
			GD.PushError("EnemySpawner: Could not find RoomDungeon!");
			return;
		}
		
		// Get or create enemies container
		if (EnemiesContainerPath != null && !string.IsNullOrEmpty(EnemiesContainerPath.ToString()))
		{
			enemiesContainer = GetNode<Node2D>(EnemiesContainerPath);
		}
		else
		{
			enemiesContainer = this; // Spawn as children of this node
		}
		
		// Wait for dungeon generation to complete
		CallDeferred(nameof(SpawnEnemies));
	}

	public override void _Process(double delta)
	{
		// If we never spawned anything, don't do anything
		if (!_hasSpawnedEnemies)
			return;

		// When all enemies are dead → next level
		if (GetAliveEnemyCount() == 0)
		{
			_hasSpawnedEnemies = false; // prevent multiple triggers
			CurrentLevel++;             // increase level
			GD.Print($"EnemySpawner: All enemies defeated, loading next level... (New level = {CurrentLevel})");

			// Reload the current scene (regenerates dungeon, respawns player, etc.)
			GetTree().ReloadCurrentScene();
		}
	}
	
	private void SpawnEnemies()
	{
		if (Enemy1Scene == null && Enemy2Scene == null)
		{
			GD.PushError("EnemySpawner: No enemy scenes assigned!");
			return;
		}
		
		var rooms = dungeon.GetRooms();
		if (rooms == null || rooms.Count == 0)
		{
			GD.PushError("EnemySpawner: No rooms found!");
			return;
		}

		// --- Level scaling ---
		int level = Math.Max(CurrentLevel, 1);

		// Per-room base scaling (+1 per level)
		int perRoomMin = Math.Max(1, MinEnemiesPerRoom + (level - 1));
		int perRoomMax = Math.Max(perRoomMin, MaxEnemiesPerRoom + (level - 1));

		// Global cap scaling (+1 per level)
		int baseMaxTotal = MaxTotalEnemies <= 0 ? int.MaxValue : MaxTotalEnemies;
		int maxTotal = baseMaxTotal == int.MaxValue 
			? int.MaxValue 
			: baseMaxTotal + (level - 1);

		// Build list of usable rooms (non-skipped)
		List<int> validRooms = new List<int>();
		for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
		{
			if (Array.IndexOf(SkipRoomIndices, roomIndex) >= 0)
			{
				GD.Print($"EnemySpawner: Skipping room {roomIndex}");
				continue;
			}
			validRooms.Add(roomIndex);
		}

		if (validRooms.Count == 0)
		{
			GD.PushError("EnemySpawner: No valid rooms to spawn enemies in!");
			return;
		}

		// Decide how many enemies to spawn TOTAL this level
		int maxPossible = perRoomMax * validRooms.Count;
		int targetMax = maxTotal == int.MaxValue ? maxPossible : Math.Min(maxTotal, maxPossible);
		int targetMin = Math.Min(perRoomMin * validRooms.Count, targetMax);

		int totalToSpawn = rng.Next(targetMin, targetMax + 1);

		GD.Print($"EnemySpawner: Level {level}, will spawn {totalToSpawn} enemies across {validRooms.Count} rooms");

		int totalEnemies = 0;

		for (int n = 0; n < totalToSpawn; n++)
		{
			// Pick a random room from valid ones
			int roomIndex = validRooms[rng.Next(validRooms.Count)];

			// Get random floor position in this room
			Vector2I spawnTile = dungeon.GetRandomFloorInRoom(roomIndex, SpawnPadding);
			Vector2 spawnPos = dungeon.Ground.MapToLocal(spawnTile);

			// Choose enemy type
			PackedScene enemyScene = ChooseEnemyType();
			if (enemyScene == null)
				continue;

			// Instance and spawn enemy
			Node2D enemy = enemyScene.Instantiate<Node2D>();
			enemy.GlobalPosition = spawnPos;
			enemiesContainer.AddChild(enemy);
			spawnedEnemies.Add(enemy);
			totalEnemies++;
			_hasSpawnedEnemies = true;

			GD.Print($"EnemySpawner: Spawned enemy at {spawnPos} in room {roomIndex}");
		}

		GD.Print($"EnemySpawner: Total enemies spawned: {totalEnemies} at level {level}");
	}
	
	private PackedScene ChooseEnemyType()
	{
		// If only one enemy type is set, use it
		if (Enemy1Scene != null && Enemy2Scene == null) return Enemy1Scene;
		if (Enemy2Scene != null && Enemy1Scene == null) return Enemy2Scene;
		
		// If both are set, use spawn chance
		float roll = (float)rng.NextDouble();
		return roll < Enemy1SpawnChance ? Enemy1Scene : Enemy2Scene;
	}
	
	/// <summary>
	/// Clear all spawned enemies
	/// </summary>
	public void ClearAllEnemies()
	{
		foreach (var enemy in spawnedEnemies)
		{
			if (IsInstanceValid(enemy))
			{
				enemy.QueueFree();
			}
		}
		spawnedEnemies.Clear();
		GD.Print("EnemySpawner: Cleared all enemies");
	}
	
	/// <summary>
	/// Get count of alive enemies
	/// </summary>
	public int GetAliveEnemyCount()
	{
		int count = 0;
		foreach (var enemy in spawnedEnemies)
		{
			if (IsInstanceValid(enemy))
				count++;
		}
		return count;
	}
}
