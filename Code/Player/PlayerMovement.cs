namespace Constructs2.Player;

/// <summary>
/// Game-specific movement on top of the engine's <see cref="PlayerController"/>:
/// speeds, slow walk, no sprinting backwards, ground inertia, and the stamina
/// limits on running and jumping. The controller does the actual movement;
/// this only feeds it the right numbers every frame.
/// </summary>
public sealed class PlayerMovement : Component
{
	[RequireComponent] public PlayerController Controller { get; set; }

	/// <summary>Normal walking speed (units/s). 90 ≈ 2.3 m/s.</summary>
	[Property, Group( "Speeds" )] public float WalkSpeed { get; set; } = 90f;

	/// <summary>Sprint speed with full stamina (units/s). 280 ≈ 7.1 m/s.</summary>
	[Property, Group( "Speeds" )] public float RunSpeed { get; set; } = 280f;

	/// <summary>Speed while holding the slow walk button (units/s).</summary>
	[Property, Group( "Speeds" )] public float SlowWalkSpeed { get; set; } = 45f;

	/// <summary>Crouched speed (units/s).</summary>
	[Property, Group( "Speeds" )] public float CrouchSpeed { get; set; } = 55f;

	/// <summary>Input action for the slow walk.</summary>
	[Property, Group( "Speeds" ), InputAction] public string SlowWalkButton { get; set; } = "Walk";

	/// <summary>Sprinting only works when moving mostly forwards.</summary>
	[Property, Group( "Speeds" )] public bool NoSprintBackwards { get; set; } = true;

	/// <summary>Time to reach walking speed from a standstill (s).</summary>
	[Property, Group( "Inertia" )] public float WalkAccelerationTime { get; set; } = 0.2f;

	/// <summary>Time to reach sprint speed (s).</summary>
	[Property, Group( "Inertia" )] public float RunAccelerationTime { get; set; } = 0.5f;

	/// <summary>Time to stop or slow down (s).</summary>
	[Property, Group( "Inertia" )] public float StopTime { get; set; } = 0.12f;

	/// <summary>Full jump speed, before stamina. Matches Source (≈45 units high).</summary>
	[Property, Group( "Jump" )] public float JumpSpeed { get; set; } = 268.3f;

	PlayerStamina _stamina;

	protected override void OnStart()
	{
		_stamina = GetComponent<PlayerStamina>();
	}

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;

		var c = Controller;
		var slow = !string.IsNullOrEmpty( SlowWalkButton ) && Input.Down( SlowWalkButton );
		var walk = slow ? SlowWalkSpeed : WalkSpeed;

		var run = _stamina.IsValid() ? _stamina.RunSpeed( RunSpeed, WalkSpeed ) : RunSpeed;
		if ( slow || (NoSprintBackwards && Input.AnalogMove.x < 0.5f) )
			run = walk;

		c.WalkSpeed = walk;
		c.RunSpeed = run;
		c.DuckedSpeed = CrouchSpeed;

		var sprinting = Input.Down( c.AltMoveButton ) && run > walk;
		c.AccelerationTime = sprinting ? RunAccelerationTime : WalkAccelerationTime;
		c.DeaccelerationTime = StopTime;

		c.JumpSpeed = JumpSpeed * (_stamina.IsValid() ? _stamina.JumpVelocityScale : 1f);
	}
}
