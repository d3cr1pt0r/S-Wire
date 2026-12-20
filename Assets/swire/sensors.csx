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

	public override Vector3 PositionAt( int slot ) => _positions.Count > 0 ? _positions[_index] : Vector3.Zero;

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
		var p = PositionAt( 1 );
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
		p.Reference( "Recall Vector", SWLink.Vector, 1 );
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
		p.Reference( "Angles", SWLink.Angle );
		p.Output( "Pitch", X );
		p.Output( "Yaw", Y );
		p.Output( "Roll", Z );
	}
}

[Icon( "speed" ), Title( "Wire Speedometer" )]
public sealed class SWSpeedometer : SWVectorSource
{
	[RequireComponent] public Rigidbody Body { get; set; }
	[Property, ClientEditable] public bool LocalAxes { get; set; }
	[Property, ClientEditable] public bool Angular { get; set; }
	public SWOutput Speed { get; set; } = new SWOutput();
	public SWOutput MPH { get; set; } = new SWOutput();
	public SWOutput KPH { get; set; } = new SWOutput();
	public override string DeviceName => "Speed";
	public override Vector3 Calculate( float dt )
	{
		float speed = Body.Velocity.Length;
		Send( Speed, speed );
		Send( MPH, speed * 3600f / 63360f );
		Send( KPH, speed * 0.09144f );
		var v = Angular ? Body.AngularVelocity : Body.Velocity;
		return LocalAxes ? WorldRotation.Inverse * v : v;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Speed, 0f );
		Send( MPH, 0f );
		Send( KPH, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Velocity" );
		p.Output( "Out", Speed );
		p.Output( "MPH", MPH );
		p.Output( "KPH", KPH );
	}
}

