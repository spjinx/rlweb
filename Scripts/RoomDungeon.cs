// RoomDungeon.cs
// Floors + airtight thick walls with proper corners and floor-underpaint
// WITH SPAWNING SUPPORT METHODS AND BIOME-BASED GENERATION

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Godot.Collections;

public partial class RoomDungeon : Node2D
{
	[Export] public NodePath GroundMapPath { get; set; }
	[Export] public NodePath WallsMapPath { get; set; }

	public TileMap Ground;
	public TileMap Walls;

	[Export] public int MapWidth  { get; set; } = 80;
	[Export] public int MapHeight { get; set; } = 60;

	[Export] public int RoomCountMin { get; set; } = 8;
	[Export] public int RoomCountMax { get; set; } = 12;

	[Export] public Vector2I RoomSizeMin { get; set; } = new Vector2I(8, 6);
	[Export] public Vector2I RoomSizeMax { get; set; } = new Vector2I(18, 12);

	[Export] public int CorridorHalfWidth { get; set; } = 2;
	[Export] public int CenterClearRadius { get; set; } = 2;

	public enum TerrainFamily { Grass, Sand, Rock, Dirt, Snow, Brick }
	[Export] public TerrainFamily FloorFamily { get; set; } = TerrainFamily.Rock;

	[ExportGroup("Floor Terrains")]
	[Export] public int Grass_TerrainSet { get; set; } = 0;  [Export] public int Grass_Terrain { get; set; } = 0;
	[Export] public int Sand_TerrainSet  { get; set; } = 1;  [Export] public int Sand_Terrain  { get; set; } = 0;
	[Export] public int Rock_TerrainSet  { get; set; } = 2;  [Export] public int Rock_Terrain  { get; set; } = 0;
	[Export] public int Dirt_TerrainSet  { get; set; } = 3;  [Export] public int Dirt_Terrain  { get; set; } = 0;
	[Export] public int Snow_TerrainSet  { get; set; } = 4;  [Export] public int Snow_Terrain  { get; set; } = 0;
	[Export] public int Brick_TerrainSet { get; set; } = 5;  [Export] public int Brick_Terrain { get; set; } = 0;

	[ExportGroup("Wall Tilesets - Grass")]
	[Export] public int Grass_WallSourceId { get; set; } = 1;
	[Export] public Vector2I Grass_OuterTopLeft     { get; set; } = new Vector2I(16, 13);
	[Export] public Vector2I Grass_TopEdge          { get; set; } = new Vector2I(14, 13);
	[Export] public Vector2I Grass_OuterTopRight    { get; set; } = new Vector2I(13, 13);
	[Export] public Vector2I Grass_LeftEdge         { get; set; } = new Vector2I(17, 2);
	[Export] public Vector2I Grass_Center           { get; set; } = new Vector2I(15, 2);
	[Export] public Vector2I Grass_RightEdge        { get; set; } = new Vector2I(12, 2);
	[Export] public Vector2I Grass_InnerTopLeft     { get; set; } = new Vector2I(13, 5);
	[Export] public Vector2I Grass_InnerTopRight    { get; set; } = new Vector2I(16, 5);
	[Export] public Vector2I Grass_InnerBottomLeft  { get; set; } = new Vector2I(16, 12);
	[Export] public Vector2I Grass_InnerBottomRight { get; set; } = new Vector2I(13, 12);
	[Export] public Vector2I Grass_OuterBottomLeft  { get; set; } = new Vector2I(16, 0);
	[Export] public Vector2I Grass_BottomEdge       { get; set; } = new Vector2I(15, 0);
	[Export] public Vector2I Grass_OuterBottomRight { get; set; } = new Vector2I(13, 0);

