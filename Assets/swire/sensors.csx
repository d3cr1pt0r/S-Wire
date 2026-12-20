[Icon( "gps_fixed" ), Title( "Wire GPS" )]
public sealed class SWGps : SWVectorSource
{
	public SWOutput RecallX { get; set; } = new SWOutput();
	public SWOutput RecallY { get; set; } = new SWOutput();
	public SWOutput RecallZ { get; set; } = new SWOutput();
	public SWOutput CurrentMemory { get; set; } = new SWOutput();
	List<Vector3> _positions = new List<Vector3>();
	int _index;
	public override string DeviceName => "GPS";

	public void Store()
	{
		if ( _positions.Count >= 256 ) return;
		_positions.Add( WorldPosition );
		_index = _positions.Count - 1;
	}

	public void Next()
	{
		if ( _positions.Count > 0 ) _index = (_index + 1) % _positions.Count;
	}

	public void RemovePosition()
	{
		if ( _positions.Count == 0 ) return;
		_positions.RemoveAt( _index );
		if ( _index > 0 && _index == _positions.Count ) _index--;
	}

	public override Vector3 Calculate( float dt )
	{
		var p = _positions.Count > 0 ? _positions[_index] : Vector3.Zero;
		Send( RecallX, p.x );
		Send( RecallY, p.y );
		Send( RecallZ, p.z );
		Send( CurrentMemory, _positions.Count > 0 ? _index + 1 : 0 );
		return WorldPosition;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( RecallX, 0f );
		Send( RecallY, 0f );
		Send( RecallZ, 0f );
		Send( CurrentMemory, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Position" );
		p.Output( "RecallX", RecallX );
		p.Output( "RecallY", RecallY );
		p.Output( "RecallZ", RecallZ );
		p.Output( "CurrentMemory", CurrentMemory );
		if ( p.Pulse( "Store" ) ) Store();
		if ( p.Pulse( "Next" ) ) Next();
		if ( p.Pulse( "RemovePosition" ) ) RemovePosition();
	}
}

[Icon( "explore" ), Title( "Wire Gyroscope" )]
public sealed class SWGyroscope : SWVectorSource
{
	[Property, ClientEditable] public bool Signed { get; set; } = true;
	public override string DeviceName => "Gyroscope";
	float Degrees( float value )
	{
		float v = SWMath.Wrap( value, 360f );
		return Signed || v >= 0f ? v : v + 360f;
	}
	public override Vector3 Calculate( float dt )
	{
		var a = WorldRotation.Angles();
		return new Vector3( Degrees( a.pitch ), Degrees( a.yaw ), Degrees( a.roll ) );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Angles" );
	}
}

[Icon( "speed" ), Title( "Wire Speedometer" )]
public sealed class SWSpeedometer : SWVectorSource
{
	[RequireComponent] public Rigidbody Body { get; set; }
	[Property, ClientEditable] public bool LocalAxes { get; set; }
	[Property, ClientEditable] public bool Angular { get; set; }
	public SWOutput MPH { get; set; } = new SWOutput();
	public SWOutput KPH { get; set; } = new SWOutput();
	public override string DeviceName => "Speed";
	public override Vector3 Calculate( float dt )
	{
		float speed = Body.Velocity.Length;
		Send( MPH, speed * 3600f / 63360f );
		Send( KPH, speed * 0.09144f );
		var v = Angular ? Body.AngularVelocity : Body.Velocity;
		return LocalAxes ? WorldRotation.Inverse * v : v;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( MPH, 0f );
		Send( KPH, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Velocity" );
		p.Output( "MPH", MPH );
		p.Output( "KPH", KPH );
	}
}

[Icon( "radar" ), Title( "Wire Beacon Sensor" )]
public sealed class SWBeacon : SWVectorSource
{
	public SWVectorSource Target { get; set; }
	[Property, ClientEditable] public bool LocalAxes { get; set; }
	public SWOutput Bearing { get; set; } = new SWOutput();
	public SWOutput Elevation { get; set; } = new SWOutput();
	public SWOutput Arrived { get; set; } = new SWOutput();
	public override string DeviceName => "Beacon";
	SWVectorSource _origin;
	SWWaypoint _goal;
	bool _inside;
	public void Restart()
	{
		_origin = Target;
		_goal = Target as SWWaypoint;
		_inside = false;
	}

