[Icon( "memory" ), Title( "Wire Array Gate" )]
public class SWArray : SWMemoryEndpoint
{
	public override string DeviceName => "Array Gate";
	[Property, ClientEditable] public int Capacity { get; set; } = 64;
	public float Index { get; set; } = 1f;
	public float Value { get; set; }
	public SWOutput Count { get; set; } = new SWOutput();
	public SWOutput Found { get; set; } = new SWOutput();

	protected float[] Cells = new float[4096];
	protected int Used;
	// Preserve heterogeneous E2 array snapshots through connector pairs.
	public SW2Value ArrayValue;
	public int Limit => Math.Clamp( Capacity, 1, 4096 );
	public int CountUsed => Math.Min( Used, Limit );
	public virtual bool Writable => true;
	public override float Read( float address )
	{
		int n = (int)address;
		return n > 0 && n <= Used && n <= Limit ? Cells[n - 1] : 0f;
	}

	public override bool WriteCell( float address, float value )
	{
		int n = (int)address;
		if ( !Writable || n < 1 || n > Limit ) return false;
		Cells[n - 1] = SWMath.Clean( value );
		Used = Math.Max( Used, n );
		return true;
	}

	public virtual void Clear()
	{
		if ( !Writable ) return;
		for ( int i = 0; i < Used; i++ ) Cells[i] = 0f;
		Used = 0;
	}
	public void Write() { WriteCell( Index, Value ); }
	public void Append() { WriteCell( Used + 1, Value ); }

	public override float Evaluate( float dt )
	{
		int count = CountUsed;
		int found = 0;
		if ( Found.Connections.Count > 0 )
			for ( int i = 0; i < count; i++ )
				if ( Cells[i] == Value ) { found = i + 1; break; }
		Send( Count, count );
		Send( Found, found );
		return Read( Index );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Count, 0f );
		Send( Found, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Index" ) ) Index = p.Value;
		if ( p.Number( "Value" ) ) Value = p.Value;
		if ( p.Pulse( "Write" ) ) Write();
		if ( p.Pulse( "Append" ) ) Append();
		if ( p.Pulse( "Clear" ) ) Clear();
		p.Output( "Count", Count );
		p.Output( "Found", Found );
		p.Reference( "Array", SWLink.Array );
		p.Reference( "Memory" );
	}
}

// Adapt small typed lists to an ordinary one-based numeric array. Like a
// vector channel, the cable owns the snapshot and destroys it on disconnect.
public sealed class SWArrayChannel : SWArray
{
	public SWDevice Device;
	public override bool Writable => false;
	protected override void Step( float dt ) {}
	public bool Refresh()
	{
		if ( Device is SWWaypoint waypoint && waypoint.IsValid() && waypoint.Active )
		{
			if ( ArrayValue == waypoint.Waypoints ) return false;
			ArrayValue = waypoint.Waypoints;
			Capacity = 4096;
			Used = ArrayValue.Items.Values.Count;
			return true;
		}
		var list = Device.IsValid() && Device.Active ? Device.NumericArray : null;
		int count = list == null ? 0 : Math.Min( list.Count, Limit );
		var items = Device is SWConnector connector ? connector.ReceivedItems : null;
		bool changed = Used != count || items != ArrayValue;
		ArrayValue = items;
		for ( int i = 0; i < count; i++ )
		{
			if ( Cells[i] != list[i] ) changed = true;
			Cells[i] = list[i];
		}
		Used = count;
		return changed;
	}
}

[Icon( "memory" ), Title( "Wire Dupe Drive" )]
public sealed class SWDupeDrive : SWArray
{
	public override string DeviceName => "Dupe Drive";
	public float AllowWrite { get; set; } = 1f;
	[Property, Hide] public float CellZero { get; set; }
	[Property, Hide] public bool HasZero { get; set; }
	public SWArray Data { get; set; }
	public SWOutput Size { get; set; } = new SWOutput();