	[ExportGroup("Wall Tilesets - Sand")]
	[Export] public int Sand_WallSourceId { get; set; } = 1;
	[Export] public Vector2I Sand_OuterTopLeft     { get; set; } = new Vector2I(10, 13);
	[Export] public Vector2I Sand_TopEdge          { get; set; } = new Vector2I(8, 13);
	[Export] public Vector2I Sand_OuterTopRight    { get; set; } = new Vector2I(7, 13);
	[Export] public Vector2I Sand_LeftEdge         { get; set; } = new Vector2I(11, 2);
	[Export] public Vector2I Sand_Center           { get; set; } = new Vector2I(9, 2);
	[Export] public Vector2I Sand_RightEdge        { get; set; } = new Vector2I(6, 2);
	[Export] public Vector2I Sand_InnerTopLeft     { get; set; } = new Vector2I(7, 5);
	[Export] public Vector2I Sand_InnerTopRight    { get; set; } = new Vector2I(10, 5);
	[Export] public Vector2I Sand_InnerBottomLeft  { get; set; } = new Vector2I(10, 12);
	[Export] public Vector2I Sand_InnerBottomRight { get; set; } = new Vector2I(7, 12);
	[Export] public Vector2I Sand_OuterBottomLeft  { get; set; } = new Vector2I(10, 0);
	[Export] public Vector2I Sand_BottomEdge       { get; set; } = new Vector2I(9, 0);
	[Export] public Vector2I Sand_OuterBottomRight { get; set; } = new Vector2I(7, 0);

	[ExportGroup("Wall Tilesets - Rock")]
	[Export] public int Rock_WallSourceId { get; set; } = 1;
	[Export] public Vector2I Rock_OuterTopLeft     { get; set; } = new Vector2I(4, 13);
	[Export] public Vector2I Rock_TopEdge          { get; set; } = new Vector2I(2, 13);
	[Export] public Vector2I Rock_OuterTopRight    { get; set; } = new Vector2I(1, 13);
	[Export] public Vector2I Rock_LeftEdge         { get; set; } = new Vector2I(5, 2);
	[Export] public Vector2I Rock_Center           { get; set; } = new Vector2I(3, 2);
	[Export] public Vector2I Rock_RightEdge        { get; set; } = new Vector2I(0, 2);
	[Export] public Vector2I Rock_InnerTopLeft     { get; set; } = new Vector2I(1, 5);
	[Export] public Vector2I Rock_InnerTopRight    { get; set; } = new Vector2I(4, 5);
	[Export] public Vector2I Rock_InnerBottomLeft  { get; set; } = new Vector2I(4, 12);
	[Export] public Vector2I Rock_InnerBottomRight { get; set; } = new Vector2I(1, 12);
	[Export] public Vector2I Rock_OuterBottomLeft  { get; set; } = new Vector2I(4, 0);
	[Export] public Vector2I Rock_BottomEdge       { get; set; } = new Vector2I(3, 0);
	[Export] public Vector2I Rock_OuterBottomRight { get; set; } = new Vector2I(1, 0);

	[ExportGroup("Wall Tilesets - Dirt")]
	[Export] public int Dirt_WallSourceId { get; set; } = 1;
	[Export] public Vector2I Dirt_OuterTopLeft     { get; set; } = new Vector2I(16, 13);
	[Export] public Vector2I Dirt_TopEdge          { get; set; } = new Vector2I(14, 13);
	[Export] public Vector2I Dirt_OuterTopRight    { get; set; } = new Vector2I(13, 13);
	[Export] public Vector2I Dirt_LeftEdge         { get; set; } = new Vector2I(17, 2);
	[Export] public Vector2I Dirt_Center           { get; set; } = new Vector2I(15, 2);
	[Export] public Vector2I Dirt_RightEdge        { get; set; } = new Vector2I(12, 2);
	[Export] public Vector2I Dirt_InnerTopLeft     { get; set; } = new Vector2I(13, 5);
	[Export] public Vector2I Dirt_InnerTopRight    { get; set; } = new Vector2I(16, 5);
	[Export] public Vector2I Dirt_InnerBottomLeft  { get; set; } = new Vector2I(16, 12);
	[Export] public Vector2I Dirt_InnerBottomRight { get; set; } = new Vector2I(13, 12);
	[Export] public Vector2I Dirt_OuterBottomLeft  { get; set; } = new Vector2I(16, 0);
	[Export] public Vector2I Dirt_BottomEdge       { get; set; } = new Vector2I(15, 0);
	[Export] public Vector2I Dirt_OuterBottomRight { get; set; } = new Vector2I(13, 0);

