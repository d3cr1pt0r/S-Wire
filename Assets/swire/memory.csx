// Edge inputs are captured on delivery, including a press and release in one tick.
// Only the fixed step publishes results.
public enum SWLatchMode { Latch, Transparent, SR, RS, Toggle, ToggleWhile }

[Icon( "lock" ), Title( "Wire Latch" )]
public sealed class SWLatch : SWNumber
{
	public static bool ValidSettings( string settings )
	{
		try
		{
			foreach ( var pair in Json.ParseToJsonObject( settings ) )
			{
				if ( pair.Value == null ) return false;
				switch ( pair.Key )
				{
					case "Mode":
						string name = pair.Value.GetValue<string>();
						if ( !Enum.TryParse<SWLatchMode>( name, out var mode ) || mode.ToString() != name || (int)mode < 0 || (int)mode > 5 ) return false;
						break;
					case "Caption": pair.Value.GetValue<string>(); break;
					case "Housing": pair.Value.GetValue<int>(); break;
					case "OnValue": case "OffValue": pair.Value.GetValue<float>(); break;
					default: return false;
				}
			}
			return true;
		}
		catch ( Exception ) { return false; }
	}

	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	SWLatchMode _mode;
	protected override int Layout => (int)Mode;
	bool ToggleMode => Mode == SWLatchMode.Toggle || Mode == SWLatchMode.ToggleWhile;
	bool SetReset => Mode == SWLatchMode.SR || Mode == SWLatchMode.RS;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWLatchMode Mode
	{
		get => _mode;
		set
		{
			if ( value == _mode || (int)value < 0 || (int)value > 5 ) return;
			var previous = BeforePortEdit();
			bool toggle = ToggleMode;
			bool sr = SetReset;
			_mode = value;
			if ( previous != null ) InputsChanged( previous );
			if ( !SetReset ) { _set = false; _reset = 0; }
			else _requestedClock = false;
			if ( !ToggleMode ) { _toggle = false; _onValue = _offValue = 0; }
			if ( Mode != SWLatchMode.ToggleWhile ) While = 0;
			if ( ToggleMode || SetReset ) Data = 0;
			if ( toggle != ToggleMode || sr != SetReset ) _stored = 0;
			// A mode edit cannot manufacture an edge from a retained high Clk.
			_clock = _requestedClock;
			RefreshClock();
			UpdateStore();
		}
	}
	[Property, ClientEditable] public float OnValue { get; set; } = 1f;
	[Property, ClientEditable] public float OffValue { get; set; }
	public float Data { get; set; }
	public float While { get; set; }
	bool _clock;
	bool _toggle;
	float _stored;
	bool _set;
	float _reset;

	float _onValue;
	float _offValue;
	bool _requestedClock;

	void RefreshClock()
	{
		bool high = _requestedClock && (Mode != SWLatchMode.ToggleWhile || While > 0f);
		if ( Mode == SWLatchMode.ToggleWhile && While <= 0f ) _toggle = false;
		if ( high && !_clock )
		{
			if ( Mode == SWLatchMode.Latch || Mode == SWLatchMode.Transparent ) _stored = Data;
			if ( Mode == SWLatchMode.Toggle || (Mode == SWLatchMode.ToggleWhile && While > 0f) ) _toggle = !_toggle;
		}
		_clock = high;
	}

	public void Clk( float value )
	{
		_requestedClock = value > 0f;
		RefreshClock();
	}

	public void S( float value ) { _set = value > 0; UpdateStore(); }
	public void R( float value ) { _reset = value; UpdateStore(); }

	void UpdateStore()
	{
		if ( Mode == SWLatchMode.Transparent && _clock ) _stored = Data;
		if ( !SetReset ) return;
		if ( _set && (Mode == SWLatchMode.RS ? _reset < 1 : _reset <= 0) ) _stored = 1;
		else if ( _reset > 0 && (!_set || Mode == SWLatchMode.RS) ) _stored = 0;
	}