	[Property, Hide] public List<float> Saved { get; set; } = new List<float>();
	public override bool Writable => AllowWrite >= 1f;
	public override float Read( float address ) => address >= 0f && address < 1f ? CellZero : base.Read( address );
	public override bool WriteCell( float address, float value )
	{
		if ( !Writable ) return false;
		if ( address >= 0f && address < 1f )
		{
			CellZero = SWMath.Clean( value );
			HasZero = true;
			return true;
		}
		if ( !base.WriteCell( address, value ) ) return false;
		int i = (int)address - 1;
		while ( Saved.Count <= i ) Saved.Add( 0f );
		Saved[i] = Cells[i];
		return true;
	}
	public override void Clear()
	{
		if ( !Writable ) return;
		base.Clear();
		CellZero = 0f;
		HasZero = false;
		Saved.Clear();
	}
	protected override void OnStart()
	{
		base.OnStart();
		for ( int i = 0; i < Saved.Count && i < Limit; i++ ) Cells[i] = Saved[i];
		Used = Math.Min( Limit, Saved.Count );
	}
	public void Store()
	{
		if ( !Writable || !Data.IsValid() || Data == this ) return;
		Clear();
		for ( int i = 1; i <= Limit && i <= Data.CountUsed; i++ ) WriteCell( i, Data.Read( i ) );
	}
	public override float Evaluate( float dt )
	{
		Send( Size, CountUsed > 0 ? CountUsed + 1 : HasZero ? 1 : 0 );
		return base.Evaluate( dt );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Size, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "AllowWrite" ) ) AllowWrite = p.Value;
		if ( p.Pulse( "Store" ) ) Store();
		if ( p.Link( "Data", SWLink.Array ) ) { Data = p.Source as SWArray; Store(); }
		p.Output( "Size", Size );
	}
}

// A volume lives as long as a drive in this scene references it. A second
// chip with the same owner and ID sees writes immediately, before disk flush.
public sealed class SWVolume
{
	public string Path;
	public float[] Cells = new float[8192];
	public bool Dirty;

	public void Flush()
	{
		if ( !Dirty || Path == null ) return;
		FileSystem.Data.WriteJson( Path, Cells );
		Dirty = false;
	}
}

[Icon( "memory" ), Title( "Wire Flash Drive" )]
public sealed class SWDrive : SWMemoryEndpoint
{
	public override string DeviceName => "Flash Drive";
	[Property, ClientEditable] public int DriveID { get; set; }
	[Property, ClientEditable] public int Capacity { get; set; } = 1024;
	public float AddrWrite { get; set; }
	public float Data { get; set; }
	public float Clk { get; set; }
	public SWOutput Size { get; set; } = new SWOutput();
	public SWOutput Identifier { get; set; } = new SWOutput();

	public SWVolume Volume { get; private set; }
	Connection _owner;
	int _id = -1;
	float _saveIn;
	int Limit => Math.Clamp( Capacity, 1, 8192 );

	void SelectDrive()
	{
		var own = GetComponentInParent<Ownable>();
		var owner = own.IsValid() ? own.Owner : null;
		int id = Math.Clamp( DriveID, 0, 31 );
		if ( Volume != null && id == _id && _owner == owner ) return;
		if ( Volume != null ) Volume.Flush();
		_owner = owner;
		_id = id;
		Volume = new SWVolume();
		if ( owner == null ) return;
		string path = "swire-drive-" + owner.SteamId + "-" + id + ".json";
		foreach ( var other in Scene.GetAllComponents<SWDrive>() )
		{
			if ( other == this || !other.Active || other.Volume == null || other.Volume.Path != path ) continue;
			Volume = other.Volume;
			return;
		}
		Volume.Path = path;
		var saved = FileSystem.Data.ReadJsonOrDefault<float[]>( path, null );
		if ( saved != null && saved.Length == Volume.Cells.Length ) Volume.Cells = saved;
	}

