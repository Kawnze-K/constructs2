

namespace Constructs2.Player;

/// <summary>
/// First-person camera feel, applied after the controller has placed the eyes:
/// head bob, strafe and turn tilt, head lift and dip on acceleration and braking,
/// jump and landing dips, trauma shake, leaning, and the breathing and heartbeat
/// of an exhausted player. Every effect can be scaled or turned off.
/// </summary>
public sealed class PlayerView : Component, ICameraModifier, PlayerController.IEvents
{
	[RequireComponent] public PlayerController Controller { get; set; }

	[Property, Group( "Bob" )] public bool Bob { get; set; } = true;
	[Property, Group( "Bob" )] public float BobScale { get; set; } = 1f;
	[Property, Group( "Bob" )] public float WalkBobUp { get; set; } = 0.9f;
	[Property, Group( "Bob" )] public float WalkBobSide { get; set; } = 0.6f;
	[Property, Group( "Bob" )] public float RunBobUp { get; set; } = 2.2f;
	[Property, Group( "Bob" )] public float RunBobSide { get; set; } = 1.3f;
	/// <summary>Camera roll per step when sprinting (degrees, half when walking).</summary>
	[Property, Group( "Bob" )] public float BobRoll { get; set; } = 0.6f;
	/// <summary>Distance covered by one step (units).</summary>
	[Property, Group( "Bob" )] public float Stride { get; set; } = 36f;
	[Property, Group( "Bob" )] public float CrouchStride { get; set; } = 24f;

	[Property, Group( "Tilt" )] public bool Tilt { get; set; } = true;
	/// <summary>Roll when strafing at walking speed (degrees).</summary>
	[Property, Group( "Tilt" )] public float StrafeTilt { get; set; } = 1.2f;
	/// <summary>Roll when turning 180°/s while moving forward (degrees).</summary>
	[Property, Group( "Tilt" )] public float TurnTilt { get; set; } = 0.8f;
	[Property, Group( "Tilt" )] public float MaxTilt { get; set; } = 3f;

	[Property, Group( "Inertia" )] public bool InertiaPitch { get; set; } = true;
	/// <summary>Degrees of pitch per unit/s² of forward acceleration.</summary>
	[Property, Group( "Inertia" )] public float InertiaPitchScale { get; set; } = 0.0015f;
	[Property, Group( "Inertia" )] public float InertiaPitchMax { get; set; } = 3f;

	[Property, Group( "Jump & Land" )] public bool JumpDip { get; set; } = true;
	[Property, Group( "Jump & Land" )] public bool LandDip { get; set; } = true;
	/// <summary>Trauma added by a hard landing (multiplier, 0 = none).</summary>
	[Property, Group( "Jump & Land" )] public float LandShake { get; set; } = 1f;

	/// <summary>Overall shake strength (0 = off).</summary>
	[Property, Group( "Shake" )] public float ShakeScale { get; set; } = 1f;
	/// <summary>Max shake angle at full trauma (degrees).</summary>
	[Property, Group( "Shake" )] public float ShakeAngle { get; set; } = 4f;
	/// <summary>Max shake offset at full trauma (units).</summary>
	[Property, Group( "Shake" )] public float ShakeOffset { get; set; } = 1f;
	[Property, Group( "Shake" )] public float ShakeFrequency { get; set; } = 14f;
	/// <summary>Trauma lost per second.</summary>
	[Property, Group( "Shake" )] public float TraumaDecay { get; set; } = 0.8f;

	/// <summary>Breathing sway when exhausted (degrees).</summary>
	[Property, Group( "Fatigue" )] public float Breathing { get; set; } = 0.7f;
	/// <summary>Field of view pulse per heartbeat when exhausted (degrees).</summary>
	[Property, Group( "Fatigue" )] public float Heartbeat { get; set; } = 1.2f;
	/// <summary>Background blur when exhausted (depth of field blur size, 0 = off).</summary>
	[Property, Group( "Fatigue" )] public float FatigueBlur { get; set; } = 14f;
	/// <summary>Distance that stays sharp when exhausted (units).</summary>
	[Property, Group( "Fatigue" )] public float FatigueFocusDistance { get; set; } = 250f;
	/// <summary>Distance beyond the focus over which the blur fades in (units).</summary>
	[Property, Group( "Fatigue" )] public float FatigueFocusRange { get; set; } = 1200f;

	/// <summary>Radius kept between the camera and walls after all view effects (units).</summary>
	[Property, Group( "Body" )] public float CameraRadius { get; set; } = 8f;