	[ExportGroup("Wall Tilesets - Snow")]
	[Export] public int Snow_WallSourceId { get; set; } = 1;
	[Export] public Vector2I Snow_OuterTopLeft     { get; set; } = new Vector2I(10, 13);
	[Export] public Vector2I Snow_TopEdge          { get; set; } = new Vector2I(8, 13);
	[Export] public Vector2I Snow_OuterTopRight    { get; set; } = new Vector2I(7, 13);
	[Export] public Vector2I Snow_LeftEdge         { get; set; } = new Vector2I(11, 2);
	[Export] public Vector2I Snow_Center           { get; set; } = new Vector2I(9, 2);
	[Export] public Vector2I Snow_RightEdge        { get; set; } = new Vector2I(6, 2);
	[Export] public Vector2I Snow_InnerTopLeft     { get; set; } = new Vector2I(7, 5);
	[Export] public Vector2I Snow_InnerTopRight    { get; set; } = new Vector2I(10, 5);
	[Export] public Vector2I Snow_InnerBottomLeft  { get; set; } = new Vector2I(10, 12);
	[Export] public Vector2I Snow_InnerBottomRight { get; set; } = new Vector2I(7, 12);
	[Export] public Vector2I Snow_OuterBottomLeft  { get; set; } = new Vector2I(10, 0);
	[Export] public Vector2I Snow_BottomEdge       { get; set; } = new Vector2I(9, 0);
	[Export] public Vector2I Snow_OuterBottomRight { get; set; } = new Vector2I(7, 0);

	[ExportGroup("Wall Tilesets - Brick")]
	[Export] public int Brick_WallSourceId { get; set; } = 1;
	[Export] public Vector2I Brick_OuterTopLeft     { get; set; } = new Vector2I(10, 13);
	[Export] public Vector2I Brick_TopEdge          { get; set; } = new Vector2I(8, 13);
	[Export] public Vector2I Brick_OuterTopRight    { get; set; } = new Vector2I(7, 13);
	[Export] public Vector2I Brick_LeftEdge         { get; set; } = new Vector2I(11, 2);
	[Export] public Vector2I Brick_Center           { get; set; } = new Vector2I(9, 2);
	[Export] public Vector2I Brick_RightEdge        { get; set; } = new Vector2I(6, 2);
	[Export] public Vector2I Brick_InnerTopLeft     { get; set; } = new Vector2I(7, 5);
	[Export] public Vector2I Brick_InnerTopRight    { get; set; } = new Vector2I(10, 5);
	[Export] public Vector2I Brick_InnerBottomLeft  { get; set; } = new Vector2I(10, 12);
	[Export] public Vector2I Brick_InnerBottomRight { get; set; } = new Vector2I(7, 12);
	[Export] public Vector2I Brick_OuterBottomLeft  { get; set; } = new Vector2I(10, 0);
	[Export] public Vector2I Brick_BottomEdge       { get; set; } = new Vector2I(9, 0);
	[Export] public Vector2I Brick_OuterBottomRight { get; set; } = new Vector2I(7, 0);

	[Export] public int WallThickness { get; set; } = 5;

	[Export] public int Seed { get; set; } = 0;

	private bool[,] floor;
	private bool[,] wall;
	private List<RectI> rooms;
	private Random rng;

	public override void _Ready()
	{
		if (GroundMapPath == null || WallsMapPath == null)
		{
			GD.PushError("Set GroundMapPath and WallsMapPath in the Inspector.");
			return;
		}
		Ground = GetNode<TileMap>(GroundMapPath);
		Walls  = GetNode<TileMap>(WallsMapPath);
		Generate();
	}

	public void Generate()
	{
		rng = (Seed == 0) ? new Random() : new Random(Seed);

		// Randomly select a biome for this generation
		var biomes = Enum.GetValues(typeof(TerrainFamily));
		FloorFamily = (TerrainFamily)biomes.GetValue(rng.Next(biomes.Length));
		GD.Print($"Selected biome: {FloorFamily}");

		Ground.Clear();
		Walls.Clear();

		floor = new bool[MapWidth, MapHeight];
		wall  = new bool[MapWidth, MapHeight];
		rooms = MakeRooms();

		foreach (var r in rooms)
		{
			CarveRect(r);
			KeepClear(r.Center(), CenterClearRadius);
		}
		ConnectRooms();

		// 1) Build airtight thick wall mask and place wall tiles first
		BuildThickWalls();

		// 2) Underpaint floor into any wall cell that touches floor (kills "moat")
		PaintFloorUnderWalls();

		// 3) Now paint the floor terrain after underpaint
		var floorCells = new Array<Vector2I>(AllFloor().ToArray());
		var (floorSet, floorTerr) = GetFloorTerrain(FloorFamily);
		Ground.SetCellsTerrainConnect(0, floorCells, floorSet, floorTerr, true);

		GD.Print($"Generated {rooms.Count} rooms with thick airtight walls + underpainted floor");
	}

