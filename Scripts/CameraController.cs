// CameraController.cs
// Advanced camera system with mouse peek, smooth follow, and zoom

using Godot;
using System;

public partial class CameraController : Camera2D
{
	[ExportGroup("Target")]
	[Export] public NodePath PlayerPath { get; set; }  // Path to player node
	
	[ExportGroup("Zoom Settings")]
	[Export] public float ZoomLevel { get; set; } = 2.5f;  // How zoomed in (higher = closer)
	[Export] public bool SmoothZoom { get; set; } = true;
	[Export] public float ZoomSpeed { get; set; } = 5.0f;

	[ExportGroup("Follow Settings")]
	[Export] public float FollowSpeed { get; set; } = 8.0f;  // How fast camera follows player
	[Export] public float FollowDeadzone { get; set; } = 5.0f;  // Distance before camera starts moving

	[ExportGroup("Mouse Peek Settings")]
	[Export] public bool EnableMousePeek { get; set; } = true;
	[Export] public float MaxPeekDistance { get; set; } = 150.0f;  // Max pixels camera can peek
	[Export] public float PeekSpeed { get; set; } = 4.0f;  // How fast camera follows mouse
	[Export] public float PeekDampening { get; set; } = 0.15f;  // Smoothness (0-1, lower = smoother)
	[Export] public float MouseDeadzone { get; set; } = 20.0f;  // Mouse distance before peek starts

	[ExportGroup("Rotation Settings")]
	[Export] public bool EnableRotation { get; set; } = false;  // Enable camera rotation
	[Export] public float RotationSpeed { get; set; } = 3.0f;
	[Export] public float MaxRotationAngle { get; set; } = 15.0f;  // Max rotation in degrees

	[ExportGroup("Screen Shake")]
	[Export] public float ShakeDecay { get; set; } = 5.0f;  // How fast shake fades

	private CharacterBody2D player;
	private Vector2 targetPosition;
	private Vector2 currentPeekOffset;
	private Vector2 targetPeekOffset;
	private float currentRotation = 0.0f;
	private float targetRotation = 0.0f;
	
	// Screen shake
	private float shakeStrength = 0.0f;
	private float shakeFade = 5.0f;
	private Random random = new Random();

	public override void _Ready()
	{
		// Set initial zoom
		Zoom = new Vector2(ZoomLevel, ZoomLevel);
		
		// Enable camera
		Enabled = true;

		// Find player
		if (PlayerPath != null && !string.IsNullOrEmpty(PlayerPath.ToString()))
		{
			player = GetNode<CharacterBody2D>(PlayerPath);
			if (player != null)
			{
				// Start at player position
				GlobalPosition = player.GlobalPosition;
				targetPosition = player.GlobalPosition;
			}
			else
			{
				GD.PushError("CameraController: Could not find player at path: " + PlayerPath);
			}
		}
		else
		{
			GD.PushWarning("CameraController: PlayerPath not set, looking for parent player...");
			// Try to find player as parent
			if (GetParent() is CharacterBody2D parentPlayer)
			{
				player = parentPlayer;
				GlobalPosition = player.GlobalPosition;
				targetPosition = player.GlobalPosition;
			}
		}
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		if (player == null || !IsInstanceValid(player))
			return;

		// Update target position to follow player
		targetPosition = player.GlobalPosition;

		// Calculate mouse peek offset
		if (EnableMousePeek)
		{
			CalculateMousePeek();
		}
		else
		{
			targetPeekOffset = Vector2.Zero;
		}

		// Calculate rotation based on mouse
		if (EnableRotation)
		{
			CalculateMouseRotation();
		}
		else
		{
			targetRotation = 0.0f;
		}

		// Smooth zoom
		if (SmoothZoom)
		{
			Zoom = Zoom.Lerp(new Vector2(ZoomLevel, ZoomLevel), ZoomSpeed * dt);
		}
		else
		{
			Zoom = new Vector2(ZoomLevel, ZoomLevel);
		}

		// Smooth peek offset
		currentPeekOffset = currentPeekOffset.Lerp(targetPeekOffset, PeekSpeed * dt);

		// Smooth rotation
		currentRotation = Mathf.Lerp(currentRotation, targetRotation, RotationSpeed * dt);
		Rotation = Mathf.DegToRad(currentRotation);

		// Calculate final camera position with peek offset
		Vector2 desiredPosition = targetPosition + currentPeekOffset;

		// Apply deadzone - only move if far enough from target
		float distanceToTarget = GlobalPosition.DistanceTo(desiredPosition);
		if (distanceToTarget > FollowDeadzone)
		{
			// Smooth follow
			GlobalPosition = GlobalPosition.Lerp(desiredPosition, FollowSpeed * dt);
		}

		// Apply screen shake
		if (shakeStrength > 0)
		{
			shakeStrength = Mathf.Lerp(shakeStrength, 0, shakeFade * dt);
			Offset = new Vector2(
				(float)(random.NextDouble() * 2 - 1) * shakeStrength,
				(float)(random.NextDouble() * 2 - 1) * shakeStrength
			);
		}
		else
		{
			Offset = Vector2.Zero;
		}
	}

