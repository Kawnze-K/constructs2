namespace Constructs2.Player;

/// <summary>
/// Player health. Takes damage from anything that deals it (trigger_hurt, falls,
/// scripted events), shakes the camera on hits, and respawns the player after
/// death. Fall damage uses the Source thresholds: safe up to ~526 units/s,
/// lethal at ~922 units/s.
/// </summary>
public sealed class PlayerHealth : Component, Component.IDamageable, PlayerController.IEvents
{
	[RequireComponent] public PlayerController Controller { get; set; }

	[Property] public float MaxHealth { get; set; } = 100f;
	[Property] public float Health { get; set; } = 100f;

	/// <summary>Takes no damage (debug).</summary>
	[Property] public bool God { get; set; }

	/// <summary>Landing faster than this hurts (units/s).</summary>
	[Property, Group( "Falling" )] public float SafeFallSpeed { get; set; } = 526.5f;

	/// <summary>Landing at this speed kills (units/s).</summary>
	[Property, Group( "Falling" )] public float FatalFallSpeed { get; set; } = 922.5f;

	/// <summary>Seconds between death and respawn.</summary>
	[Property] public float RespawnDelay { get; set; } = 3f;

	public bool IsDead => Health <= 0f;

	/// <summary>Time since the last hit, for UI flashes.</summary>
	public TimeSince SinceDamaged { get; private set; } = 100f;

	Transform _spawn;
	TimeSince _sinceDeath;

	protected override void OnStart()
	{
		_spawn = WorldTransform;
		Health = MaxHealth;
	}

	public void OnDamage( in DamageInfo damage )
	{
		if ( IsDead || God || damage.Damage <= 0f ) return;

		Health = MathF.Max( 0f, Health - damage.Damage );
		SinceDamaged = 0;
		GetComponent<PlayerView>()?.AddTrauma( (damage.Damage / 50f).Clamp( 0.1f, 0.8f ) );

		if ( IsDead ) Die();
	}

	/// <summary>Deals plain damage with no attacker (falls, debug commands).</summary>
	public void Hurt( float amount, string tag = null )
	{
		var info = new DamageInfo { Damage = amount };
		if ( !string.IsNullOrEmpty( tag ) ) info.Tags.Add( tag );
		OnDamage( info );
	}

	public void Heal( float amount ) => Health = MathF.Min( MaxHealth, Health + amount );

	void Die()
	{
		_sinceDeath = 0;
		Controller.UseInputControls = false;
		Log.Info( "Player died" );
	}

	public void Respawn()
	{
		WorldTransform = _spawn;
		Controller.Body.Velocity = Vector3.Zero;
		Controller.EyeAngles = _spawn.Rotation.Angles();
		Health = MaxHealth;
		GetComponent<PlayerStamina>()?.Set( 1f );
		Controller.UseInputControls = true;
	}

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;
		if ( IsDead && _sinceDeath > RespawnDelay ) Respawn();
	}

	void PlayerController.IEvents.OnLanded( float distance, Vector3 impactVelocity )
	{
		var fallSpeed = -impactVelocity.z;
		if ( fallSpeed <= SafeFallSpeed ) return;

		var damage = (fallSpeed - SafeFallSpeed) * (MaxHealth / MathF.Max( FatalFallSpeed - SafeFallSpeed, 1f ));
		Hurt( damage, "fall" );
	}
}
