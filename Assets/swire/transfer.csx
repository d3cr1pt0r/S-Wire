// A store can be read by a transfer ray or by an addressed port.
[Icon( "save" ), Title( "Wire Data Store" )]
public sealed class SWDataStore : SWMemoryEndpoint
{
	float[] _stored = new float[8];
	public override string DeviceName => "Store";
	public override float Read( float address ) => address >= 0f && address < 8f ? _stored[(int)address] : 0f;
	public override bool WriteCell( float address, float value )
	{
		if ( !(address >= 0f && address < 8f) ) return false;
		_stored[(int)address] = SWMath.Clean( value );
		return true;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Memory" );
	}
}

[Icon( "satellite_alt" ), Title( "Wire Satellite Dish" )]
public sealed class SWDish : SWNumber
{
	public SWTransfer Receiver { get; set; }
	public override string DeviceName => "Dish";
	public override float Evaluate( float dt ) => Receiver != null && Receiver.Active ? 1f : 0f;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Receiver", SWLink.Transfer ) ) Receiver = p.Source as SWTransfer;
	}
}

// Each of A through H has independent transmit and receive registers.
[Icon( "sync_alt" ), Title( "Wire Data Transferer" )]
public sealed class SWTransfer : SWDataPort
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;

	[Property, ClientEditable] public float Distance { get; set; } = 25000f;
	[Property, ClientEditable] public bool DefaultZero { get; set; }
	[Property, ClientEditable] public bool IgnoreZero { get; set; }
	public float Range { get; set; }
	public float StoreEnabled { get; set; }
	public SWOutput Linked { get; set; } = new SWOutput();
	float _poll;
	float _timeout;
	bool _linked;
	public override string DeviceName => "Transfer";

	bool Receive( SWTransfer source )
	{
		if ( !Active || !AcceptsWriteFrom( source ) ) return false;
		for ( int i = 0; i < 8; i++ )
		{
			float value = source.Read( i );
			if ( value != 0f || !IgnoreZero ) WriteCell( i, value );
		}
		_timeout = 0.5f;
		return true;
	}

	bool TraceBank()
	{
		float distance = SWMath.Limit( Wired( "Range" ) || Range > 0f ? Range : Distance, 0f, 65536f );
		var end = WorldPosition + WorldRotation.Up * distance;
		var trace = Scene.Trace.FromTo( WorldPosition, end ).IgnoreGameObjectHierarchy( GameObject ).Run();
		AimHit( trace.EndPosition );
		if ( !trace.Hit || trace.GameObject == null ) return false;
		var target = trace.GameObject;
		var store = target.GetComponentInParent<SWDataStore>();
		if ( store != null && store.Active && store.AcceptsWriteFrom( this ) )
		{
			for ( int i = 0; i < 8; i++ )
			{
				WriteCell( i, store.Read( i ) );
				if ( StoreEnabled > 0f ) store.WriteCell( i, Read( i ) );
			}
			_timeout = 0.5f;
			return true;
		}
		var receiver = target.GetComponentInParent<SWTransfer>();
		var dish = target.GetComponentInParent<SWDish>();
		if ( dish != null && dish.Active && dish.AcceptsWriteFrom( this ) ) receiver = dish.Receiver;
		return receiver != null && receiver != this && receiver.Receive( this );
	}

	protected override void Step( float dt )
	{
		_poll -= dt;
		if ( _poll <= 0f )
		{
			_poll = 0.125f;
			_linked = TraceBank();
		}
		if ( _timeout > 0f )
		{
			_timeout -= dt;
			if ( _timeout <= 0f && DefaultZero )
				for ( int i = 0; i < 8; i++ ) WriteCell( i, 0f );
		}
		base.Step( dt );
		Send( Linked, _linked ? 1f : 0f );
	}

	protected override void ReleaseOutputs() { base.ReleaseOutputs(); Send( Linked, 0f ); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Range" ) ) Range = p.Value;
		if ( p.Number( "Send" ) ) StoreEnabled = p.Value;
		p.Output( "Linked", Linked );
	}
}

[Icon( "speed" ), Title( "Wire Data Rate" )]
public sealed class SWDataRate : SWMemory
{
	public SWMemoryEndpoint Source { get; set; }
	[Property, ClientEditable] public float Interval { get; set; } = 0.25f;
	[Property, ClientEditable, Range( 0, 1 )] public float Smooth { get; set; } = 0.95f;
	float _intervalInput, _smoothInput;
	public SWOutput WireRate { get; set; } = new SWOutput();
	public SWOutput MemoryRate { get; set; } = new SWOutput();
	int _signals;
	int _accesses;
	float _wire;
	float _memory;
	float _elapsed;
	float _value;
	public override string DeviceName => "Data Rate";
	public void Input( float value )
	{
		if ( value != _value ) _signals++;
		_value = value;
	}
	public override float Read( float address )
	{
		if ( Source == null || !Source.Active ) return 0f;
		_accesses++;
		return Source.Read( address );
	}
	public override bool WriteCell( float address, float value )
	{
		if ( Source == null || !Source.Active || !Source.AcceptsWriteFrom( this ) ) return false;
		_accesses++;
		return Source.WriteCell( address, value );
	}
	public override float Evaluate( float dt )
	{
		_elapsed += dt;
		if ( _elapsed >= SWMath.Limit( Wired( "Interval" ) ? _intervalInput : Interval, 0.1f, 2f ) )
		{
			float weight = 1f - SWMath.Limit( Wired( "Smooth" ) ? _smoothInput : Smooth, 0f, 1f );
			_wire += weight * (_signals / _elapsed - _wire);
			_memory += weight * (_accesses / _elapsed - _memory);
			_accesses = 0;
			_signals = 0;
			_elapsed = 0f;
		}
		return _value;
	}
	protected override void Step( float dt )
	{
		base.Step( dt );
		Send( WireRate, _wire ); Send( MemoryRate, _memory );
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( WireRate, 0f ); Send( MemoryRate, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Memory" );
		if ( p.Link( "Source", SWLink.Bank ) ) Source = p.Source as SWMemoryEndpoint;
		if ( p.Number( "Interval" ) ) _intervalInput = p.Value;
		if ( p.Number( "Smooth" ) ) _smoothInput = p.Value;
		p.Output( "Wire_DataRate", WireRate );
		p.Output( "HiSpeed_DataRate", MemoryRate );
		p.Output( "Output", Out );
		if ( p.Number( "Input" ) ) Input( p.Value );
	}
}
