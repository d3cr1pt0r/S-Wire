// Inputs latch requests on delivery. Only the host's fixed step changes the world.
public class SWOrdnance : SWNumber
{
	protected GameObject Attacker()
	{
		var owner = SpawnOwner();
		var player = owner == null ? null : Player.FindForConnection( owner );
		return player.IsValid() ? player.GameObject : GameObject;
	}

	protected void Blast( float radius, float damage, float force )
	{
		var blast = new ExplosionEvent { Source = GameObject };
		blast.Attacker = Attacker();
		blast.Position = WorldPosition;
		blast.Rotation = WorldRotation;
		blast.Radius = SWMath.Limit( radius, 1f, 512f );
		blast.Damage = SWMath.Limit( damage, 0f, 1500f );
		blast.ForceScale = SWMath.Limit( force, 0f, 5f );
		Explosion.Spawn( blast );
	}
}

public class SWCharge : SWOrdnance
{
	[Property, ClientEditable] public float Damage { get; set; } = 200f;
	[Property, ClientEditable] public float Radius { get; set; } = 300f;
	[Property, ClientEditable] public float TriggerValue { get; set; } = 1f;
	[Property, ClientEditable] public bool RemoveAfter { get; set; }
	protected virtual float Countdown => 0f;
	protected virtual float ReloadTime => 0.2f;
	protected virtual bool WaitForZero => true;
	public bool Armed => !_pending && !_held && _reload <= 0f;
	bool _held;
	bool _pending;
	float _remaining;
	float _reload;
	public void Detonate( float value )
	{
		if ( value == 0f ) { _held = false; return; }
		if ( !Armed || MathF.Abs( value ) != MathF.Abs( TriggerValue ) ) return;
		_held = WaitForZero;
		_remaining = SWMath.Limit( Countdown, 0f, 600f );
		_pending = true;
	}

	public void Explode( bool consume )
	{
		if ( !Networking.IsHost || !Active || _reload > 0f ) return;
		_pending = false;
		_reload = SWMath.Limit( ReloadTime, 0.2f, 600f );
		Blast( Radius, Damage, 1f );
		if ( consume || RemoveAfter ) GameObject.Destroy();
	}

	public override float Evaluate( float dt )
	{
		_reload -= dt;
		if ( !_pending ) return 0f;
		_remaining -= dt;
		if ( _remaining <= 0f ) Explode( false );
		return MathF.Max( 0f, _remaining );
	}
	protected override void ReleaseOutputs()
	{
		_pending = false;
		_held = false;
		base.ReleaseOutputs();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Detonate" ) && p.Changed ) Detonate( p.Value );
	}
}

[Title( "Wire Explosive" ), Icon( "timer" )]
public sealed class SWExplosive : SWCharge
{
	public override string DeviceName => "Explosive";
	[Property, ClientEditable] public float Delay { get; set; } = 1f;
	[Property, ClientEditable] public float ReloadTimeSeconds { get; set; } = 1f;
	protected override float Countdown => Delay;
	protected override float ReloadTime => ReloadTimeSeconds;
	protected override bool WaitForZero => false;
}

[Title( "Wire Simple Explosive" ), Icon( "flash_on" )]
public sealed class SWSimpleExplosive : SWCharge
{
	public override string DeviceName => "Simple Explosive";
}

[Title( "Wire Detonator" ), Icon( "warning" )]
public sealed class SWDetonator : SWOrdnance
{
	public override string DeviceName => "Detonator";
	[Property, ClientEditable] public float Damage { get; set; } = 100f;
	public SWDevice Target;
	bool _trigger;

	public override float Evaluate( float dt )
	{
		if ( !_trigger ) return 0f;
		_trigger = false;
		var obj = Target.IsValid() ? Resolve( Target ) : Support;
		if ( !CanChange( obj ) || obj == GameObject ) return 0f;
		var charge = obj.GetComponentInParent<SWCharge>();
		if ( charge.IsValid() ) charge.Explode( true );
		else
		{
			var prop = obj.GetComponentInParent<Prop>();
			var info = new DamageInfo( SWMath.Limit( Damage, 0f, 1500f ), Attacker(), GameObject );
			if ( prop.IsValid() && prop.IsExplosive ) prop.Kill( info );
			else
			{
				var target = obj.GetComponentInParent<Component.IDamageable>();
				if ( target != null ) target.OnDamage( info );
			}
		}
		if ( GameObject.IsValid() ) { Blast( 1f, 0f, 0f ); GameObject.Destroy(); }
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Trigger" ) ) _trigger = true;
		if ( p.Link( "Entity", SWLink.Entity ) ) Target = p.Source as SWDevice;
	}
}

// Lifetime follows the target, even if the device that lit it is removed.
public sealed class SWFireLifetime : Component
{
	public float Remaining;
	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		Remaining -= Time.Delta;
		if ( Remaining <= 0f ) Extinguish();
	}
	public void Extinguish()
	{
		var parent = GameObject.Parent;
		GameObject.Destroy();
		if ( parent.IsValid() && parent.Network.Active ) parent.Network.Refresh( GameObject );
	}
}

