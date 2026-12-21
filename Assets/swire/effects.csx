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
public sealed class SWHoloGrid : SWInteractive
{
	public override string DeviceName => "Holo Grid";
	[Property, ClientEditable] public bool StartGPS { get; set; }
	bool _toggled;
	public float UseGPS { get; set; }
	public bool WorldMode => (Wired("UseGPS") ? UseGPS != 0 : StartGPS || UseGPS != 0) != _toggled;
	public override void Touch( float x, float y, bool down ) { if ( down && !Held ) _toggled = !_toggled; }
	public SWDevice Reference { get; set; }

	public Vector3 Project( Vector3 point )
	{
		if ( WorldMode ) return point;
		var obj = Resolve( Reference );
		return obj.IsValid() ? obj.WorldTransform.PointToWorld( point ) : WorldTransform.PointToWorld( point );
	}
	public override float Evaluate( float dt ) => WorldMode ? 1f : 0f;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "UseGPS" ) ) { UseGPS = p.Value; _toggled = false; }
		if ( p.Link( "Reference", SWLink.Entity ) ) Reference = p.Source as SWDevice;
		p.Reference( "Grid", SWLink.Grid );
	}
}

[Icon( "memory" ), Title( "Wire Holo Emitter" )]
public sealed class SWHolo : SWMemory
{
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	// 0 emitter, 1 linked prop, 2 grid/reference, 3 GPS. Only a
	// grid changes membership. Its effective frame can move every tick.
	[Sync( SyncFlags.FromHost )] public int FrameMode { get; set; }
	[Sync( SyncFlags.FromHost )] public Vector3 Origin { get; set; }
	[Sync( SyncFlags.FromHost )] public Rotation Facing { get; set; } = Rotation.Identity;
	[Sync( SyncFlags.FromHost )] public Vector3 FrameScale { get; set; } = Vector3.One;
	protected override int Layout => FrameMode >= 2 ? 1 : 0;
	bool _refreshing, _explicitLocal, _clear;
	Vector3 _coordinates;
	Vector3 _color = new Vector3( 50, 245, 200 );
	bool Relative => _explicitLocal ? _local != 0 : FrameMode == 1 || !Pos.IsValid();

	public void RefreshFrame()
	{
		if ( !Networking.IsHost || _refreshing ) return;
		var direct = LinkedObject;
		var grid = direct.IsValid() ? direct.GetComponentInParent<SWHoloGrid>() : Grid;
		bool linked = grid.IsValid() && grid.Active;
		int mode = linked ? (grid.WorldMode ? 3 : 2) : direct.IsValid() ? 1 : 0;
		var frame = linked ? Resolve( grid.Reference ) : direct;
		if ( !frame.IsValid() ) frame = linked ? grid.GameObject : GameObject;
		Origin = (mode == 3 ? grid.GameObject : frame).WorldPosition;
		Facing = frame.WorldRotation;
		FrameScale = frame.WorldScale;
		if ( FrameMode == mode ) return;
		var previous = mode >= 2 && FrameMode < 2 ? BeforePortEdit() : null;
		FrameMode = mode;
		if ( previous == null ) return;
		_explicitLocal = false;
		_local = 0;
		_refreshing = true;
		try { InputsChanged( previous ); }
		finally { _refreshing = false; }
	}