	public override float Read( float address )
	{
		if ( !(address >= 0f && address < Limit) ) return 0f;
		SelectDrive();
		return Volume.Cells[(int)address];
	}
	public override bool WriteCell( float address, float value )
	{
		if ( !(address >= 0f && address < Limit) ) return false;
		SelectDrive();
		int i = (int)address;
		if ( Volume.Cells[i] != value ) { Volume.Cells[i] = SWMath.Clean( value ); Volume.Dirty = true; }
		return true;
	}

	public override float Evaluate( float dt )
	{
		_saveIn -= dt;
		if ( _saveIn <= 0f ) { SelectDrive(); Volume.Flush(); _saveIn = 1f; }
		if ( Clk > 0f ) WriteCell( AddrWrite, Data );
		Send( Size, Limit );
		Send( Identifier, Math.Clamp( DriveID, 0, 31 ) );
		return Read( AddrRead );
	}

	protected override void ReleaseOutputs()
	{
		if ( Volume != null ) Volume.Flush();
		Volume = null;
		base.ReleaseOutputs();
		Send( Size, 0f );
		Send( Identifier, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "AddrWrite" ) ) AddrWrite = p.Value;
		if ( p.Number( "Data" ) ) Data = p.Value;
		if ( p.Number( "Clk" ) ) Clk = p.Value;
		p.Output( "Data", Out );
		p.Output( "Capacity", Size );
		p.Output( "DriveID", Identifier );
		p.Reference( "Memory" );
	}
}

[Icon( "memory" ), Title( "Wire Extended Bus" )]
public sealed class SWExtendedBus : SWMemory
{
	public override string DeviceName => "Extended Bus";
	public SWOutput Rate { get; set; } = new SWOutput();

	public SWMemoryEndpoint[] Banks = new SWMemoryEndpoint[8];
	int[] _ranges = new int[16];
	int _base = 32;
	float _rate;
	float _time;
	int _bytes;
	bool Mapped( int i, int address ) => Banks[i].IsValid() && Banks[i].Active && address >= _ranges[i * 2] && address <= _ranges[i * 2 + 1];
	public override float Read( float address )
	{
		int n = (int)address;
		if ( n < 0 ) return 0f;
		if ( n < 16 ) return _ranges[n];
		if ( n == 16 ) return _base;
		if ( n == 18 ) return _rate;
		if ( n < _base ) return n >= 32 && n < 40 && Banks[n - 32].IsValid() ? 1f : 0f;
		n -= _base;
		for ( int i = 0; i < 8; i++ )
			if ( Mapped( i, n ) ) { _bytes++; return Banks[i].Read( n - _ranges[i * 2] ); }
		return 0f;
	}

	public override bool WriteCell( float address, float value )
	{
		int n = (int)address;
		if ( n < 0 ) return false;
		if ( n < 16 ) { _ranges[n] = Math.Clamp( (int)value, 0, 16777215 ); return true; }
		if ( n == 16 ) { _base = Math.Clamp( (int)value, 32, 65536 ); return true; }
		if ( n < _base ) return false;
		n -= _base;
		bool success = false;
		for ( int i = 0; i < 8; i++ )
			if ( Mapped( i, n ) && Banks[i].WriteCell( n - _ranges[i * 2], value ) ) { _bytes++; success = true; }
		return success;
	}

	public override float Evaluate( float dt )
	{
		_time += dt;
		if ( _time >= 1f ) { _rate = _bytes / _time; _time = 0f; _bytes = 0; }
		Send( Rate, _rate );
		return Read( AddrRead );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Rate, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "Rate", Rate );
		p.Reference( "Memory" );
		for ( int i = 0; i < 8; i++ )
			if ( p.Link( "Memory" + (i + 1), SWLink.Bank ) ) Banks[i] = p.Source as SWMemoryEndpoint;
	}
}

[Icon( "memory" ), Title( "Wire Optical Head" )]
public sealed class SWDiskHead : SWMemoryEndpoint
{
	public override string DeviceName => "Optical Head";
	public static readonly int[] Models = new int[] { 300, 304, 302, 328 };

