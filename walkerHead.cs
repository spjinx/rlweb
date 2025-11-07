using Godot;
using System;
using System.Collections.Generic;

public partial class walkerHead : Node2D
{
	[Export] public int NumWalkers { get; set; } = 3;
	[Export] public bool AddOuterWalls { get; set; } = true;

	// Tile IDs / atlas coords
	[Export] public int PitTileX { get; set; } = 3; // x index inside atlas for pit/fill
	[Export] public int PitLayer { get; set; } = 0; // layer to paint pits on

	private TileMap _tilemap;

	public override void _Ready()
	{
		GD.Randomize();

		_tilemap = GetNodeOrNull<TileMap>("../TileMap") ?? GetNodeOrNull<TileMap>("TileMap");
		if (_tilemap == null)
		{
			GD.PushError("TileMap not found! Put it as a child or sibling of this node.");
			return;
		}

		// Ensure you have at least 2 layers in the TileMap (0 = floor, 1 = walls/cover)
		GenerateLevel();
	}

	private void GenerateLevel()
	{
		_tilemap.Clear();

		// Call all child walkers
		foreach (Node child in GetChildren())
		{
			if (child.HasMethod("CalculatePath"))
				child.Call("CalculatePath");
		}

		if (AddOuterWalls)
			AddOuterBoundary();

		GD.Print($"Level generated with {GetChildCount()} walkers");
	}

	private void AddOuterBoundary()
	{
		// Find bounds from used cells on layer 0
		var used = _tilemap.GetUsedCells(0);
		if (used.Count == 0)
			return;

		int minX = used[0].X, maxX = used[0].X, minY = used[0].Y, maxY = used[0].Y;
		foreach (var cell in used)
		{
			if (cell.X < minX) minX = cell.X;
			if (cell.X > maxX) maxX = cell.X;
			if (cell.Y < minY) minY = cell.Y;
			if (cell.Y > maxY) maxY = cell.Y;
		}

		int padding = 3;
		minX -= padding; maxX += padding;
		minY -= padding; maxY += padding;

		int pitThickness = 2;
		for (int x = minX - pitThickness; x <= maxX + pitThickness; x++)
		{
			for (int y = minY - pitThickness; y <= maxY + pitThickness; y++)
			{
				var pos = new Vector2I(x, y);
				int s0 = _tilemap.GetCellSourceId(0, pos);
				int s1 = _tilemap.GetCellSourceId(1, pos);

				if (s0 == -1 && s1 == -1)
				{
					// source_id = 0, atlas = (PitTileX, 0)
					_tilemap.SetCell(PitLayer, pos, 0, new Vector2I(PitTileX, 0));
				}
			}
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("ui_cancel")) // ESC
			GenerateLevel();

		if (@event.IsActionPressed("ui_accept")) // Space
			GetTree().ReloadCurrentScene();
	}

	// Optional helper if you want to spawn walkers in code
	public void CreateWalkers(PackedScene walkerScene, int count)
	{
		foreach (Node c in GetChildren())
			c.QueueFree();

		for (int i = 0; i < count; i++)
		{
			var w = walkerScene.Instantiate<Node2D>();
			AddChild(w);
		}
	}

	// Exposed for walkers to read
	public TileMap GetTileMap() => _tilemap;
}
