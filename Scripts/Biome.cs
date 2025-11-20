using Godot;

public enum Biome
{
	Grass = 0,
	Sand = 1,
	Rock = 2,
	Dirt = 3,
	Snow = 4
}

public partial class BiomeConfig : Resource
{
	// Terrain set that holds the floor terrains (usually 0)
	[Export] public int TerrainSetId { get; set; } = 0;

	// TerrainId from Floors_Tiles.png Terrains panel (must match editor order)
	[Export] public int TerrainId { get; set; } = 0;

	// Atlas sources (resolved by name or set directly)
	[Export] public int FloorsSourceId { get; set; } = -1;         // atlas for floors (normally not used directly when using terrain)
	[Export] public int WallsSourceId { get; set; } = -1;          // atlas for basic walls/props (from Wall_Tiles.png)
	[Export] public int WallVariantsSourceId { get; set; } = -1;   // atlas for doors (from Wall_Variations.png)

	// Atlas coords per biome
	[Export] public Vector2I Wall { get; set; } = new(0, 0);
	[Export] public Vector2I WallBroken { get; set; } = new(1, 0);
	[Export] public Vector2I Door { get; set; } = new(0, 1);
	[Export] public Vector2I Cover { get; set; } = new(1, 2);
}