	[Rpc.Host]
	public void SelectHousing( int id )
	{
		if ( !Networking.IsHost || !Active || Rpc.Caller == null || !OwnableExtensions.HasAccess(GameObject, Rpc.Caller) ||
			GetComponentInParent<Player>().IsValid() || !Models.Contains(id) ) return;
		Housing = id;
		CustomModel = "";
		RefreshBody();
	}

	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	[Property, ClientEditable, Range(1,512), Step(0.01f)] public float Range { get; set; } = 64f;
	[Property, ClientEditable, Title("Default Zero")] public bool DefaultZero { get; set; }
	[Sync( SyncFlags.FromHost )] public Color Indicator { get; private set; } = Color.White;
	protected override bool LaserEnabled => ShowLaser;
	protected override Color LaserColor => Indicator;
	// Housings are bottom aligned. The Mini LED's model pivot is above its base.
	protected override Vector3 BeamOrigin => HousingRenderer.IsValid() ? HousingRenderer.WorldPosition : WorldPosition;
	float _range;
	public float Reach => Wired("Range") ? _range : SWMath.Limit( SWMath.Clean(Range), 1, 512 );

	public SWOutput LocalSector { get; set; } = new SWOutput();
	public SWOutput Stack { get; set; } = new SWOutput();
	public SWOutput Sector { get; set; } = new SWOutput();
	public SWOutput Track { get; set; } = new SWOutput();
	public SWOutput Address { get; set; } = new SWOutput();
	public SWOutput Data { get; set; } = new SWOutput();

	// Only the host accesses the registers and buffer. The disk owns its own copy.
	const int Size = SWDiskLayout.Stride;
	readonly float[] _command = new float[Size];
	readonly Dictionary<int,float> _buffer = new Dictionary<int,float>();
	bool _hit;
	public override float Read( float address )
	{
		if ( !Networking.IsHost || !(address >= 0 && address < 2*Size) ) return 0;
		int cell = (int)address;
		if ( cell < Size ) return _command[cell];
		return _buffer.TryGetValue( cell-Size, out var value ) ? value : 0;
	}

	public override bool WriteCell( float address, float value )
	{
		if ( !Networking.IsHost || !Active || !(address >= 0 && address < 2*Size) || !float.IsFinite(value) ) return false;
		int cell = (int)address;
		if ( cell < Size )
		{
			_command[cell] = value;
			if ( cell == 8 && value != 0 ) Sample();
		}
		else if ( value == 0 ) _buffer.Remove( cell-Size );
		else _buffer[cell-Size] = value;
		return true;
	}

	void WireInput( int cell, float value )
	{
		if ( !WriteCell( cell, value ) ) return;
		_command[8] = 1;
		_command[9] = 1;
	}

	void Transfer( SWDisk disk, int key )
	{
		if ( _command[8] == 0 || (_command[0] == 0 && _command[1] == 0) ) return;
		if ( _command[10] != 0 && _command[11] != _command[7] ) return;
		if ( _command[12] != 0 && (_command[13] != _command[3] || _command[14] != _command[4]) ) return;
		if ( _command[0] != 0 )
		{
			if ( !disk.AcceptsWriteFrom(this) || !disk.Contents.Replace(key,_buffer) ) return;
		}
		else
		{
			if ( disk.Contents.Invalid ) return;
			disk.Contents.CopyBlock( key, _buffer );
		}
		if ( _command[9] == 0 ) _command[8] = 0;
	}

