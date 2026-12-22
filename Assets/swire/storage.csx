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

[Icon( "memory" ), Title( "Wire Optical Disk" )]
public sealed class SWDisk : SWMemoryEndpoint
{
	public override string DeviceName => "Optical Disk";
	public SWDiskLock Dock { get; set; }

	float[] _data = new float[1024];
	public int AddressAt( Vector3 point )
	{
		var local = WorldTransform.PointToLocal( point );
		float angle = MathF.Atan2( local.y, local.x ) / (MathF.PI * 2f);
		int track = Math.Clamp( (int)(new Vector3( local.x, local.y, 0f ).Length * 16f / 7f), 0, 15 );
		return track * 64 + (int)((angle + 1f) * 64f) % 64;
	}
	public override float Read( float address ) => address >= 0f && address < 1024f ? _data[(int)address] : 0f;
	public override bool WriteCell( float address, float value )
	{
		if ( !(address >= 0f && address < 1024f) ) return false;
		_data[(int)address] = SWMath.Clean( value );
		return true;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Memory" );
	}
}

[Icon( "memory" ), Title( "Wire Optical Head" )]
public sealed class SWDiskHead : SWNumber
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;

	public override string DeviceName => "Optical Head";
	public float Read { get; set; } = 1f;
	public float Write { get; set; }
	public float Value { get; set; }
	[Property, ClientEditable] public float Range { get; set; } = 64f;
	[Property, ClientEditable] public bool DefaultZero { get; set; }
	float _range;
	SWOutput _localSector = new SWOutput(), _stack = new SWOutput();
	public SWOutput Sector { get; set; } = new SWOutput();
	public SWOutput Track { get; set; } = new SWOutput();
	public SWOutput Address { get; set; } = new SWOutput();
	public SWOutput Data { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		var hit = TraceUp( Wired("Range") ? _range : Range );
		var disk = hit.GameObject.IsValid() ? hit.GameObject.GetComponentInParent<SWDisk>() : null;
		int n = disk.IsValid() ? disk.AddressAt( hit.EndPosition ) : -1;
		if ( n < 0 && !DefaultZero ) return Data.Value;
		// One stack and one numeric cell per sector in the S&Wire disk.
		n = Math.Max(0, n);
		Send( Address, n );
		Send( Track, n / 64 );
		Send( Sector, n );
		Send( _localSector, n % 64 );
		Send( _stack, 0f );
		if ( disk.IsValid() && Write > 0f && disk.AcceptsWriteFrom( this ) ) disk.WriteCell( n, Value );
		float data = disk.IsValid() && Read > 0f ? disk.Read( n ) : 0f;
		Send( Data, data );
		return data;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Sector, 0f );
		Send( _localSector, 0f );
		Send( _stack, 0f );
		Send( Track, 0f );
		Send( Address, 0f );
		Send( Data, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Read" ) ) Read = p.Value;
		if ( p.Number( "Write" ) ) Write = p.Value;
		if ( p.Number( "Value" ) ) Value = p.Value;
		if ( p.Number( "Range" ) ) _range = p.Value;
		p.Output( "LocalSector", _localSector );
		p.Output( "Stack", _stack );
		p.Output( "Sector", Sector );
		p.Output( "Track", Track );
		p.Output( "Address", Address );
		p.Output( "Data", Data );
	}
}

[Icon( "album" ), Title( "Wire Optical Disk Lock" )]
public sealed class SWDiskLock : SWNumber
{
	public override string DeviceName => "Disk Lock";
	SWDisk _disk;
	FixedJoint _joint;
	float _scan = 0.25f;
	bool _disabled;
	public override GameObject Marked => _disk.IsValid() && _joint.IsValid() ? _disk.GameObject : null;

	void ReleaseDisk()
	{
		if ( _joint.IsValid() ) _joint.Destroy();
		if ( _disk.IsValid() && _disk.Dock == this ) _disk.Dock = null;
		_disk = null;
		_joint = null;
		_scan = 2f;
	}
	public override float Evaluate( float dt )
	{
		if ( _disk != null || _joint != null )
		{
			if ( !_disabled && _disk.IsValid() && _disk.Active && _joint.IsValid() && CanChange( _disk.GameObject ) ) return 1f;
			ReleaseDisk();
		}
		_scan -= dt;
		if ( _disabled || _scan > 0f ) return 0f;
		_scan = 1f;
		foreach ( var disk in Scene.GetAllComponents<SWDisk>() )
		{
			if ( !disk.Active || disk.Dock.IsValid() || (disk.WorldPosition - WorldPosition).Length > 16f ) continue;
			var body = disk.GetComponent<Rigidbody>();
			if ( !body.IsValid() || !body.MotionEnabled || body.IsProxy || !CanChange( disk.GameObject ) ) continue;
			if ( disk.GetComponentInChildren<FixedJoint>().IsValid() ) continue;
			disk.WorldRotation = WorldRotation;
			disk.WorldPosition = WorldPosition;
			_joint = disk.GameObject.AddComponent<FixedJoint>(false);
			_joint.Body = GameObject;
			_joint.EnableCollision = false;
			_joint.BreakForce = 5000f;
			_joint.Enabled = true;
			_disk = disk;
			disk.Dock = this;
			return 1f;
		}
		return 0f;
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
			if ( _disabled && _disk.IsValid() ) ReleaseDisk();
		}
		p.Output( "Locked", Out );
		p.Reference( "DiskEntity", SWLink.Entity );
	}
}
