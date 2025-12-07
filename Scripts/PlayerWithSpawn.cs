// PlayerWithSpawn.cs
using Godot;
using System;

public partial class PlayerWithSpawn : CharacterBody2D
{
	// HEALTH SYSTEM
	[Signal]
	public delegate void HealthChangedEventHandler(float currentHealth, float maxHealth);

	[ExportGroup("Health")]
	[Export] public float MaxHealth { get; set; } = 100f;
	private float currentHealth;

	// Combat (Hurtbox + Attack)
	[ExportGroup("Combat")]
	[Export] public Area2D Hurtbox { get; set; }
	[Export] public Area2D AttackHitbox { get; set; }

	[Export] public float AttackDuration { get; set; } = 0.2f;  // how long hitbox is active
	[Export] public float AttackCooldown { get; set; } = 0.4f;  // delay between attacks

	// STAMINA SIGNAL
	[Signal]
	public delegate void StaminaChangedEventHandler(float currentStamina, float maxStamina);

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
	private RoomDungeon dungeon;
	private string lastDirection = "down";

	// Damage cooldown (i-frames)
	private bool canTakeDamage = true;
	private float damageCooldown = 0.5f;
	private float damageCooldownTimer = 0f;

	// Attack state
	private bool isAttacking = false;
	private float attackCooldownTimer = 0f;

	public override void _Ready()
	{
		stamina = MaxStamina;
		EmitSignal(SignalName.StaminaChanged, stamina, MaxStamina);

		if (Sprite == null) Sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		if (WalkSound == null) WalkSound = GetNode<AudioStreamPlayer2D>("WalkSound");
		if (RunSound == null) RunSound = GetNode<AudioStreamPlayer2D>("RunSound");

		// Health init
		currentHealth = MaxHealth;
		EmitSignal(SignalName.HealthChanged, currentHealth, MaxHealth);

		// Auto-find Hurtbox if not set in inspector
		if (Hurtbox == null)
			Hurtbox = GetNode<Area2D>("Hurtbox");

		// Connect hurtbox signal
		if (Hurtbox != null)
			Hurtbox.BodyEntered += OnHurtboxBodyEntered;

		// Auto-find AttackHitbox if not set in inspector
		if (AttackHitbox == null)
			AttackHitbox = GetNode<Area2D>("AttackHitbox");

		// Disable attack hitbox by default
		if (AttackHitbox != null)
		{
			AttackHitbox.Monitoring = false;
			AttackHitbox.AddToGroup("player_attack");
		}

		if (SpawnOnReady && DungeonPath != null && !string.IsNullOrEmpty(DungeonPath.ToString()))
		{
			dungeon = GetNode<RoomDungeon>(DungeonPath);
			if (dungeon != null) CallDeferred(nameof(SpawnInDungeon), SpawnRoomIndex);
		}
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		HandleInput();
		MoveAndAnimate(dt);
		HandleFootsteps(dt);
		UpdateStamina(dt);

		// Attack cooldown timer
		if (attackCooldownTimer > 0f)
		{
			attackCooldownTimer -= dt;
			if (attackCooldownTimer < 0f)
				attackCooldownTimer = 0f;
		}

		// Damage cooldown / i-frames
		if (!canTakeDamage)
		{
			damageCooldownTimer -= dt;
			if (damageCooldownTimer <= 0f)
			{
				canTakeDamage = true;
				Sprite.Modulate = Colors.White; // reset sprite color
			}
		}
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

		// If attacking, ignore movement input
		if (!isAttacking)
		{
			if (Input.IsActionPressed("ui_left")) inputVelocity.X -= 1;
			if (Input.IsActionPressed("ui_right")) inputVelocity.X += 1;
			if (Input.IsActionPressed("ui_up")) inputVelocity.Y -= 1;
			if (Input.IsActionPressed("ui_down")) inputVelocity.Y += 1;
		}

		Velocity = inputVelocity.Normalized();

		if (Input.IsActionPressed("run") && stamina > 0 && canRun && !isAttacking)
			isRunning = true;
		else
			isRunning = false;

		// Attack input
		if (Input.IsActionJustPressed("attack"))
			TryAttack();
	}

	private void MoveAndAnimate(float delta)
	{
		// If attacking, freeze movement and let attack animation play
		if (isAttacking)
		{
			Velocity = Vector2.Zero;
			MoveAndSlide();
			return;
		}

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
			if (stamina > MaxStamina) stamina = MaxStamina;
			if (!canRun && stamina > StaminaRechargeThreshold) canRun = true;
		}

