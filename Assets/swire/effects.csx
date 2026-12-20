// Play one local, non-colliding particle effect per emitter. Never spawn physical debris.
public class SWBurst : SWNumber
{
	protected const string Sparks = "entities/particles/fx_sparks.prefab";
	protected const string Dust = "entities/particles/emitter/fx_stomper_dust.prefab";

	[Sync( SyncFlags.FromHost )] public int Sequence { get; set; }
	[Sync( SyncFlags.FromHost )] public string ParticlePath { get; set; }
	[Sync( SyncFlags.FromHost )] public Vector3 Origin { get; set; }
	[Sync( SyncFlags.FromHost )] public Rotation Facing { get; set; }
	int _seen;
	float _life;
	GameObject _effect;

	protected void Burst( string prefab, Vector3 position, Rotation rotation )
	{
		ParticlePath = prefab;
		Origin = position;
		Facing = rotation;
		Sequence++;
	}

	protected override void OnUpdate()
	{
		base.OnUpdate();
		_life -= Time.Delta;
		if ( _effect.IsValid() && _life <= 0f ) _effect.Destroy();
		if ( _seen == Sequence ) return;
		_seen = Sequence;
		if ( _effect.IsValid() ) _effect.Destroy();
		_effect = Sandbox.GameObject.Clone( ParticlePath, new Transform( Origin, Facing ) );
		if ( !_effect.IsValid() ) return;
		_effect.NetworkMode = NetworkMode.Never;
		_effect.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		// Some stock effects detach smoke when destroyed. Keep it with this burst.
		foreach ( var part in _effect.GetComponentsInChildren<TemporaryEffect>( true ) ) part.BecomeOrphan = false;
		_life = 1.5f;
	}
	protected override void OnDisabled()
	{
		if ( _effect.IsValid() ) _effect.Destroy();
		base.OnDisabled();
	}
}

[Icon( "memory" ), Title( "Wire Holo Grid" )]
public sealed class SWHoloGrid : SWNumber
{
	public override string DeviceName => "Holo Grid";
	public float UseGPS { get; set; }
	public SWDevice Reference { get; set; }

	public Vector3 Project( Vector3 point )
	{
		if ( UseGPS > 0f ) return point;
		var obj = Resolve( Reference );
		return obj.IsValid() ? obj.WorldTransform.PointToWorld( point ) : WorldTransform.PointToWorld( point );
	}
	public override float Evaluate( float dt ) => UseGPS > 0f ? 1f : 0f;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "UseGPS" ) ) UseGPS = p.Value;
		if ( p.Link( "Reference", SWLink.Entity ) ) Reference = p.Source as SWDevice;
		p.Reference( "Grid", SWLink.Grid );
	}
}

[Icon( "memory" ), Title( "Wire Holo Emitter" )]
public sealed class SWHolo : SWNumber
{
	public override string DeviceName => "Holo Emitter";
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Size { get; set; } = 2f;
	public float FadeTime { get; set; }
	public float LineBeam { get; set; }
	public float GroundBeam { get; set; }
	public float EnabledInput { get; set; } = 1f;
	public SWHoloGrid Grid { get; set; }
	public SWVectorSource Pos { get; set; }
	public SWVectorSource RGB { get; set; }

	[Sync( SyncFlags.FromHost )] public Vector3 Point { get; set; }
	[Sync( SyncFlags.FromHost )] public Vector3 Shape { get; set; }
	[Sync( SyncFlags.FromHost )] public Color Ink { get; set; }
	[Sync( SyncFlags.FromHost )] public int ResetId { get; set; }
	float _time;
	bool _visible;
	int _seen;
	GameObject _dot;
	ModelRenderer _pixel;
	TrailRenderer _tail;
	SWLine _beam = new SWLine();
	List<GameObject> _empty = new List<GameObject>();
	List<Vector3> _points = new List<Vector3>();

