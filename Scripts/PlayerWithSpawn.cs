// Player.cs
using Godot;
using System;

public partial class PlayerWithSpawn : CharacterBody2D
{
	// Define the signal. Note: It must end with 'EventHandler' in C#
	[Signal]
	public delegate void StaminaChangedEventHandler(float currentStamina, float maxStamina);
	// ------------------------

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
	[Export] public NodePath DungeonPath { get; set; }
	[Export] public int SpawnRoomIndex { get; set; } = 0;
	[Export] public bool SpawnOnReady { get; set; } = true;

	private bool isRunning = false;
	private float stamina;
	private bool canRun = true;

	private float stepTimer = 0.0f;
	private float runToWalkTimer = 0.0f;
	// Unused in provided code, but kept for compatibility
	private float runToWalkDelay = 0.2f; 

	private RoomDungeon dungeon;
	private string lastDirection = "down";

	public override void _Ready()
	{
		stamina = MaxStamina;
		
		// Emit once at start so HUD syncs immediately
		EmitSignal(SignalName.StaminaChanged, stamina, MaxStamina);
		// ---------------------

		if (Sprite == null) Sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		if (WalkSound == null) WalkSound = GetNode<AudioStreamPlayer2D>("WalkSound");
		if (RunSound == null) RunSound = GetNode<AudioStreamPlayer2D>("RunSound");

		if (SpawnOnReady && DungeonPath != null && !string.IsNullOrEmpty(DungeonPath.ToString()))
		{
			dungeon = GetNode<RoomDungeon>(DungeonPath);
			if (dungeon != null) CallDeferred(nameof(SpawnInDungeon), SpawnRoomIndex);
			else GD.PushWarning($"Player: Could not find dungeon at path: {DungeonPath}");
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

	public void SpawnInDungeon(int roomIndex = -1)
	{
		if (dungeon == null) return;
		var rooms = dungeon.GetRooms();
		if (rooms == null || rooms.Count == 0) return;

		if (roomIndex < 0) roomIndex = SpawnRoomIndex;
		roomIndex = Math.Clamp(roomIndex, 0, rooms.Count - 1);

		Vector2I spawnTile = dungeon.GetRandomFloorInRoom(roomIndex, 2);
		Vector2 spawnPos = dungeon.Ground.MapToLocal(spawnTile);

		GlobalPosition = spawnPos;
	}

	private void HandleInput()
	{
		Vector2 inputVelocity = Vector2.Zero;
		if (Input.IsActionPressed("ui_left")) inputVelocity.X -= 1;
		if (Input.IsActionPressed("ui_right")) inputVelocity.X += 1;
		if (Input.IsActionPressed("ui_up")) inputVelocity.Y -= 1;
		if (Input.IsActionPressed("ui_down")) inputVelocity.Y += 1;

		Velocity = inputVelocity.Normalized();

		if (Input.IsActionPressed("run") && stamina > 0 && canRun)
			isRunning = true;
		else
			isRunning = false;
	}

	private void MoveAndAnimate(float delta)
	{
		float currentSpeed = isRunning ? SpeedRun : SpeedWalk;
		Velocity *= currentSpeed;
		MoveAndSlide();

		if (Velocity == Vector2.Zero) PlayIdleAnimation();
		else PlayMovementAnimation();
	}

	private void UpdateStamina(float delta)
	{
		float previousStamina = stamina;

		if (isRunning && Velocity != Vector2.Zero)
		{
			canRun = true;
			stamina -= StaminaDrainRate * delta;

			if (stamina <= 0)
			{
				stamina = 0;
				isRunning = false;
				canRun = false;
			}
		}
		else
		{
			stamina += StaminaRechargeRate * delta;
			if (stamina > MaxStamina)
				stamina = MaxStamina;

			if (!canRun && stamina > StaminaRechargeThreshold)
				canRun = true;
		}

		// --- ADD THIS BLOCK ---
		// Only emit signal if value actually changed to save performance
		if (Math.Abs(stamina - previousStamina) > 0.01f)
		{
			EmitSignal(SignalName.StaminaChanged, stamina, MaxStamina);
		}
		// ----------------------
	}

	private void PlayIdleAnimation()
	{
		string dir = GetDirectionName();
		string anim = "idle_" + dir;
		// Simple safety check
		if(Sprite.SpriteFrames.HasAnimation(anim)) 
			Sprite.Play(anim);
	}

	private void PlayMovementAnimation()
	{
		string prefix = (isRunning) ? "run" : "walk";
		string dir = GetDirectionName();
		Sprite.Play($"{prefix}_{dir}");

		if (dir == "side")
			Sprite.FlipH = Velocity.X < 0;
	}

	private string GetDirectionName()
	{
		if (Velocity.LengthSquared() == 0) return "down";

		string direction;
		if (Mathf.Abs(Velocity.X) > Mathf.Abs(Velocity.Y)) direction = "side";
		else if (Velocity.Y < 0) direction = "up";
		else direction = "down";

		lastDirection = direction;
		return direction;
	}

	private void HandleFootsteps(float delta)
	{
		stepTimer -= delta;
		if (Velocity == Vector2.Zero)
		{
			WalkSound.Stop();
			RunSound.Stop();
			stepTimer = 0.0f;
			return;
		}

		if (isRunning)
		{
			if (stepTimer <= 0)
			{
				RunSound.Play();
				stepTimer = RunStepDelay;
			}
			return;
		}

		if (stepTimer <= 0)
		{
			WalkSound.Play();
			stepTimer = WalkStepDelay;
		}
	}
}