	private void PlaceWallTilesWithInnerCorners()
	{
		int placed = 0;

		// Get the appropriate wall tiles for the current biome
		var (sourceId, outerTL, topE, outerTR, leftE, center, rightE, 
			 innerTL, innerTR, innerBL, innerBR, outerBL, bottomE, outerBR) = GetWallTiles(FloorFamily);

		for (int y = 0; y < MapHeight; y++)
		for (int x = 0; x < MapWidth; x++)
		{
			if (!wall[x, y]) continue;

			bool hasFloorN  = InBounds(x, y - 1) && floor[x, y - 1];
			bool hasFloorS  = InBounds(x, y + 1) && floor[x, y + 1];
			bool hasFloorE  = InBounds(x + 1, y) && floor[x + 1, y];
			bool hasFloorW  = InBounds(x - 1, y) && floor[x - 1, y];
			bool hasFloorNE = InBounds(x + 1, y - 1) && floor[x + 1, y - 1];
			bool hasFloorNW = InBounds(x - 1, y - 1) && floor[x - 1, y - 1];
			bool hasFloorSE = InBounds(x + 1, y + 1) && floor[x + 1, y + 1];
			bool hasFloorSW = InBounds(x - 1, y + 1) && floor[x - 1, y + 1];

			Vector2I tileToUse = center;

			// Concave inner corners: two orthogonals = floor, diagonal = not floor
			if (hasFloorN && hasFloorW && !hasFloorNW)
				tileToUse = innerTL;
			else if (hasFloorN && hasFloorE && !hasFloorNE)
				tileToUse = innerTR;
			else if (hasFloorS && hasFloorW && !hasFloorSW)
				tileToUse = innerBL;
			else if (hasFloorS && hasFloorE && !hasFloorSE)
				tileToUse = innerBR;
			// Convex outer corners
			else if (hasFloorS && hasFloorE && !hasFloorN && !hasFloorW)
				tileToUse = outerTL;
			else if (hasFloorS && hasFloorW && !hasFloorN && !hasFloorE)
				tileToUse = outerTR;
			else if (hasFloorN && hasFloorE && !hasFloorS && !hasFloorW)
				tileToUse = outerBL;
			else if (hasFloorN && hasFloorW && !hasFloorS && !hasFloorE)
				tileToUse = outerBR;
			// Edges
			else if (hasFloorS)      tileToUse = topE;
			else if (hasFloorN)      tileToUse = bottomE;
			else if (hasFloorE)      tileToUse = leftE;
			else if (hasFloorW)      tileToUse = rightE;

			Walls.SetCell(0, new Vector2I(x, y), sourceId, tileToUse);
			placed++;
		}

		GD.Print($"Placed {placed} wall tiles (with inner corners) for biome: {FloorFamily}");
	}

	// ---------- FLOOR GEN HELPERS ----------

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

