using Godot;
using System;
using System.Collections.Generic;
using Godot.Collections;

public partial class RoomDungeon : TileMap
{
	// ---------- Generation ----------
	[Export] public int NumRooms { get; set; } = 8;
	[Export] public int RoomMinSize { get; set; } = 8;
	[Export] public int RoomMaxSize { get; set; } = 15;
	[Export] public int CorridorWidth { get; set; } = 3;
	[Export] public int WorldSeed { get; set; } = 0; // 0 = random

	// ---------- Features ----------
	[Export] public float WallCutoutChance { get; set; } = 0.30f;
	[Export] public float PillarChance { get; set; } = 0.15f;
	[Export] public float CoverDensity { get; set; } = 0.08f;

	// ---------- Atlas source & coords (for non-terrain tiles) ----------
	[Export] public int AtlasSourceId { get; set; } = 0;             // Atlas source holding sprites
	[Export] public Vector2I TileWall { get; set; } = new Vector2I(1, 0);
	[Export] public Vector2I TileWallDestroyed { get; set; } = new Vector2I(2, 0);
	[Export] public Vector2I TilePit { get; set; } = new Vector2I(3, 0);
	[Export] public Vector2I TileCover { get; set; } = new Vector2I(4, 0);

	// ---------- Terrains (for floors via SetCellsTerrainConnect) ----------
	[Export] public int TerrainSetId { get; set; } = 0;   // e.g., "Terrain Set 0"
	[Export] public int FloorTerrainId { get; set; } = 0; // e.g., "Snowy" inside that set

	// ---------- Layers ----------
	[Export] public int FloorLayer { get; set; } = 0;
	[Export] public int DecoLayer  { get; set; } = 1;
	[Export] public int PitLayer   { get; set; } = 2;

	private RandomNumberGenerator _rng;
	private readonly List<Room> _rooms = new();
	private readonly List<Vector2I> _floorCellsToConnect = new();

	private sealed class Room
	{
		public int X, Y, W, H;
		public Vector2I Center;
		public Room(int x, int y, int w, int h)
		{ X = x; Y = y; W = w; H = h; Center = new Vector2I(x + w / 2, y + h / 2); }

		public bool Intersects(Room o, int pad = 2) =>
			!(X + W + pad < o.X || X > o.X + o.W + pad || Y + H + pad < o.Y || Y > o.Y + o.H + pad);
	}

