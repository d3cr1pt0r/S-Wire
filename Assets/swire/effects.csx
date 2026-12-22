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
	// Keep the saved setting name. Setup, Use and wire changes all edit the same mode.
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Use GPS coordinates" )] public bool StartGPS { get; set; }
	public bool WorldMode => StartGPS;
	public float UseGPS { get => StartGPS ? 1f : 0f; set => StartGPS = value != 0; }
	public override void Touch( float x, float y, bool down ) { if ( down && !Held ) StartGPS = !StartGPS; }
	public SWDevice Reference { get; set; }

	public Vector3 Project( Vector3 point )
	{
		if ( WorldMode ) return point;
		var obj = Resolve( Reference );
		return obj.IsValid() ? obj.WorldTransform.PointToWorld( point ) : WorldTransform.PointToWorld( point );
	}
	public override float Evaluate( float dt ) => WorldMode ? 1f : 0f;

	// A saved grid can have a manual mode different from the connected level.
	// On load, Bind can deliver zero before the source publishes its first sample.
	[Property, Hide] public float? LastGpsLevel { get; set; }
	bool _gpsBound;
	void ReceiveGPS( SWPorts p )
	{
		if ( p.Releasing )
		{
			_gpsBound = false;
			LastGpsLevel = null;
			StartGPS = false;
			return;
		}
		bool restoring = !_gpsBound && LastGpsLevel.HasValue;
		_gpsBound = true;
		if ( restoring && p.Value == 0 ) return;
		if ( LastGpsLevel == p.Value ) return;
		LastGpsLevel = p.Value;
		UseGPS = p.Value;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "UseGPS" ) ) ReceiveGPS( p );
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
	bool _refreshing;

	public void RefreshFrame()
	{
		if ( !Networking.IsHost || _refreshing ) return;
		var direct = LinkedObject;
		var grid = direct.IsValid() ? direct.GetComponentInParent<SWHoloGrid>() : Grid;
		bool linked = grid.IsValid() && grid.Active;
		int mode = linked ? (grid.WorldMode ? 3 : 2) : direct.IsValid() ? 1 : 0;
		var frame = linked ? (grid.WorldMode ? grid.GameObject : Resolve( grid.Reference )) : direct;
		if ( !frame.IsValid() ) frame = linked ? grid.GameObject : GameObject;
		Origin = frame.WorldPosition;
		Facing = frame.WorldRotation;
		FrameScale = frame.WorldScale;
		if ( FrameMode == mode ) return;
		var previous = mode >= 2 && FrameMode < 2 ? BeforePortEdit() : null;
		FrameMode = mode;
		if ( previous == null ) return;
		_local = false;
		_refreshing = true;
		try { InputsChanged( previous ); }
		finally { _refreshing = false; }
	}

	public Vector3 Project( Vector3 value, bool relative ) => FrameMode == 2 || relative ?
		Origin + Facing * (value * FrameScale) : value;

	protected override void OnHousingChanged( BoxCollider box )
	{
		if ( HousingRenderer.IsValid() ) HousingRenderer.RenderType = ModelRenderer.ShadowRenderType.Off;
	}

	public override string DeviceName => "Holo Emitter";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 0, 100 ), Title( "Max fade time (seconds)" )] public float MaxFadeTime { get; set; } = 5f;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Keep latest dot" )] public bool KeepLatestDot { get; set; }
	[Sync( SyncFlags.FromHost )] public bool Visible { get; set; } = true;
	public SWHoloGrid Grid { get; set; }
	public Vector3 Point => Project( _coordinates, _local );
	public float X { get => _coordinates.x; set => Move( new Vector3( value, Y, Z ) ); }
	public float Y { get => _coordinates.y; set => Move( new Vector3( X, value, Z ) ); }
	public float Z { get => _coordinates.z; set => Move( new Vector3( X, Y, value ) ); }
	public float Size { get; set; } = 1f;
	public float FadeTime { get; set; } = 1f;
	public float LineBeam { get; set; }
	public float GroundBeam { get; set; }
	public float EnabledInput { get; set; } = 1f;
	SWOutput _memory = new SWOutput();
	SWVectorSource _pos, _rgb;
	Vector3 _lastPos, _lastColor;
	Vector3 _coordinates;
	Vector3 _color = Vector3.One * 255f;
	bool _local, _clear;

	// Reference ports publish once on connection. Compare their actual samples
	// thereafter, so a stationary vector never overwrites later scalar/cell edits.
	void PollVectors()
	{
		if ( _rgb.IsValid() )
		{
			var rgb = SWVectorSource.Read( _rgb );
			if ( rgb != _lastColor ) _color = _lastColor = rgb;
		}
		if ( _pos.IsValid() )
		{
			var pos = SWVectorSource.Read( _pos );
			if ( pos != _lastPos ) Move( _lastPos = pos );
		}
	}

	void Move( Vector3 value )
	{
		if ( value == _coordinates ) return;
		_coordinates = value;
		Sample();
	}

	// Two vectors per draw. The RGB integer fits exactly in a float. Keep
	// event order even when a chip draws its entire shape in a single step.
	const int BatchLimit = 1024;
	public const int Limit = 2048;
	List<Vector4> _batch = new List<Vector4>();
	float _untilBatch;
	static int Channel( float value ) => (int)SWMath.Limit( value, 0, 255 );
	static float Quantize( float value ) => MathF.Floor( SWMath.Limit( value, 0, 100 ) * 100 ) / 100;
	void Sample()
	{
		if ( !Networking.IsHost || _clear ) return;
		if ( _batch.Count >= BatchLimit * 2 )
		{
			// A truncated curve must not connect across missing samples.
			var last = _batch[_batch.Count-2];
			last.w = (int)last.w & ~2;
			_batch[_batch.Count-2] = last;
			return;
		}
		int flags = (_local ? 1 : 0) + (LineBeam != 0 ? 2 : 0) + (GroundBeam != 0 ? 4 : 0);
		int rgb = Channel( _color.x ) * 65536 + Channel( _color.y ) * 256 + Channel( _color.z );
		_batch.Add( new Vector4( X, Y, Z, flags ) );
		_batch.Add( new Vector4( rgb, Quantize( Size ), Quantize( FadeTime ), 0 ) );
	}

	List<SWHoloPoint> _points = new List<SWHoloPoint>();
	public int Count { get; private set; }
	public SWHoloPoint SampleAt( int index ) => _points[index];
	SWHoloView _view = new SWHoloView();
	public bool HasProjection => _view.Active;

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Playback( Vector4[] batch, float interval )
	{
		_dirty = true;
		_wake = 0;
		if ( batch.Length == 0 )
		{
			_points.Clear();
			Count = 0;
			return;
		}
		int drop = _points.Count + batch.Length / 2 - Limit;
		if ( drop > 0 ) _points.RemoveRange( 0, drop );
		for ( int i = 0; i < batch.Length; i += 2 )
		{
			var a = batch[i];
			var b = batch[i+1];
			int flags = (int)a.w;
			int rgb = (int)b.x;
			_points.Add( new SWHoloPoint {
				Position = new Vector3( a.x, a.y, a.z ),
				Local = (flags & 1) != 0, Line = (flags & 2) != 0, Ground = (flags & 4) != 0,
				Ink = SWColor.Make( rgb >> 16, (rgb >> 8) & 255, rgb & 255, 255 ),
				Size = b.y, Fade = b.z, Start = Time.Now + interval * (i+2) / batch.Length
			} );
		}
	}

	bool _dirty;
	float _wake;
	bool _lastPin;
	float _lastCutoff;
	void Advance()
	{
		float now = Time.Now;
		// Static projections need no scan or upload until a point starts,
		// expires, or the user changes the lifetime policy.
		if ( now < _wake && _lastPin == KeepLatestDot && _lastCutoff == MaxFadeTime ) return;
		_lastPin = KeepLatestDot;
		_lastCutoff = MaxFadeTime;
		int ready = 0;
		while ( ready < _points.Count && _points[ready].Start <= now ) ready++;
		_wake = ready < _points.Count ? _points[ready].Start : float.MaxValue;
		int kept = 0;
		float cutoff = SWMath.Limit( MaxFadeTime, 0, 100 );
		for ( int i = 0; i < ready; i++ )
		{
			var p = _points[i];
			float age = now - p.Start;
			bool pin = KeepLatestDot && i == ready-1;
			if ( !pin && (p.Fade > 0 && age >= p.Fade || cutoff > 0 && age >= cutoff) )
			{
				if ( kept > 0 ) _points[kept-1].Line = false;
				continue;
			}
			float alpha = pin || p.Fade == 0 ? 1 : 1 - age / p.Fade;
			if ( alpha != p.Alpha ) _dirty = true;
			p.Alpha = alpha;
			if ( !pin && p.Fade > 0 ) _wake = now;
			else if ( !pin && cutoff > 0 ) _wake = MathF.Min( _wake, p.Start + cutoff );
			_points[kept++] = p;
		}
		if ( kept < ready ) _points.RemoveRange( kept, ready-kept );
		if ( Count != kept || ready != kept ) _dirty = true;
		Count = kept;
	}

	public void Clear()
	{
		_batch.Clear();
		Playback( new Vector4[0], 0 );
	}

	public override float Evaluate( float dt )
	{
		RefreshFrame();
		PollVectors();
		Visible = EnabledInput != 0 && !_clear;
		float interval = SWLimits.Get( "emitter_ms" ) / 1000f;
		_untilBatch = MathF.Min( interval, _untilBatch ) - dt;
		if ( _untilBatch <= 0.00001f )
		{
			_untilBatch = interval;
			if ( _batch.Count > 0 )
			{
				Playback( _batch.ToArray(), interval );
				_batch.Clear();
			}
		}
		Advance();
		Send( _memory, Count );
		return Visible ? 1f : 0f;
	}

	Vector3 _drawOrigin, _drawScale;
	Rotation _drawFacing;
	int _drawMode, _drawCount;
	protected override void OnUpdate()
	{
		base.OnUpdate();
		Advance();
		int count = Visible ? Count : 0;
		if ( count == _drawCount && (count == 0 || !_dirty && _drawMode == FrameMode &&
			_drawOrigin == Origin && _drawFacing == Facing && _drawScale == FrameScale) ) return;
		_view.Draw( this, _points, count );
		_drawOrigin = Origin;
		_drawFacing = Facing;
		_drawScale = FrameScale;
		_drawMode = FrameMode;
		_drawCount = count;
		_dirty = false;
	}
	protected override void OnDisabled()
	{
		_view.Clear();
		_drawCount = 0;
		_points.Clear();
		_batch.Clear();
		Count = 0;
		base.OnDisabled();
	}

	public override float Read( float address )
	{
		switch ( (int)MathF.Floor( address ) )
		{
			case 0: return 1;
			case 1: return X;
			case 2: return Y;
			case 3: return Z;
			case 4: return _local ? 1 : 0;
			case 5: return _color.x;
			case 6: return _color.y;
			case 7: return _color.z;
			case 8: return FadeTime;
			case 9: return LineBeam != 0 ? 1 : 0;
			case 10: return GroundBeam != 0 ? 1 : 0;
			case 11: return Size;
			case 12: return _clear ? 1 : 0;
			case 13: return EnabledInput != 0 ? 1 : 0;
		}
		return 0;
	}

	public override bool WriteCell( float address, float value )
	{
		if ( !Networking.IsHost || !float.IsFinite( value ) ) return false;
		switch ( (int)MathF.Floor( address ) )
		{
			case 0: Sample(); break;
			case 1: _coordinates.x = value; break;
			case 2: _coordinates.y = value; break;
			case 3: _coordinates.z = value; break;
			case 4: _local = value != 0; break;
			case 5: _color.x = value; break;
			case 6: _color.y = value; break;
			case 7: _color.z = value; break;
			case 8: FadeTime = value; break;
			case 9: LineBeam = value; break;
			case 10: GroundBeam = value; break;
			case 11: Size = value; break;
			case 12:
				if ( !_clear && value != 0 ) Clear();
				_clear = value != 0;
				break;
			case 13: EnabledInput = value; break;
			default: return false;
		}
		return true;
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Link( "Pos", SWLink.Vector ) )
		{
			_pos = p.Source as SWVectorSource;
			Move( _lastPos = SWVectorSource.Read( _pos ) );
		}
		if ( p.Number( "X" ) && p.Changed ) X = p.Value;
		if ( p.Number( "Y" ) && p.Changed ) Y = p.Value;
		if ( p.Number( "Z" ) && p.Changed ) Z = p.Value;
		if ( (FrameMode < 2 || p.Releasing) && p.Number( "Local" ) && p.Changed ) _local = p.Value != 0;
		if ( p.Link( "Color", SWLink.Vector ) )
		{
			_rgb = p.Source as SWVectorSource;
			_color = _lastColor = SWVectorSource.Read( _rgb );
		}
		if ( p.Number( "FadeTime" ) && p.Changed ) FadeTime = p.Value;
		if ( p.Number( "LineBeam" ) && p.Changed ) LineBeam = p.Value;
		if ( p.Number( "GroundBeam" ) && p.Changed ) GroundBeam = p.Value;
		if ( p.Number( "Size" ) && p.Changed ) Size = p.Value;
		if ( p.Number( "Clear" ) && p.Changed ) WriteCell( 12, p.Value );
		if ( p.Number( "Active" ) && p.Changed ) EnabledInput = p.Value;
		if ( p.Link( "Grid", SWLink.Grid ) ) { Grid = p.Source as SWHoloGrid; RefreshFrame(); }
		if ( p.Pulse( "Draw" ) ) Sample();
		p.Output( "Out", Out );
		p.Output( "Memory", _memory );
	}
}

public sealed class SWHoloPoint
{
	public Vector3 Position;
	public Color Ink;
	public float Fade, Size, Start, Alpha;
	public bool Line, Ground, Local;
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