	public override string DeviceName => Mode == SWLatchMode.ToggleWhile ? "Toggle While" : Mode.ToString();
	public override float Evaluate( float dt )
	{
		UpdateStore();
		if ( Mode == SWLatchMode.ToggleWhile ) RefreshClock();
		if ( Mode == SWLatchMode.Toggle || Mode == SWLatchMode.ToggleWhile )
			return _toggle ? (Wired( "OnValue" ) ? _onValue : OnValue) : (Wired( "OffValue" ) ? _offValue : OffValue);
		return _stored;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( SetReset || p.Releasing )
		{
			if ( p.Number( "S" ) ) S( p.Value );
			if ( p.Number( "R" ) ) R( p.Value );
			if ( !p.Releasing ) return;
		}
		if ( !ToggleMode || p.Releasing )
		{
			if ( p.Number( "Data" ) ) { Data = p.Value; UpdateStore(); }
		}
		if ( p.Number( "Clk" ) ) Clk( p.Value );
		if ( !ToggleMode && !p.Releasing ) return;
		if ( p.Number( "OnValue" ) ) _onValue = p.Value;
		if ( p.Number( "OffValue" ) ) _offValue = p.Value;
		if ( (Mode == SWLatchMode.ToggleWhile || p.Releasing) && p.Number( "While" ) ) { While = p.Value; RefreshClock(); }
	}
}

[Icon( "exposure_plus_1" ), Title( "Wire Counter" )]
public sealed class SWCounter : SWNumber
{
	[Property, ClientEditable] public float Amount { get; set; } = 1f;
	[Property, ClientEditable] public bool UseData { get; set; }
	public float Data { get; set; }
	float _count;
	bool _up;
	bool _down;
	bool _reset;

	bool _clock;
	void ChangeDirection( bool rising, float sign )
	{
		if ( _reset ) return;
		if ( Wired( "Clk" ) )
		{
			if ( !_clock || _up == _down ) return;
			sign = _up ? 1f : -1f;
		}
		else if ( !rising ) return;
		_count = SWMath.Clean( _count + sign * (UseData ? Data : Amount) );
	}
	public void Clk( float v )
	{
		if ( v > 0f && !_clock && !_reset && _up != _down )
			_count = SWMath.Clean( _count + (_up ? 1f : -1f) * (UseData ? Data : Amount) );
		_clock = v > 0f;
	}

	public void Increment( float v )
	{
		if ( _up == (v > 0f) ) return;
		_up = v > 0f;
		ChangeDirection( _up, 1f );
	}

	public void Decrement( float v )
	{
		if ( _down == (v > 0f) ) return;
		_down = v > 0f;
		ChangeDirection( _down, -1f );
	}

	public void Reset( float v )
	{
		_reset = v > 0f;
		if ( _reset ) _count = 0f;
	}
	public override string DeviceName => "Count";
	public override float Evaluate( float dt ) => _count;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Data" ) ) Data = p.Value;
		if ( p.Number( "Clk" ) ) Clk( p.Value );
		if ( p.Number( "Increment" ) ) Increment( p.Value );
		if ( p.Number( "Decrement" ) ) Decrement( p.Value );
		if ( p.Number( "Reset" ) ) Reset( p.Value );
	}
}

// Shared typed wirelink for addressed numeric devices. The device owns the storage.
public class SWMemory : SWNumber
{
	public float AddrRead { get; set; }
	public virtual float Read( float address ) => 0f;
	public virtual bool WriteCell( float address, float value ) => false;
	public override float Evaluate( float dt ) => Read( AddrRead );

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "AddrRead" ) ) AddrRead = p.Value;
	}
}

// Bus banks take endpoints only. Two buses cannot recurse through one another.
public class SWMemoryEndpoint : SWMemory
{
}

