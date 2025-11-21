// Player.cs
// Complete C# player script with movement, stamina, animations, and dungeon spawning

using Godot;
using System;

public partial class PlayerWithSpawn : CharacterBody2D
{
	[ExportGroup("Node References")]
	[Export] public AnimatedSprite2D Sprite { get; set; }
	[Export] public AudioStreamPlayer2D WalkSound { get; set; }
	[Export] public AudioStreamPlayer2D RunSound { get; set; }

	[ExportGroup("Movement")]
	[Export] public float SpeedWalk { get; set; } = 100.0f;
	[Export] public float SpeedRun { get; set; } = 200.0f;

	[ExportGroup("Stamina")]
	[Export] public float MaxStamina { get; set; } = 100.0f;
	[Export] public float StaminaDrainRate { get; set; } = 30.0f;
	[Export] public float StaminaRechargeRate { get; set; } = 20.0f;
	[Export] public float StaminaRechargeThreshold { get; set; } = 25.0f;

	[ExportGroup("Footsteps")]
	[Export] public float WalkStepDelay { get; set; } = 0.35f;
	[Export] public float RunStepDelay { get; set; } = 0.20f;

	[ExportGroup("Dungeon Spawning")]
	[Export] public NodePath DungeonPath { get; set; }  // Path to RoomDungeon node
	[Export] public int SpawnRoomIndex { get; set; } = 0;
	[Export] public bool SpawnOnReady { get; set; } = true;

	private bool isRunning = false;
	private float stamina;
	private bool canRun = true;

	private float stepTimer = 0.0f;
	private float runToWalkTimer = 0.0f;
	private float runToWalkDelay = 0.2f;

	private RoomDungeon dungeon;
	private string lastDirection = "down";

	public override void _Ready()
	{
		// Initialize stamina
		stamina = MaxStamina;

		// Get node references if not set in inspector
		if (Sprite == null)
			Sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		if (WalkSound == null)
			WalkSound = GetNode<AudioStreamPlayer2D>("WalkSound");
		if (RunSound == null)
			RunSound = GetNode<AudioStreamPlayer2D>("RunSound");

		// Find and spawn in dungeon if configured
		if (SpawnOnReady && DungeonPath != null && !string.IsNullOrEmpty(DungeonPath.ToString()))
		{
			dungeon = GetNode<RoomDungeon>(DungeonPath);

			if (dungeon != null)
			{
				// Wait for dungeon to generate
				CallDeferred(nameof(SpawnInDungeon), SpawnRoomIndex);
			}
			else
			{
				GD.PushWarning($"Player: Could not find dungeon at path: {DungeonPath}");
			}
		}
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		HandleInput();
		MoveAndAnimate(dt);
		HandleFootsteps(dt);
		UpdateStamina(dt);
	}

	/// <summary>
	/// Spawn player at a random floor position in specified room
	/// </summary>
	public void SpawnInDungeon(int roomIndex = -1)
	{
		if (dungeon == null)
		{
			GD.PushError("Player: No dungeon reference set");
			return;
		}

		var rooms = dungeon.GetRooms();
		if (rooms == null || rooms.Count == 0)
		{
			GD.PushError("Player: No rooms in dungeon");
			return;
		}

		// Use specified room or default SpawnRoomIndex
		if (roomIndex < 0)
			roomIndex = SpawnRoomIndex;

		roomIndex = Math.Clamp(roomIndex, 0, rooms.Count - 1);

		// Get random floor tile in room
		Vector2I spawnTile = dungeon.GetRandomFloorInRoom(roomIndex, 2);
		Vector2 spawnPos = dungeon.Ground.MapToLocal(spawnTile);

		GlobalPosition = spawnPos;
		GD.Print($"Player spawned at {spawnPos} in room {roomIndex}");
	}

