using Godot;
using System;
using System.Collections.Generic;

public partial class ItemSpawner : Node2D
{
	[ExportGroup("References")]
	[Export] public NodePath DungeonPath { get; set; }
	
	// Optional: Keep items organized in the scene tree
	[Export] public NodePath ItemsContainerPath { get; set; }
	
	[ExportGroup("Item Settings")]
	// Drag your HealthPotion.tscn (and any future items) into this array in the Inspector
	[Export] public Godot.Collections.Array<PackedScene> ItemScenes { get; set; }
	
	[Export] public int MinItemsToSpawn { get; set; } = 3;
	[Export] public int MaxItemsToSpawn { get; set; } = 6;
	
	[ExportGroup("Placement Settings")]
	[Export] public int SpawnPadding { get; set; } = 2; // Distance from walls
	[Export] public int[] SkipRoomIndices { get; set; } = { 0 }; // Skip spawn room
	
	private RoomDungeon dungeon;
	private Node2D itemsContainer;
	private Random rng = new Random();
	
	public override void _Ready()
	{
		// 1. Get Dungeon Reference
		if (DungeonPath != null && !string.IsNullOrEmpty(DungeonPath.ToString()))
		{
			dungeon = GetNode<RoomDungeon>(DungeonPath);
		}
		
		if (dungeon == null)
		{
			GD.PushError("ItemSpawner: Could not find RoomDungeon!");
			return;
		}
		
		// 2. Get Container Reference
		if (ItemsContainerPath != null && !string.IsNullOrEmpty(ItemsContainerPath.ToString()))
		{
			itemsContainer = GetNode<Node2D>(ItemsContainerPath);
		}
		else
		{
			itemsContainer = this; // Default to self if no container set
		}
		
		// 3. Spawn Items after dungeon is ready
		CallDeferred(nameof(SpawnItems));
	}
	
	public void SpawnItems()
	{
		if (ItemScenes == null || ItemScenes.Count == 0)
		{
			GD.PushError("ItemSpawner: No ItemScenes assigned in Inspector!");
			return;
		}
		
		var rooms = dungeon.GetRooms();
		if (rooms == null || rooms.Count == 0) return;
		
		// Filter valid rooms (remove start room)
		List<int> validRooms = new List<int>();
		for (int i = 0; i < rooms.Count; i++)
		{
			if (Array.IndexOf(SkipRoomIndices, i) == -1)
				validRooms.Add(i);
		}
		
		if (validRooms.Count == 0) return;
		
		// Determine how many items to spawn total
		int totalToSpawn = rng.Next(MinItemsToSpawn, MaxItemsToSpawn + 1);
		
		GD.Print($"ItemSpawner: Spawning {totalToSpawn} items.");
		
		for (int i = 0; i < totalToSpawn; i++)
		{
		 // 1. Pick Random Room
			int roomIndex = validRooms[rng.Next(validRooms.Count)];
			
			// 2. Pick Random Location in Room
			Vector2I spawnTile = dungeon.GetRandomFloorInRoom(roomIndex, SpawnPadding);
			Vector2 spawnPos = dungeon.Ground.MapToLocal(spawnTile);
			
			// 3. Pick Random Item Type (Potion? Gold? Key?)
			PackedScene itemToSpawn = PickRandomItem();
			
			// 4. Instantiate 
			Node2D itemInstance = itemToSpawn.Instantiate<Node2D>();
			itemInstance.GlobalPosition = spawnPos;
			
			itemsContainer.AddChild(itemInstance);
		}
	}
	
	private PackedScene PickRandomItem()
	{
		// Simple random pick from the array
		int index = rng.Next(ItemScenes.Count);
		return ItemScenes[index];
	}
	
	// Helper to clean up items if you restart the game without reloading the scene
	public void ClearAllItems()
	{
		foreach (Node child in itemsContainer.GetChildren())
		{
			child.QueueFree();
		}
	}
}