	Vector3 Project( Vector3 value, bool relative ) => FrameMode == 3 || FrameMode != 2 && !relative ?
		value : Origin + Facing * (value * FrameScale);
	Vector3 StoredPoint( Vector4 dot ) => Project( new Vector3( dot.x, dot.y, dot.z ), dot.w > 0 );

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
	[Property, ClientEditable] public float MaxFadeTime { get; set; } = 600f;
	float _local;
	SWOutput _memory = new SWOutput();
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

	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool KeepPoints { get; set; }
	[Sync( SyncFlags.FromHost )] public NetDictionary<int,Vector4> Dots { get; set; } = new NetDictionary<int,Vector4>();
	[Sync( SyncFlags.FromHost )] public NetDictionary<int,Color> Colors { get; set; } = new NetDictionary<int,Color>();
	[Sync( SyncFlags.FromHost )] public NetDictionary<int,Vector4> Styles { get; set; } = new NetDictionary<int,Vector4>();
	[Sync( SyncFlags.FromHost )] public int LastPoint { get; set; }
	const int Limit = 150;
	SWHoloPoint[] _drawn = new SWHoloPoint[Limit];
	bool _recording;
	bool _sample;
	void Forget( int id )
	{
		Dots.Remove( id );
		Colors.Remove( id );
		Styles.Remove( id );
	}
	float _nextPoint;
	void Record( bool active )
	{
		if ( !KeepPoints )
		{
			if ( _recording ) Clear();
			_recording = false;
			return;
		}
		_recording = true;
		for ( int i = LastPoint; i > 0 && i > LastPoint-Limit; i-- )
		{
			if ( !Styles.ContainsKey(i) ) continue;
			var style = Styles[i];
			if ( style.y > 0 && Time.Now - style.x >= style.y ) Forget(i);
		}
		if ( !active ) { _sample = false; return; }
		if ( Time.Now < _nextPoint ) return;
		_nextPoint = Time.Now + SWLimits.Get("emitter_ms") / 1000f;
		if ( LastPoint >= Limit ) Forget( LastPoint - Limit + 1 );
		LastPoint++;
		Dots[LastPoint] = new Vector4( _coordinates.x, _coordinates.y, _coordinates.z, Relative ? Shape.x : -Shape.x );
		Colors[LastPoint] = Ink;
		Styles[LastPoint] = new Vector4( Time.Now, SWMath.Limit(FadeTime,0f,SWMath.Limit(MaxFadeTime,0,600)), LineBeam, GroundBeam );
		_sample = false;
	}
	void PaintPoints()
	{
		for ( int i = 0; i < Limit; i++ )
		{
			int id = LastPoint - i;
			int slot = (id + Limit) % Limit;
			if ( id <= 0 || !Dots.ContainsKey(id) || !Colors.ContainsKey(id) || !Styles.ContainsKey(id) )
			{
				if ( _drawn[slot] != null ) { _drawn[slot].Clear(); _drawn[slot] = null; }
				continue;
			}
			var style = Styles[id];
			var dot = Dots[id];
			var point = StoredPoint( dot );
			float fade = style.y <= 0 ? 1f : SWMath.Limit( 1f - (Time.Now-style.x)/style.y, 0f, 1f );
			if ( _drawn[slot] == null ) _drawn[slot] = new SWHoloPoint();
			var draw = _drawn[slot];
			draw.Show( point, MathF.Abs( dot.w ), Colors[id].WithAlpha(fade) );
			if ( style.z > 0 && Dots.ContainsKey(id-1) )
			{
				var last = Dots[id-1];
				draw.Link.Draw( StoredPoint( last ), point, null, null, Colors[id].WithAlpha(fade), 0.24f );
			}
			else draw.Link.Clear();
			if ( style.w > 0 ) draw.Ground.Draw( Origin, point, null, null, Colors[id].WithAlpha(fade), 0.24f );
			else draw.Ground.Clear();
		}
	}
	void ClearDrawings()
	{
		for ( int i = 0; i < Limit; i++ ) if ( _drawn[i] != null ) { _drawn[i].Clear(); _drawn[i] = null; }
	}
	public void Clear()
	{
		ResetId++;
		Dots.Clear(); Colors.Clear(); Styles.Clear();
		LastPoint = 0;
		_sample = false;
		_visible = false;
	}
	public override float Evaluate( float dt )
	{
		RefreshFrame();
		var local = Pos.IsValid() ? SWVectorSource.Read( Pos ) : new Vector3( X, Y, Z );
		var point = Project( local, Relative );
		Send(_memory,Dots.Count);
		if ( EnabledInput == 0f || _clear ) { _visible = false; Shape = Vector3.Zero; Record(false); return 0f; }
		bool sample = _sample || !_visible || local != _coordinates;
		_coordinates = local;
		Point = point;
		_time -= dt;
		if ( sample || _time <= 0f )
		{
			_visible = true;
			_time = 0.1f;
			var c = RGB.IsValid() ? SWVectorSource.Read( RGB ) : _color;
			Ink = SWColor.Make( c.x, c.y, c.z, 255f );
			Shape = new Vector3( SWMath.Limit( Size, 0.1f, 32f ), LineBeam > 0f ? SWMath.Limit( FadeTime, 0.1f, 10f ) : 0f, GroundBeam );
		}
		Record( sample );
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
		if ( _seen != ResetId ) { _seen = ResetId; RemoveDot(); ClearDrawings(); }
		if ( KeepPoints ) { RemoveDot(); if ( Shape.x > 0 ) PaintPoints(); else ClearDrawings(); return; }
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
		if ( Shape.z > 0f ) _beam.Draw( Origin, Point, _empty, _points, Ink, 0.24f );
		else _beam.Clear();
	}
	protected override void OnDisabled() { RemoveDot(); ClearDrawings(); base.OnDisabled(); }