	// Both a fixed step and an immediate Ready command take a fresh sample.
	// No disk reference survives a sample and writable telemetry cannot select a block.
	void Sample()
	{
		bool active = _command[0] != 0 || _command[1] != 0;
		Indicator = !active ? Color.White : _command[0] == 1 ? Color.Blue : Color.Red;
		_hit = false;
		for ( int i = 2; i <= 7; i++ ) _command[i] = 0;
		for ( int i = 21; i <= 32; i++ ) _command[i] = 0;
		float length = Reach;
		if ( length == 0 ) { AimHit(WorldPosition); return; }
		var origin = BeamOrigin;
		var hit = Scene.Trace.FromTo( origin, origin + WorldRotation.Up * length )
			.IgnoreGameObjectHierarchy( GameObject ).Run();
		AimHit( hit.EndPosition );
		if ( !hit.Hit || !hit.GameObject.IsValid() ) return;
		var disk = hit.GameObject.GetComponentInParent<SWDisk>();
		if ( !disk.IsValid() || !disk.Active ) return;
		var layout = disk.Geometry;
		_command[25] = layout.Spacing;
		_command[26] = layout.Sectors;
		_command[27] = layout.Tracks;
		_command[28] = layout.First;
		_command[29] = Size;
		_command[30] = layout.Sectors * Size;
		_command[31] = layout.Sectors * layout.Stacks;
		_command[32] = EntityNumber( disk.GameObject );

		var point = disk.WorldTransform.PointToLocal( hit.EndPosition );
		int address = layout.AddressAt( point, out var angle, out var radius, out var height );
		if ( address < 0 ) return;
		_hit = true;
		int key = layout.Block( address );
		_command[2] = address / Size;
		_command[3] = SWDiskLayout.LocalOf( key );
		_command[4] = SWDiskLayout.TrackOf( key );
		_command[5] = SWDiskLayout.StackOf( key );
		_command[6] = address;
		_command[7] = address % (layout.Sectors * Size);
		var body = disk.GetComponent<Rigidbody>();
		if ( body.IsValid() ) _command[21] = (disk.WorldRotation.Inverse * body.AngularVelocity).z * (180f / MathF.PI);
		_command[22] = angle;
		_command[23] = radius;
		_command[24] = height;
		Transfer( disk, key );
	}

	public override float Evaluate( float dt )
	{
		if ( !Networking.IsHost || !Active ) return 0;
		Sample();
		Send( Sector, _command[2] );
		Send( LocalSector, _command[3] );
		Send( Track, _command[4] );
		Send( Stack, _command[5] );
		Send( Address, _command[6] );
		float data = !_hit && DefaultZero ? 0 : Read(Size);
		Send( Data, data );
		return data;
	}

	protected override void OnFixedUpdate()
	{
		base.OnFixedUpdate();
		if ( HousingRenderer.IsValid() && HousingRenderer.Tint != Indicator ) HousingRenderer.Tint = Indicator;
	}

	public string Summary()
	{
		string mode = _command[0] != 0 ? "Write" : _command[1] != 0 ? "Read" : "Idle";
		string text = mode + (_command[8] != 0 && _command[9] == 0 ? " · waiting" : "") + "   Data " + SWMath.Format(Data.Value);
		if ( !_hit ) return text + (_command[32] == 0 ? "\nAim at an Optical Disk within " + SWMath.Format(Reach) + " units." : "\nAim between the inner radius and the outer rim.");
		return text + "\nTrack " + _command[4] + "   Local sector " + _command[3] + "   Stack " + _command[5] +
			"\nSector " + _command[2] + "   Address " + (int)_command[6] + "\n" + _command[26] + " sectors per stack   " + _command[31] + " blocks total";
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Sector, 0f );
		Send( LocalSector, 0f );
		Send( Stack, 0f );
		Send( Track, 0f );
		Send( Address, 0f );
		Send( Data, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		// Out always mirrors Data. The inherited AddrRead selector does not apply.
		p.Output( "Out", Out );
		if ( p.Number( "Read" ) && p.Changed ) WireInput( 1, p.Value );
		if ( p.Number( "Write" ) && p.Changed ) WireInput( 0, p.Value );
		if ( p.Number( "Value" ) && p.Changed ) WireInput( Size, p.Value );
		if ( p.Number( "Range" ) ) _range = SWMath.Limit( SWMath.Clean(p.Value), 0, 32000 );
		p.Output( "LocalSector", LocalSector );
		p.Output( "Stack", Stack );
		p.Output( "Sector", Sector );
		p.Output( "Track", Track );
		p.Output( "Address", Address );
		p.Output( "Data", Data );
		p.Reference( "Memory" );
	}
}

