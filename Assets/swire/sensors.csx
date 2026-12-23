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
		if ( _positions.Count > 1 ) _index++;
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
		p.Reference( "Vector", SWLink.Vector );
		p.Reference( "Recall Vector", SWLink.Vector, 1 );
		p.Output( "Recall X", RecallX );
		p.Output( "Recall Y", RecallY );
		p.Output( "Recall Z", RecallZ );
		p.Output( "Current Memory", CurrentMemory );
		if ( p.Pulse( "Store/Save Pos" ) ) Store();
		if ( p.Pulse( "Next" ) ) Next();
		if ( p.Pulse( "Remove Save Position" ) ) RemovePosition();
	}
}

[Icon( "explore" ), Title( "Wire Gyroscope" )]
public sealed class SWGyroscope : SWVectorSource
{
	[Property, ClientEditable] public bool Signed { get; set; }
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
		p.Reference( "Angle", SWLink.Angle );
		p.Output( "Pitch", X );
		p.Output( "Yaw", Y );
		p.Output( "Roll", Z );
	}
}

[Icon( "speed" ), Title( "Wire Speedometer" )]
public sealed class SWSpeedometer : SWVectorSource
{
	[RequireComponent] public Rigidbody Body { get; set; }
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	bool _localAxes;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Split into local X, Y, Z" )] public bool LocalAxes
	{
		get => _localAxes;
		set
		{
			if ( _localAxes == value ) return;
			var old = BeforePortEdit();
			_localAxes = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	bool _angular;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Angular velocity" )] public bool Angular
	{
		get => _angular;
		set
		{
			if ( _angular == value ) return;
			var old = BeforePortEdit();
			_angular = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	protected override int Layout => (LocalAxes ? 1 : 0) + (Angular ? 2 : 0);
	public SWOutput Speed { get; set; } = new SWOutput();
	public SWOutput MPH { get; set; } = new SWOutput();
	public SWOutput KPH { get; set; } = new SWOutput();
	public SWOutput AngularPitch { get; set; } = new SWOutput();
	public SWOutput AngularYaw { get; set; } = new SWOutput();
	public SWOutput AngularRoll { get; set; } = new SWOutput();
	public override string DeviceName => "Speed";
	void SendAngular( Vector3 local )
	{
		Send( AngularPitch, local.y );
		Send( AngularYaw, local.z );
		Send( AngularRoll, local.x );
	}
	public override Vector3 Calculate( float dt )
	{
		float speed = Body.Velocity.Length;
		Send( Speed, speed );
		// Original Wiremod uses three quarters of an inch per velocity unit.
		Send( MPH, speed * 3600f / 63360f * 0.75f );
		Send( KPH, speed * 0.09144f * 0.75f );
		SendAngular( Angular ? WorldRotation.Inverse * Body.AngularVelocity * (180f / MathF.PI) : Vector3.Zero );
		if ( !LocalAxes ) return Body.Velocity;
		var v = WorldRotation.Inverse * Body.Velocity;
		return new Vector3( -v.y, v.x, v.z );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Speed, 0f );
		Send( MPH, 0f );
		Send( KPH, 0f );
		SendAngular( Vector3.Zero );
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( LocalAxes )
		{
			p.Output( "X", X );
			p.Output( "Y", Y );
			p.Output( "Z", Z );
		}
		else
		{
			p.Output( "Out", Speed );
			p.Output( "MPH", MPH );
			p.Output( "KPH", KPH );
		}
		if ( Angular )
		{
			p.Output( "AngVel_P", AngularPitch );
			p.Output( "AngVel_Y", AngularYaw );
			p.Output( "AngVel_R", AngularRoll );
		}
		p.Reference( "Velocity", SWLink.Vector );
		p.Output( "Magnitude", Magnitude );
	}
}

[Icon( "radar" ), Title( "Wire Beacon Sensor" )]
public sealed class SWBeacon : SWVectorSource
{
	// Direct links and numeric Target wires select a provider, even at signal zero.
	public static SWDevice Provider( GameObject obj )
	{
		if ( !obj.IsValid() ) return null;
		var device = obj.GetComponentInParent<SWDevice>();
		return device is SWLocator || device is SWWaypoint || device is SWFinder || device is SWPod || device is SWLaserReceiver ? device : null;
	}

	SWDevice _wiredTarget;
	bool _pointerPosition;
	public SWDevice Target
	{
		get => _wiredTarget.IsValid() ? _wiredTarget : Provider( LinkedObject );
		set
		{
			_wiredTarget = value;
			_pointerPosition = value is SWLaserReceiver && SWCable.At( this, "Target" )?.Output == "Pos";
			ResetSample();
		}
	}

	// Only the active provider crosses the network. The inspecting player's tool owns the line.
	[Sync( SyncFlags.FromHost )] public GameObject ActiveBeacon { get; private set; }

	public void LinkBeacon( SWDevice provider )
	{
		DirectLinks = provider.IsValid() ? new List<GameObject> { provider.GameObject } : null;
		if ( !_wiredTarget.IsValid() ) ResetSample();
	}

	// Store the requested switches separately from the effective fallback.
	int _groups = 1;
	public int Measurements => _groups == 0 ? 1 : _groups;
	protected override int Layout => Measurements;
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();

	void SelectGroup( int bit, bool enabled )
	{
		int next = enabled ? _groups | bit : _groups & ~bit;
		if ( _groups == next ) return;
		var previous = BeforePortEdit();
		_groups = next;
		if ( previous != null && previous != Pins() ) OutputsChanged( previous );
	}
	protected override void OutputsChanged( SWPorts previous )
	{
		base.OutputsChanged( previous );
		// SWVectorSource publishes the sample for Offset even when XYZ is hidden.
		if ( OutputRelative && !previous.Outputs.Any( p => p.Name == "X" ) )
		{
			Send( X, 0 );
			Send( Y, 0 );
			Send( Z, 0 );
		}
		foreach ( var pin in previous.Outputs )
			if ( pin.Port != null && SWPorts.Find( this, pin.Name, true ) == null ) Send( pin.Port, 0 );
	}

	public static bool ValidSettings( string settings )
	{
		try
		{
			foreach ( var pair in Json.ParseToJsonObject( settings ) )
			{
				if ( pair.Value == null ) return false;
				switch ( pair.Key )
				{
					case "Caption": pair.Value.GetValue<string>(); break;
					case "Housing": if ( pair.Value.GetValue<int>() != 0 ) return false; break;
					case "MaxRange": if ( !float.IsFinite( pair.Value.GetValue<float>() ) ) return false; break;
					case "OutputDistance": case "OutputRelative": case "OutputAngles":
					case "OutputWorld": case "OutputDirection": case "OutputVelocity":
					case "NormalizeDirection": case "NormalizeVelocity": case "AutoFind": case "LocalAxes":
						pair.Value.GetValue<bool>(); break;
					default: return false;
				}
			}
			return true;
		}
		catch ( Exception ) { return false; }
	}

	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Distance" )] public bool OutputDistance
	{
		get => (_groups & 1) != 0;
		set => SelectGroup( 1, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Relative XYZ" )] public bool OutputRelative
	{
		get => (_groups & 2) != 0;
		set => SelectGroup( 2, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Bearing and elevation" )] public bool OutputAngles
	{
		get => (_groups & 4) != 0;
		set => SelectGroup( 4, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "World XYZ" )] public bool OutputWorld
	{
		get => (_groups & 8) != 0;
		set => SelectGroup( 8, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Direction" )] public bool OutputDirection
	{
		get => (_groups & 16) != 0;
		set => SelectGroup( 16, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool NormalizeDirection { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Target velocity" )] public bool OutputVelocity
	{
		get => (_groups & 32) != 0;
		set => SelectGroup( 32, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool NormalizeVelocity { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Local axes for XYZ and Offset" )] public bool LocalAxes { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Find nearest locator when unlinked" )] public bool AutoFind { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Search range (0 for unlimited)" )] public float MaxRange { get; set; }

	SWOutput _distance = new SWOutput();
	SWOutput[] _axes = new SWOutput[] {
		new SWOutput(), new SWOutput(), new SWOutput(),
		new SWOutput(), new SWOutput(), new SWOutput(),
		new SWOutput(), new SWOutput(), new SWOutput() };
	static readonly string[] AxisNames = "World_X World_Y World_Z Direction_X Direction_Y Direction_Z Velocity_X Velocity_Y Velocity_Z".Split( ' ' );
	void Axes( int index, Vector3 v )
	{
		Send( _axes[index], v.x );
		Send( _axes[index+1], v.y );
		Send( _axes[index+2], v.z );
	}
	public SWOutput Bearing { get; set; } = new SWOutput();
	public SWOutput Elevation { get; set; } = new SWOutput();
	public override string DeviceName => "Beacon";
	SWOutput _found = new SWOutput();
	SWLocator _nearest;
	float _scan;
	float _waypointDelay;
	bool _ended;

	void ResetSample()
	{
		_waypointDelay = 0;
		_ended = false;
		ActiveBeacon = null;
	}

	protected override void Step( float dt )
	{
		if ( Target is SWWaypoint )
		{
			_waypointDelay -= dt;
			if ( _waypointDelay > 0 ) return;
			_waypointDelay = .04f;
		}
		else if ( _ended && !AutoFind && !Target.IsValid() ) return;
		base.Step( dt );
	}

	SWLocator Nearest( float dt )
	{
		_scan -= dt;
		if ( _scan <= 0 )
		{
			_scan = 0.2f;
			_nearest = null;
			float best = MaxRange > 0 ? MaxRange : float.MaxValue;
			foreach ( var item in Scene.GetAllComponents<SWLocator>() )
			{
				if ( !item.Active ) continue;
				float distance = (item.WorldPosition - WorldPosition).Length;
				if ( distance <= best ) { _nearest = item; best = distance; }
			}
		}
		return _nearest;
	}

	public override Vector3 Calculate( float dt )
	{
		var source = Target;
		var provider = source;
		if ( AutoFind && !source.IsValid() ) provider = Nearest( dt );
		else _scan = 0;
		var channel = provider as SWChannelSource;
		var owner = channel.IsValid() ? channel.Device : provider;
		bool valid = provider.IsValid() && provider.Active && owner.IsValid() && owner.Active;
		ActiveBeacon = valid ? owner.GameObject : null;
		Vector3 point = Vector3.Zero;
		GameObject moving = null;
		if ( valid )
		{
			moving = owner.GameObject;
			if ( owner is SWFinder || provider is SWMarker || provider is SWMarkerList )
			{
				moving = Resolve( provider );
				valid = moving.IsValid();
				if ( valid ) point = moving.WorldPosition;
				else if ( owner is SWFinder ) { point = WorldPosition; moving = GameObject; }
			}
			else if ( owner is SWPod pod && (!channel.IsValid() || channel.Slot == 1) )
			{
				point = pod.PositionAt( 1 );
				if ( OutputVelocity )
				{
					var chair = pod.Chair;
					if ( chair.IsValid() ) moving = chair.GameObject;
				}
			}
			else if ( provider is SWLaserReceiver && !_pointerPosition )
			{
				// Wiremod's receiver beacon is a stationary world origin. Pos is a separate vector.
				moving = null;
			}
			else if ( provider is SWWaypoint waypoint )
			{
				// Wiremod samples the old position, then asks the new provider for velocity.
				point = waypoint.WorldPosition;
				if ( (point - WorldPosition).Length < waypoint.Range )
				{
					var next = waypoint.Next;
					moving = next.IsValid() ? next.GameObject : null;
					ActiveBeacon = moving;
					_ended = !moving.IsValid();
					if ( _wiredTarget.IsValid() ) _wiredTarget = next;
					else if ( _ended ) DirectLinks = null;
					else DirectLinks[0] = moving;
				}
			}
			else if ( provider is SWLocator ) point = provider.WorldPosition;
			else if ( provider is SWVectorSource vector ) point = vector.Sample;
			else { valid = false; moving = null; }
		}
		Send( _found, valid && ActiveBeacon.IsValid() ? 1f : 0f );
		var offset = valid ? point - WorldPosition : Vector3.Zero;
		if ( (Measurements & 1) != 0 ) Send( _distance, offset.Length );
		if ( OutputWorld ) Axes( 0, point );
		if ( OutputDirection ) Axes( 3, NormalizeDirection ? offset.Normal : offset );
		if ( OutputVelocity )
		{
			var body = moving.IsValid() ? moving.GetComponentInParent<Rigidbody>() : null;
			var velocity = body.IsValid() ? body.Velocity : Vector3.Zero;
			Axes( 6, NormalizeVelocity ? velocity.Normal : velocity );
		}
		var local = WorldRotation.Inverse * offset;
		if ( OutputAngles )
		{
			float deg = 180f / MathF.PI;
			Send( Bearing, -MathF.Atan2( local.y, local.x ) * deg );
			Send( Elevation, MathF.Atan2( local.z, MathF.Sqrt( local.x * local.x + local.y * local.y ) ) * deg );
		}
		return LocalAxes ? new Vector3( -local.y, local.x, local.z ) : offset;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		ActiveBeacon = null;
		foreach ( var axis in _axes ) Send( axis, 0f );
		Send( _distance, 0f );
		Send( _found, 0f );
		Send( Bearing, 0f );
		Send( Elevation, 0f );
	}

	string Triple( int i ) => _axes[i].Value.ToString( "F3" ) + ", " + _axes[i+1].Value.ToString( "F3" ) + ", " + _axes[i+2].Value.ToString( "F3" );
	public string MeasurementsText()
	{
		var lines = new List<string>();
		if ( (Measurements & 1) != 0 ) lines.Add( "Distance = " + _distance.Value.ToString( "F3" ) );
		if ( OutputRelative ) lines.Add( "Offset = " + X.Value.ToString( "F3" ) + ", " + Y.Value.ToString( "F3" ) + ", " + Z.Value.ToString( "F3" ) );
		if ( OutputAngles ) lines.Add( "Bearing, Elevation = " + Bearing.Value.ToString( "F3" ) + ", " + Elevation.Value.ToString( "F3" ) );
		if ( OutputWorld ) lines.Add( "World = " + Triple( 0 ) );
		if ( OutputDirection ) lines.Add( "Direction = " + Triple( 3 ) );
		if ( OutputVelocity ) lines.Add( "Velocity = " + Triple( 6 ) );
		return string.Join( "\n", lines );
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Link( "Target", SWLink.Vector, true ) ) Target = p.Source as SWDevice;
		if ( p.Registering )
		{
			if ( (Measurements & 1) != 0 ) p.Output( "Distance", _distance );
			if ( OutputRelative )
			{
				p.Output( "X", X );
				p.Output( "Y", Y );
				p.Output( "Z", Z );
			}
			if ( OutputAngles )
			{
				p.Output( "Bearing", Bearing );
				p.Output( "Elevation", Elevation );
			}
			for ( int i = 0; i < _axes.Length; i++ )
				if ( (Measurements & (8 << (i / 3))) != 0 ) p.Output( AxisNames[i], _axes[i] );
			p.Output( "Magnitude", Magnitude );
			p.Reference( "Offset" );
			p.Output( "Found", _found );
		}
	}
}

[Icon( "straighten" ), Title( "Wire Ranger" )]
public sealed class SWRanger : SWVectorSource
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;

	[Property, ClientEditable] public float Distance { get; set; } = 1500f;
	[Property, ClientEditable] public bool ZeroOnMiss { get; set; } = true;
	public int SelectValue { get; set; } = 1;
	public SWOutput ValueOut { get; set; } = new SWOutput();
	public SWOutput ValueCount { get; set; } = new SWOutput();
	void SampleOutputs( GameObject obj )
	{
		var device = obj.IsValid() ? SWDevice.AtHit( obj ) : null;
		float selected = 0f;
		int count = 0;
		if ( device.IsValid() && device.Active && device != this )
			foreach ( var output in device.Pins().Outputs )
				if ( !output.Reference && output.Port != null && ++count == SelectValue )
					selected = output.Port.Value;
		Send( ValueOut, selected );
		Send( ValueCount, SelectValue > count ? 0f : count );
	}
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
	[Property, ClientEditable, Title( "High resolution" )] public bool HighResolution { get; set; }
	float _remaining;
	protected override void Step( float dt )
	{
		if ( _remaining > 0 ) _remaining -= dt;
		// Do not retain an invalid hit for the rest of the sampling interval.
		if ( !HighResolution && _remaining > 0.00001f && (Hit.Value == 0 || HitObject.IsValid()) ) return;
		_remaining = HighResolution ? 0 : Math.Clamp( _remaining + 0.04f, 0, 0.04f );
		base.Step( dt );
	}
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	int _measurements = 1;
	protected override int Layout => _measurements;
	void SetMeasurement( int flag, bool enabled )
	{
		int next = enabled ? _measurements | flag : _measurements & ~flag;
		if ( next == _measurements ) return;
		var old = BeforePortEdit();
		_measurements = next;
		if ( old != null ) OutputsChanged( old );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Distance" )] public bool OutputDistance
	{
		get => (_measurements & 1) != 0;
		set => SetMeasurement( 1, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Position" )] public bool OutputPosition
	{
		get => (_measurements & 2) != 0;
		set => SetMeasurement( 2, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Velocity" )] public bool OutputMotion
	{
		get => (_measurements & 4) != 0;
		set => SetMeasurement( 4, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Angle" )] public bool OutputAngle
	{
		get => (_measurements & 8) != 0;
		set => SetMeasurement( 8, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Colour" )] public bool OutputColour
	{
		get => (_measurements & 16) != 0;
		set => SetMeasurement( 16, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Value" )] public bool OutputValue
	{
		get => (_measurements & 32) != 0;
		set => SetMeasurement( 32, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Steam ID" )] public bool OutputSteamId
	{
		get => (_measurements & 64) != 0;
		set => SetMeasurement( 64, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Unique ID" )] public bool OutputUniqueId
	{
		get => (_measurements & 128) != 0;
		set => SetMeasurement( 128, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Entity and ID" )] public bool OutputIds
	{
		get => (_measurements & 256) != 0;
		set => SetMeasurement( 256, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Hit normal" )] public bool OutputNormal
	{
		get => (_measurements & 512) != 0;
		set => SetMeasurement( 512, value );
	}
	public void RestoreMeasurement( string port )
	{
		if ( port == "Dist" ) OutputDistance = true;
		else if ( port == "Pos" || port.StartsWith( "Pos " ) ) OutputPosition = true;
		else if ( port == "Vel" || port.StartsWith( "Vel " ) ) OutputMotion = true;
		else if ( port == "Ang" || port.StartsWith( "Ang " ) ) OutputAngle = true;
		else if ( port.StartsWith( "Col " ) ) OutputColour = true;
		else if ( port == "Val" || port == "ValSize" ) OutputValue = true;
		else if ( port == "SteamID" ) OutputSteamId = true;
		else if ( port == "UniqueID" ) OutputUniqueId = true;
		else if ( port == "EntID" || port == "Entity" ) OutputIds = true;
		else if ( port.StartsWith( "HitNormal" ) ) OutputNormal = true;
	}
	Vector3 _colour;
	public string HitSteamId { get; private set; } = "";
	static readonly string[] DetailNames = { "Vel X", "Vel Y", "Vel Z", "Ang Pitch", "Ang Yaw", "Ang Roll", "Col R", "Col G", "Col B", "Col A", "EntID", "UniqueID" };
	SWOutput[] _details = new SWOutput[12];
	public override Vector3 PositionAt( int slot ) => slot == 1 ? _normal : slot == 2 ? _velocity : slot == 4 ? _colour : _angles;

	void ReportDetails()
	{
		if ( OutputMotion )
		{
			Send( _details[0], _velocity.x );
			Send( _details[1], _velocity.y );
			Send( _details[2], _velocity.z );
		}
		if ( OutputAngle )
		{
			Send( _details[3], _angles.x );
			Send( _details[4], _angles.y );
			Send( _details[5], _angles.z );
		}
		if ( OutputColour )
		{
			var model = HitObject.IsValid() ? HitObject.GetComponentInChildren<ModelRenderer>() : null;
			var c = model.IsValid() ? model.Tint : Color.White;
			_colour = new Vector3( c.r, c.g, c.b ) * 255f;
			Send( _details[6], _colour.x );
			Send( _details[7], _colour.y );
			Send( _details[8], _colour.z );
			Send( _details[9], c.a * 255f );
		}
		if ( OutputIds || OutputSteamId || OutputUniqueId )
		{
			var player = HitObject.IsValid() ? HitObject.GetComponentInParent<Player>() : null;
			var owner = player.IsValid() ? player.Network.Owner : null;
			HitSteamId = owner == null ? "" : owner.SteamId.ToString();
			Send( _details[10], EntityNumber( player.IsValid() ? player.GameObject : HitObject ) );
			Send( _details[11], owner == null ? 0 : 1 + (owner.Id.GetHashCode() & 0x00ffffff) );
		}
	}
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
		float max = SWMath.Limit( Wired( "Length" ) ? Range : Distance, 0f, 65536f );
		var target = Read( AimTarget );
		var axis = target != Vector3.Zero ? target - WorldPosition : Read( Direction );
		if ( axis.Length < 0.001f ) axis = WorldRotation.Up + WorldRotation.Right * SkewX + WorldRotation.Forward * SkewY;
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
		SetTrace( HitObject, trace.EndPosition, _normal, trace.Distance );
		SampleOutputs( HitObject );
		var body = HitObject.IsValid() ? HitObject.GetComponentInParent<Rigidbody>() : null;
		_velocity = body.IsValid() ? body.Velocity : Vector3.Zero;
		_angles = Vector3.Zero;
		if ( HitObject.IsValid() )
		{
			var angles = HitObject.WorldRotation.Angles();
			_angles = new Vector3( angles.pitch, angles.yaw, angles.roll );
		}
		ReportDetails();
		Send( Hit, trace.Hit ? 1f : 0f );
		Send( Dist, trace.Hit ? trace.Distance : (ZeroOnMiss ? 0f : max) );
		Send( NormalX, trace.Hit ? trace.Normal.x : 0f );
		Send( NormalY, trace.Hit ? trace.Normal.y : 0f );
		Send( NormalZ, trace.Hit ? trace.Normal.z : 0f );
		return trace.Hit ? trace.EndPosition : Vector3.Zero;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		HitObject = null;
		_normal = _velocity = _angles = _colour = Vector3.Zero;
		HitSteamId = "";
		foreach ( var output in _details ) Send( output, 0f );
		SetTrace( null, Vector3.Zero, Vector3.Zero, 0f );
		SampleOutputs( null );
		Send( Hit, 0f );
		Send( Dist, 0f );
		Send( NormalX, 0f );
		Send( NormalY, 0f );
		Send( NormalZ, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Number( "X" ) ) SkewX = p.Value;
		if ( p.Number( "Y" ) ) SkewY = p.Value;
		if ( p.Number( "SelectValue" ) ) SelectValue = (int)p.Value;
		if ( p.Number( "Length" ) ) Range = p.Value;
		if ( p.Link( "Target", SWLink.Vector ) ) AimTarget = p.Source as SWVectorSource;
		if ( p.Link( "Ignore", SWLink.EntityList ) ) IgnoreList = p.Source as SWDevice;
		if ( p.Link( "Ignore Entity", SWLink.Entity ) ) Ignore = p.Source as SWDevice;
		if ( p.Link( "Direction", SWLink.Vector ) ) Direction = p.Source as SWVectorSource;
		if ( !p.Registering ) return;
		if ( OutputDistance ) p.Output( "Dist", Dist );
		if ( OutputPosition )
		{
			p.Reference( "Pos", SWLink.Vector );
			p.Output( "Pos X", X );
			p.Output( "Pos Y", Y );
			p.Output( "Pos Z", Z );
		}
		if ( OutputMotion )
		{
			p.Reference( "Vel", SWLink.Vector, 2 );
			Detail( p, 0, 3 );
		}
		if ( OutputAngle )
		{
			p.Reference( "Ang", SWLink.Angle, 3 );
			Detail( p, 3, 6 );
		}
		if ( OutputColour )
		{
			p.Reference( "Col RGB", SWLink.Vector, 4 );
			Detail( p, 6, 10 );
		}
		if ( OutputValue )
		{
			p.Output( "Val", ValueOut );
			p.Output( "ValSize", ValueCount );
		}
		if ( OutputSteamId ) p.Reference( "SteamID", SWLink.Text, 5 );
		if ( OutputUniqueId ) Detail( p, 11, 12 );
		if ( OutputIds )
		{
			Detail( p, 10, 11 );
			p.Reference( "Entity", SWLink.Entity );
		}
		if ( OutputNormal )
		{
			p.Reference( "HitNormal", SWLink.Vector, 1 );
			p.Output( "HitNormal X", NormalX );
			p.Output( "HitNormal Y", NormalY );
			p.Output( "HitNormal Z", NormalZ );
		}
		p.Reference( "RangerData", SWLink.Ranger );
		p.Output( "Hit", Hit );
	}
	void Detail( SWPorts p, int start, int end )
	{
		for ( int i = start; i < end; i++ )
		{
			if ( _details[i] == null ) _details[i] = new SWOutput();
			p.Output( DetailNames[i], _details[i] );
		}
	}
}

public enum SWProbe { Position, Velocity, AngularVelocity, Angles, Forward, Right, Up, Scale }

[Icon( "search" ), Title( "Wire Entity Probe" )]
public sealed class SWEntityProbe : SWVectorSource
{
	public SWDevice Marker { get; set; }
	public SWDevice Ranger { get; set; }
	[Property, ClientEditable] public SWProbe Operation { get; set; }
	public SWOutput Mass { get; set; } = new SWOutput();
	public SWOutput Valid { get; set; } = new SWOutput();
	public SWOutput Frozen { get; set; } = new SWOutput();
	public override string DeviceName => "Probe";

	public override Vector3 Calculate( float dt )
	{
		var obj = Ranger == null || !Ranger.Active ? null : Ranger.TraceEntity;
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
		if ( p.Link( "Ranger", SWLink.Ranger ) ) Ranger = p.Source as SWDevice;
		if ( p.Link( "Entity", SWLink.Entity ) ) Marker = p.Source as SWDevice;
		p.Output( "Mass", Mass );
		p.Output( "Valid", Valid );
		p.Output( "Frozen", Frozen );
	}
}

[Icon( "location_on" ), Title( "Wire Locator" )]
public sealed class SWLocator : SWVectorSource
{
	public override string DeviceName => "Locator";
	[RequireComponent] public Rigidbody Body { get; set; }
	public SWOutput VX { get; set; } = new SWOutput();
	public SWOutput VY { get; set; } = new SWOutput();
	public SWOutput VZ { get; set; } = new SWOutput();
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
public sealed class SWWaypoint : SWDevice
{
	[Property, ClientEditable, Range( 1, 2000 )] public float Range { get; set; } = 150f;
	public override string DeviceName => "Waypoint";
	[Sync( SyncFlags.FromHost )] public GameObject Destination { get; private set; }
	public SWWaypoint Next => Destination.IsValid() ? Destination.GetComponent<SWWaypoint>() : null;

	// Every member shares one ordered array. Rebuild only the affected group
	// when an edge is cut, including incoming links at branches and cycles.
	List<SWWaypoint> _group;
	public SW2Value Waypoints { get; private set; }
	void PublishGroup( List<SWWaypoint> group )
	{
		var array = SW2Value.Zero( "r" );
		foreach ( var point in group )
		{
			array.Items.Keys.Add( array.Items.Keys.Count.ToString() );
			array.Items.Values.Add( SW2Value.Entity( point.GameObject ) );
			point._group = group;
			point.Waypoints = array;
		}
	}

	protected override void OnEnabled()
	{
		base.OnEnabled();
		PublishGroup( new List<SWWaypoint> { this } );
	}

	void Join( SWWaypoint next )
	{
		if ( !next.IsValid() || next._group == _group ) return;
		_group.AddRange( next._group );
		PublishGroup( _group );
	}

	void Rebuild( bool removing )
	{
		var previous = _group;
		foreach ( var point in previous )
		{
			if ( !point.IsValid() || removing && point == this ) continue;
			if ( removing && point.Destination == GameObject ) point.Destination = null;
			point.PublishGroup( new List<SWWaypoint> { point } );
		}
		foreach ( var point in previous )
			if ( point.IsValid() && (!removing || point != this) ) point.Join( point.Next );
	}

	public void SetNext( SWWaypoint next )
	{
		if ( !Networking.IsHost || next.IsValid() && (next.Scene != Scene || !next.Active) ) return;
		if ( Next == next ) return;
		bool replacing = Next.IsValid();
		Destination = next.IsValid() ? next.GameObject : null;
		if ( replacing ) Rebuild( false );
		else Join( next );
	}

	protected override void OnDisabled()
	{
		if ( Networking.IsHost && _group != null )
		{
			Destination = null;
			Rebuild( true );
		}
		base.OnDisabled();
	}

	protected override void DefinePorts( SWPorts p )
	{
		p.Reference( "Waypoints", SWLink.Array, 1 );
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
	[Property, ClientEditable] public Vector3 LocalOffset { get; set; }
	public SWVectorSource Size { get; set; }
	public SWVectorSource Offset { get; set; }
	public SWOutput Entered { get; set; } = new SWOutput();
	public SWOutput Exited { get; set; } = new SWOutput();
	HashSet<GameObject> _inside = new HashSet<GameObject>();
	HashSet<GameObject> _hits = new HashSet<GameObject>();
	float _next;
	public override string DeviceName => "Trigger";

	// Sandbox assigns the placer through Ownable. The network object is host-owned.
	public bool CanPreview( Connection viewer ) => viewer != null && viewer == SpawnOwner();
	public Vector3 ZoneSize { get; private set; }
	public Vector3 ZoneOffset { get; private set; }
	public SWTriggerFilter ZoneFilter { get; private set; }
	public bool ZoneOwnerOnly { get; private set; }

	static float Extent( float n ) => SWMath.Limit( MathF.Abs( SWMath.Clean( n ) ) * 0.5f, 0.1f, 500f );
	public static BBox BoundsAt( Transform tx, Vector3 size, Vector3 offset )
	{
		var half = new Vector3( Extent( size.x ), Extent( size.y ), Extent( size.z ) );
		var center = tx.Position + tx.Rotation * offset;
		return new BBox( center - half, center + half );
	}
	public BBox ZoneBounds => BoundsAt( WorldTransform, ZoneSize, ZoneOffset );

	// A debugger watch and the placement tool can both request this box.
	double _previewFrame = -1;
	float _nextPreview;
	bool _sampled;
	public void DrawZone()
	{
		if ( !Active || !CanPreview( Connection.Local ) || _previewFrame == RealTime.NowDouble ) return;
		_previewFrame = RealTime.NowDouble;
		if ( !Networking.IsHost && Time.Now >= _nextPreview )
		{
			_nextPreview = Time.Now + 0.1f;
			// Static settings are already available on the client. Only the host evaluates cables.
			if ( SWCable.At( this, "Size" ).IsValid() || SWCable.At( this, "Offset" ).IsValid() ||
				SWCable.At( this, "Filter" ).IsValid() || SWCable.At( this, "Owneronly" ).IsValid() )
				RequestZone();
			else SetZone( Dimensions, LocalOffset, Filter, SameOwner );
		}
		if ( _sampled ) SWZonePreview.Draw( Scene, WorldPosition, ZoneBounds, SignalDisplayName, ZoneFilter, ZoneOwnerOnly, Reading );
	}

	[Rpc.Host]
	public void RequestZone()
	{
		if ( !Active || !CanPreview( Rpc.Caller ) || !_sampled || Time.Now < _nextPreview ) return;
		_nextPreview = Time.Now + 0.08f;
		using ( Rpc.FilterInclude( Rpc.Caller ) )
			ReceiveZone( ZoneSize, ZoneOffset, ZoneFilter, ZoneOwnerOnly );
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void ReceiveZone( Vector3 size, Vector3 offset, SWTriggerFilter filter, bool same )
	{
		if ( CanPreview( Connection.Local ) ) SetZone( size, offset, filter, same );
	}

	void SetZone( Vector3 size, Vector3 offset, SWTriggerFilter filter, bool same )
	{
		ZoneSize = size;
		ZoneOffset = offset;
		ZoneFilter = filter;
		ZoneOwnerOnly = same;
		_sampled = true;
	}

	void Include( GameObject obj, bool same )
	{
		if ( !obj.IsValid() || obj == GameObject.Root || _hits.Contains( obj ) ) return;
		if ( same )
		{
			var player = obj.GetComponent<Player>();
			if ( player.IsValid() ? player.Network.Owner != SpawnOwner() : !SharesOwner( obj ) ) return;
		}
		_hits.Add( obj );
		_members.Add( obj );
		if ( !_inside.Contains( obj ) ) { _lastIn = obj; Entered.Emit( this ); }
	}
	public override float Evaluate( float dt )
	{
		_next -= dt;
		if ( _next > 0f ) return _inside.Count;
		_next = 0.1f;
		var size = Size != null && Size.Active ? Size.Sample : Dimensions;
		var offset = Offset != null && Offset.Active ? Offset.Sample : LocalOffset;
		_hits.Clear();
		_members.Clear();
		var filter = Wired( "Filter" ) ? (SWTriggerFilter)Math.Clamp( (int)_filter, 0, 2 ) : Filter;
		bool same = Wired( "Owneronly" ) ? _owner > 0f : SameOwner;
		SetZone( size, offset, filter, same );
		var bounds = ZoneBounds;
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
		_sampled = false;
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
		if ( p.Number( "Owneronly" ) ) _owner = p.Value;
		p.Output( "EntCount", Out );
		p.Reference( "Entities", SWLink.EntityList );
		p.Reference( "Entered", SWLink.Entity, 1 );
		p.Reference( "Exited", SWLink.Entity, 2 );
		p.Output( "Enter Pulse", Entered );
		p.Output( "Exit Pulse", Exited );
	}
}