	public void Clear() { ResetId++; _visible = false; }
	public override float Evaluate( float dt )
	{
		var local = Pos.IsValid() ? SWVectorSource.Read( Pos ) : new Vector3( X, Y, Z );
		var point = Grid.IsValid() ? Grid.Project( local ) : Pos.IsValid() ? local : WorldTransform.PointToWorld( local );
		if ( EnabledInput <= 0f ) { _visible = false; Shape = Vector3.Zero; return 0f; }
		_time -= dt;
		if ( !_visible || point != Point || _time <= 0f )
		{
			_visible = true;
			_time = 0.1f;
			Point = point;
			var c = RGB.IsValid() ? SWVectorSource.Read( RGB ) : new Vector3( 50f, 245f, 200f );
			Ink = SWColor.Make( c.x, c.y, c.z, 255f );
			Shape = new Vector3( SWMath.Limit( Size, 0.1f, 32f ), LineBeam > 0f ? SWMath.Limit( FadeTime, 0.1f, 10f ) : 0f, GroundBeam );
		}
		return 1f;
	}
	void RemoveDot()
	{
		_beam.Clear();
		if ( _dot.IsValid() ) _dot.Destroy();
		_dot = null;
	}
	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( _seen != ResetId ) { _seen = ResetId; RemoveDot(); }
		if ( Shape.x <= 0f ) { RemoveDot(); return; }
		if ( !_dot.IsValid() )
		{
			_dot = new GameObject( true, "Wire hologram" );
			_dot.NetworkMode = NetworkMode.Never;
			_dot.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
			_dot.WorldPosition = Point;
			_pixel = _dot.AddComponent<ModelRenderer>();
			_pixel.Model = Model.Load( "models/dev/box.vmdl" );
			_pixel.MaterialOverride = Material.Load( "materials/dev/primary_white_emissive.vmat" );
			_tail = _dot.AddComponent<TrailRenderer>();
			_tail.MaxPoints = 128;
		}
		_dot.WorldPosition = Point;
		_dot.WorldScale = Vector3.One * Shape.x / 50f;
		_pixel.Tint = Ink;
		_tail.Emitting = Shape.y > 0f;
		if ( Shape.y > 0f ) { _tail.Width = Shape.x; _tail.Color = Ink; _tail.LifeTime = Shape.y; }
		if ( Shape.z > 0f ) _beam.Draw( WorldPosition, Point, _empty, _points, Ink, 0.24f );
		else _beam.Clear();
	}
	protected override void OnDisabled() { RemoveDot(); base.OnDisabled(); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Z" ) ) Z = p.Value;
		if ( p.Number( "Size" ) ) Size = p.Value;
		if ( p.Number( "FadeTime" ) ) FadeTime = p.Value;
		if ( p.Number( "LineBeam" ) ) LineBeam = p.Value;
		if ( p.Number( "GroundBeam" ) ) GroundBeam = p.Value;
		if ( p.Number( "Active" ) ) EnabledInput = p.Value;
		if ( p.Pulse( "Clear" ) ) Clear();
		if ( p.Link( "Grid", SWLink.Grid ) ) Grid = p.Source as SWHoloGrid;
		if ( p.Link( "Pos", SWLink.Vector ) ) Pos = p.Source as SWVectorSource;
		if ( p.Link( "Color", SWLink.Vector ) ) RGB = p.Source as SWVectorSource;
	}
}

