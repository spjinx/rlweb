// DungeonWithCliffs_Min.cs  (Godot 4.x, C#)
// Attach to your parent Node2D (e.g., "DungeonRoot").
// Set GroundMapPath and CliffsMapPath in the Inspector.

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Godot.Collections;

public partial class RoomDungeon : Node2D
{
	// --- Node paths to your two TileMaps ---
	[Export] public NodePath GroundMapPath { get; set; }
	[Export] public NodePath CliffsMapPath { get; set; }

	private TileMap Ground;   // floors (terrain connect)
	private TileMap Cliffs;   // cliffs (manual stamp)

	// --- Map / generation knobs ---
	[Export] public int MapWidth  { get; set; } = 80;
	[Export] public int MapHeight { get; set; } = 60;

	[Export] public int RoomCountMin { get; set; } = 8;
	[Export] public int RoomCountMax { get; set; } = 12;

	[Export] public Vector2I RoomSizeMin { get; set; } = new Vector2I(8, 6);
	[Export] public Vector2I RoomSizeMax { get; set; } = new Vector2I(18, 12);

	// Corridors wide enough to dash: total width = 2*half + 1  (2 => 5-wide)
	[Export] public int CorridorHalfWidth { get; set; } = 2;
	[Export] public int CenterClearRadius { get; set; } = 2;

	// --- Floor terrain mapping (use your dump: set=0..5, terrain=0 for each) ---
	public enum TerrainFamily { Grass, Sand, Rock, Dirt, Snow, Brick }
	[Export] public TerrainFamily FloorFamily { get; set; } = TerrainFamily.Rock;

	[ExportGroup("Floor Terrains (Terrain Set / Terrain)")]
	[Export] public int Grass_TerrainSet { get; set; } = 0;  [Export] public int Grass_Terrain { get; set; } = 0;
	[Export] public int Sand_TerrainSet  { get; set; } = 1;  [Export] public int Sand_Terrain  { get; set; } = 0;
	[Export] public int Rock_TerrainSet  { get; set; } = 2;  [Export] public int Rock_Terrain  { get; set; } = 0;
	[Export] public int Dirt_TerrainSet  { get; set; } = 3;  [Export] public int Dirt_Terrain  { get; set; } = 0;
	[Export] public int Snow_TerrainSet  { get; set; } = 4;  [Export] public int Snow_Terrain  { get; set; } = 0;
	[Export] public int Brick_TerrainSet { get; set; } = 5;  [Export] public int Brick_Terrain { get; set; } = 0;

	// --- Cliff tiles (atlas coords in the Cliffs TileSet source) ---
	[ExportGroup("Cliff Tiles")]
	[Export] public int CliffSourceId { get; set; } = 1;               // your wall/cliff source id
	[Export] public Vector2I CliffTopAtlas { get; set; } = new Vector2I(0, 0); // the lip
	[Export] public Vector2I CliffMidAtlas { get; set; } = new Vector2I(1, 0); // repeating column
	[Export] public Vector2I CliffBotAtlas { get; set; } = new Vector2I(2, 0); // optional bottom cap
	[Export] public bool UseBottomCap { get; set; } = true;
	[Export] public int CliffHeightRows { get; set; } = 2;              // how many mid rows under the top

	[Export] public int Seed { get; set; } = 0;

	// --- internals ---
	private bool[,] floor;
	private List<RectI> rooms;
	private Random rng;

	private static readonly Vector2I[] Cardinal = new[]
	{
		new Vector2I( 0, -1), new Vector2I( 1,  0),
		new Vector2I( 0,  1), new Vector2I(-1,  0)
	};

	public override void _Ready()
	{
		if (GroundMapPath == null || CliffsMapPath == null)
		{
			GD.PushError("Set GroundMapPath and CliffsMapPath in the Inspector.");
			return;
		}

		Ground = GetNode<TileMap>(GroundMapPath);
		Cliffs = GetNode<TileMap>(CliffsMapPath);

		Generate();
	}

	public void Generate()
	{
		rng = (Seed == 0) ? new Random() : new Random(Seed);

		Ground.Clear();
		Cliffs.Clear();

		floor = new bool[MapWidth, MapHeight];
		rooms = MakeRooms();

		foreach (var r in rooms)
		{
			CarveRect(r);
			KeepClear(r.Center(), CenterClearRadius);
		}

		ConnectRooms();

		// 1) Floors via terrain connect on Ground
		var cells = new Array<Vector2I>(AllFloor().ToArray());
		var (setId, terrId) = GetFloorTerrain(FloorFamily);
		Ground.SetCellsTerrainConnect(0, cells, setId, terrId, true);

		// 2) Cliffs stamped around boundary on Cliffs (top + stacked mids + optional bottom)
		StampCliffs();
	}

	// ---------- Cliff stamping ----------
	private void StampCliffs()
	{
		foreach (var rim in GatherRim())
		{
			// place top at rim
			Cliffs.SetCell(0, rim, CliffSourceId, CliffTopAtlas);

			// stack middles going down (+Y)
			for (int i = 1; i <= CliffHeightRows; i++)
			{
				var below = new Vector2I(rim.X, rim.Y + i);
				if (!InBounds(below)) break;
				if (floor[below.X, below.Y]) break; // don't overwrite walkable
				Cliffs.SetCell(0, below, CliffSourceId, CliffMidAtlas);
			}

			// optional bottom cap
			if (UseBottomCap)
			{
				var bot = new Vector2I(rim.X, rim.Y + CliffHeightRows + 1);
				if (InBounds(bot) && !floor[bot.X, bot.Y])
					Cliffs.SetCell(0, bot, CliffSourceId, CliffBotAtlas);
			}
		}
	}

