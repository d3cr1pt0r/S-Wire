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
		blast.Radius = SWMath.Limit( radius, 1f, SWLimits.Get("explosive_range") );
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
	protected bool Pending => _pending;
	protected bool Reloading => _reload > 0f;
	protected virtual void Reloaded() { }
	protected void StartCountdown()
	{
		if ( _pending || _reload > 0f ) return;
		_remaining = SWMath.Limit( Countdown, 0f, 600f );
		_pending = true;
	}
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
		StartCountdown();
	}

	public void Explode( bool consume )
	{
		if ( !Networking.IsHost || !Active || _reload > 0f ) return;
		_pending = false;
		_reload = SWMath.Limit( ReloadTime, SWLimits.Get("explosive_ms") / 1000f, 600f );
		Blast( Radius, Damage, 1f );
		if ( consume || RemoveAfter ) GameObject.Destroy();
	}

	public override float Evaluate( float dt )
	{
		if ( _reload > 0f )
		{
			_reload -= dt;
			if ( _reload <= 0f ) Reloaded();
		}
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
	[Property, ClientEditable] public float Delay { get; set; }
	[Property, ClientEditable] public float ReloadTimeSeconds { get; set; }
	protected override float Countdown => Delay;
	protected override float ReloadTime => ReloadTimeSeconds;
	protected override bool WaitForZero => false;
	[Property, ClientEditable, Range( 1, 10000 )] public float MaxHealth { get; set; } = 100f;
	[Property, ClientEditable] public bool ExplodeAtZero { get; set; } = true;
	[Property, ClientEditable, Title( "Restore health after reload" )] public bool ResetAtExplode { get; set; } = true;
	[Property, ClientEditable, Title( "Show damage colour" )] public bool ColorEffect { get; set; } = true;
	[Property, ClientEditable, Title( "Burn during countdown" )] public bool FireEffect { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public float HealthFraction { get; set; } = 1f;
	SWOutput _health = new SWOutput();
	float _maximum;
	Prop _receiver;
	GameObject _fire;

	// Breen cannot implement the engine's by-reference IDamageable method.
	// Use a native receiver with enough headroom to survive lethal hits.
	const float Reserve = 50000f;
	protected override Component CreateAdapter()
	{
		if ( !Networking.IsHost ) return null;
		_receiver = GameObject.AddComponent<Prop>(false);
		_receiver.Health = Reserve;
		return _receiver;
	}
	void SetHealth( float value )
	{
		HealthFraction = SWMath.Limit( value / _maximum, 0f, 1f );
		Send( _health, HealthFraction * _maximum );
	}
	void Repair()
	{
		_maximum = SWMath.Limit( MaxHealth, 1f, 10000f );
		SetHealth( _maximum );
	}
	protected override void Reloaded()
	{
		if ( ResetAtExplode ) Repair();
	}
	public override float Evaluate( float dt )
	{
		if ( _maximum != SWMath.Limit( MaxHealth, 1f, 10000f ) ) Repair();
		if ( _receiver.IsValid() && _receiver.Health != Reserve )
		{
			float loss = Reserve - _receiver.Health;
			_receiver.Health = Reserve;
			if ( loss > 0f && _health.Value > 0f && !Reloading )
			{
				SetHealth( _health.Value - loss );
				if ( ExplodeAtZero && _health.Value <= 0f ) StartCountdown();
			}
		}
		var left = base.Evaluate( dt );
		if ( Pending && FireEffect && !_fire.IsValid() )
		{
			_fire = Sandbox.GameObject.Clone( "/prefabs/engine/ignite.prefab", WorldTransform, GameObject, false, null );
			if ( _fire.IsValid() )
			{
				_fire.Flags |= GameObjectFlags.NotSaved;
				_fire.Enabled = true;
				if ( GameObject.Network.Active ) GameObject.Network.Refresh( _fire );
			}
		}
		else if ( !Pending || !FireEffect ) ClearFire();
		return left;
	}
	void ClearFire()
	{
		if ( !_fire.IsValid() ) return;
		_fire.Destroy();
		if ( GameObject.IsValid() && GameObject.Network.Active ) GameObject.Network.Refresh( _fire );
		_fire = null;
	}
	protected override void OnUpdate()
	{
		base.OnUpdate();
		var model = HousingRenderer;
		if ( model.IsValid() ) model.Tint = ColorEffect ? new Color( 1f, HealthFraction, HealthFraction ) : Color.White;
	}
	protected override void ReleaseOutputs()
	{
		ClearFire();
		_maximum = 0f;
		Send( _health, 0f );
		base.ReleaseOutputs();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "ResetHealth" ) && p.Changed && p.Value != 0f ) Repair();
		p.Output( "Health", _health );
	}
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
	[Property, ClientEditable] public float Damage { get; set; } = 1f;
	public SWDevice Target;
	bool _trigger;

	public override float Evaluate( float dt )
	{
		if ( !_trigger ) return 0f;
		_trigger = false;
		var obj = Target.IsValid() ? Resolve( Target ) : LinkedOrSupport;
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
	[Property, ClientEditable] public bool IgnitePlayers { get; set; }
	[Property, ClientEditable] public float Range { get; set; } = 2048f;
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
		var player = hit.GameObject.GetComponentInParent<Player>();
		var obj = player.IsValid() ? player.GameObject : body.IsValid() ? body.GameObject : null;
		if ( player.IsValid() )
		{
			var owner = SpawnOwner();
			if ( !SWLimits.On("igniter_players") || !IgnitePlayers || owner == null || (!owner.IsHost && !OwnableExtensions.HasAccess(obj,owner)) ) return 0f;
		}
		else if ( !CanChange(obj) ) return 0f;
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
		timer.Remaining = SWMath.Limit( Wired( "Length" ) ? _length : Duration, 0.1f, SWLimits.Get("igniter_seconds") );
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

public enum SWTracerStyle
{
	Default,
	[Title( "AR2" )] AR2,
	Helicopter,
	Airboat,
	Laser,
	Tool,
	None
}

[Title( "Wire Turret" ), Icon( "my_location" )]
public sealed class SWTurret : SWOrdnance
{
	public override string DeviceName => "Turret";
	[Property, ClientEditable] public float Damage { get; set; } = 10f;
	[Property, ClientEditable, Range( 0.01f, 10f )] public float Delay { get; set; } = 0.05f;
	[Property, ClientEditable] public float Force { get; set; } = 1f;
	[Property, ClientEditable, Range( 0, 1 )] public float Spread { get; set; }
	[Property, ClientEditable, Range( 1, 10 )] public int Bullets { get; set; } = 1;
	float _damage, _delay, _force, _spread, _bullets, _cooldown;
	bool _fire, _shoot;
	GameObject _hit;
	public override GameObject Marked => _hit;
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_hit = null;
		SetTrace( null, Vector3.Zero, Vector3.Zero, 0f );
	}
	[Sync( SyncFlags.FromHost )] public Vector3 EndPoint { get; set; }
	[Sync( SyncFlags.FromHost )] public int Shots { get; set; }
	string _shootSound;
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "sound", Popup = true ), Title( "Firing sound" ), Description( "Clear to restore the selected gun’s sound." )] public string ShootSound
	{
		get => string.IsNullOrWhiteSpace(_shootSound) ? SWModel.GunSound(BodyId, CustomModel) : _shootSound;
		set => _shootSound = value;
	}
	[Property, ClientEditable, Title( "Mute shots" )] public bool MuteShots { get; set; }
	[Property, ClientEditable, Title( "Tracer" )] public SWTracerStyle TracerStyle { get; set; }
	[Property, ClientEditable, Range( 0, 15 ), Title( "Tracer every X bullets" ), Description( "Set to 0 to hide tracers." )] public int TracerEvery { get; set; } = 1;

	// The original Wiremod names still work on the text wire and in existing saves.
	static readonly string[] tracerNames = "Tracer AR2Tracer HelicopterTracer AirboatGunHeavyTracer LaserTracer ToolTracer".Split(' ');
	static SWTracerStyle ReadTracer( string name )
	{
		name = (name ?? "").Trim();
		if ( name == "AirboatGunTracer" ) return SWTracerStyle.Airboat;
		for ( int i=0; i<tracerNames.Length; i++ )
			if ( tracerNames[i] == name ) return (SWTracerStyle)i;
		return SWTracerStyle.None;
	}
	[Property, Hide] public string Tracer
	{
		get => (int)TracerStyle >= 0 && (int)TracerStyle < tracerNames.Length ? tracerNames[(int)TracerStyle] : "";
		set => TracerStyle = ReadTracer(value);
	}
	SWTextSource _soundInput, _tracerInput;

	public string FiringSound
	{
		get
		{
			if ( MuteShots ) return "";
			if ( _soundInput.IsValid() ) return SWMedia.SoundPath( _soundInput.Text );
			var selected = SWMedia.SoundPath( ShootSound );
			return selected == "" ? SWModel.GunSound( BodyId, CustomModel ) : selected;
		}
	}

	public Vector3 Muzzle
	{
		get
		{
			var barrel = HousingRenderer;
			if ( !barrel.IsValid() || barrel.Model == null ) return WorldPosition;
			// Model bounds include optional parts and don't identify the barrel axis.
			var socket = barrel.Model.GetAttachment( "muzzle" );
			return socket.HasValue ? barrel.WorldTransform.PointToWorld( socket.Value.Position ) : WorldPosition;
		}
	}
	public override float Evaluate( float dt )
	{
		_cooldown -= dt;
		bool requested = _shoot || _fire;
		_shoot = false;
		if ( !requested || _cooldown > 0f ) return 0f;
		_cooldown = MathF.Max( SWLimits.Get("turret_ms") / 1000f, SWMath.Clean( Wired("Delay") ? _delay : Delay ) );
		float damage = SWMath.Limit( Wired("Damage") ? _damage : Damage, 0f, 100f );
		float force = SWMath.Limit( Wired("Force") ? _force : Force, 0f, 5000f );
		float spread = MathF.Asin( SWMath.Limit( Wired("Spread") ? _spread : Spread, 0f, 1f ) ) * (180f / MathF.PI);
		int count = !SWLimits.On("turret_multi") ? 1 : Math.Clamp( Wired("NumBullets") ? (int)_bullets : Bullets, 1, 10 );
		var muzzle = new Transform( Muzzle, WorldRotation );
		var ray = new Ray( muzzle.Position, muzzle.Forward );
		var hits = BaseCombatWeapon.ShootBullets( Scene, ray, count, new Vector2( spread, spread ), 20000f, 0f, damage, force, Attacker(), GameObject, GameObject, null );
		var ends = new List<Vector3>();
		var impacts = new List<bool>();
		foreach ( var hit in hits )
		{
			EndPoint = hit.EndPosition;
			SetTrace( hit.Hit ? hit.GameObject : null, EndPoint, hit.Normal, (EndPoint - muzzle.Position).Length );
			ends.Add( EndPoint );
			impacts.Add( hit.Hit );
			if ( !hit.Hit || !hit.GameObject.IsValid() ) continue;
			var body = hit.GameObject.GetComponentInParent<Rigidbody>();
			_hit = body.IsValid() ? body.GameObject : hit.GameObject.Network.RootGameObject ?? hit.GameObject;
		}
		Shots++;
		var style = _tracerInput.IsValid() ? ReadTracer(_tracerInput.Text) : TracerStyle;
		ShotEffects( muzzle, ends.ToArray(), impacts.ToArray(), style, SWLimits.On("turret_tracer") ? Math.Clamp(TracerEvery,0,15) : 0, FiringSound );
		return 1f;
	}

	// Keep the Sandbox default intact. Recreate the other Wiremod styles with
	// the same temporary tracer component so all beams follow the bullet endpoint.
	static void StyleTracer( TracerEffect tracer, SWTracerStyle style, float distance )
	{
		switch ( style )
		{
			case SWTracerStyle.AR2:
				tracer.LineColor = new Color(0.35f,0.75f,2f);
				tracer.Length = 180f;
				break;
			case SWTracerStyle.Helicopter:
				tracer.LineColor = new Color(2f,1.35f,0.35f);
				tracer.Length = 360f;
				tracer.LineWidth = 2f;
				break;
			case SWTracerStyle.Airboat:
				tracer.LineColor = new Color(1.7f,2f,2f);
				tracer.Length = 512f;
				tracer.LineWidth = 3f;
				break;
			case SWTracerStyle.Laser:
				tracer.LineColor = new Color(2f,0.05f,0.05f);
				tracer.Length = distance;
				tracer.DistancePerSecond = MathF.Max(5000f, distance*20f);
				break;
			case SWTracerStyle.Tool:
				tracer.LineColor = new Color(0.1f,1.8f,2f);
				tracer.Length = distance;
				tracer.LineWidth = 1.5f;
				break;
		}
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void ShotEffects( Transform muzzle, Vector3[] ends, bool[] impacts, SWTracerStyle style, int interval, string sound )
	{
		if ( !Scene.Camera.IsValid() ) return;
		// One local flash per shot. The stock prefab's TemporaryEffect handles cleanup.
		var flash = Sandbox.GameObject.Clone( "/prefabs/effects/default_muzzleflash.prefab", muzzle );
		if ( flash.IsValid() ) flash.NetworkMode = NetworkMode.Never;
		var origin = muzzle.Position;
		if ( !string.IsNullOrEmpty(sound) ) Sandbox.Sound.Play( sound, origin );
		for ( int i=0; i<ends.Length; i++ )
		{
			var direction = (ends[i] - origin).Normal;
			if ( style != SWTracerStyle.None && interval > 0 && i % interval == 0 )
			{
				var obj = Sandbox.GameObject.Clone( "/prefabs/effects/default_tracer.prefab", new Transform( origin, Rotation.LookAt(direction) ) );
				var tracer = obj?.GetComponentInChildren<TracerEffect>(true);
				if ( tracer.IsValid() )
				{
					StyleTracer( tracer, style, (ends[i] - origin).Length );
					var target = new SceneAnchor();
					target.LocalPosition = ends[i];
					tracer.SetTarget(target);
				}
			}
			if ( !impacts[i] ) continue;
			var trace = Scene.Trace.Ray( origin, ends[i]+direction*4f ).IgnoreGameObjectHierarchy( GameObject ).Run();
			if ( trace.Hit ) BaseCombatWeapon.ImpactEffect(trace);
		}
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Fire" ) ) _fire = p.Value > 0f;
		if ( p.Pulse( "Shoot" ) && _cooldown <= 0f ) _shoot = true;
		if ( p.Link( "Sound", SWLink.Text ) ) _soundInput = p.Source as SWTextSource;
		if ( p.Link( "Tracer", SWLink.Text ) ) _tracerInput = p.Source as SWTextSource;
		if ( p.Number( "Damage" ) ) _damage = p.Value;
		if ( p.Number( "Delay" ) ) _delay = p.Value;
		if ( p.Number( "Force" ) ) _force = p.Value;
		if ( p.Number( "Spread" ) ) _spread = p.Value;
		if ( p.Number( "NumBullets" ) ) _bullets = p.Value;
		p.Reference( "HitEntity", SWLink.Entity );
		p.Reference( "Bullet", SWLink.Ranger );
	}
}