	private void CalculateMousePeek()
	{
		if (player == null)
			return;

		// Get mouse position in world space
		Vector2 mousePos = GetViewport().GetMousePosition();
		Vector2 viewportSize = GetViewportRect().Size;
		Vector2 screenCenter = viewportSize / 2;

		// Calculate offset from center of screen
		Vector2 mouseOffset = mousePos - screenCenter;
		float mouseDistance = mouseOffset.Length();

		// Apply deadzone - don't peek if mouse is near center
		if (mouseDistance < MouseDeadzone)
		{
			targetPeekOffset = Vector2.Zero;
			return;
		}

		// Remove deadzone from calculation
		mouseDistance -= MouseDeadzone;
		Vector2 peekDirection = mouseOffset.Normalized();

		// Calculate peek amount with dampening
		float peekAmount = Mathf.Min(mouseDistance * PeekDampening, MaxPeekDistance);
		
		// Apply zoom compensation (peek less when zoomed in)
		peekAmount /= ZoomLevel;

		targetPeekOffset = peekDirection * peekAmount;
	}

	private void CalculateMouseRotation()
	{
		if (player == null)
			return;

		// Get mouse position relative to player
		Vector2 mousePos = GetGlobalMousePosition();
		Vector2 playerPos = player.GlobalPosition;
		
		Vector2 direction = (mousePos - playerPos).Normalized();
		
		// Calculate angle
		float angle = Mathf.RadToDeg(direction.Angle());
		
		// Clamp rotation
		targetRotation = Mathf.Clamp(angle, -MaxRotationAngle, MaxRotationAngle);
	}

	// Public API for camera effects

	/// <summary>
	/// Shake the camera for impact effects
	/// </summary>
	public void Shake(float strength, float duration)
	{
		shakeStrength = strength;
		shakeFade = strength / duration;
	}

	/// <summary>
	/// Quick shake for hits/impacts
	/// </summary>
	public void ShakeImpact(float strength = 10.0f)
	{
		Shake(strength, 0.3f);
	}

	/// <summary>
	/// Set zoom level dynamically
	/// </summary>
	public void SetZoom(float newZoom)
	{
		ZoomLevel = newZoom;
	}

	/// <summary>
	/// Instantly snap camera to player (useful after teleport)
	/// </summary>
	public void SnapToPlayer()
	{
		if (player != null)
		{
			GlobalPosition = player.GlobalPosition;
			targetPosition = player.GlobalPosition;
			currentPeekOffset = Vector2.Zero;
			targetPeekOffset = Vector2.Zero;
		}
	}

	/// <summary>
	/// Get the world position the camera is looking at (useful for click-to-move)
	/// </summary>
	public Vector2 GetLookPosition()
	{
		return GlobalPosition + currentPeekOffset;
	}

	/// <summary>
	/// Enable/disable mouse peek at runtime
	/// </summary>
	public void SetMousePeekEnabled(bool enabled)
	{
		EnableMousePeek = enabled;
		if (!enabled)
		{
			targetPeekOffset = Vector2.Zero;
			currentPeekOffset = Vector2.Zero;
		}
	}

	/// <summary>
	/// Get direction player is peeking (for UI indicators)
	/// </summary>
	public Vector2 GetPeekDirection()
	{
		return currentPeekOffset.Normalized();
	}

	/// <summary>
	/// Get how far player is peeking (0-1)
	/// </summary>
	public float GetPeekAmount()
	{
		return currentPeekOffset.Length() / MaxPeekDistance;
	}
}