// OnDisabled can run after a disappearing body's native joints are gone.
// Break while both bodies still exist so the survivor drops its joint entry.
public sealed class SWDiskJointCleanup : Component
{
	public FixedJoint Weld;
	public override void OnParentDestroy()
	{
		if ( Weld.IsValid() && !Weld.IsBroken ) Weld.Break();
	}
}

[Icon( "album" ), Title( "Wire Optical Disk Lock" )]
public sealed class SWDiskLock : SWNumber
{
	public const int Spindle = 444;
	// Source OBB, including the space below the visible base.
	public const float MountOffset = 0.466389f;
	public override string DeviceName => "Disk Lock";
	SWDisk _disk;
	FixedJoint _joint;
	GameObject _constraint, _guard;
	float _wait = .25f;
	bool _disabled, _release, _started, _locked;
	public override GameObject Marked => _locked && _disk.IsValid() ? _disk.GameObject : null;
	public string Summary() => _disabled ? "Disabled · Lower Disable below 1" : Marked.IsValid() ? "Locked · Raise Disable to release" :
		_wait > 0 ? "Waiting to capture" : "Ready · Bring a loose disk within 16 units";

	public void DiskRemoved( SWDisk disk )
	{
		if ( disk == _disk ) ReleaseOutputs();
	}

	void ReleaseDisk()
	{
		if ( _joint.IsValid() && !_joint.IsBroken ) _joint.Break();
		if ( _disk.IsValid() && _disk.Dock == this ) _disk.Dock = null;
		_disk = null;
		if ( _constraint.IsValid() )
		{
			_constraint.Enabled = false;
			_constraint.Destroy();
		}
		if ( _guard.IsValid() ) _guard.Destroy();
		_guard = null;
		_constraint = null;
		_joint = null;
		_started = _locked = _release = false;
		_wait = 2f;
	}

	static bool LocalBody( Rigidbody body ) => body.IsValid() && body.Active && !body.IsProxy && body.PhysicsBody.IsValid();

	bool InRange( SWDisk disk )
	{
		// ents.FindInSphere tests the oriented bounds, including the center opening.
		var local = disk.WorldTransform.PointToLocal( WorldPosition );
		var delta = (disk.Shape.Bounds.ClosestPoint(local) - local) * disk.WorldScale;
		return delta.LengthSquared <= 16f*16f;
	}

	bool CanSeat( SWDisk disk, Rigidbody body )
	{
		if ( !LocalBody(body) || disk.Constrained(body) || !CanChange(disk.GameObject) ) return false;
		// Test the destination, allowing only the spindle through the center.
		var seat = new Transform( WorldPosition, WorldRotation, disk.WorldScale );
		var hit = Scene.Trace.Body( body.PhysicsBody, seat, seat.Position )
			.IgnoreGameObjectHierarchy( disk.GameObject ).IgnoreGameObjectHierarchy( GameObject ).Run();
		return !hit.StartedSolid && !hit.Hit;
	}

	SWDisk Candidate()
	{
		SWDisk best = null;
		float distance = float.MaxValue;
		foreach ( var disk in Scene.GetAllComponents<SWDisk>() )
		{
			if ( !disk.Active || disk.Dock.IsValid() || !InRange(disk) ) continue;
			float d = (disk.WorldPosition - WorldPosition).LengthSquared;
			if ( d > distance || d == distance && best != null && disk.GameObject.Id.CompareTo(best.GameObject.Id) >= 0 ) continue;
			if ( !CanSeat(disk,disk.GetComponent<Rigidbody>()) ) continue;
			best = disk;
			distance = d;
		}
		return best;
	}

	bool Seated( Rigidbody anchor, Rigidbody body )
	{
		return LocalBody(anchor) && LocalBody(body) && body.MotionEnabled && _joint.IsValid() && _joint.Active &&
			!_joint.IsBroken && _joint.Body == GameObject && body.Joints.Contains(_joint) && anchor.Joints.Contains(_joint);
	}