[Icon( "memory" ), Title( "Wire RAM" )]
public sealed class SWRam : SWMemoryEndpoint
{
	[Property, ClientEditable, Range( 1, 131072 )] public int Capacity { get; set; } = 1024;
	public float AddrWrite { get; set; }
	public float Data { get; set; }
	Dictionary<int, float> _cells = new Dictionary<int, float>();
	bool _clock;
	bool _reset;

	public override string DeviceName => "RAM";
	public override float Read( float address )
	{
		if ( address < 0f || address >= Capacity || address >= 131072f || !float.IsFinite( address ) ) return 0f;
		int index = (int)address;
		return _cells.ContainsKey( index ) ? _cells[index] : 0f;
	}

	public override bool WriteCell( float address, float value )
	{
		if ( _reset || address < 0f || address >= Capacity || address >= 131072f || !float.IsFinite( address ) ) return false;
		_cells[(int)address] = SWMath.Clean( value );
		return true;
	}

	public void Clk( float value )
	{
		_clock = value > 0f;
		if ( _clock ) WriteCell( AddrWrite, Data );
	}

	public void Reset( float value )
	{
		_reset = value > 0f;
		if ( _reset && _cells.Count > 0 ) _cells.Clear();
	}

	public override float Evaluate( float dt )
	{
		if ( _clock ) WriteCell( AddrWrite, Data );
		return Read( AddrRead );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Memory" );
		if ( p.Number( "AddrWrite" ) ) AddrWrite = p.Value;
		if ( p.Number( "Data" ) ) Data = p.Value;
		if ( p.Number( "Clk" ) ) Clk( p.Value );
		if ( p.Number( "Reset" ) ) Reset( p.Value );
	}
}

[Icon( "storage" ), Title( "Wire Read Port" )]
public sealed class SWReadPort : SWNumber
{
	public SWMemory Memory { get; set; }
	public float Address { get; set; }
	public override string DeviceName => "Read";
	[Property, ClientEditable] public bool Clocked { get; set; }
	float _held;
	bool _clock;

	public void Clk( float value )
	{
		_clock = value > 0f;
		if ( _clock ) _held = Memory == null || !Memory.Active ? 0f : Memory.Read( Address );
	}

	public override float Evaluate( float dt )
	{
		if ( Memory == null || !Memory.Active ) return 0f;
		if ( _clock || !Clocked ) _held = Memory.Read( Address );
		return _held;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Memory", SWLink.Memory ) ) Memory = p.Source as SWMemory;
		if ( p.Number( "Address" ) ) Address = p.Value;
		if ( p.Number( "Clk" ) ) Clk( p.Value );
	}
}

[Icon( "keyboard" ), Title( "Wire Input" )]
public class SWInput : SWNumber
{
	protected override Component CreateAdapter()
	{
		var adapter = GameObject.AddComponent<SWInputAdapter>( false );
		adapter.Device = this;
		return adapter;
	}

	[Property, ClientEditable] public ClientInput Positive { get; set; }
	[Property, ClientEditable] public ClientInput Negative { get; set; }
	[Property, ClientEditable] public float Scale { get; set; } = 1f;
	[Property, ClientEditable] public bool ToggleMode { get; set; }
	[Property, ClientEditable] public float OffValue { get; set; }
	public bool HasCreatorInput => Positive.UsesCreator || Negative.UsesCreator;
	public override string DeviceName => "Input";
	protected float HeldInput;

	public virtual void OnControl()
	{
		if ( !ToggleMode ) HeldInput = Positive.GetAnalog() - Negative.GetAnalog();
		else if ( Positive.Pressed() ) HeldInput = HeldInput > 0f ? 0f : 1f;
		else if ( Negative.Pressed() ) HeldInput = HeldInput < 0f ? 0f : -1f;
	}

	public override float Evaluate( float dt ) => HeldInput == 0f ? OffValue : HeldInput * Scale;
	protected override void ReleaseOutputs()
	{
		HeldInput = 0f;
		base.ReleaseOutputs();
	}
}