	public override void _Ready()
	{
		_rng = new RandomNumberGenerator();
		if (WorldSeed == 0) _rng.Randomize(); else _rng.Seed = (ulong)WorldSeed;

		// Try to pick a valid atlas source if the current one is missing
		if (TileSet != null && !TileSet.HasSource(AtlasSourceId))
		{
			AtlasSourceId = FindFirstAtlasSource();
			GD.Print($"[RoomDungeonTerrain] Auto-picked AtlasSourceId = {AtlasSourceId}");
		}

		GenerateLevel();
	}

	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("ui_cancel"))
		{
			if (WorldSeed == 0) _rng.Randomize();
			GenerateLevel();
			GetTree().CallGroup("player", "respawn", GetSpawnPosition());
		}
	}

	// -------- Public helpers --------
	public Vector2 GetSpawnPosition() =>
		_rooms.Count > 0 ? MapToLocal(_rooms[0].Center) : Vector2.Zero;

	public Vector2 GetExitPosition() =>
		_rooms.Count > 0 ? MapToLocal(_rooms[^1].Center) : Vector2.Zero;

	// -------- Generation pipeline --------
	private void GenerateLevel()
	{
		Clear();
		_rooms.Clear();
		_floorCellsToConnect.Clear();

		GenerateRoomsLinear();
		CreateCorridors();

		// Use TERRAIN to place all floor cells so edges/corners auto-pick
		if (TileSet == null)
		{
			GD.PushError("[RoomDungeonTerrain] TileSet is null on TileMap.");
			return;
		}

		if (_floorCellsToConnect.Count > 0)
		{
			// This API exists in Godot 4.2+. If you’re on 4.1, update or switch to SetCell().
			SetCellsTerrainConnect(
				FloorLayer,
				new Array<Vector2I>(_floorCellsToConnect),
				TerrainSetId,
				FloorTerrainId
			);
		}
		else
		{
			GD.Print("[RoomDungeonTerrain] No floor cells collected.");
		}

		CreateWalls();       // optional overlays
		AddRoomFeatures();
		AddOuterPits();

		GD.Print($"[RoomDungeonTerrain] Rooms: {_rooms.Count}, Floor cells: {_floorCellsToConnect.Count}");
	}

	private void GenerateRoomsLinear()
	{
		int currentX = 5;
		int currentY = 20;

		for (int i = 0; i < NumRooms; i++)
		{
			int w = _rng.RandiRange(RoomMinSize, RoomMaxSize);
			int h = _rng.RandiRange(RoomMinSize, RoomMaxSize);
			var candidate = new Room(currentX, currentY, w, h);

			bool overlaps = false;
			foreach (var r in _rooms) { if (candidate.Intersects(r)) { overlaps = true; break; } }

			if (!overlaps)
			{
				_rooms.Add(candidate);
				CarveRoom(candidate);

				currentX += w + _rng.RandiRange(3, 8);
				currentY += _rng.RandiRange(-5, 5);
			}
			else
			{
				currentY += _rng.RandiRange(-3, 3);
				i--; // retry
			}
		}
	}

	private void CarveRoom(Room room)
	{
		for (int x = room.X; x < room.X + room.W; x++)
		for (int y = room.Y; y < room.Y + room.H; y++)
			_floorCellsToConnect.Add(new Vector2I(x, y));
	}

	private void CreateCorridors()
	{
		for (int i = 0; i < _rooms.Count - 1; i++)
		{
			var a = _rooms[i];
			var b = _rooms[i + 1];
			var start = a.Center;
			var end   = b.Center;

			if (_rng.Randf() > 0.5f)
			{
				CreateHorizontalCorridor(start.X, end.X, start.Y);
				CreateVerticalCorridor(start.Y, end.Y, end.X);
			}
			else
			{
				CreateVerticalCorridor(start.Y, end.Y, start.X);
				CreateHorizontalCorridor(start.X, end.X, end.Y);
			}
		}
	}

	private void CreateHorizontalCorridor(int x1, int x2, int y)
	{
		int sx = Math.Min(x1, x2), ex = Math.Max(x1, x2);
		int half = CorridorWidth / 2;
		for (int x = sx; x <= ex; x++)
		for (int off = -half; off <= half; off++)
			_floorCellsToConnect.Add(new Vector2I(x, y + off));
	}

	private void CreateVerticalCorridor(int y1, int y2, int x)
	{
		int sy = Math.Min(y1, y2), ey = Math.Max(y1, y2);
		int half = CorridorWidth / 2;
		for (int y = sy; y <= ey; y++)
		for (int off = -half; off <= half; off++)
			_floorCellsToConnect.Add(new Vector2I(x + off, y));
	}

	private void CreateWalls()
	{
		// For each floor cell, if a neighbor is empty on both Floor/Deco, place a wall (edge overlay)
		var floors = GetUsedCells(FloorLayer);
		foreach (var c in floors)
		{
			for (int dx = -1; dx <= 1; dx++)
			for (int dy = -1; dy <= 1; dy++)
			{
				if (dx == 0 && dy == 0) continue;
				var n = new Vector2I(c.X + dx, c.Y + dy);

				bool emptyFloor = GetCellSourceId(FloorLayer, n) == -1;
				bool emptyDeco  = GetCellSourceId(DecoLayer,  n) == -1;

				if (emptyFloor && emptyDeco)
					SetCell(DecoLayer, n, AtlasSourceId, TileWall);
			}
		}
	}

	private void AddRoomFeatures()
	{
		foreach (var room in _rooms)
		{
			// Pillars (2x2)
			if (_rng.Randf() < PillarChance)
			{
				int num = _rng.RandiRange(1, 3);
				for (int i = 0; i < num; i++)
				{
					int px = _rng.RandiRange(room.X + 2, room.X + room.W - 3);
					int py = _rng.RandiRange(room.Y + 2, room.Y + room.H - 3);
					for (int dx = 0; dx < 2; dx++)
					for (int dy = 0; dy < 2; dy++)
						SetCell(DecoLayer, new Vector2I(px + dx, py + dy), AtlasSourceId, TileWall);
				}
			}

			// Cover
			int numCover = Mathf.FloorToInt(room.W * room.H * CoverDensity);
			for (int i = 0; i < numCover; i++)
			{
				int cx = _rng.RandiRange(room.X + 1, room.X + room.W - 2);
				int cy = _rng.RandiRange(room.Y + 1, room.Y + room.H - 2);
				var pos = new Vector2I(cx, cy);

				bool isFloor = GetCellSourceId(FloorLayer, pos) != -1;
				bool decoEmpty = GetCellSourceId(DecoLayer, pos) == -1;

				if (isFloor && decoEmpty)
					SetCell(DecoLayer, pos, AtlasSourceId, TileCover);
			}

			AddWallCutouts(room);
		}
	}

	private void AddWallCutouts(Room room)
	{
		var border = new List<Vector2I>();
		for (int x = room.X - 1; x <= room.X + room.W; x++)
		{ border.Add(new Vector2I(x, room.Y - 1)); border.Add(new Vector2I(x, room.Y + room.H)); }
		for (int y = room.Y - 1; y <= room.Y + room.H; y++)
		{ border.Add(new Vector2I(room.X - 1, y)); border.Add(new Vector2I(room.X + room.W, y)); }

		foreach (var p in border)
		{
			if (GetCellSourceId(DecoLayer, p) != -1 &&
				GetCellAtlasCoords(DecoLayer, p) == TileWall)
			{
				if (_rng.Randf() < WallCutoutChance)
				{
					if (_rng.Randf() > 0.5f)
						SetCell(DecoLayer, p, AtlasSourceId, TileWallDestroyed);
					else
						// Turn it into a walkable opening (we just draw a basic floor sprite here;
						// terrain visuals will still look correct because the surrounding cells are connected)
						SetCell(FloorLayer, p, AtlasSourceId, new Vector2I(0, 0));
				}
			}
		}
	}

	private void AddOuterPits()
	{
		var filled = GetUsedCells(FloorLayer);
		if (filled.Count == 0) return;

		int minX = filled[0].X, maxX = filled[0].X;
		int minY = filled[0].Y, maxY = filled[0].Y;
		foreach (var c in filled)
		{
			if (c.X < minX) minX = c.X; if (c.X > maxX) maxX = c.X;
			if (c.Y < minY) minY = c.Y; if (c.Y > maxY) maxY = c.Y;
		}

		int thick = 2;
		for (int x = minX - thick - 2; x <= maxX + thick + 2; x++)
		for (int y = minY - thick - 2; y <= maxY + thick + 2; y++)
		{
			var pos = new Vector2I(x, y);
			bool emptyFloor = GetCellSourceId(FloorLayer, pos) == -1;
			bool emptyDeco  = GetCellSourceId(DecoLayer,  pos) == -1;
			if (emptyFloor && emptyDeco)
				SetCell(PitLayer, pos, AtlasSourceId, TilePit);
		}
	}

	// -------- helpers --------
	private int FindFirstAtlasSource()
	{
		if (TileSet == null) return 0;
		int count = TileSet.GetSourceCount();
		for (int i = 0; i < count; i++)
		{
			int sid = TileSet.GetSourceId(i);
			if (TileSet.GetSource(sid) is TileSetAtlasSource) return sid;
		}
		return 0;
	}
}