	// FixedJoint creates its native joint only after OnStart. Reserve the disk
	// while it starts, without moving it or reporting a successful capture.
	void Reserve( SWDisk disk )
	{
		_constraint = new GameObject(false, "Disk lock weld");
		_constraint.NetworkMode = NetworkMode.Never;
		_constraint.Flags = GameObjectFlags.NotSaved;
		_constraint.Parent = disk.GameObject;
		_constraint.LocalTransform = new Transform( Vector3.Zero, Rotation.Identity );
		_constraint.Tags.Add("constraint");
		_joint = _constraint.AddComponent<FixedJoint>();
		_joint.Flags |= ComponentFlags.NotSaved | ComponentFlags.NotCloned | ComponentFlags.NotNetworked;
		_joint.Attachment = Joint.AttachmentMode.LocalFrames;
		_joint.LocalFrame1 = _constraint.LocalTransform;
		_joint.LocalFrame2 = _constraint.LocalTransform;
		_joint.Body = GameObject;
		_joint.EnableCollision = false;
		_joint.LinearFrequency = 0;
		_joint.AngularFrequency = 0;
		_joint.BreakForce = 5000f;
		_guard = new GameObject(true, "Disk lock cleanup");
		_guard.NetworkMode = NetworkMode.Never;
		_guard.Flags = GameObjectFlags.NotSaved;
		_guard.Parent = GameObject;
		_guard.AddComponent<SWDiskJointCleanup>().Weld = _joint;
		_constraint.AddComponent<SWDiskJointCleanup>().Weld = _joint;
		_joint.StartBroken = true;
		_joint.OnComponentStart = () => _started = true;
		disk.Dock = this;
		_disk = disk;
		_constraint.Enabled = true;
	}

	void AttachDisk( Rigidbody anchor, Rigidbody body )
	{
		var before = _disk.WorldTransform;
		var velocity = body.Velocity;
		var spin = body.AngularVelocity;
		try
		{
			_disk.WorldTransform = new Transform( WorldPosition, WorldRotation, before.Scale );
			body.Velocity = anchor.Velocity;
			body.AngularVelocity = anchor.AngularVelocity;
			_joint.Unbreak();
			_locked = Seated(anchor,body);
			if ( _locked ) _disk.Transform.ClearInterpolation();
		}
		finally
		{
			if ( !_locked )
			{
				if ( _disk.IsValid() ) _disk.WorldTransform = before;
				if ( LocalBody(body) ) { body.Velocity = velocity; body.AngularVelocity = spin; }
				ReleaseDisk();
			}
		}
	}

	public override float Evaluate( float dt )
	{
		if ( !Networking.IsHost || !Active ) return 0;
		var anchor = GetComponent<Rigidbody>();
		if ( _constraint == null && _disk == null )
		{
			if ( _wait > 0 ) _wait -= dt;
			if ( _disabled || _wait > .00001f || !LocalBody(anchor) ) return 0;
			var disk = Candidate();
			if ( disk.IsValid() ) Reserve(disk);
			return 0;
		}

		if ( _release || _disabled || !_disk.IsValid() || !_disk.Active || _disk.Dock != this ||
			!_joint.IsValid() || !_joint.Active || !LocalBody(anchor) )
		{
			ReleaseDisk();
			return 0;
		}
		var body = _disk.GetComponent<Rigidbody>();
		if ( _locked )
		{
			if ( !Seated(anchor,body) || !CanChange(_disk.GameObject) ) ReleaseDisk();
		}
		else if ( _started )
		{
			if ( InRange(_disk) && CanSeat(_disk,body) ) AttachDisk(anchor,body);
			else ReleaseDisk();
		}
		return _locked ? 1 : 0;
	}

	protected override void ReleaseOutputs()
	{
		ReleaseDisk();
		base.ReleaseOutputs();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Disable" ) )
		{
			_disabled = p.Value >= 1f;
			// Latch even a short pulse. Change both outputs in the host step.
			if ( _disabled && _disk != null ) _release = true;
		}
		p.Output( "Locked", Out );
		p.Reference( "DiskEntity", SWLink.Entity );
	}
}