	private (int sourceId, Vector2I outerTL, Vector2I topE, Vector2I outerTR, 
			 Vector2I leftE, Vector2I center, Vector2I rightE,
			 Vector2I innerTL, Vector2I innerTR, Vector2I innerBL, Vector2I innerBR,
			 Vector2I outerBL, Vector2I bottomE, Vector2I outerBR) GetWallTiles(TerrainFamily f) => f switch
	{
		TerrainFamily.Grass => (
			Grass_WallSourceId, Grass_OuterTopLeft, Grass_TopEdge, Grass_OuterTopRight,
			Grass_LeftEdge, Grass_Center, Grass_RightEdge,
			Grass_InnerTopLeft, Grass_InnerTopRight, Grass_InnerBottomLeft, Grass_InnerBottomRight,
			Grass_OuterBottomLeft, Grass_BottomEdge, Grass_OuterBottomRight
		),
		TerrainFamily.Sand => (
			Sand_WallSourceId, Sand_OuterTopLeft, Sand_TopEdge, Sand_OuterTopRight,
			Sand_LeftEdge, Sand_Center, Sand_RightEdge,
			Sand_InnerTopLeft, Sand_InnerTopRight, Sand_InnerBottomLeft, Sand_InnerBottomRight,
			Sand_OuterBottomLeft, Sand_BottomEdge, Sand_OuterBottomRight
		),
		TerrainFamily.Rock => (
			Rock_WallSourceId, Rock_OuterTopLeft, Rock_TopEdge, Rock_OuterTopRight,
			Rock_LeftEdge, Rock_Center, Rock_RightEdge,
			Rock_InnerTopLeft, Rock_InnerTopRight, Rock_InnerBottomLeft, Rock_InnerBottomRight,
			Rock_OuterBottomLeft, Rock_BottomEdge, Rock_OuterBottomRight
		),
		TerrainFamily.Dirt => (
			Dirt_WallSourceId, Dirt_OuterTopLeft, Dirt_TopEdge, Dirt_OuterTopRight,
			Dirt_LeftEdge, Dirt_Center, Dirt_RightEdge,
			Dirt_InnerTopLeft, Dirt_InnerTopRight, Dirt_InnerBottomLeft, Dirt_InnerBottomRight,
			Dirt_OuterBottomLeft, Dirt_BottomEdge, Dirt_OuterBottomRight
		),
		TerrainFamily.Snow => (
			Snow_WallSourceId, Snow_OuterTopLeft, Snow_TopEdge, Snow_OuterTopRight,
			Snow_LeftEdge, Snow_Center, Snow_RightEdge,
			Snow_InnerTopLeft, Snow_InnerTopRight, Snow_InnerBottomLeft, Snow_InnerBottomRight,
			Snow_OuterBottomLeft, Snow_BottomEdge, Snow_OuterBottomRight
		),
		TerrainFamily.Brick => (
			Brick_WallSourceId, Brick_OuterTopLeft, Brick_TopEdge, Brick_OuterTopRight,
			Brick_LeftEdge, Brick_Center, Brick_RightEdge,
			Brick_InnerTopLeft, Brick_InnerTopRight, Brick_InnerBottomLeft, Brick_InnerBottomRight,
			Brick_OuterBottomLeft, Brick_BottomEdge, Brick_OuterBottomRight
		),
		_ => (
			Rock_WallSourceId, Rock_OuterTopLeft, Rock_TopEdge, Rock_OuterTopRight,
			Rock_LeftEdge, Rock_Center, Rock_RightEdge,
			Rock_InnerTopLeft, Rock_InnerTopRight, Rock_InnerBottomLeft, Rock_InnerBottomRight,
			Rock_OuterBottomLeft, Rock_BottomEdge, Rock_OuterBottomRight
		)
	};

	private void BuildThickWalls()
	{
		// First ring: 8-neighbor dilation of floor, minus floor itself
		bool[,] ring = Dilate(floor, includeDiagonals: true);
		for (int y = 0; y < MapHeight; y++)
		for (int x = 0; x < MapWidth; x++)
			wall[x, y] = ring[x, y] && !floor[x, y];

		// Bridge diagonal pinholes inside L turns
		BridgeDiagonalGaps();

		// Thicken outward
		for (int i = 1; i < WallThickness; i++)
		{
			bool[,] next = Dilate(wall, includeDiagonals: true);
			for (int y = 0; y < MapHeight; y++)
			for (int x = 0; x < MapWidth; x++)
				wall[x, y] = wall[x, y] || (next[x, y] && !floor[x, y]);
		}

		PlaceWallTilesWithInnerCorners();
	}

	private bool[,] Dilate(bool[,] src, bool includeDiagonals)
	{
		bool[,] outm = new bool[MapWidth, MapHeight];
		Vector2I[] neigh = includeDiagonals
			? new Vector2I[] { new(0,-1), new(1,0), new(0,1), new(-1,0), new(-1,-1), new(1,-1), new(-1,1), new(1,1) }
			: new Vector2I[] { new(0,-1), new(1,0), new(0,1), new(-1,0) };

		for (int y = 0; y < MapHeight; y++)
		for (int x = 0; x < MapWidth; x++)
		{
			if (src[x, y]) { outm[x, y] = true; continue; }
			foreach (var d in neigh)
			{
				int nx = x + d.X, ny = y + d.Y;
				if (InBounds(nx, ny) && src[nx, ny]) { outm[x, y] = true; break; }
			}
		}
		return outm;
	}