	private IEnumerable<Vector2I> GatherRim()
	{
		for (int y = 0; y < MapHeight; y++)
		for (int x = 0; x < MapWidth; x++)
		{
			if (floor[x, y]) continue;
			bool nextToFloor = false;
			foreach (var d in Cardinal)
			{
				int nx = x + d.X, ny = y + d.Y;
				if (InBounds(nx, ny) && floor[nx, ny]) { nextToFloor = true; break; }
			}
			if (nextToFloor) yield return new Vector2I(x, y);
		}
	}

	// ---------- floor terrain mapping ----------
	private (int setId, int terrId) GetFloorTerrain(TerrainFamily f) => f switch
	{
		TerrainFamily.Grass => (Grass_TerrainSet, Grass_Terrain),
		TerrainFamily.Sand  => (Sand_TerrainSet,  Sand_Terrain),
		TerrainFamily.Rock  => (Rock_TerrainSet,  Rock_Terrain),
		TerrainFamily.Dirt  => (Dirt_TerrainSet,  Dirt_Terrain),
		TerrainFamily.Snow  => (Snow_TerrainSet,  Snow_Terrain),
		TerrainFamily.Brick => (Brick_TerrainSet, Brick_Terrain),
		_ => (Rock_TerrainSet, Rock_Terrain)
	};

	// ---------- carving ----------
	private struct RectI
	{
		public int X, Y, W, H;
		public RectI(int x,int y,int w,int h){X=x;Y=y;W=w;H=h;}
		public Vector2I Center() => new Vector2I(X + W/2, Y + H/2);
		public bool Intersects(RectI o, int pad=2)
		{
			return !(X + W + pad <= o.X || o.X + o.W + pad <= X ||
					 Y + H + pad <= o.Y || o.Y + o.H + pad <= Y);
		}
	}

	private List<RectI> MakeRooms()
	{
		int target = rng.Next(RoomCountMin, RoomCountMax + 1);
		var list = new List<RectI>();
		int tries = target * 20;

		while (list.Count < target && tries-- > 0)
		{
			int w = rng.Next(RoomSizeMin.X, RoomSizeMax.X + 1);
			int h = rng.Next(RoomSizeMin.Y, RoomSizeMax.Y + 1);
			int x = rng.Next(2, Math.Max(2, MapWidth  - w - 2));
			int y = rng.Next(2, Math.Max(2, MapHeight - h - 2));
			var r = new RectI(x,y,w,h);

			bool overlap = false;
			foreach (var e in list) { if (r.Intersects(e, 3)) { overlap = true; break; } }
			if (!overlap) list.Add(r);
		}
		return list;
	}

	private void CarveRect(RectI r)
	{
		for (int yy = r.Y; yy < r.Y + r.H; yy++)
		for (int xx = r.X; xx < r.X + r.W; xx++)
			if (InBounds(xx, yy)) floor[xx, yy] = true;
	}

	private void KeepClear(Vector2I c, int radius)
	{
		for (int y = c.Y - radius; y <= c.Y + radius; y++)
		for (int x = c.X - radius; x <= c.X + radius; x++)
			if (InBounds(x, y)) floor[x, y] = true;
	}

	private void ConnectRooms()
	{
		if (rooms.Count <= 1) return;

		var centers = rooms.Select(r => r.Center()).ToList();
		var connected = new List<int> { 0 };
		var remaining = new HashSet<int>(Enumerable.Range(1, centers.Count - 1));

		while (remaining.Count > 0)
		{
			float best = float.MaxValue; int a = -1, b = -1;
			foreach (int i in connected)
			foreach (int j in remaining)
			{
				float d = centers[i].DistanceTo(centers[j]);
				if (d < best) { best = d; a = i; b = j; }
			}

			CarveWide(centers[a], centers[b], CorridorHalfWidth);
			connected.Add(b);
			remaining.Remove(b);
		}
	}

	private void CarveWide(Vector2I a, Vector2I b, int half)
	{
		bool firstX = rng.NextDouble() < 0.5;
		if (firstX)
		{
			DiskLine(a, new Vector2I(b.X, a.Y), half);
			DiskLine(new Vector2I(b.X, a.Y), b, half);
		}
		else
		{
			DiskLine(a, new Vector2I(a.X, b.Y), half);
			DiskLine(new Vector2I(a.X, b.Y), b, half);
		}
		KeepClear(a, 1);
		KeepClear(b, 1);
	}

	private void DiskLine(Vector2I from, Vector2I to, int r)
	{
		var p = from;
		var step = new Vector2I(Math.Sign(to.X - from.X), Math.Sign(to.Y - from.Y));
		while (p != to)
		{
			Disk(p, r);
			p = new Vector2I(p.X + step.X, p.Y + step.Y);
		}
		Disk(to, r);
	}

	private void Disk(Vector2I c, int r)
	{
		for (int y = c.Y - r; y <= c.Y + r; y++)
		for (int x = c.X - r; x <= c.X + r; x++)
		{
			if (!InBounds(x, y)) continue;
			if ((x - c.X)*(x - c.X) + (y - c.Y)*(y - c.Y) <= r*r)
				floor[x, y] = true;
		}
	}

	private IEnumerable<Vector2I> AllFloor()
	{
		for (int y = 0; y < MapHeight; y++)
		for (int x = 0; x < MapWidth; x++)
			if (floor[x, y]) yield return new Vector2I(x, y);
	}

	private bool InBounds(Vector2I p) => InBounds(p.X, p.Y);
	private bool InBounds(int x, int y) => x >= 0 && x < MapWidth && y >= 0 && y < MapHeight;
}
