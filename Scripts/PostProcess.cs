// PostProcess.cs
// Attach this to a ColorRect that's a child of the Camera2D

using Godot;

public partial class PostProcess : ColorRect
{
	[ExportGroup("Vignette")]
	[Export(PropertyHint.Range, "0,1,")] public float VignetteIntensity { get; set; } = 0.5f;
	[Export(PropertyHint.Range, "0,1,")] public float VignetteSmoothness { get; set; } = 0.5f;

	[ExportGroup("Color Grading")]
	[Export(PropertyHint.Range, "0.5,2,")] public float Contrast { get; set; } = 1.2f;
	[Export(PropertyHint.Range, "0,2,")] public float Saturation { get; set; } = 0.85f;
	[Export(PropertyHint.Range, "-0.3,0.3,")] public float Brightness { get; set; } = -0.1f;

	[ExportGroup("Atmosphere")]
	[Export(PropertyHint.Range, "0,0.5,")] public float FogIntensity { get; set; } = 0.15f;
	[Export] public Color FogColor { get; set; } = new Color(0.1f, 0.12f, 0.15f);

	[ExportGroup("Film Grain")]
	[Export(PropertyHint.Range, "0,0.2,")] public float GrainAmount { get; set; } = 0.03f;
	[Export(PropertyHint.Range, "0,10,")] public float GrainSpeed { get; set; } = 1.0f;

	[ExportGroup("Chromatic Aberration")]
	[Export(PropertyHint.Range, "0,0.01,")] public float AberrationAmount { get; set; } = 0.002f;

	[ExportGroup("Bloom")]
	[Export] public bool EnableBloom { get; set; } = true;
	[Export(PropertyHint.Range, "0,2,")] public float BloomThreshold { get; set; } = 0.8f;  // Brightness needed for bloom
	[Export(PropertyHint.Range, "0,3,")] public float BloomIntensity { get; set; } = 0.6f;  // Strength of bloom
	[Export(PropertyHint.Range, "0,0.02,")] public float BloomSpread { get; set; } = 0.005f;  // How far it spreads
	[Export(PropertyHint.Range, "3,16,")] public int BloomSamples { get; set; } = 8;  // Quality

	private ShaderMaterial shaderMaterial;
	private Camera2D camera;

	public override void _Ready()
	{
		// Try to find the camera
		camera = GetParent() as Camera2D;
		if (camera == null)
		{
			// Try to find it in the scene tree
			camera = GetViewport().GetCamera2D();
			if (camera == null)
			{
				GD.PushError("PostProcess: No Camera2D found! This node should be a child of your Camera2D.");
				return;
			}
		}

		// Set up the ColorRect to cover the screen
		// When parented to Camera2D, we need to account for the viewport size
		SetAnchorsPreset(LayoutPreset.FullRect);
		
		// Center the rect on the camera
		Position = -GetViewportRect().Size / 2;
		Size = GetViewportRect().Size;
		
		// CRITICAL: Set high Z-index so it renders ABOVE everything (including terrain)
		ZIndex = 100;  // High value to render on top
		
		MouseFilter = MouseFilterEnum.Ignore;

		// Get or create shader material
		if (Material is ShaderMaterial shader)
		{
			shaderMaterial = shader;
		}
		else
		{
			GD.PushWarning("PostProcess: No ShaderMaterial found. Please assign the post_process.gdshader to the Material property.");
			return;
		}

		UpdateShaderParameters();
	}

	public override void _Process(double delta)
	{
		// Update size if viewport changes
		Vector2 viewportSize = GetViewportRect().Size;
		if (camera != null)
		{
			// Account for camera zoom
			Vector2 adjustedSize = viewportSize / camera.Zoom;
			Position = -adjustedSize / 2;
			Size = adjustedSize;
		}

		UpdateShaderParameters();
	}

	private void UpdateShaderParameters()
	{
		if (shaderMaterial == null) return;

		// Vignette
		shaderMaterial.SetShaderParameter("vignette_intensity", VignetteIntensity);
		shaderMaterial.SetShaderParameter("vignette_smoothness", VignetteSmoothness);

		// Color grading
		shaderMaterial.SetShaderParameter("contrast", Contrast);
		shaderMaterial.SetShaderParameter("saturation", Saturation);
		shaderMaterial.SetShaderParameter("brightness", Brightness);

		// Atmosphere
		shaderMaterial.SetShaderParameter("fog_intensity", FogIntensity);
		shaderMaterial.SetShaderParameter("fog_color", new Vector3(FogColor.R, FogColor.G, FogColor.B));

		// Grain
		shaderMaterial.SetShaderParameter("grain_amount", GrainAmount);
		shaderMaterial.SetShaderParameter("grain_speed", GrainSpeed);

		// Chromatic aberration
		shaderMaterial.SetShaderParameter("aberration_amount", AberrationAmount);

		// Bloom
		shaderMaterial.SetShaderParameter("enable_bloom", EnableBloom);
		shaderMaterial.SetShaderParameter("bloom_threshold", BloomThreshold);
		shaderMaterial.SetShaderParameter("bloom_intensity", BloomIntensity);
		shaderMaterial.SetShaderParameter("bloom_spread", BloomSpread);
		shaderMaterial.SetShaderParameter("bloom_samples", BloomSamples);
	}

	// Helper methods to adjust effects at runtime
	public void SetDarkness(float amount)
	{
		// amount from 0 (normal) to 1 (very dark)
		Brightness = Mathf.Lerp(-0.05f, -0.3f, amount);
		VignetteIntensity = Mathf.Lerp(0.3f, 0.7f, amount);
		Saturation = Mathf.Lerp(1.0f, 0.6f, amount);
	}

	public void SetAtmosphere(float amount)
	{
		// amount from 0 (clear) to 1 (very foggy)
		FogIntensity = Mathf.Lerp(0.0f, 0.4f, amount);
	}

	public void SetGrain(float amount)
	{
		// amount from 0 (no grain) to 1 (heavy grain)
		GrainAmount = Mathf.Lerp(0.0f, 0.15f, amount);
	}
}
