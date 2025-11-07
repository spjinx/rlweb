using Godot;
using System;
using System.Collections.Generic;

public partial class WalkerUnit : Node2D
{
	public enum Dirs { LEFT, RIGHT, UP, DOWN }

	[Export] public int PathLength { get; set; } = 100;

	// Atlas tile coordinates (indices inside the TileSet atlas source)
	[Export] public Vector2I FloorAtlasCoords { get; set; } = new Vector2I(0, 0);
	[Export] public Vector2I WallAtlasCoords { get; set; }  = new Vector2I(3, 0);
	[Export] public Vector2I WallDestroyedCoords { get; set; } = new Vector2I(2, 0);
	[Export] public Vector2I CoverAtlasCoords { get; set; } = new Vector2I(1, 2);
	[Export] public Vector2I AltFloorAtlasCoords { get; set; } = new Vector2I(1, 0);

	[Export] public float DirectionChangeChance { get; set; } = 0.3f;
	[Export] public float PlaceCoverChance { get; set; } = 0.05f;
	[Export] public float RoomChance { get; set; } = 0.15f;

	[Export] public int FloorLayer { get; set; } = 0;  // Floor layer
	[Export] public int DecoLayer { get; set; }  = 1;  // Walls/cover layer

	private Dirs _currentDirection = Dirs.RIGHT;
	private RandomNumberGenerator _rng;

	public override void _Ready()
	{
		_rng = new RandomNumberGenerator();
		_rng.Randomize();
	}

	public void CalculatePath()
	{
		var head = GetParent() as walkerHead;
		var tm = head?.GetTileMap();
		if (tm == null) return;

		// Start at this walker's position, converted to the tilemap's cell coords
		Vector2I cell = tm.LocalToMap(tm.ToLocal(GlobalPosition));

		var placed = new List<Vector2I>(PathLength);

		for (int i = 0; i < PathLength; i++)
		{
			if (_rng.Randf() < DirectionChangeChance)
				_currentDirection = (Dirs)(_rng.Randi() % 4);

			Vector2I step = Vector2I.Zero;
			switch (_currentDirection)
			{
				case Dirs.LEFT:  step = Vector2I.Left; break;
				case Dirs.RIGHT: step = Vector2I.Right; break;
				case Dirs.UP:    step = Vector2I.Up; break;
				case Dirs.DOWN:  step = Vector2I.Down; break;
			}

			cell += step;

			if (_rng.Randf() < RoomChance)
				CarveRoom(tm, cell);
			else
				CarveCorridor(tm, cell, step);

			placed.Add(cell);
		}

		AddWallsAroundFloors(tm, placed);
	}

	private void CarveCorridor(TileMap tm, Vector2I center, Vector2I direction)
	{
		// Perpendicular direction: widen to 3 tiles
		Vector2I perp = (direction.X != 0) ? Vector2I.Up : Vector2I.Left;

		foreach (int offset in new int[] { -1, 0, 1 })
		{
			var pos = center + perp * offset;
			tm.SetCell(FloorLayer, pos, 0, FloorAtlasCoords);

			if (offset != 0 && _rng.Randf() < PlaceCoverChance)
				tm.SetCell(DecoLayer, pos, 0, CoverAtlasCoords);
		}
	}

	private void CarveRoom(TileMap tm, Vector2I center)
	{
		int roomW = _rng.RandiRange(4, 8);
		int roomH = _rng.RandiRange(4, 8);

		int x0 = -roomW / 2;
		int x1 =  roomW / 2;
		int y0 = -roomH / 2;
		int y1 =  roomH / 2;

		for (int x = x0; x < x1; x++)
		{
			for (int y = y0; y < y1; y++)
			{
				var pos = center + new Vector2I(x, y);
				tm.SetCell(FloorLayer, pos, 0, FloorAtlasCoords);

				if (_rng.Randf() < PlaceCoverChance * 2.0f)
					tm.SetCell(DecoLayer, pos, 0, CoverAtlasCoords);
			}
		}
	}

	private void AddWallsAroundFloors(TileMap tm, List<Vector2I> floorPositions)
	{
		var seen = new HashSet<Vector2I>();

		foreach (var fpos in floorPositions)
		{
			for (int dx = -1; dx <= 1; dx++)
			for (int dy = -1; dy <= 1; dy++)
			{
				if (dx == 0 && dy == 0) continue;

				var n = fpos + new Vector2I(dx, dy);
				if (seen.Contains(n)) continue;
				seen.Add(n);

				// Only place wall if empty on both layers
				bool empty0 = tm.GetCellSourceId(FloorLayer, n) == -1;
				bool empty1 = tm.GetCellSourceId(DecoLayer, n) == -1;

				if (empty0 && empty1)
				{
					var coords = (_rng.Randf() < 0.2f) ? WallDestroyedCoords : WallAtlasCoords;
					tm.SetCell(DecoLayer, n, 0, coords);
				}
			}
		}
	}
}