[Icon( "radar" ), Title( "Wire Beacon Sensor" )]
public sealed class SWBeacon : SWVectorSource
{
	public SWVectorSource Target { get; set; }
	[Property, ClientEditable] public bool LocalAxes { get; set; }
	[Property, ClientEditable] public bool NormalizeDirection { get; set; }
	[Property, ClientEditable] public bool NormalizeVelocity { get; set; }
	SWOutput[] _axes = new SWOutput[9];
	static readonly string[] AxisNames = "World_X World_Y World_Z Direction_X Direction_Y Direction_Z Velocity_X Velocity_Y Velocity_Z".Split( ' ' );
	void Axes( int index, Vector3 v )
	{
		Send( _axes[index], v.x );
		Send( _axes[index+1], v.y );
		Send( _axes[index+2], v.z );
	}
	public SWOutput Bearing { get; set; } = new SWOutput();
	public SWOutput Elevation { get; set; } = new SWOutput();
	public SWOutput Arrived { get; set; } = new SWOutput();
	public override string DeviceName => "Beacon";
	[Property, ClientEditable] public float MaxRange { get; set; }
	SWOutput _found = new SWOutput();
	SWLocator _nearest;
	float _scan;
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
		if ( _origin != Target || !Target.IsValid() || !Target.Active || (Target is SWWaypoint && (!_goal.IsValid() || !_goal.Active)) ) Restart();
		var point = WorldPosition;
		bool valid = false;
		GameObject tracked = null;
		if ( Target.IsValid() && Target.Active )
		{
			if ( Target is SWFinder || Target is SWChannelSource && ((SWChannelSource)Target).Device is SWFinder )
			{
				tracked = Resolve( Target );
				valid = tracked.IsValid();
				if ( valid ) point = tracked.WorldPosition;
			}
			else
			{
				bool marker = Target is SWMarker || Target is SWMarkerList;
				tracked = marker ? Resolve( Target ) : Target.GameObject;
				valid = tracked.IsValid();
				if ( valid ) point = marker ? tracked.WorldPosition : Target.Sample;
			}
		}
		if ( !Target.IsValid() )
		{
			_scan -= dt;
			if ( _scan <= 0 )
			{
				_scan = 0.2f;
				_nearest = null;
				float best = MaxRange > 0 ? MaxRange : float.MaxValue;
				foreach ( var item in Scene.GetAllComponents<SWLocator>() )
				{
					float distance = (item.WorldPosition - WorldPosition).Length;
					if ( item.Active && distance <= best ) { _nearest = item; best = distance; }
				}
			}
			if ( _nearest.IsValid() && _nearest.Active ) { tracked = _nearest.GameObject; point = tracked.WorldPosition; valid = true; }
		}
		Send(_found,valid ? 1f : 0f);
		var offset = point - WorldPosition;
		if ( _goal.IsValid() && _goal.Active && Target.IsValid() && Target.Active )
		{
			offset = _goal.WorldPosition - WorldPosition;
			bool reached = offset.Length < MathF.Max( _goal.Radius, 0f );
			if ( reached && !_inside )
			{
				Arrived.Emit( this );
				if ( _goal.Next.IsValid() && _goal.Next.Active )
				{
					_goal = _goal.Next;
					offset = _goal.WorldPosition - WorldPosition;
					reached = offset.Length < MathF.Max( _goal.Radius, 0f );
				}
			}
			_inside = reached;
		}
		if ( _goal.IsValid() && _goal.Active ) tracked = _goal.GameObject;
		var body = tracked.IsValid() ? tracked.GetComponentInParent<Rigidbody>() : null;
		var velocity = body.IsValid() ? body.Velocity : Vector3.Zero;
		Axes( 0, valid ? WorldPosition + offset : Vector3.Zero );
		Axes( 3, NormalizeDirection ? offset.Normal : offset );
		Axes( 6, NormalizeVelocity ? velocity.Normal : velocity );
		var local = WorldRotation.Inverse * offset;
		float deg = 180f / MathF.PI;
		Send( Bearing, MathF.Atan2( local.y, local.x ) * deg );
		Send( Elevation, MathF.Atan2( local.z, MathF.Sqrt( local.x * local.x + local.y * local.y ) ) * deg );
		return LocalAxes ? local : offset;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		foreach ( var axis in _axes ) Send( axis, 0f );
		Send( Bearing, 0f );
		Send( Elevation, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Offset" );
		p.Output("Found",_found);
		if ( p.Link( "Target", SWLink.Vector ) ) Target = p.Source as SWVectorSource;
		p.Output( "Distance", Magnitude );
		if ( p.Registering )
		{
			for ( int i = 0; i < _axes.Length; i++ )
			{
				_axes[i] = new SWOutput();
				p.Output( AxisNames[i], _axes[i] );
			}
		}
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
	[Property, ClientEditable] public bool IgnoreWorld { get; set; }
	[Property, ClientEditable] public bool TraceWater { get; set; }
	public SWDevice Ignore { get; set; }
	public SWDevice IgnoreList { get; set; }
	public SWVectorSource AimTarget { get; set; }
	public float SkewX { get; set; }
	public float SkewY { get; set; }
	public override GameObject Marked => HitObject;
	Vector3 _normal;
	Vector3 _velocity;
	Vector3 _angles;
	public override Vector3 PositionAt( int slot ) => slot == 1 ? _normal : slot == 2 ? _velocity : _angles;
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
		var axis = AimTarget.IsValid() ? Read( AimTarget ) - WorldPosition : Read( Direction );
		if ( axis.Length < 0.001f ) axis = WorldRotation.Up + WorldRotation.Forward * SkewX + WorldRotation.Right * SkewY;
		var end = WorldPosition + axis.Normal * max;
		var ray = Scene.Trace.FromTo( WorldPosition, end ).IgnoreGameObjectHierarchy( GameObject );
		if ( IgnoreWorld ) ray = ray.IgnoreStatic();
		var ignored = Resolve( Ignore );
		if ( ignored.IsValid() ) ray = ray.IgnoreGameObjectHierarchy( ignored );
		var ignoredItems = IgnoreList.IsValid() && IgnoreList.Active ? IgnoreList.Entities : null;
		if ( ignoredItems != null )
			foreach ( var obj in ignoredItems )
				if ( obj.IsValid() ) ray = ray.IgnoreGameObjectHierarchy( obj );
		var trace = ray.WithoutTags( "water" ).Run();
		if ( TraceWater )
		{
			var water = ray.WithTag( "water" ).HitTriggers().Run();
			if ( water.Hit && (!trace.Hit || water.Distance < trace.Distance) ) trace = water;
		}
		AimHit( trace.EndPosition );
		HitObject = trace.Hit ? trace.GameObject : null;
		_normal = trace.Hit ? trace.Normal : Vector3.Zero;
		var body = HitObject.IsValid() ? HitObject.GetComponentInParent<Rigidbody>() : null;
		_velocity = body.IsValid() ? body.Velocity : Vector3.Zero;
		_angles = Vector3.Zero;
		if ( HitObject.IsValid() )
		{
			var angles = HitObject.WorldRotation.Angles();
			_angles = new Vector3( angles.pitch, angles.yaw, angles.roll );
		}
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
		p.Reference( "Entity", SWLink.Entity );
		p.Reference( "Normal", SWLink.Vector, 1 );
		p.Reference( "Velocity", SWLink.Vector, 2 );
		p.Reference( "Angles", SWLink.Angle, 3 );
		if ( p.Link( "Ignore", SWLink.Entity ) ) Ignore = p.Source as SWDevice;
		if ( p.Link( "IgnoreList", SWLink.EntityList ) ) IgnoreList = p.Source as SWDevice;
		if ( p.Link( "Target", SWLink.Vector ) ) AimTarget = p.Source as SWVectorSource;
		if ( p.Number( "X" ) ) SkewX = p.Value;
		if ( p.Number( "Y" ) ) SkewY = p.Value;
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
	List<GameObject> _route = new List<GameObject>();
	public override List<GameObject> Entities
	{
		get
		{
			_route.Clear();
			var current = this;
			while ( current.IsValid() && current.Active && !_route.Contains( current.GameObject ) && _route.Count < 128 )
			{
				_route.Add( current.GameObject );
				current = current.Next;
			}
			return _route;
		}
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Waypoints", SWLink.EntityList );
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
	GameObject _lastIn;
	GameObject _lastOut;
	float _filter;
	float _owner;
	public override List<GameObject> Entities => _members;
	public override GameObject EntityAt( int slot ) => slot == 1 ? _lastIn : _lastOut;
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
	void Include( GameObject obj, bool same )
	{
		if ( !obj.IsValid() || obj == GameObject.Root || (same && !SharesOwner( obj )) || !_hits.Add( obj ) ) return;
		_members.Add( obj );
		if ( !_inside.Contains( obj ) ) { _lastIn = obj; Entered.Emit( this ); }
	}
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
		var filter = Wired( "Filter" ) ? (SWTriggerFilter)Math.Clamp( (int)_filter, 0, 2 ) : Filter;
		bool same = Wired( "OwnerOnly" ) ? _owner > 0f : SameOwner;
		var bounds = new BBox( center - half, center + half );
		if ( filter != SWTriggerFilter.NonPlayers )
			foreach ( var player in Scene.GetAllComponents<Player>() )
				if ( bounds.Contains( player.WorldPosition ) ) Include( player.GameObject, same );
		foreach ( var go in Scene.FindInPhysics( bounds ) )
		{
			if ( !go.IsValid() ) continue;
			var player = go.GetComponentInParent<Player>();
			if ( player.IsValid() )
			{
				if ( filter != SWTriggerFilter.NonPlayers ) Include( player.GameObject, same );
			}
			else if ( filter != SWTriggerFilter.Players ) Include( go.Root, same );
		}
		foreach ( var old in _inside ) if ( !_hits.Contains( old ) ) { _lastOut = old; Exited.Emit( this ); }
		var previous = _inside;
		_inside = _hits;
		_hits = previous;
		return _inside.Count;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_lastIn = null;
		_lastOut = null;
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
		if ( p.Number( "Filter" ) ) _filter = p.Value;
		if ( p.Number( "OwnerOnly" ) ) _owner = p.Value;
		p.Output( "EntCount", Out );
		p.Reference( "Entities", SWLink.EntityList );
		p.Reference( "EnteredEntity", SWLink.Entity, 1 );
		p.Reference( "ExitedEntity", SWLink.Entity, 2 );
		p.Output( "Entered", Entered );
		p.Output( "Exited", Exited );
	}
}