	private void BridgeDiagonalGaps()
	{
		for (int y = 0; y < MapHeight; y++)
		for (int x = 0; x < MapWidth; x++)
		{
			if (wall[x, y] || floor[x, y]) continue;

			bool n = InBounds(x, y - 1) && floor[x, y - 1];
			bool s = InBounds(x, y + 1) && floor[x, y + 1];
			bool e = InBounds(x + 1, y) && floor[x + 1, y];
			bool w = InBounds(x - 1, y) && floor[x - 1, y];

			if ((n && w) || (n && e) || (s && w) || (s && e))
				wall[x, y] = true;
		}
	}

	private void PaintFloorUnderWalls()
	{
		for (int y = 0; y < MapHeight; y++)
		for (int x = 0; x < MapWidth; x++)
		{
			if (!wall[x, y]) continue;

			bool n  = InBounds(x, y - 1) && floor[x, y - 1];
			bool s  = InBounds(x, y + 1) && floor[x, y + 1];
			bool e  = InBounds(x + 1, y) && floor[x + 1, y];
			bool w  = InBounds(x - 1, y) && floor[x - 1, y];
			bool ne = InBounds(x + 1, y - 1) && floor[x + 1, y - 1];
			bool nw = InBounds(x - 1, y - 1) && floor[x - 1, y - 1];
			bool se = InBounds(x + 1, y + 1) && floor[x + 1, y + 1];
			bool sw = InBounds(x - 1, y + 1) && floor[x - 1, y + 1];

			if (n || s || e || w || ne || nw || se || sw)
				floor[x, y] = true; // underpaint
		}
	}

	public struct RectI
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

	// ---------- SPAWNING SUPPORT METHODS ----------

	/// <summary>
	/// Exposes the list of generated rooms for spawn systems
	/// </summary>
	public List<RectI> GetRooms()
	{
		return rooms;
	}

	/// <summary>
	/// Gets the center position of a specific room in world coordinates
	/// </summary>
	public Vector2 GetRoomCenterWorld(int roomIndex)
	{
		if (roomIndex < 0 || roomIndex >= rooms.Count)
		{
			GD.PushError($"Invalid room index: {roomIndex}");
			return Vector2.Zero;
		}

		Vector2I tileCenter = rooms[roomIndex].Center();
		return Ground.MapToLocal(tileCenter);
	}

	/// <summary>
	/// Checks if a tile coordinate is floor
	/// </summary>
	public bool IsFloorTile(Vector2I tile)
	{
		if (!InBounds(tile))
			return false;
		
		return floor[tile.X, tile.Y];
	}

	/// <summary>
	/// Checks if a tile coordinate is wall
	/// </summary>
	public bool IsWallTile(Vector2I tile)
	{
		if (!InBounds(tile))
			return false;
		
		return wall[tile.X, tile.Y];
	}

	/// <summary>
	/// Gets a random floor tile within a specific room
	/// </summary>
	public Vector2I GetRandomFloorInRoom(int roomIndex, int padding = 1)
	{
		if (roomIndex < 0 || roomIndex >= rooms.Count)
		{
			GD.PushError($"Invalid room index: {roomIndex}");
			return Vector2I.Zero;
		}

		var room = rooms[roomIndex];
		
		// Create list of valid tiles in room
		var validTiles = new List<Vector2I>();
		
		for (int y = room.Y + padding; y < room.Y + room.H - padding; y++)
		{
			for (int x = room.X + padding; x < room.X + room.W - padding; x++)
			{
				Vector2I tile = new Vector2I(x, y);
				if (IsFloorTile(tile) && !IsWallTile(tile))
				{
					validTiles.Add(tile);
				}
			}
		}

		if (validTiles.Count == 0)
		{
			return room.Center();
		}

		int randomIndex = rng.Next(0, validTiles.Count);
		return validTiles[randomIndex];
	}
}