	private void HandleInput()
	{
		Vector2 inputVelocity = Vector2.Zero;

		if (Input.IsActionPressed("ui_left"))
			inputVelocity.X -= 1;
		if (Input.IsActionPressed("ui_right"))
			inputVelocity.X += 1;
		if (Input.IsActionPressed("ui_up"))
			inputVelocity.Y -= 1;
		if (Input.IsActionPressed("ui_down"))
			inputVelocity.Y += 1;

		Velocity = inputVelocity.Normalized();

		if (Input.IsActionPressed("run") && stamina > 0 && canRun)
			isRunning = true;
		else
			isRunning = false;
	}

	private void MoveAndAnimate(float delta)
	{
		// This logic is simpler now. If isRunning is true, use SpeedRun.
		// If isRunning is false (by choice OR force), it uses SpeedWalk.
		float currentSpeed = isRunning ? SpeedRun : SpeedWalk;
		Velocity *= currentSpeed;
		MoveAndSlide();

		if (Velocity == Vector2.Zero)
			PlayIdleAnimation();
		else
			PlayMovementAnimation();
	}

	private void UpdateStamina(float delta)
	{
		// Check if we are running and moving
		if (isRunning && Velocity != Vector2.Zero)
		{
			canRun = true;
			stamina -= StaminaDrainRate * delta;

			if (stamina <= 0)
			{
				stamina = 0;
				isRunning = false; // Force stop running
				canRun = false;    // CRITICAL: Prevent running until stamina recovers
			}
		}
		else
		{
			// This 'else' block now handles recharging
			stamina += StaminaRechargeRate * delta;
			if (stamina > MaxStamina)
				stamina = MaxStamina;

			if (!canRun && stamina > StaminaRechargeThreshold)
				canRun = true;
		}
	}

	private void PlayIdleAnimation()
	{
		string dir = GetDirectionName();
		switch (dir)
		{
			case "up":
				Sprite.Play("idle_up");
				break;
			case "down":
				Sprite.Play("idle_down");
				break;
			case "side":
				Sprite.Play("idle_side");
				// Keeps facing the same way as before
				break;
		}
	}

	private void PlayMovementAnimation()
	{
		string prefix = (isRunning || runToWalkTimer > 0) ? "run" : "walk";
		string dir = GetDirectionName();
		Sprite.Play($"{prefix}_{dir}");

		if (dir == "side")
			Sprite.FlipH = Velocity.X < 0;
	}

	private string GetDirectionName()
	{
		// Check for movement first
		if (Velocity.LengthSquared() == 0)
		{
			// If no movement, try to use the last known direction from sprite
			return "down"; // Default idle direction
		}

		// If moving, calculate direction
		string direction;
		if (Mathf.Abs(Velocity.X) > Mathf.Abs(Velocity.Y))
			direction = "side";
		else if (Velocity.Y < 0)
			direction = "up";
		else
			direction = "down";

		lastDirection = direction;
		return direction;
	}

	private void HandleFootsteps(float delta)
	{
		stepTimer -= delta;

		// No movement → stop sounds
		if (Velocity == Vector2.Zero)
		{
			WalkSound.Stop();
			RunSound.Stop();
			stepTimer = 0.0f;
			return;
		}

		// Running footsteps
		if (isRunning)
		{
			if (stepTimer <= 0)
			{
				RunSound.Play();
				stepTimer = RunStepDelay;
			}
			return;
		}

		// Walking footsteps
		if (stepTimer <= 0)
		{
			WalkSound.Play();
			stepTimer = WalkStepDelay;
		}
	}

	// ------------------------------------------------------
	// Marker function so enemies can identify this as Player
	// ------------------------------------------------------
	public void PlayerMarker()
	{
		// Empty marker method
	}

	// ------------------------------------------------------
	// Public getters for stamina (useful for UI)
	// ------------------------------------------------------
	public float GetStamina() => stamina;
	public float GetMaxStamina() => MaxStamina;
	public bool IsRunning() => isRunning;
	public bool CanRun() => canRun;
	public float GetStaminaPercent() => stamina / MaxStamina;
}
