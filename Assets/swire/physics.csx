[Icon( "open_with" ), Title( "Wire Vector Thruster" )]
public sealed class SWVectorThruster : SWDevice
{
	[RequireComponent] public Rigidbody Body { get; set; }
	public SWVectorSource Direction { get; set; }
	public SWDevice Entity { get; set; }
	[Property, ClientEditable] public bool LocalAxes { get; set; } = true;
	[Property, ClientEditable] public float Force { get; set; } = 8000f;
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Mul { get; set; }
	public override string DeviceName => "Thruster";

	protected override void Step( float dt )
	{
		if ( Mul == 0f ) return;
		var body = Entity == null ? Body : ControlledBody( Entity );
		if ( !body.IsValid() || body.IsProxy ) return;
		var axis = Direction == null ? new Vector3( X, Y, Z ) : SWVectorSource.Read( Direction );
		if ( axis.Length < 0.0001f || !float.IsFinite( axis.Length ) ) return;
		if ( LocalAxes ) axis = WorldRotation * axis;
		float strength = SWMath.Limit( SWMath.Clean( Force * Mul ), -100000f, 100000f );
		body.ApplyForce( axis.Normal * strength );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Direction", SWLink.Vector ) ) Direction = p.Source as SWVectorSource;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
		if ( p.Number( "X" ) ) X = p.Value;
		if ( p.Number( "Y" ) ) Y = p.Value;
		if ( p.Number( "Z" ) ) Z = p.Value;
		if ( p.Number( "Mul" ) ) Mul = p.Value;
	}
}

[Icon( "scale" ), Title( "Wire Weight" )]
public sealed class SWWeight : SWNumber
{
	[RequireComponent] public Rigidbody Body { get; set; }
	[Property, ClientEditable] public float DefaultMass { get; set; } = 4f;
	public float Mass { get; set; }
	public SWDevice Entity { get; set; }
	public override string DeviceName => "Weight";
	Rigidbody _modified;
	float _original;
	float _applied;

	void Restore()
	{
		if ( _modified.IsValid() && !_modified.IsProxy && _modified.MassOverride == _applied )
			_modified.MassOverride = _original;
		_modified = null;
	}

	protected override void ReleaseOutputs() { Restore(); base.ReleaseOutputs(); }

	public override float Evaluate( float dt )
	{
		var body = Entity == null ? Body : ControlledBody( Entity );
		if ( body != _modified ) Restore();
		if ( !body.IsValid() || body.IsProxy ) return 0f;
		if ( _modified == null )
		{
			_modified = body;
			_original = body.MassOverride;
		}
		_applied = SWMath.Limit( SWMath.Clean( Mass > 0f ? Mass : DefaultMass ), 0.1f, 10000f );
		if ( body.MassOverride != _applied ) body.MassOverride = _applied;
		return body.Mass;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Mass" ) ) Mass = p.Value;
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

[Icon( "water" ), Title( "Wire Water Sensor" )]
public sealed class SWWater : SWNumber
{
	public override string DeviceName => "Water";
	public override float Evaluate( float dt ) => WaterBody.Find( Scene, WorldPosition ) == null ? 0f : 1f;
}

[Icon( "ac_unit" ), Title( "Wire Freezer" )]
public sealed class SWFreezer : SWDevice
{
	[RequireComponent] public Rigidbody Body { get; set; }
	public SWDevice Entity { get; set; }
	Rigidbody _frozen;
	bool _on;
	public override string DeviceName => "Freezer";
	protected override void ReleaseOutputs() { Freeze( 0f ); }
	protected override void Step( float dt ) { if ( _on ) Freeze( 1f ); }

	public void Freeze( float value )
	{
		_on = value > 0f;
		var body = !_on ? null : Entity == null ? Body : ControlledBody( Entity );
		if ( _frozen.IsValid() && body != _frozen )
		{
			if ( !_frozen.IsProxy ) _frozen.MotionEnabled = true;
			_frozen = null;
		}
		if ( !body.IsValid() || body.IsProxy || !body.MotionEnabled ) return;
		body.MotionEnabled = false;
		_frozen = body;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Freeze" ) ) Freeze( p.Value );
		if ( p.Link( "Entity", SWLink.Entity ) ) Entity = p.Source as SWDevice;
	}
}

// A named, owner-local four-channel bus. Discovery is rate-limited per receiver.
// Only the host reads values, and no global scene or component references survive.
[Icon( "settings_input_antenna" ), Title( "Wire Radio" )]
public sealed class SWRadio : SWDevice
{
	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable] public bool Transmit { get; set; }
	public float InA { get; set; }
	public float InB { get; set; }
	public float InC { get; set; }
	public float InD { get; set; }
	public SWOutput A { get; set; } = new SWOutput();
	public SWOutput B { get; set; } = new SWOutput();
	public SWOutput C { get; set; } = new SWOutput();
	public SWOutput D { get; set; } = new SWOutput();
	public override string DeviceName => Transmit ? "Transmitter" : "Receiver";
	SWRadio _source;
	float _searchIn;

	bool Compatible( SWRadio radio )
	{
		if ( radio == null || !radio.Active || !radio.Transmit || Channel != radio.Channel ) return false;
		var a = GetComponentInParent<Ownable>();
		var b = radio.GetComponentInParent<Ownable>();
		if ( a == null || b == null ) return a == null && b == null;
		return a.Owner != null && a.Owner == b.Owner;
	}

	protected override void Step( float dt )
	{
		if ( Transmit )
		{
			if ( _source != null ) ReleaseOutputs();
			return;
		}
		_searchIn -= dt;
		if ( !Compatible( _source ) )
		{
			if ( _source != null ) ReleaseOutputs();
			if ( _searchIn <= 0f )
			{
				_searchIn = 0.5f;
				foreach ( var candidate in Scene.GetAllComponents<SWRadio>() )
				{
					if ( !Compatible( candidate ) ) continue;
					_source = candidate;
					break;
				}
			}
		}
		if ( _source == null ) return;
		Send( A, _source.InA ); Send( B, _source.InB );
		Send( C, _source.InC ); Send( D, _source.InD );
	}

	protected override void ReleaseOutputs()
	{
		_source = null;
		Send( A, 0f ); Send( B, 0f ); Send( C, 0f ); Send( D, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "InA" ) ) InA = p.Value;
		if ( p.Number( "InB" ) ) InB = p.Value;
		if ( p.Number( "InC" ) ) InC = p.Value;
		if ( p.Number( "InD" ) ) InD = p.Value;
		p.Output( "A", A );
		p.Output( "B", B );
		p.Output( "C", C );
		p.Output( "D", D );
	}
}