[Icon( "tune" ), Title( "Wire Advanced Input" )]
public sealed class SWAdvancedInput : SWInput
{
	[Property, ClientEditable] public float Minimum { get; set; }
	[Property, ClientEditable] public float Maximum { get; set; } = 10f;
	[Property, ClientEditable] public float StartValue { get; set; } = 5f;
	[Property, ClientEditable] public float Speed { get; set; } = 1f;
	public float Direction { get; set; }
	float _value;
	bool _start = true;
	public void ResetValue() { _start = true; }
	public override string DeviceName => "Advanced Input";
	public override float Evaluate( float dt )
	{
		if ( _start ) _value = StartValue;
		else _value += dt * Speed * (Direction + HeldInput * Scale);
		_start = false;
		_value = SWMath.Limit( SWMath.Clean( _value ), MathF.Min( Minimum, Maximum ), MathF.Max( Minimum, Maximum ) );
		return _value;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Direction" ) ) Direction = p.Value;
		if ( p.Pulse( "Reset" ) ) ResetValue();
	}
}

[Icon( "sd_card" ), Title( "Wire ROM" )]
public sealed class SWRom : SWMemoryEndpoint
{
	[Property, ClientEditable, TextArea, Description( "Separate numbers with spaces, commas or line breaks." )] public string Values { get; set; } = "";
	public SWOutput Size { get; set; } = new SWOutput();
	public float AllowWrite { get; set; } = 1f;
	[Property, Hide] public string LoadedValues { get; set; }
	[Property, Hide] public List<float> Cells { get; set; } = new List<float>();
	public override string DeviceName => "ROM";

	void LoadValues()
	{
		if ( LoadedValues == Values ) return;
		LoadedValues = Values;
		Cells.Clear();
		if ( Values == null || Values.Length > 8192 ) return;
		int start = 0;
		for ( int i = 0; i <= Values.Length && Cells.Count < 1024; i++ )
		{
			if ( i < Values.Length && !" ,\t\r\n".Contains( Values[i] ) ) continue;
			float value;
			if ( i > start ) Cells.Add( float.TryParse( Values.Substring( start, i - start ), out value ) ? SWMath.Clean( value ) : 0f );
			start = i + 1;
		}
	}

	public override float Read( float address )
	{
		LoadValues();
		return address >= 0f && address < Cells.Count ? Cells[(int)address] : 0f;
	}
	public override bool WriteCell( float address, float value )
	{
		if ( AllowWrite < 1f || !(address >= 0f && address < 4096f) ) return false;
		LoadValues();
		int index = (int)address;
		while ( Cells.Count <= index ) Cells.Add( 0f );
		Cells[index] = SWMath.Clean( value );
		return true;
	}
	void Import( SWArray data )
	{
		if ( !data.IsValid() || AllowWrite < 1f ) return;
		LoadValues();
		Cells.Clear();
		for ( int i = 1; i <= data.CountUsed; i++ ) WriteCell( i, data.Read( i ) );
	}
	protected override void Step( float dt ) { base.Step( dt ); Send( Size, Cells.Count ); }
	protected override void ReleaseOutputs() { base.ReleaseOutputs(); Send( Size, 0f ); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "AllowWrite" ) ) AllowWrite = p.Value;
		if ( p.Link( "Data", SWLink.Array ) ) Import( p.Source as SWArray );
		if ( p.Number( "Clear" ) && p.Value != 0f && p.Changed ) { LoadValues(); Cells.Clear(); }
		p.Reference( "Memory" );
		p.Output( "Size", Size );
	}
}

