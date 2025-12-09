// SlashEffect.cs
// Creates visual effects for player attacks with particles, trails, and impacts

using Godot;
using System;

public partial class SlashEffect : Node2D
{
	[ExportGroup("Particles")]
	[Export] public GpuParticles2D SlashParticles { get; set; }
	[Export] public GpuParticles2D ImpactParticles { get; set; }
	
	[ExportGroup("Trail")]
	[Export] public Line2D TrailLine { get; set; }
	[Export] public int MaxTrailPoints { get; set; } = 20;
	[Export] public float TrailWidth { get; set; } = 8.0f;
	[Export] public Color TrailColor { get; set; } = new Color(1.0f, 0.8f, 0.3f, 0.8f);
	[Export] public float TrailFadeSpeed { get; set; } = 5.0f;
	
	[ExportGroup("Slash Arc")]
	[Export] public bool DrawSlashArc { get; set; } = true;
	[Export] public float ArcRadius { get; set; } = 60.0f;
	[Export] public float ArcAngle { get; set; } = 120.0f; // degrees
	[Export] public Color ArcColor { get; set; } = new Color(1.0f, 0.9f, 0.5f, 0.6f);
	[Export] public float ArcLifetime { get; set; } = 0.15f;
	
	[ExportGroup("Flash Effect")]
	[Export] public bool EnableFlash { get; set; } = true;
	[Export] public Color FlashColor { get; set; } = Colors.White;
	[Export] public float FlashDuration { get; set; } = 0.08f;
	
	[ExportGroup("Animation")]
	[Export] public float EffectDuration { get; set; } = 0.3f;
	[Export] public Curve AnimationCurve { get; set; }
	
	private float elapsedTime = 0.0f;
	private bool isPlaying = false;
	private Vector2 slashDirection;
	private float slashAngle;
	private Vector2[] trailPoints;
	private int trailIndex = 0;
	
	// Flash effect
	private ColorRect flashRect;
	private float flashTimer = 0.0f;

	public override void _Ready()
	{
		// Create default animation curve if none provided
		if (AnimationCurve == null)
		{
			AnimationCurve = new Curve();
			AnimationCurve.AddPoint(new Vector2(0, 0));
			AnimationCurve.AddPoint(new Vector2(0.2f, 1.0f));
			AnimationCurve.AddPoint(new Vector2(1.0f, 0));
		}
		
		// Setup trail
		if (TrailLine == null)
		{
			TrailLine = new Line2D();
			AddChild(TrailLine);
		}
		TrailLine.Width = TrailWidth;
		TrailLine.DefaultColor = TrailColor;
		TrailLine.BeginCapMode = Line2D.LineCapMode.Round;
		TrailLine.EndCapMode = Line2D.LineCapMode.Round;
		
		trailPoints = new Vector2[MaxTrailPoints];
		
		// Setup flash effect
		if (EnableFlash)
		{
			flashRect = new ColorRect();
			flashRect.Color = new Color(FlashColor.R, FlashColor.G, FlashColor.B, 0);
			flashRect.MouseFilter = Control.MouseFilterEnum.Ignore;
			flashRect.ZIndex = 999; // Render on top
			AddChild(flashRect);
			
			// Make it cover viewport
			flashRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			flashRect.Position = -GetViewportRect().Size / 2;
			flashRect.Size = GetViewportRect().Size * 2;
		}
		
		Hide();
	}