	public override float Read( float address )
	{
		var c = RGB.IsValid() ? SWVectorSource.Read( RGB ) : _color;
		var xyz = Pos.IsValid() ? SWVectorSource.Read( Pos ) : new Vector3( X, Y, Z );
		switch ( (int)MathF.Floor( address ) )
		{
			case 0: return 1;
			case 1: return xyz.x;
			case 2: return xyz.y;
			case 3: return xyz.z;
			case 4: return Relative ? 1 : 0;
			case 5: return c.x;
			case 6: return c.y;
			case 7: return c.z;
			case 8: return FadeTime;
			case 9: return LineBeam;
			case 10: return GroundBeam;
			case 11: return Size;
			case 12: return _clear ? 1 : 0;
			case 13: return EnabledInput;
		}
		return 0;
	}

	public override bool WriteCell( float address, float value )
	{
		switch ( (int)MathF.Floor( address ) )
		{
			case 0: _sample = true; break;
			case 1: X = value; break;
			case 2: Y = value; break;
			case 3: Z = value; break;
			case 4: if ( FrameMode >= 2 ) return false; _explicitLocal = true; _local = value; break;
			case 5: _color.x = value; break;
			case 6: _color.y = value; break;
			case 7: _color.z = value; break;
			case 8: FadeTime = value; break;
			case 9: LineBeam = value; break;
			case 10: GroundBeam = value; break;
			case 11: Size = value; break;
			case 12: _clear = value != 0; if ( _clear ) Clear(); break;
			case 13: EnabledInput = value; break;
			default: return false;
		}
		return true;
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Link( "Pos", SWLink.Vector ) ) Pos = p.Source as SWVectorSource;
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Z" ) ) Z = p.Value;
		if ( (FrameMode < 2 || p.Releasing) && p.Number( "Local" ) ) { _local = p.Value; _explicitLocal = !p.Releasing; }
		if ( p.Link( "Color", SWLink.Vector ) ) RGB = p.Source as SWVectorSource;
		if ( p.Number( "FadeTime" ) ) FadeTime = p.Value;
		if ( p.Number( "LineBeam" ) ) LineBeam = p.Value;
		if ( p.Number( "GroundBeam" ) ) GroundBeam = p.Value;
		if ( p.Number( "Size" ) ) Size = p.Value;
		if ( p.Number( "Clear" ) ) WriteCell( 12, p.Value );
		if ( p.Number( "Active" ) ) EnabledInput = p.Value;
		if ( p.Link( "Grid", SWLink.Grid ) ) { Grid = p.Source as SWHoloGrid; RefreshFrame(); }
		if ( p.Pulse( "Draw" ) ) _sample = true;
		p.Output( "Out", Out );
		p.Output( "Memory", _memory );
	}
}

[Icon( "memory" ), Title( "Wire FX Emitter" )]
public sealed class SWEffects : SWBurst
{
	public override string DeviceName => "FX Emitter";
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "semit", AllowPackages = true ), Title( "#tool.setting.effect" )] public string EffectDef { get; set; } = "entities/particles/sparks.semit";
	public float On { get; set; }
	public float Effect { get; set; }
	[Property, ClientEditable] public float Delay { get; set; } = 0.07f;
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
		_next = SWMath.Limit( Delay, 0.05f, 20f );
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

public sealed class SWHoloPoint
{
	public SWLine Link = new SWLine();
	public SWLine Ground = new SWLine();
	ModelRenderer _dot;
	public void Show( Vector3 point, float size, Color ink )
	{
		if ( !_dot.IsValid() )
		{
			var obj = new GameObject( true, "Wire point" );
			obj.NetworkMode = NetworkMode.Never;
			obj.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
			_dot = obj.AddComponent<ModelRenderer>();
			_dot.Model = Model.Load( "models/dev/box.vmdl" );
			_dot.MaterialOverride = Material.Load( "materials/dev/primary_white_emissive.vmat" );
		}
		_dot.WorldPosition = point;
		_dot.WorldScale = Vector3.One * size / 50f;
		_dot.Tint = ink;
	}
	public void Clear()
	{
		Link.Clear();
		Ground.Clear();
		if ( _dot.IsValid() ) _dot.GameObject.Destroy();
	}
}