		if (Math.Abs(stamina - previousStamina) > 0.01f)
		{
			EmitSignal(SignalName.StaminaChanged, stamina, MaxStamina);
		}
	}

	private void PlayIdleAnimation()
	{
		if (isAttacking) return; // don't override swing

		string dir = GetDirectionName();
		string anim = $"idle_{dir}";
		if (Sprite.SpriteFrames.HasAnimation(anim)) Sprite.Play(anim);
	}

	private void PlayMovementAnimation()
	{
		if (isAttacking) return; // don't override swing

		string prefix = (isRunning) ? "run" : "walk";
		string dir = GetDirectionName();
		string anim = $"{prefix}_{dir}";

		if (Sprite.SpriteFrames.HasAnimation(anim)) Sprite.Play(anim);

		if (dir == "side") Sprite.FlipH = Velocity.X < 0;
	}

	private string GetDirectionName()
	{
		// If standing still, keep the last direction
		if (Velocity.LengthSquared() == 0)
			return lastDirection;

		// Horizontal movement
		if (Mathf.Abs(Velocity.X) > Mathf.Abs(Velocity.Y))
		{
			lastDirection = "side";
			return "side";
		}

		// Up/down movement
		if (Velocity.Y < 0)
		{
			lastDirection = "up";
			return "up";
		}
		else
		{
			lastDirection = "down";
			return "down";
		}
	}

	private void HandleFootsteps(float delta)
	{
		if (isAttacking)
		{
			// No footsteps while swinging
			WalkSound.Stop();
			RunSound.Stop();
			return;
		}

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
			if (stepTimer <= 0) { RunSound.Play(); stepTimer = RunStepDelay; }
		}
		else
		{
			if (stepTimer <= 0) { WalkSound.Play(); stepTimer = WalkStepDelay; }
		}
	}

	public float GetStamina() => stamina;
	public float GetMaxStamina() => MaxStamina;

	// ----------------- DAMAGE / HEALTH LOGIC -----------------

	private void OnHurtboxBodyEntered(Node2D body)
	{
		if (body.IsInGroup("Enemy"))
		{
			TakeDamage(30);
		}
	}

	public void TakeDamage(float amount)
	{
		if (!canTakeDamage)
			return; // ignore damage during i-frames

		canTakeDamage = false;
		damageCooldownTimer = damageCooldown;

		currentHealth -= amount;
		if (currentHealth < 0)
			currentHealth = 0;

		GD.Print($"PLAYER TOOK DAMAGE: {amount} | Health = {currentHealth}");

		EmitSignal(SignalName.HealthChanged, currentHealth, MaxHealth);

		if (currentHealth <= 0)
			Die();

		// Flash on hit
		Sprite.Modulate = new Color(1, 1, 1, 0.5f);
	}
// Add this getter if you want to check health from other scripts
	public float GetHealth() => currentHealth;
	// Add this helper method so the HUD can read the max health
	public float GetMaxHealth() => MaxHealth;

	public void Heal(float amount)
	{
		// Don't heal if already dead
		if (currentHealth <= 0) return;
	 	currentHealth += amount;
		// Clamp to MaxHealth so we don't go over 100%
		if (currentHealth > MaxHealth)
			currentHealth = MaxHealth;
		GD.Print($"PLAYER HEALED: {amount} | Health = {currentHealth}");
		// Update UI
		EmitSignal(SignalName.HealthChanged, currentHealth, MaxHealth);
		// Optional: Add a visual flash (e.g., Green)
		Sprite.Modulate = new Color(0.5f, 1f, 0.5f, 1f); 
		GetTree().CreateTimer(0.2f).Timeout += () => Sprite.Modulate = Colors.White;
	}

	private async void Die()
	{
		GD.Print("PLAYER DIED!");

		// Wait 1 second
		await ToSignal(GetTree().CreateTimer(1.0f), "timeout");

		// Load start screen
		GetTree().ChangeSceneToFile("res://Scene/start_screen.tscn");
	}

	// ----------------- ATTACK LOGIC -----------------

	private void TryAttack()
	{
		if (isAttacking)
			return;

		if (attackCooldownTimer > 0f)
			return;

		_ = DoAttack(); // fire-and-forget async Task
	}

	private async System.Threading.Tasks.Task DoAttack()
	{
		if (AttackHitbox == null)
			return;

		isAttacking = true;
		attackCooldownTimer = AttackCooldown;

		// Enable attack hitbox
		AttackHitbox.Monitoring = true;

		// Play swing animation based on direction:
		// EXPECTED animation names: swing_up, swing_down, swing_side
		string dir = GetDirectionName();
		string attackAnim = $"swing_{dir}";

		if (Sprite.SpriteFrames.HasAnimation(attackAnim))
		{
			Sprite.Play(attackAnim);

			// Wait until the animation finishes
			await ToSignal(Sprite, "animation_finished");
		}
		else
		{
			// Fallback: just use a timer if animation missing
			await ToSignal(GetTree().CreateTimer(AttackDuration), "timeout");
		}

		// Turn off hitbox and end attack
		AttackHitbox.Monitoring = false;
		isAttacking = false;
	}
	
		public float GetHealth2()
	{
		return currentHealth;
	}

	public float GetMaxHealth2()
	{
		return MaxHealth;
	}


}
