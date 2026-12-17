namespace Constructs2.Player;

/// <summary>
/// Sprint stamina. Running drains it, walking and standing still refill it.
/// When it runs low the player keeps running, only slower, and jumps get weaker
/// instead of being blocked. Every jump costs stamina, even standing still.
/// </summary>
public sealed class PlayerStamina : Component, PlayerController.IEvents
{
	[RequireComponent] public PlayerController Controller { get; set; }

	/// <summary>Current stamina, 0 (exhausted) to 1 (full).</summary>
	[Property, ReadOnly] public float Value { get; private set; } = 1f;

	/// <summary>Seconds of running to go from full to exhausted.</summary>
	[Property, Group( "Drain" )] public float RunTime { get; set; } = 10f;

	/// <summary>Stamina lost on every jump.</summary>
	[Property, Group( "Drain" ), Range( 0, 1 )] public float JumpCost { get; set; } = 0.08f;

	/// <summary>Seconds of walking to refill from empty.</summary>
	[Property, Group( "Recovery" )] public float WalkRecoveryTime { get; set; } = 12f;

	/// <summary>Seconds standing still (or crouched) to refill from empty.</summary>
	[Property, Group( "Recovery" )] public float RestRecoveryTime { get; set; } = 6f;

	/// <summary>No recovery for this long after running or jumping.</summary>
	[Property, Group( "Recovery" )] public float RecoveryDelay { get; set; } = 1f;

	/// <summary>Run speed when exhausted (never below walk speed).</summary>
	[Property, Group( "Effect" )] public float ExhaustedRunSpeed { get; set; } = 140f;

	/// <summary>Jump height when exhausted, as a fraction of a full jump.</summary>
	[Property, Group( "Effect" ), Range( 0, 1 )] public float ExhaustedJumpHeight { get; set; } = 0.12f;

	/// <summary>True while the player is actually sprinting (button held and moving fast).</summary>
	public bool IsSprinting { get; private set; }

	TimeSince _sinceDrain = 10f;

	/// <summary>Run speed for the current stamina: drops smoothly towards <see cref="ExhaustedRunSpeed"/>.</summary>
	public float RunSpeed( float fullRunSpeed, float walkSpeed )
	{
		var low = MathF.Max( ExhaustedRunSpeed, walkSpeed );
		// Stays close to full speed for most of the bar, then falls off near the end.
		var t = 1f - MathF.Pow( 1f - Value, 2f );
		return low.LerpTo( fullRunSpeed, t );
	}

	/// <summary>
	/// Multiplier for the jump velocity. Jump height grows with the square of the
	/// velocity, so the height fraction is square-rooted.
	/// </summary>
	public float JumpVelocityScale => MathF.Sqrt( ExhaustedJumpHeight.LerpTo( 1f, Value ) );

	public void Set( float value ) => Value = value.Clamp( 0f, 1f );

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;

		var speed = Controller.Velocity.WithZ( 0 ).Length;
		IsSprinting = Input.Down( Controller.AltMoveButton ) && Controller.IsOnGround && speed > Controller.WalkSpeed + 10f;

		if ( IsSprinting )
		{
			Value = MathF.Max( 0f, Value - Time.Delta / MathF.Max( RunTime, 0.1f ) );
			_sinceDrain = 0;
			return;
		}

		if ( _sinceDrain < RecoveryDelay || !Controller.IsOnGround ) return;

		var resting = speed < 10f || Controller.IsDucking;
		var time = resting ? RestRecoveryTime : WalkRecoveryTime;
		Value = MathF.Min( 1f, Value + Time.Delta / MathF.Max( time, 0.1f ) );
	}

	void PlayerController.IEvents.OnJumped()
	{
		Value = MathF.Max( 0f, Value - JumpCost );
		_sinceDrain = 0;
	}
}