[Icon( "account_tree" ), Title( "Wire Address Bus" )]
public sealed class SWAddressBus : SWMemory
{
	public SWMemoryEndpoint Memory1 { get; set; }
	public SWMemoryEndpoint Memory2 { get; set; }
	public SWMemoryEndpoint Memory3 { get; set; }
	public SWMemoryEndpoint Memory4 { get; set; }
	[Property, ClientEditable] public int Start1 { get; set; }
	[Property, ClientEditable] public int Size1 { get; set; } = 1024;
	[Property, ClientEditable] public int Offset1 { get; set; }
	[Property, ClientEditable] public int Start2 { get; set; } = 1024;
	[Property, ClientEditable] public int Size2 { get; set; } = 1024;
	[Property, ClientEditable] public int Offset2 { get; set; }
	[Property, ClientEditable] public int Start3 { get; set; } = 2048;
	[Property, ClientEditable] public int Size3 { get; set; } = 1024;
	[Property, ClientEditable] public int Offset3 { get; set; }
	[Property, ClientEditable] public int Start4 { get; set; } = 3072;
	[Property, ClientEditable] public int Size4 { get; set; } = 1024;
	[Property, ClientEditable] public int Offset4 { get; set; }
	public SWOutput Rate { get; set; } = new SWOutput();
	public override string DeviceName => "Address Bus";
	int _accesses;
	float _elapsed;
	float _rate;

	bool Matches( float addr, int start, int size ) => addr >= start && addr - start < size;

	float Fetch( SWMemoryEndpoint bank, float index )
	{
		if ( bank == null || !bank.Active ) return 0f;
		_accesses++;
		return bank.Read( index );
	}

	public override float Read( float address )
	{
		float a = MathF.Floor( address );
		if ( Matches( a, Start1, Size1 ) ) return Fetch( Memory1, a - Start1 + Offset1 );
		if ( Matches( a, Start2, Size2 ) ) return Fetch( Memory2, a - Start2 + Offset2 );
		if ( Matches( a, Start3, Size3 ) ) return Fetch( Memory3, a - Start3 + Offset3 );
		if ( Matches( a, Start4, Size4 ) ) return Fetch( Memory4, a - Start4 + Offset4 );
		return 0f;
	}

	bool Store( SWMemoryEndpoint bank, float index, float value )
	{
		if ( bank == null || !bank.Active || !bank.AcceptsWriteFrom( this ) ) return false;
		_accesses++;
		return bank.WriteCell( index, value );
	}

	public override bool WriteCell( float address, float value )
	{
		float a = MathF.Floor( address );
		bool success = false;
		if ( Matches( a, Start1, Size1 ) ) success |= Store( Memory1, a - Start1 + Offset1, value );
		if ( Matches( a, Start2, Size2 ) ) success |= Store( Memory2, a - Start2 + Offset2, value );
		if ( Matches( a, Start3, Size3 ) ) success |= Store( Memory3, a - Start3 + Offset3, value );
		if ( Matches( a, Start4, Size4 ) ) success |= Store( Memory4, a - Start4 + Offset4, value );
		return success;
	}

	protected override void Step( float dt )
	{
		int before = _accesses;
		base.Step( dt );
		// Exclude the on-chip readout from the transaction rate.
		_accesses = before;
		_elapsed += dt;
		if ( _elapsed >= 0.5f )
		{
			_rate = _accesses / _elapsed;
			_accesses = 0;
			_elapsed = 0f;
		}
		Send( Rate, _rate );
	}
	protected override void ReleaseOutputs() { base.ReleaseOutputs(); Send( Rate, 0f ); }

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Memory" );
		if ( p.Link( "Memory1", SWLink.Bank ) ) Memory1 = p.Source as SWMemoryEndpoint;
		if ( p.Link( "Memory2", SWLink.Bank ) ) Memory2 = p.Source as SWMemoryEndpoint;
		if ( p.Link( "Memory3", SWLink.Bank ) ) Memory3 = p.Source as SWMemoryEndpoint;
		if ( p.Link( "Memory4", SWLink.Bank ) ) Memory4 = p.Source as SWMemoryEndpoint;
		p.Output( "Rate", Rate );
	}
}