	/// <summary>
	/// How far the eyes move forward when looking straight down (units), so the
	/// player sees their legs and feet instead of the top of their own belly.
	/// </summary>
	[Property, Group( "Body" )] public float LookDownForward { get; set; } = 16f;
	/// <summary>How far the eyes drop when looking straight down (units).</summary>
	[Property, Group( "Body" )] public float LookDownDrop { get; set; } = 5f;

	/// <summary>0..1, shakes the camera; decays over time. Shake strength is trauma squared.</summary>
	public float Trauma { get; private set; }

	public int CameraOrder => 10;

	PlayerStamina _stamina;
	PlayerLean _lean;
	DepthOfField _dof;

	float _bobPhase, _bobAmount, _bobRun, _smoothSpeed;
	float _tilt, _inertiaPitch, _lastForwardSpeed, _lastYaw, _turnRate;
	float _dip, _dipVelocity;
	float _fatigue;

	public void AddTrauma( float amount ) => Trauma = (Trauma + amount).Clamp( 0f, 1f );

	protected override void OnStart()
	{
		_stamina = GetComponent<PlayerStamina>();
		_lean = GetComponent<PlayerLean>();
		_lastYaw = Controller.EyeAngles.yaw;
	}

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;

		var dt = Time.Delta;
		var c = Controller;
		// The physics velocity jitters a little from frame to frame; deriving camera motion from it
		// makes the view tremble. The wish velocity is already smoothed by the controller, and the
		// measured speed is low-passed before use.
		var velocity = c.WishVelocity.WithZ( 0 );
		_smoothSpeed = _smoothSpeed.LerpTo( c.Velocity.WithZ( 0 ).Length, dt * 10f );
		var speed = _smoothSpeed;
		var forward = c.EyeAngles.WithPitch( 0 ).ToRotation();

		// Bob: phase follows distance walked, amplitude follows speed.
		var grounded = c.IsOnGround;
		var stride = c.IsDucking ? CrouchStride : Stride;
		if ( grounded ) _bobPhase += speed * dt / MathF.Max( stride, 1f ) * MathF.PI;
		var targetAmount = grounded && Bob ? (speed / MathF.Max( c.WalkSpeed, 1f )).Clamp( 0f, 1f ) : 0f;
		_bobAmount = _bobAmount.LerpTo( targetAmount, dt * 6f );
		var runFraction = ((speed - c.WalkSpeed) / MathF.Max( c.RunSpeed - c.WalkSpeed, 1f )).Clamp( 0f, 1f );
		_bobRun = _bobRun.LerpTo( runFraction, dt * 6f );

		// Tilt: sideways speed plus turn rate while moving forward.
		var lateral = velocity.Dot( forward.Right ) / MathF.Max( c.WalkSpeed, 1f );
		var yaw = c.EyeAngles.yaw;
		_turnRate = _turnRate.LerpTo( MathX.DeltaDegrees( _lastYaw, yaw ) / MathF.Max( dt, 0.0001f ), dt * 6f );
		var turnRate = _turnRate;
		_lastYaw = yaw;
		var forwardSpeed = velocity.Dot( forward.Forward );
		var tiltTarget = 0f;
		if ( Tilt )
		{
			tiltTarget = lateral * StrafeTilt;
			if ( forwardSpeed > 10f ) tiltTarget += turnRate / 180f * TurnTilt * (forwardSpeed / MathF.Max( c.WalkSpeed, 1f )).Clamp( 0f, 1f );
			tiltTarget = tiltTarget.Clamp( -MaxTilt, MaxTilt );
		}
		_tilt = _tilt.LerpTo( tiltTarget, dt * 7f );

		// Head lifts when speeding up, dips when braking.
		var accel = (forwardSpeed - _lastForwardSpeed) / MathF.Max( dt, 0.0001f );
		_lastForwardSpeed = forwardSpeed;
		var pitchTarget = InertiaPitch && grounded ? (-accel * InertiaPitchScale).Clamp( -InertiaPitchMax, InertiaPitchMax ) : 0f;
		_inertiaPitch = _inertiaPitch.LerpTo( pitchTarget, dt * 8f );

		// Jump / landing dip: a damped spring on the eye height.
		const float stiffness = 120f, damping = 14f;
		_dipVelocity += (-stiffness * _dip - damping * _dipVelocity) * dt;
		_dip += _dipVelocity * dt;

		Trauma = MathF.Max( 0f, Trauma - TraumaDecay * dt );