	public override Vector3 Calculate( float dt )
	{
		if ( _origin != Target || Target == null || !Target.Active || (_goal != null && !_goal.Active) ) Restart();
		var offset = Target == null || !Target.Active ? Vector3.Zero : Target.Sample - WorldPosition;
		if ( _goal != null && _goal.Active && Target != null && Target.Active )
		{
			offset = _goal.WorldPosition - WorldPosition;
			bool reached = offset.Length < MathF.Max( _goal.Radius, 0f );
			if ( reached && !_inside )
			{
				Arrived.Emit( this );
				if ( _goal.Next != null && _goal.Next.Active )
				{
					_goal = _goal.Next;
					offset = _goal.WorldPosition - WorldPosition;
					reached = offset.Length < MathF.Max( _goal.Radius, 0f );
				}
			}
			_inside = reached;
		}
		var local = WorldRotation.Inverse * offset;
		float deg = 180f / MathF.PI;
		Send( Bearing, MathF.Atan2( local.y, local.x ) * deg );
		Send( Elevation, MathF.Atan2( local.z, MathF.Sqrt( local.x * local.x + local.y * local.y ) ) * deg );
		return LocalAxes ? local : offset;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Bearing, 0f );
		Send( Elevation, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Offset" );
		if ( p.Link( "Target", SWLink.Vector ) ) Target = p.Source as SWVectorSource;
		p.Output( "Bearing", Bearing );
		p.Output( "Elevation", Elevation );
		p.Output( "Arrived", Arrived );
		if ( p.Pulse( "Restart" ) ) Restart();
	}
}

[Icon( "straighten" ), Title( "Wire Ranger" )]
public sealed class SWRanger : SWVectorSource
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;

	[Property, ClientEditable] public float Distance { get; set; } = 1024f;
	[Property, ClientEditable] public bool ZeroOnMiss { get; set; }
	public SWVectorSource Direction { get; set; }
	public float Range { get; set; }
	public SWOutput Hit { get; set; } = new SWOutput();
	public SWOutput Dist { get; set; } = new SWOutput();
	public SWOutput NormalX { get; set; } = new SWOutput();
	public SWOutput NormalY { get; set; } = new SWOutput();
	public SWOutput NormalZ { get; set; } = new SWOutput();
	public override string DeviceName => "Ranger";
	public GameObject HitObject { get; private set; }

	public override Vector3 Calculate( float dt )
	{
		float max = SWMath.Limit( Range > 0f ? Range : Distance, 0f, 32768f );
		var axis = Read( Direction );
		if ( axis.Length < 0.001f ) axis = WorldRotation.Up;
		var end = WorldPosition + axis.Normal * max;
		var trace = Scene.Trace.FromTo( WorldPosition, end ).IgnoreGameObjectHierarchy( GameObject ).Run();
		AimHit( trace.EndPosition );
		HitObject = trace.Hit ? trace.GameObject : null;
		Send( Hit, trace.Hit ? 1f : 0f );
		Send( Dist, trace.Hit ? trace.Distance : (ZeroOnMiss ? 0f : max) );
		Send( NormalX, trace.Hit ? trace.Normal.x : 0f );
		Send( NormalY, trace.Hit ? trace.Normal.y : 0f );
		Send( NormalZ, trace.Hit ? trace.Normal.z : 0f );
		return trace.Hit ? trace.EndPosition : (ZeroOnMiss ? Vector3.Zero : end);
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		HitObject = null;
		Send( Hit, 0f );
		Send( Dist, 0f );
		Send( NormalX, 0f );
		Send( NormalY, 0f );
		Send( NormalZ, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Hit position" );
		if ( p.Link( "Direction", SWLink.Vector ) ) Direction = p.Source as SWVectorSource;
		if ( p.Number( "Range" ) ) Range = p.Value;
		p.Output( "Hit", Hit );
		p.Output( "Dist", Dist );
		p.Output( "NormalX", NormalX );
		p.Output( "NormalY", NormalY );
		p.Output( "NormalZ", NormalZ );
	}
}

public enum SWProbe { Position, Velocity, AngularVelocity, Angles, Forward, Right, Up, Scale }

[Icon( "search" ), Title( "Wire Entity Probe" )]
public sealed class SWEntityProbe : SWVectorSource
{
	public SWDevice Marker { get; set; }
	public SWRanger Ranger { get; set; }
	[Property, ClientEditable] public SWProbe Operation { get; set; }
	public SWOutput Mass { get; set; } = new SWOutput();
	public SWOutput Valid { get; set; } = new SWOutput();
	public SWOutput Frozen { get; set; } = new SWOutput();
	public override string DeviceName => "Probe";

