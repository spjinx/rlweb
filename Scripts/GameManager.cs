// GameManager.cs
// Handles player spawning in the generated dungeon

using Godot;
using System;

public partial class GameManager : Node2D
{
	[ExportGroup("References")]
	[Export] public NodePath DungeonGeneratorPath { get; set; }
	[Export] public PackedScene PlayerScene { get; set; }  // Drag your player.tscn here
	
	[ExportGroup("Spawn Settings")]
	[Export] public int SpawnRoomIndex { get; set; } = 0;  // Which room to spawn in (0 = first room)
	[Export] public int SpawnPadding { get; set; } = 2;    // Distance from walls

	private RoomDungeon dungeon;
	private CharacterBody2D player;

	public override void _Ready()
	{
		// Get the dungeon generator
		if (DungeonGeneratorPath == null || string.IsNullOrEmpty(DungeonGeneratorPath.ToString()))
		{
			GD.PushError("GameManager: Please set DungeonGeneratorPath in Inspector");
			return;
		}

		dungeon = GetNode<RoomDungeon>(DungeonGeneratorPath);

		if (dungeon == null)
		{
			GD.PushError("GameManager: Could not find RoomDungeon node at path: " + DungeonGeneratorPath);
			return;
		}

		// Wait for dungeon to generate (next frame)
		CallDeferred(nameof(SpawnPlayer));
	}

	private void SpawnPlayer()
	{
		if (PlayerScene == null)
		{
			GD.PushError("GameManager: Please set PlayerScene in Inspector");
			return;
		}

		if (dungeon == null)
		{
			GD.PushError("GameManager: Dungeon not initialized");
			return;
		}

		// Get rooms from dungeon
		var rooms = dungeon.GetRooms();

		if (rooms == null || rooms.Count == 0)
		{
			GD.PushError("GameManager: No rooms generated");
			return;
		}

		// Clamp spawn room index to valid range
		int roomIndex = Math.Clamp(SpawnRoomIndex, 0, rooms.Count - 1);

		// Get a random floor tile in the spawn room
		Vector2I spawnTile = dungeon.GetRandomFloorInRoom(roomIndex, SpawnPadding);

		// Convert tile coordinates to world position
		Vector2 spawnPosition = dungeon.Ground.MapToLocal(spawnTile);

		// Instance the player
		player = PlayerScene.Instantiate<CharacterBody2D>();
		player.GlobalPosition = spawnPosition;
		
		player.AddToGroup("player");

		// Add player to scene
		AddChild(player);

		GD.Print($"GameManager: Player spawned at {spawnPosition} in room {roomIndex}");
	}

	/// <summary>
	/// Respawn player in a different room
	/// </summary>
	/// <param name="roomIndex">Room index to spawn in, or -1 for random room</param>
	public void RespawnPlayer(int roomIndex = -1)
	{
		if (player == null || !IsInstanceValid(player))
		{
			SpawnPlayer();
			return;
		}

		var rooms = dungeon.GetRooms();

		if (rooms == null || rooms.Count == 0)
		{
			GD.PushError("GameManager: No rooms available for respawn");
			return;
		}

		if (roomIndex < 0)
		{
			// Random room
			roomIndex = GD.RandRange(0, rooms.Count - 1);
		}
		else
		{
			roomIndex = Math.Clamp(roomIndex, 0, rooms.Count - 1);
		}

		Vector2I spawnTile = dungeon.GetRandomFloorInRoom(roomIndex, SpawnPadding);
		Vector2 spawnPosition = dungeon.Ground.MapToLocal(spawnTile);

		player.GlobalPosition = spawnPosition;
		GD.Print($"GameManager: Player respawned at {spawnPosition} in room {roomIndex}");
	}

	/// <summary>
	/// Get reference to the spawned player
	/// </summary>
	public CharacterBody2D GetPlayer()
	{
		return player;
	}

	/// <summary>
	/// Get reference to the dungeon
	/// </summary>
	public RoomDungeon GetDungeon()
	{
		return dungeon;
	}

	/// <summary>
	/// Teleport player to a specific room
	/// </summary>
	public void TeleportPlayerToRoom(int roomIndex)
	{
		RespawnPlayer(roomIndex);
	}

	/// <summary>
	/// Teleport player to center of a specific room
	/// </summary>
	public void TeleportPlayerToRoomCenter(int roomIndex)
	{
		if (player == null || !IsInstanceValid(player))
		{
			GD.PushError("GameManager: No player to teleport");
			return;
		}

		var rooms = dungeon.GetRooms();
		if (roomIndex < 0 || roomIndex >= rooms.Count)
		{
			GD.PushError($"GameManager: Invalid room index: {roomIndex}");
			return;
		}

		Vector2 centerPos = dungeon.GetRoomCenterWorld(roomIndex);
		player.GlobalPosition = centerPos;
		GD.Print($"GameManager: Player teleported to center of room {roomIndex}");
	}
}
