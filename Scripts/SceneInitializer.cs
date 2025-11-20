// SceneInitializer.cs
// Attach to root of WebRogue.tscn to ensure everything initializes properly

using Godot;

public partial class SceneInitializer : Node
{
	[Export] public NodePath DungeonPath;
	[Export] public NodePath DungeonSpawnerPath;
	
	public override void _Ready()
	{
		GD.Print("\n=== SceneInitializer: WebRogue Loading ===");
		
		// Wait one frame for all nodes to be ready
		CallDeferred(nameof(Initialize));
	}
	
	private void Initialize()
	{
		GD.Print("SceneInitializer: Checking scene setup...");
		
		// 1. Check and trigger dungeon generation
		if (DungeonPath != null)
		{
			var dungeon = GetNode<RoomDungeon>(DungeonPath);
			if (dungeon != null)
			{
				GD.Print($"SceneInitializer: Found dungeon '{dungeon.Name}'");
				
				// Check if it has tilemaps
				if (dungeon.Ground == null || dungeon.Walls == null)
				{
					GD.PrintErr("SceneInitializer: Dungeon TileMaps not assigned! Check GroundMapPath and WallsMapPath in Inspector");
				}
				else
				{
					GD.Print("SceneInitializer: Dungeon TileMaps assigned");
					
					// Force regeneration
					GetTree().CreateTimer(0.1f).Timeout += () => {
						GD.Print("SceneInitializer: Triggering dungeon generation...");
						dungeon.Generate();
						
						// Verify generation
						GetTree().CreateTimer(0.2f).Timeout += () => {
							var rooms = dungeon.GetRooms();
							if (rooms != null && rooms.Count > 0)
							{
								GD.Print($"✓ Dungeon generated: {rooms.Count} rooms");
							}
							else
							{
								GD.PrintErr("✗ Dungeon generation failed!");
							}
						};
					};
				}
			}
			else
			{
				GD.PrintErr($"SceneInitializer: Dungeon not found at path '{DungeonPath}'");
			}
		}
		
		// 2. Check spawner
		if (DungeonSpawnerPath != null)
		{
			var spawner = GetNode(DungeonSpawnerPath);
			if (spawner != null)
			{
				GD.Print($"SceneInitializer: Found spawner '{spawner.Name}'");
			}
			else
			{
				GD.PrintErr($"SceneInitializer: Spawner not found at path '{DungeonSpawnerPath}'");
			}
		}
		
		GD.Print("=== SceneInitializer: Complete ===\n");
	}
}