	public override Vector3 Calculate( float dt )
	{
		var obj = Ranger == null || !Ranger.Active ? null : Ranger.HitObject;
		if ( Marker.IsValid() ) obj = Resolve( Marker );
		if ( obj == null || obj.IsDestroyed )
		{
			Send( Mass, 0f ); Send( Valid, 0f ); Send( Frozen, 0f );
			return Vector3.Zero;
		}
		var body = obj.GetComponentInParent<Rigidbody>();
		Send( Valid, 1f );
		Send( Mass, body == null ? 0f : body.Mass );
		Send( Frozen, body == null || !body.MotionEnabled ? 1f : 0f );
		switch ( Operation )
		{
			case SWProbe.Velocity: return body == null ? Vector3.Zero : body.Velocity;
			case SWProbe.AngularVelocity: return body == null ? Vector3.Zero : body.AngularVelocity;
			case SWProbe.Angles:
				var a = obj.WorldRotation.Angles();
				return new Vector3( a.pitch, a.yaw, a.roll );
			case SWProbe.Forward: return obj.WorldRotation.Forward;
			case SWProbe.Right: return obj.WorldRotation.Right;
			case SWProbe.Up: return obj.WorldRotation.Up;
			case SWProbe.Scale: return obj.WorldScale;
		}
		return obj.WorldPosition;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Mass, 0f ); Send( Valid, 0f ); Send( Frozen, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Vector" );
		if ( p.Link( "Ranger", SWLink.Ranger ) ) Ranger = p.Source as SWRanger;
		if ( p.Link( "Entity", SWLink.Entity ) ) Marker = p.Source as SWDevice;
		p.Output( "Mass", Mass );
		p.Output( "Valid", Valid );
		p.Output( "Frozen", Frozen );
	}
}

[Icon( "location_on" ), Title( "Wire Locator" )]
public class SWLocator : SWVectorSource
{
	[RequireComponent] public Rigidbody Body { get; set; }
	public SWOutput VX { get; set; } = new SWOutput();
	public SWOutput VY { get; set; } = new SWOutput();
	public SWOutput VZ { get; set; } = new SWOutput();
	public override string DeviceName => "Locator";
	public override Vector3 Calculate( float dt )
	{
		var v = Body.Velocity;
		Send( VX, v.x ); Send( VY, v.y ); Send( VZ, v.z );
		return WorldPosition;
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( VX, 0f ); Send( VY, 0f ); Send( VZ, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Position" );
		p.Output( "VX", VX );
		p.Output( "VY", VY );
		p.Output( "VZ", VZ );
	}
}

[Icon( "flag" ), Title( "Wire Waypoint" )]
public sealed class SWWaypoint : SWLocator
{
	public SWWaypoint Next { get; set; }
	[Property, ClientEditable] public float Radius { get; set; } = 32f;
	public override string DeviceName => "Waypoint";

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Next", SWLink.Waypoint ) ) Next = p.Source as SWWaypoint;
	}
}

public enum SWTriggerFilter { All, Players, NonPlayers }

[Icon( "select_all" ), Title( "Wire Trigger" )]
public sealed class SWTrigger : SWNumber
{
	[Property, ClientEditable] public SWTriggerFilter Filter { get; set; }
	[Property, ClientEditable] public bool SameOwner { get; set; }
	public float Index { get; set; } = 1f;
	List<GameObject> _members = new List<GameObject>();
	public override GameObject Marked => Index >= 1f && Index < _members.Count + 1 ? _members[(int)Index - 1] : null;
	[Property, ClientEditable] public Vector3 Dimensions { get; set; } = new Vector3( 64, 64, 64 );
	[Property, ClientEditable] public Vector3 LocalOffset { get; set; } = new Vector3( 0, 0, 32 );
	public SWVectorSource Size { get; set; }
	public SWVectorSource Offset { get; set; }
	public SWOutput Entered { get; set; } = new SWOutput();
	public SWOutput Exited { get; set; } = new SWOutput();
	HashSet<GameObject> _inside = new HashSet<GameObject>();
	HashSet<GameObject> _hits = new HashSet<GameObject>();
	float _next;
	public override string DeviceName => "Trigger";
	float Extent( float n ) => SWMath.Limit( MathF.Abs( SWMath.Clean( n ) ) * 0.5f, 0.1f, 500f );
	public override float Evaluate( float dt )
	{
		_next -= dt;
		if ( _next > 0f ) return _inside.Count;
		_next = 0.1f;
		var size = Size != null && Size.Active ? Size.Sample : Dimensions;
		var half = new Vector3( Extent( size.x ), Extent( size.y ), Extent( size.z ) );
		var offset = Offset != null && Offset.Active ? Offset.Sample : LocalOffset;
		var center = WorldPosition + WorldRotation * offset;
		_hits.Clear();
		_members.Clear();
		foreach ( var go in Scene.FindInPhysics( new BBox( center - half, center + half ) ) )
		{
			if ( go == null || go.Root == GameObject.Root || _hits.Contains( go.Root ) ) continue;
			if ( SameOwner && !SharesOwner( go.Root ) ) continue;
			if ( Filter != SWTriggerFilter.All )
			{
				bool player = go.GetComponentInParent<Player>() != null;
				if ( player != (Filter == SWTriggerFilter.Players) ) continue;
			}
			_hits.Add( go.Root );
			_members.Add( go.Root );
			if ( !_inside.Contains( go.Root ) ) Entered.Emit( this );
		}
		foreach ( var old in _inside ) if ( !_hits.Contains( old ) ) Exited.Emit( this );
		var previous = _inside;
		_inside = _hits;
		_hits = previous;
		return _inside.Count;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_inside.Clear();
		_hits.Clear();
		_members.Clear();
		_next = 0f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Size", SWLink.Vector ) ) Size = p.Source as SWVectorSource;
		if ( p.Number( "Index" ) ) Index = p.Value;
		p.Reference( "Entity", SWLink.Entity );
		if ( p.Link( "Offset", SWLink.Vector ) ) Offset = p.Source as SWVectorSource;
		p.Output( "Entered", Entered );
		p.Output( "Exited", Exited );
	}
}