		// Fatigue effects ramp in during the last half of the stamina bar.
		var stamina = _stamina.IsValid() ? _stamina.Value : 1f;
		_fatigue = _fatigue.LerpTo( (1f - stamina * 2f).Clamp( 0f, 1f ), dt * 2f );
		UpdateFatigueBlur();
	}

	/// <summary>Exhaustion blurs the far background with the camera's depth of field.</summary>
	void UpdateFatigueBlur()
	{
		var cam = Scene.Camera;
		if ( !cam.IsValid() ) return;
		if ( !_dof.IsValid() )
			_dof = cam.GetComponent<DepthOfField>() ?? cam.AddComponent<DepthOfField>();

		var active = FatigueBlur > 0f && _fatigue > 0.01f;
		_dof.Enabled = active;
		if ( !active ) return;

		_dof.BackBlur = true;
		_dof.FrontBlur = false;
		_dof.FocalDistance = FatigueFocusDistance;
		_dof.FocusRange = FatigueFocusRange;
		_dof.BlurSize = FatigueBlur * _fatigue;
	}

	public void ModifyCamera( CameraComponent camera, ref CameraView view )
	{
		if ( IsProxy || Controller.ThirdPerson || camera != Scene.Camera ) return;

		var t = Time.Now;
		var rot = view.Rotation;

		// Looking down: lean the head forward over the feet, like a real neck does.
		var down = (Controller.EyeAngles.pitch / 90f).Clamp( 0f, 1f );
		// Cubic: almost nothing at a normal downward glance, full effect looking at the feet.
		down = down * down * down;
		var flatForward = Controller.EyeAngles.WithPitch( 0 ).ToRotation().Forward;
		view.Position += flatForward * (LookDownForward * down) + Vector3.Down * (LookDownDrop * down);

		// Bob
		var up = WalkBobUp.LerpTo( RunBobUp, _bobRun ) * _bobAmount * BobScale;
		var side = WalkBobSide.LerpTo( RunBobSide, _bobRun ) * _bobAmount * BobScale;
		var roll = BobRoll * (0.5f + 0.5f * _bobRun) * _bobAmount * BobScale;
		// sin² keeps the low point of each step rounded (abs(sin) has a sharp kink there).
		var stepHeight = MathF.Sin( _bobPhase );
		view.Position += rot.Up * (stepHeight * stepHeight * up - up * 0.5f) + rot.Right * (MathF.Sin( _bobPhase * 0.5f ) * side);
		view.Position += Vector3.Up * _dip;

		// Shake (trauma squared, Perlin noise per axis)
		var shake = Trauma * Trauma * ShakeScale;
		var n = t * ShakeFrequency;
		float Noise( float seed ) => (Sandbox.Utility.Noise.Perlin( n, seed ) - 0.5f) * 2f;
		var shakeAngles = new Angles( Noise( 1f ), Noise( 2f ), Noise( 3f ) ) * (ShakeAngle * shake);
		view.Position += (rot.Right * Noise( 4f ) + rot.Up * Noise( 5f )) * (ShakeOffset * shake);

		// Breathing when exhausted
		var breath = MathF.Sin( t * MathF.PI * 2f * 0.4f ) * Breathing * _fatigue;

		var extra = new Angles( _inertiaPitch + breath, 0f, _tilt + MathF.Sin( _bobPhase * 0.5f ) * roll ) + shakeAngles;
		view.Rotation = rot * extra.ToRotation();

		// Heartbeat: short double pulse on the field of view (~70 bpm at rest, faster when exhausted)
		var bpm = 70f + 80f * _fatigue;
		var beat = (t * bpm / 60f) % 1f;
		var pulse = MathF.Exp( -beat * 18f ) + 0.6f * MathF.Exp( -MathF.Abs( beat - 0.25f ) * 18f );
		view.FieldOfView += pulse * Heartbeat * _fatigue;

		_lean?.ApplyToView( ref view );

		// Every offset above (lean, look-down, bob, shake) is traced from the real eyes,
		// so the camera can never end up inside a wall.
		var eyes = Controller.EyePosition;
		var tr = Scene.Trace.Sphere( CameraRadius, eyes, view.Position )
			.IgnoreGameObjectHierarchy( GameObject.Root )
			.Run();
		view.Position = tr.StartedSolid ? eyes : tr.EndPosition;
	}

	void PlayerController.IEvents.OnJumped()
	{
		if ( JumpDip ) _dipVelocity -= 25f;
	}

	void PlayerController.IEvents.OnLanded( float distance, Vector3 impactVelocity )
	{
		var fallSpeed = MathF.Max( 0f, -impactVelocity.z );
		if ( LandDip ) _dipVelocity -= (fallSpeed * 0.12f).Clamp( 0f, 90f );
		if ( LandShake > 0f && fallSpeed > 300f ) AddTrauma( ((fallSpeed - 300f) / 600f).Clamp( 0f, 0.6f ) * LandShake );
	}
}
