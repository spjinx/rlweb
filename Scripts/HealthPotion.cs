using Godot;
using System;

public partial class HealthPotion : Area2D
{
	[Export] public float HealAmount { get; set; } = 25f;
	
	public override void _Ready()
	{
		// Connect the BodyEntered signal via code
		BodyEntered += OnBodyEntered;
	}
	
	private void OnBodyEntered(Node2D body)
	{
		// Check if the body is the Player
		if (body is PlayerWithSpawn player)
		{
			// Optional: Only pick up if player is hurt
			if (player.GetHealth() < player.MaxHealth)
			{ 
				player.Heal(HealAmount);
				QueueFree(); // Delete the potion
			}
		}
	}
}
