namespace Constructs2.Player;

/// <summary>
/// Leaning left and right around corners. Only the camera moves: the body and
/// its collision stay put. The head offset is traced so the camera never ends
/// up inside a wall. Applied to the view by <see cref="PlayerView"/>.
/// </summary>
public sealed class PlayerLean : Component
{
	[RequireComponent] public PlayerController Controller { get; set; }

	[Property, InputAction] public string LeanLeftButton { get; set; } = "LeanLeft";
	[Property, InputAction] public string LeanRightButton { get; set; } = "LeanRight";

	/// <summary>Sideways head offset at full lean (units).</summary>
	[Property] public float Distance { get; set; } = 16f;

	/// <summary>Camera roll at full lean (degrees). 0 if it makes people sick.</summary>
	[Property, Range( 0, 15 )] public float Roll { get; set; } = 10f;

	/// <summary>Time to lean all the way out (s).</summary>
	[Property] public float LeanTime { get; set; } = 0.4f;

	/// <summary>Time to straighten back up (s).</summary>
	[Property] public float ReturnTime { get; set; } = 0.45f;

	/// <summary>Radius kept between the camera and walls while leaning (units).</summary>
	[Property] public float HeadRadius { get; set; } = 12f;

	/// <summary>Eased lean, -1 (left) to 1 (right).</summary>
	public float Amount { get; private set; }

	// Linear progress towards the target; Amount is this run through an ease curve.
	float _progress;

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;

		var target = ForceLean;
		if ( Input.Down( LeanLeftButton ) ) target -= 1f;
		if ( Input.Down( LeanRightButton ) ) target += 1f;
		target = target.Clamp( -1f, 1f );
		// No leaning while sprinting or in the air.
		if ( !Controller.IsOnGround || Controller.Velocity.WithZ( 0 ).Length > Controller.WalkSpeed + 20f )
			target = 0f;

		var time = target == 0f ? ReturnTime : LeanTime;
		var step = Time.Delta / MathF.Max( time, 0.01f );
		_progress = _progress < target ? MathF.Min( target, _progress + step ) : MathF.Max( target, _progress - step );

		// A wall on the leaning side stops the lean where the head touches it: the lean
		// amount itself (and so the roll) is limited, not just the camera position.
		if ( _progress != 0f )
		{
			var limit = FreeFraction( MathF.Sign( _progress ) );
			_limit = limit < _limit ? limit : _limit.LerpTo( limit, Time.Delta * 8f );
			var maxProgress = InverseEase( _limit );
			if ( MathF.Abs( _progress ) > maxProgress )
				_progress = MathF.Sign( _progress ) * maxProgress;
		}
		else
		{
			_limit = 1f;
		}

		var a = MathF.Abs( _progress );
		Amount = MathF.Sign( _progress ) * Ease( a );
	}

	float _limit = 1f;

	/// <summary>Holds a lean without input, for testing (-1 left, 1 right).</summary>
	[ConVar( "lean_force", Help = "Hold a lean without input, for testing: -1 left, 1 right, 0 off" )]
	public static float ForceLean { get; set; }

	static float Ease( float t ) => t * t * (3f - 2f * t);

	/// <summary>Progress (0..1) that eases to the given amount.</summary>
	static float InverseEase( float amount )
	{
		amount = amount.Clamp( 0f, 1f );
		float lo = 0f, hi = 1f;
		for ( int i = 0; i < 12; i++ )
		{
			var mid = (lo + hi) * 0.5f;
			if ( Ease( mid ) < amount ) lo = mid; else hi = mid;
		}
		return (lo + hi) * 0.5f;
	}

	/// <summary>How much of the full lean distance is free on that side (0..1), traced from the eyes.</summary>
	float FreeFraction( float side )
	{
		var eyes = Controller.EyePosition;
		var right = Controller.EyeAngles.WithPitch( 0 ).ToRotation().Right;
		var tr = Scene.Trace.Sphere( HeadRadius, eyes, eyes + right * (side * Distance) )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.Run();
		return tr.StartedSolid ? 0f : tr.Fraction;
	}

	/// <summary>Offsets the view sideways (traced against the world) and rolls it.</summary>
	public void ApplyToView( ref CameraView view )
	{
		if ( Amount == 0f ) return;

		var start = view.Position;
		var wanted = start + view.Rotation.Right * (Amount * Distance);
		var tr = Scene.Trace.Sphere( HeadRadius, start, wanted )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.Run();

		view.Position = tr.EndPosition;
		view.Rotation *= Rotation.FromRoll( Amount * Roll );
	}
}
