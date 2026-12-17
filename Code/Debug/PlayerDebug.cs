using Constructs2.Player;

namespace Constructs2.Debug;

/// <summary>
/// Console commands and an on-screen readout for testing the player:
/// damage, healing, god mode, stamina, camera shake.
/// </summary>
public static class PlayerDebug
{
	/// <summary>Shows speed, stamina, health, lean and trauma on screen.</summary>
	[ConVar( "debug_player", Help = "Show player movement and state on screen" )]
	public static bool ShowPlayer { get; set; }

	static T Find<T>() where T : Component => Game.ActiveScene?.GetAllComponents<T>().FirstOrDefault();

	[ConCmd( "hurt", Help = "Damage the player: hurt <amount>" )]
	public static void Hurt( float amount = 10f ) => Find<PlayerHealth>()?.Hurt( amount, "debug" );

	[ConCmd( "heal", Help = "Heal the player: heal <amount>" )]
	public static void Heal( float amount = 100f ) => Find<PlayerHealth>()?.Heal( amount );

	[ConCmd( "kill", Help = "Kill the player" )]
	public static void Kill()
	{
		var health = Find<PlayerHealth>();
		if ( health is null ) return;
		health.God = false;
		health.Hurt( health.Health + 1f, "debug" );
	}

	[ConCmd( "god", Help = "Toggle god mode" )]
	public static void God()
	{
		var health = Find<PlayerHealth>();
		if ( health is null ) return;
		health.God = !health.God;
		Log.Info( $"god {(health.God ? "on" : "off")}" );
	}

	[ConCmd( "stamina_set", Help = "Set stamina: stamina_set <0..1>" )]
	public static void StaminaSet( float value = 1f ) => Find<PlayerStamina>()?.Set( value );

	[ConCmd( "shake", Help = "Add camera trauma: shake <0..1>" )]
	public static void Shake( float amount = 0.5f ) => Find<PlayerView>()?.AddTrauma( amount );

	[ConCmd( "respawn", Help = "Respawn the player at the start" )]
	public static void Respawn() => Find<PlayerHealth>()?.Respawn();
}

/// <summary>Draws the <see cref="PlayerDebug.ShowPlayer"/> readout every frame.</summary>
public sealed class PlayerDebugOverlay : GameObjectSystem
{
	public PlayerDebugOverlay( Scene scene ) : base( scene )
	{
		Listen( Stage.FinishUpdate, 0, Draw, "PlayerDebugOverlay" );
	}

	void Draw()
	{
		if ( !PlayerDebug.ShowPlayer ) return;

		var c = Scene.GetAllComponents<PlayerController>().FirstOrDefault();
		if ( c is null ) return;

		var stamina = c.GetComponent<PlayerStamina>();
		var health = c.GetComponent<PlayerHealth>();
		var lean = c.GetComponent<PlayerLean>();
		var view = c.GetComponent<PlayerView>();

		var lines = new[]
		{
			$"speed {c.Velocity.WithZ( 0 ).Length:0} / walk {c.WalkSpeed:0} run {c.RunSpeed:0}",
			$"vertical {c.Velocity.z:0}  ground {c.IsOnGround}  duck {c.IsDucking}",
			$"stamina {(stamina?.Value ?? 1f):0.00}  sprint {stamina?.IsSprinting}  jump x{(stamina?.JumpVelocityScale ?? 1f):0.00}",
			$"health {(health?.Health ?? 0f):0} / {(health?.MaxHealth ?? 0f):0}  god {health?.God}",
			$"lean {(lean?.Amount ?? 0f):0.00}  trauma {(view?.Trauma ?? 0f):0.00}",
		};

		for ( int i = 0; i < lines.Length; i++ )
			Scene.DebugOverlay.ScreenText( new Vector2( 32, 80 + i * 18 ), lines[i], 14f, TextFlag.LeftTop, Color.White );
	}
}