[Icon( "memory" ), Title( "Wire FX Emitter" )]
public sealed class SWEffects : SWBurst
{
	public override string DeviceName => "FX Emitter";
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "semit", AllowPackages = true ), Title( "#tool.setting.effect" )] public string EffectDef { get; set; } = "entities/particles/sparks.semit";
	public float On { get; set; }
	public float Effect { get; set; }
	public float Delay { get; set; } = 0.5f;
	public SWVectorSource Direction { get; set; }

	float _next;
	ScriptedEmitter SelectedEffect()
	{
		// Wire IDs stay independent of the order and contents of the resource grid.
		string path = EffectDef;
		if ( Wired( "Effect" ) || Effect != 0f )
		{
			switch ( (int)Effect )
			{
				case 1: path = "entities/particles/emitter/water_splash.semit"; break;
				case 2: path = "entities/particles/emitter/stomper_dust.semit"; break;
				case 3: path = "entities/particles/emitter/energy_orb.semit"; break;
				default: path = "entities/particles/sparks.semit"; break;
			}
		}
		if ( string.IsNullOrWhiteSpace( path ) || !path.EndsWith( ".semit" ) ) return null;
		return GameResource.Load<ScriptedEmitter>( path );
	}

	public override float Evaluate( float dt )
	{
		_next -= dt;
		if ( On <= 0f ) { _next = 0f; return 0f; }
		if ( _next > 0f ) return 0f;
		_next = SWMath.Limit( Delay, 0.15f, 60f );
		var effect = SelectedEffect();
		var dir = SWVectorSource.Read( Direction );
		var aim = dir.Length > 0.001f ? Rotation.LookAt( dir.Normal ) : WorldRotation * Rotation.From( -90, 0, 0 );
		string prefab = Sparks;
		if ( effect.IsValid() && effect.Prefab != null )
		{
			prefab = effect.Prefab.ResourcePath;
			if ( effect.Direction == ScriptedEmitter.EffectDirection.Up ) aim *= Rotation.From( 90, 0, 0 );
		}
		Burst( prefab, WorldPosition + WorldRotation.Up * 4f, aim );
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "On" ) ) On = p.Value;
		if ( p.Number( "Effect" ) ) Effect = p.Value;
		if ( p.Number( "Delay" ) ) Delay = p.Value;
		if ( p.Link( "Direction", SWLink.Vector ) ) Direction = p.Source as SWVectorSource;
	}
}

[Icon( "memory" ), Title( "Wire Signal Pop" )]
public sealed class SWSignalPop : SWBurst
{
	public override string DeviceName => "Signal Pop";
	public SWDevice Target { get; set; }

	bool _pop;
	public void Trigger() { _pop = true; }
	public override float Evaluate( float dt )
	{
		if ( !_pop ) return 0f;
		_pop = false;
		var obj = Resolve( Target );
		Burst( Dust, obj.IsValid() ? obj.WorldPosition : WorldPosition, WorldRotation );
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Trigger" ) ) Trigger();
		if ( p.Link( "Target", SWLink.Entity ) ) Target = p.Source as SWDevice;
	}
}

[Icon( "memory" ), Title( "Wire Timed Pop" )]
public sealed class SWTimedPop : SWBurst
{
	public override string DeviceName => "Timed Pop";
	public float Delay { get; set; } = 1f;
	public SWOutput Remaining { get; set; } = new SWOutput();

	float _time = -1f;
	public void Begin() { _time = SWMath.Limit( Delay, 0f, 120f ); }
	public void Cancel() { _time = -1f; }
	public override float Evaluate( float dt )
	{
		if ( _time >= 0f )
		{
			_time -= dt;
			if ( _time <= 0f ) { Cancel(); Send( Remaining, 0f ); Burst( Dust, WorldPosition, WorldRotation ); return 1f; }
		}
		Send( Remaining, MathF.Max( _time, 0f ) );
		return 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Remaining, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Delay" ) ) Delay = p.Value;
		if ( p.Pulse( "Start" ) ) Begin();
		if ( p.Pulse( "Cancel" ) ) Cancel();
		p.Output( "Remaining", Remaining );
	}
}

[Icon( "memory" ), Title( "Wire Spark Light" )]
public sealed class SWSpark : SWBurst
{
	public override string DeviceName => "Spark Light";
	public float Lit { get; set; }

	float _next;
	public override float Evaluate( float dt )
	{
		_next -= dt;
		if ( Lit <= 0f ) return 0f;
		if ( _next <= 0f ) { Burst( Sparks, WorldPosition + WorldRotation.Up * 4f, WorldRotation ); _next = 1f; }
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Lit" ) ) Lit = p.Value;
	}
}