[Title( "Wire Igniter" ), Icon( "local_fire_department" )]
public sealed class SWIgniter : SWOrdnance
{
	public override string DeviceName => "Igniter";
	[Property, ClientEditable] public float Range { get; set; } = 512f;
	[Property, ClientEditable] public float Duration { get; set; } = 10f;
	protected override float AimRange => Range;
	protected override bool LaserEnabled => true;
	float _length;
	int _action;
	public override float Evaluate( float dt )
	{
		if ( _action == 0 ) return 0f;
		bool ignite = _action > 0;
		_action = 0;
		var hit = TraceUp( Range );
		if ( !hit.GameObject.IsValid() ) return 0f;
		var body = hit.GameObject.GetComponentInParent<Rigidbody>();
		if ( !body.IsValid() || !CanChange( body.GameObject ) ) return 0f;
		var obj = body.GameObject;
		// Native Sandbox fires are separate children too. Never remove the
		// target itself or a nested body carrying its own damage component.
		foreach ( var old in obj.GetComponentsInChildren<FireDamage>( true ).ToList() )
		{
			if ( !old.IsValid() || old.GameObject.Parent != obj || old.GetComponent<Rigidbody>().IsValid() ) continue;
			var effect = old.GameObject;
			effect.Destroy();
			if ( obj.Network.Active ) obj.Network.Refresh( effect );
		}
		if ( !ignite ) return 1f;
		var fire = Sandbox.GameObject.Clone( "/prefabs/engine/ignite.prefab", new Transform( obj.WorldPosition, obj.WorldRotation ), obj, false, null );
		if ( !fire.IsValid() ) return 0f;
		fire.LocalPosition = Vector3.Zero;
		var emitter = fire.GetComponentInChildren<ParticleModelEmitter>( true );
		if ( emitter.IsValid() ) emitter.Target = obj;
		var timer = fire.AddComponent<SWFireLifetime>();
		timer.Remaining = SWMath.Limit( Wired( "Length" ) ? _length : Duration, 0.1f, 30f );
		fire.Flags |= GameObjectFlags.NotSaved;
		fire.Enabled = true;
		if ( obj.Network.Active ) obj.Network.Refresh( fire );
		return 1f;
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Length" ) ) _length = p.Value;
		if ( p.Pulse( "A" ) ) _action = 1;
		if ( p.Pulse( "Extinguish" ) ) _action = -1;
	}
}

[Title( "Wire Turret" ), Icon( "my_location" )]
public sealed class SWTurret : SWOrdnance
{
	public override string DeviceName => "Turret";
	[Property, ClientEditable] public float Damage { get; set; } = 10f;
	[Property, ClientEditable] public float Delay { get; set; } = 0.1f;
	[Property, ClientEditable] public float Force { get; set; } = 1f;
	[Property, ClientEditable] public float Spread { get; set; }
	[Property, ClientEditable] public int Bullets { get; set; } = 1;
	float _damage, _delay, _force, _spread, _bullets, _cooldown;
	bool _fire, _shoot;
	GameObject _hit;
	public override GameObject Marked => _hit;
	[Sync( SyncFlags.FromHost )] public Vector3 EndPoint { get; set; }
	[Sync( SyncFlags.FromHost )] public int Shots { get; set; }
	SWLine _tracer = new SWLine();
	int _seen;
	float _life;
	public override float Evaluate( float dt )
	{
		_cooldown -= dt;
		if ( (!_shoot && !_fire) || _cooldown > 0f ) return 0f;
		_shoot = false;
		_cooldown = SWMath.Limit( Wired( "Delay" ) ? _delay : Delay, 0.04f, 10f );
		float damage = SWMath.Limit( Wired( "Damage" ) ? _damage : Damage, 0f, 100f );
		float force = SWMath.Limit( Wired( "Force" ) ? _force : Force, 0f, 5000f );
		float spread = SWMath.Limit( Wired( "Spread" ) ? _spread : Spread, 0f, 90f );
		int count = Math.Clamp( Wired( "NumBullets" ) ? (int)_bullets : Bullets, 1, 10 );
		var ray = new Ray( WorldPosition, WorldRotation.Up );
		var hits = BaseCombatWeapon.ShootBullets( Scene, ray, count, new Vector2( spread, spread ), 20000f, 0f, damage, force, Attacker(), GameObject, GameObject, null );
		_hit = null;
		EndPoint = WorldPosition + WorldRotation.Up * 20000f;
		foreach ( var hit in hits )
		{
			if ( hit.Hit && hit.GameObject.IsValid() ) { _hit = hit.GameObject; EndPoint = hit.EndPosition; break; }
		}
		Shots++;
		return 1f;
	}
	protected override void OnUpdate()
	{
		if ( _seen != Shots )
		{
			_seen = Shots;
			_life = 0.055f;
			_tracer.Draw( WorldPosition, EndPoint, null, null, new Color( 1f, 0.7f, 0.15f ), 0.25f );
		}
		else if ( _life > 0f && (_life -= Time.Delta) <= 0f ) _tracer.Clear();
	}
	protected override void OnDisabled() { _tracer.Clear(); base.OnDisabled(); }
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Fire" ) ) _fire = p.Value > 0f;
		if ( p.Pulse( "Shoot" ) ) _shoot = true;
		if ( p.Number( "Damage" ) ) _damage = p.Value;
		if ( p.Number( "Delay" ) ) _delay = p.Value;
		if ( p.Number( "Force" ) ) _force = p.Value;
		if ( p.Number( "Spread" ) ) _spread = p.Value;
		if ( p.Number( "NumBullets" ) ) _bullets = p.Value;
		p.Reference( "HitEntity", SWLink.Entity );
	}
}