	public override void _Process(double delta)
	{
		if (!isPlaying) return;
		
		float dt = (float)delta;
		elapsedTime += dt;
		
		float progress = Mathf.Clamp(elapsedTime / EffectDuration, 0.0f, 1.0f);
		float curveValue = AnimationCurve.Sample(progress);
		
		// Update trail fade
		UpdateTrail(dt);
		
		// Update flash
		if (EnableFlash && flashTimer > 0)
		{
			flashTimer -= dt;
			float flashAlpha = Mathf.Clamp(flashTimer / FlashDuration, 0.0f, 1.0f);
			if (flashRect != null)
			{
				flashRect.Color = new Color(FlashColor.R, FlashColor.G, FlashColor.B, flashAlpha * 0.3f);
			}
		}
		
		// End effect
		if (progress >= 1.0f)
		{
			EndEffect();
		}
		
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (!isPlaying || !DrawSlashArc) return;
		
		float progress = Mathf.Clamp(elapsedTime / ArcLifetime, 0.0f, 1.0f);
		if (progress >= 1.0f) return;
		
		float alpha = 1.0f - progress;
		Color arcColorFaded = new Color(ArcColor.R, ArcColor.G, ArcColor.B, ArcColor.A * alpha);
		
		// Draw slash arc
		float startAngle = slashAngle - Mathf.DegToRad(ArcAngle / 2);
		float endAngle = slashAngle + Mathf.DegToRad(ArcAngle / 2);
		int pointCount = 20;
		
		Vector2[] arcPoints = new Vector2[pointCount];
		for (int i = 0; i < pointCount; i++)
		{
			float angle = Mathf.Lerp(startAngle, endAngle, i / (float)(pointCount - 1));
			arcPoints[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ArcRadius;
		}
		
		// Draw arc with gradient
		for (int i = 0; i < pointCount - 1; i++)
		{
			float t = i / (float)(pointCount - 1);
			float width = Mathf.Lerp(3.0f, 8.0f, Mathf.Sin(t * Mathf.Pi)) * (1.0f - progress);
			DrawLine(arcPoints[i], arcPoints[i + 1], arcColorFaded, width);
		}
	}

	/// <summary>
	/// Play slash effect in a direction
	/// </summary>
	public void PlaySlash(Vector2 direction, Vector2? worldPosition = null)
	{
		if (worldPosition.HasValue)
		{
			GlobalPosition = worldPosition.Value;
		}
		
		slashDirection = direction.Normalized();
		slashAngle = slashDirection.Angle();
		
		// Rotate effect to match slash direction
		Rotation = slashAngle;
		
		isPlaying = true;
		elapsedTime = 0.0f;
		trailIndex = 0;
		
		Show();
		
		// Start particles
		if (SlashParticles != null)
		{
			SlashParticles.Emitting = true;
			SlashParticles.Rotation = 0; // Particle system handles its own rotation
		}
		
		// Flash effect
		if (EnableFlash)
		{
			flashTimer = FlashDuration;
		}
		
		// Initialize trail
		for (int i = 0; i < MaxTrailPoints; i++)
		{
			trailPoints[i] = Vector2.Zero;
		}
		
		QueueRedraw();
	}

	/// <summary>
	/// Play impact effect at hit location
	/// </summary>
	public void PlayImpact(Vector2 worldPosition, Vector2 direction)
	{
		if (ImpactParticles != null)
		{
			ImpactParticles.GlobalPosition = worldPosition;
			ImpactParticles.Rotation = direction.Angle();
			ImpactParticles.Emitting = true;
		}
	}

	/// <summary>
	/// Add trail point (call from weapon script during slash)
	/// </summary>
	public void AddTrailPoint(Vector2 worldPoint)
	{
		if (!isPlaying) return;
		
		Vector2 localPoint = ToLocal(worldPoint);
		trailPoints[trailIndex] = localPoint;
		trailIndex = (trailIndex + 1) % MaxTrailPoints;
		
		UpdateTrailLine();
	}

	private void UpdateTrail(float delta)
	{
		// Fade trail color
		if (TrailLine != null)
		{
			Color currentColor = TrailLine.DefaultColor;
			float newAlpha = Mathf.Max(0, currentColor.A - TrailFadeSpeed * delta);
			TrailLine.DefaultColor = new Color(currentColor.R, currentColor.G, currentColor.B, newAlpha);
		}
	}

	private void UpdateTrailLine()
	{
		if (TrailLine == null) return;
		
		TrailLine.ClearPoints();
		
		// Add points in order
		for (int i = 0; i < MaxTrailPoints; i++)
		{
			int index = (trailIndex + i) % MaxTrailPoints;
			if (trailPoints[index] != Vector2.Zero)
			{
				TrailLine.AddPoint(trailPoints[index]);
			}
		}
	}

	private void EndEffect()
	{
		isPlaying = false;
		
		// Stop particles
		if (SlashParticles != null)
		{
			SlashParticles.Emitting = false;
		}
		
		// Clear trail after a delay
		GetTree().CreateTimer(0.5f).Timeout += () => {
			if (TrailLine != null)
			{
				TrailLine.ClearPoints();
			}
			Hide();
		};
	}

	/// <summary>
	/// Create a simple slash effect without needing particles
	/// </summary>
	public static SlashEffect CreateSimpleSlash(Node parent)
	{
		SlashEffect slash = new SlashEffect();
		parent.AddChild(slash);
		
		// Will use default drawn arc
		slash.DrawSlashArc = true;
		slash.EnableFlash = true;
		
		return slash;
	}
}
