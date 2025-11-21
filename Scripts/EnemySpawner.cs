// EnemySpawner.cs
// Spawns enemies in procedurally generated dungeon rooms

using Godot;
using System;
using System.Collections.Generic;

public partial class EnemySpawner : Node2D
{
	[ExportGroup("References")]
	[Export] public NodePath DungeonPath { get; set; }
	[Export] public NodePath EnemiesContainerPath { get; set; }
	
	[ExportGroup("Enemy Scenes")]
	[Export] public PackedScene Enemy1Scene { get; set; }
	[Export] public PackedScene Enemy2Scene { get; set; }
	
	[ExportGroup("Spawn Settings")]
	[Export] public int MinEnemiesPerRoom { get; set; } = 1;
	[Export] public int MaxEnemiesPerRoom { get; set; } = 3;
	[Export] public int SpawnPadding { get; set; } = 3;
	[Export] public int[] SkipRoomIndices { get; set; } = { 0 }; // Skip room 0 (player spawn)
	
	[ExportGroup("Enemy Distribution")]
	[Export] public float Enemy1SpawnChance { get; set; } = 0.6f; // 60% Enemy1, 40% Enemy2
	
	private RoomDungeon dungeon;
	private Node2D enemiesContainer;
	private Random rng = new Random();
	private List<Node2D> spawnedEnemies = new List<Node2D>();
	
	public override void _Ready()
	{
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
		
		int totalEnemies = 0;
		
		// Spawn enemies in each room
		for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
		{
			// Skip specified rooms (like player spawn room)
			if (Array.IndexOf(SkipRoomIndices, roomIndex) >= 0)
			{
				GD.Print($"EnemySpawner: Skipping room {roomIndex}");
				continue;
			}
			
			// Determine number of enemies for this room
			int enemyCount = rng.Next(MinEnemiesPerRoom, MaxEnemiesPerRoom + 1);
			
			for (int i = 0; i < enemyCount; i++)
			{
				// Get random floor position in this room
				Vector2I spawnTile = dungeon.GetRandomFloorInRoom(roomIndex, SpawnPadding);
				Vector2 spawnPos = dungeon.Ground.MapToLocal(spawnTile);
				
				// Choose enemy type
				PackedScene enemyScene = ChooseEnemyType();
				if (enemyScene == null) continue;
				
				// Instance and spawn enemy
				Node2D enemy = enemyScene.Instantiate<Node2D>();
				enemy.GlobalPosition = spawnPos;
				enemiesContainer.AddChild(enemy);
				spawnedEnemies.Add(enemy);
				totalEnemies++;
				
				GD.Print($"EnemySpawner: Spawned enemy at {spawnPos} in room {roomIndex}");
			}
		}
		
		GD.Print($"EnemySpawner: Total enemies spawned: {totalEnemies} across {rooms.Count} rooms");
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
