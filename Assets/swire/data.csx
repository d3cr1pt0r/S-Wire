[Icon( "save" ), Title( "Wire Write Port" )]
public sealed class SWWritePort : SWNumber
{
	public SWMemory Memory { get; set; }
	public float Address { get; set; }
	public float Data { get; set; }
	bool _held;
	bool _success;
	public override string DeviceName => "Write";

	bool Write()
	{
		if ( Memory == null || !Memory.Active ) return false;
		if ( !Memory.AcceptsWriteFrom( this ) ) return false;
		return Memory.WriteCell( Address, Data );
	}

	public void Clk( float value )
	{
		_held = value > 0f;
		if ( _held ) _success = Write();
	}

	public override float Evaluate( float dt )
	{
		bool ok = _held ? Write() : _success;
		_success = false;
		return ok ? 1f : 0f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Memory", SWLink.Memory ) ) Memory = p.Source as SWMemory;
		if ( p.Number( "Address" ) ) Address = p.Value;
		if ( p.Number( "Data" ) ) Data = p.Value;
		if ( p.Number( "Clk" ) ) Clk( p.Value );
	}
}

[Icon( "swap_horiz" ), Title( "Wire Data Port" )]
public class SWDataPort : SWMemoryEndpoint
{
	public float In0 { get; set; }
	public float In1 { get; set; }
	public float In2 { get; set; }
	public float In3 { get; set; }
	public float In4 { get; set; }
	public float In5 { get; set; }
	public float In6 { get; set; }
	public float In7 { get; set; }
	public SWOutput Port0 { get; set; } = new SWOutput();
	public SWOutput Port1 { get; set; } = new SWOutput();
	public SWOutput Port2 { get; set; } = new SWOutput();
	public SWOutput Port3 { get; set; } = new SWOutput();
	public SWOutput Port4 { get; set; } = new SWOutput();
	public SWOutput Port5 { get; set; } = new SWOutput();
	public SWOutput Port6 { get; set; } = new SWOutput();
	public SWOutput Port7 { get; set; } = new SWOutput();
	float[] _outgoing = new float[8];
	public override string DeviceName => "Data";
	public override float Read( float address )
	{
		switch ( (int)MathF.Floor( address ) )
		{
			case 0: return In0;
			case 1: return In1;
			case 2: return In2;
			case 3: return In3;
			case 4: return In4;
			case 5: return In5;
			case 6: return In6;
			case 7: return In7;
		}
		return 0f;
	}

	public override bool WriteCell( float address, float value )
	{
		if ( address < 0f || address >= 8f || !float.IsFinite( address ) ) return false;
		_outgoing[(int)address] = SWMath.Clean( value );
		return true;
	}

	protected override void Step( float dt )
	{
		base.Step( dt );
		Send( Port0, _outgoing[0] );
		Send( Port1, _outgoing[1] );
		Send( Port2, _outgoing[2] );
		Send( Port3, _outgoing[3] );
		Send( Port4, _outgoing[4] );
		Send( Port5, _outgoing[5] );
		Send( Port6, _outgoing[6] );
		Send( Port7, _outgoing[7] );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Port0, 0f );
		Send( Port1, 0f );
		Send( Port2, 0f );
		Send( Port3, 0f );
		Send( Port4, 0f );
		Send( Port5, 0f );
		Send( Port6, 0f );
		Send( Port7, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "Memory" );
		if ( Line( p, 0, Port0 ) ) In0 = p.Value;
		if ( Line( p, 1, Port1 ) ) In1 = p.Value;
		if ( Line( p, 2, Port2 ) ) In2 = p.Value;
		if ( Line( p, 3, Port3 ) ) In3 = p.Value;
		if ( Line( p, 4, Port4 ) ) In4 = p.Value;
		if ( Line( p, 5, Port5 ) ) In5 = p.Value;
		if ( Line( p, 6, Port6 ) ) In6 = p.Value;
		if ( Line( p, 7, Port7 ) ) In7 = p.Value;
	}

	bool Line( SWPorts p, int index, SWOutput output )
	{
		string name = this is SWTransfer ? "ABCDEFGH".Substring( index, 1 ) : "Port" + index;
		p.Output( name, output );
		return p.Number( name );
	}
}

[Icon( "alt_route" ), Title( "Wire Relay" )]
public sealed class SWRelay : SWDevice
{
	protected override Component CreateAdapter()
	{
		var adapter = GameObject.AddComponent<SWRelayAdapter>( false );
		adapter.Device = this;
		return adapter;
	}

	public override string DeviceName => "Relay";
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	int _poles = 1;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 8 )] public int Poles
	{
		get => _poles;
		set
		{
			if ( _poles == value || value < 1 || value > 8 ) return;
			var old = BeforePortEdit();
			_poles = value;
			if ( old != null ) CommitPorts( old );
		}
	}
	int _throws = 2;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 1, 10 )] public int Throws
	{
		get => _throws;
		set
		{
			if ( _throws == value || value < 1 || value > 10 ) return;
			var old = BeforePortEdit();
			_throws = value;
			if ( old != null ) CommitPorts( old );
		}
	}
	[Property, ClientEditable, Range( 0, 10 ), Title( "Normal position (0 opens)" )] public int NormalPosition { get; set; }
	[Property, ClientEditable] public bool Toggle { get; set; } = true;
	[Property, ClientEditable] public ClientInput Key1 { get; set; }
	[Property, ClientEditable] public ClientInput Key2 { get; set; }
	[Property, ClientEditable] public ClientInput Key3 { get; set; }
	[Property, ClientEditable] public ClientInput Key4 { get; set; }
	[Property, ClientEditable] public ClientInput Key5 { get; set; }
	[Property, ClientEditable] public ClientInput Off { get; set; }
	[Property, ClientEditable] public bool NoKeySwitching { get; set; }
	public bool HasCreatorInput => Key1.UsesCreator || Key2.UsesCreator || Key3.UsesCreator || Key4.UsesCreator || Key5.UsesCreator || Off.UsesCreator;
	public float Switch { get; set; }
	int Lines => Math.Clamp( Poles, 1, 8 );
	int Positions => Math.Clamp( Throws, 1, 10 );
	protected override int Layout => Lines * 16 + Positions;
	int _key = -1;
	float[] _values = new float[80];
	SWOutput[] _outputs = new SWOutput[8];

	public void OnControl()
	{
		if ( NoKeySwitching ) { _key = -1; return; }
		int key = Off.Pressed() ? 0 : Key1.Pressed() ? 1 : Key2.Pressed() ? 2 : Key3.Pressed() ? 3 :
			Key4.Pressed() ? 4 : Key5.Pressed() ? 5 : -1;
		if ( key >= 0 && key <= Positions ) _key = Toggle && _key == key ? -1 : key;
		if ( Toggle || _key < 0 ) return;
		float level = _key == 0 ? Off.GetAnalog() : _key == 1 ? Key1.GetAnalog() : _key == 2 ? Key2.GetAnalog() :
			_key == 3 ? Key3.GetAnalog() : _key == 4 ? Key4.GetAnalog() : Key5.GetAnalog();
		if ( level <= 0f ) _key = -1;
	}
	int Selected => !NoKeySwitching && _key >= 0 ? _key : Wired( "Switch" ) ? (Switch % 1 == 0 ? (int)MathF.Abs( Switch ) : 0) : NormalPosition;
	public string TipValues()
	{
		int pos = Selected;
		string text = Lines + "P" + Positions + "T   Sel: " + (pos > 0 && pos <= Positions ? pos.ToString() : "off");
		for ( int i = 0; i < Lines; i++ )
			text += (i % 2 == 0 ? "\n" : "   ") + "ABCDEFGH"[i] + " = " + SWMath.Format( _outputs[i] == null ? 0f : _outputs[i].Value );
		return text;
	}
	protected override void Step( float dt )
	{
		int pos = Selected;
		bool on = pos > 0 && pos <= Positions;
		for ( int i = 0; i < _outputs.Length; i++ )
			Send( _outputs[i], on && i < Lines ? _values[(pos-1)*8+i] : 0f );
	}
	protected override void ReleaseOutputs()
	{
		_key = -1;
		foreach ( var output in _outputs ) Send( output, 0f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( !p.Registering && p.Number( "Switch" ) ) { if ( MathF.Abs( p.Value ) <= Positions ) Switch = p.Value; return; }
		if ( !p.Registering ) { _values[p.Index] = p.Value; return; }
		// Keep the storage stride independent of the selected dimensions.
		for ( int i = 0; i < Lines; i++ )
			for ( int j = 0; j < Positions; j++ )
			{
				string pole = "ABCDEFGH".Substring( i, 1 );
				string name = (j+1) + pole;
				p.Indexed( name, j*8+i );
			}
		for ( int i = 0; i < Lines; i++ )
		{
			if ( _outputs[i] == null ) _outputs[i] = new SWOutput();
			p.Output( "ABCDEFGH".Substring( i, 1 ), _outputs[i] );
		}
		p.Number( "Switch" );
	}
}

public enum SWUnit
{
	[Title( "Inches (in)" )] Inches,
	[Title( "Feet (ft)" )] Feet,
	[Title( "Yards (yd)" )] Yards,
	[Title( "Miles (mi)" )] Miles,
	[Title( "Nautical miles (nmi)" )] NauticalMiles,
	[Title( "Millimeters (mm)" )] Millimeters,
	[Title( "Centimeters (cm)" )] Centimeters,
	[Title( "Decimeters (dm)" )] Decimeters,
	[Title( "Meters (m)" )] Meters,
	[Title( "Kilometers (km)" )] Kilometers,
	[Title( "Source units (u)" )] SourceUnits,
	[Title( "Grams (g)" )] Grams,
	[Title( "Kilograms (kg)" )] Kilograms,
	[Title( "Tonnes (t)" )] Tonnes,
	[Title( "Ounces (oz)" )] Ounces,
	[Title( "Pounds (lb)" )] Pounds,
	[Title( "in/s" )] InchesPerSecond,
	[Title( "ft/s" )] FeetPerSecond,
	[Title( "yd/s" )] YardsPerSecond,
	[Title( "mi/s" )] MilesPerSecond,
	[Title( "nmi/s" )] NauticalMilesPerSecond,
	[Title( "mm/s" )] MillimetersPerSecond,
	[Title( "cm/s" )] CentimetersPerSecond,
	[Title( "dm/s" )] DecimetersPerSecond,
	[Title( "m/s" )] MetersPerSecond,
	[Title( "km/s" )] KilometersPerSecond,
	[Title( "u/s" )] SourceUnitsPerSecond,
	[Title( "in/min" )] InchesPerMinute,
	[Title( "ft/min" )] FeetPerMinute,
	[Title( "yd/min" )] YardsPerMinute,
	[Title( "mi/min" )] MilesPerMinute,
	[Title( "nmi/min" )] NauticalMilesPerMinute,
	[Title( "mm/min" )] MillimetersPerMinute,
	[Title( "cm/min" )] CentimetersPerMinute,
	[Title( "dm/min" )] DecimetersPerMinute,
	[Title( "m/min" )] MetersPerMinute,
	[Title( "km/min" )] KilometersPerMinute,
	[Title( "u/min" )] SourceUnitsPerMinute,
	[Title( "in/h" )] InchesPerHour,
	[Title( "ft/h" )] FeetPerHour,
	[Title( "yd/h" )] YardsPerHour,
	[Title( "mm/h" )] MillimetersPerHour,
	[Title( "cm/h" )] CentimetersPerHour,
	[Title( "dm/h" )] DecimetersPerHour,
	[Title( "m/h" )] MetersPerHour,
	[Title( "km/h" )] KilometersPerHour,
	[Title( "u/h" )] SourceUnitsPerHour,
	[Title( "Miles per hour (mph)" )] MilesPerHour,
	[Title( "Knots" )] Knots,
	[Title( "Mach" )] Mach,
}

[Icon( "straighten" ), Title( "Wire Unit Converter" )]
public sealed class SWUnits : SWNumber
{
	[Property, ClientEditable, Title( "From" )] public SWUnit SourceUnit { get; set; } = SWUnit.Inches;
	[Property, ClientEditable, Title( "To" )] public SWUnit DestinationUnit { get; set; } = SWUnit.Meters;

	// Old saves and the two optional text inputs use these abbreviations.
	static readonly string[] codes = "in ft yd mi nmi mm cm dm m km u g kg t oz lb in/s ft/s yd/s mi/s nmi/s mm/s cm/s dm/s m/s km/s u/s in/m ft/m yd/m mi/m nmi/m mm/m cm/m dm/m m/m km/m u/m in/h ft/h yd/h mm/h cm/h dm/h m/h km/h u/h mph knots mach".Split(' ');
	static string Code( SWUnit unit ) => (int)unit >= 0 && (int)unit < codes.Length ? codes[(int)unit] : "";
	static SWUnit Unit( string code, SWUnit fallback )
	{
		if ( code == "mi/h" ) return SWUnit.MilesPerHour;
		if ( code == "nmi/h" ) return SWUnit.Knots;
		for ( int i=0; i<codes.Length; i++ ) if ( codes[i] == code ) return (SWUnit)i;
		return fallback;
	}
	[Property, Hide] public string From
	{
		get => Code(SourceUnit);
		set => SourceUnit = Unit(value, SWUnit.Inches);
	}
	[Property, Hide] public string To
	{
		get => Code(DestinationUnit);
		set => DestinationUnit = Unit(value, SWUnit.Meters);
	}
	public SWTextSource FromUnit { get; set; }
	public SWTextSource ToUnit { get; set; }
	public float Value { get; set; }
	public override string DeviceName => "Convert";
	string _from;
	string _to;
	float _factor;

	float LengthFactor( string u )
	{
		switch ( u )
		{
			case "u": return 1f / 0.75f;
			case "in": return 1f;
			case "ft": return 1f / 12f;
			case "yd": return 1f / 36f;
			case "mi": return 1f / 63360f;
			case "nmi": return 0.0254f / 1852f;
			case "mm": return 25.4f;
			case "cm": return 2.54f;
			case "dm": return 0.254f;
			case "m": return 0.0254f;
			case "km": return 0.0000254f;
		}
		return 0f;
	}

	float MassFactor( string u )
	{
		switch ( u )
		{
			case "g": return 1000f;
			case "kg": return 1f;
			case "t": return 0.001f;
			case "oz": return 1f / 0.028349523125f;
			case "lb": return 1f / 0.45359237f;
		}
		return 0f;
	}

	float SpeedFactor( string u )
	{
		if ( u == "mph" ) return 3600f / 63360f;
		if ( u == "knots" ) return 3600f * 0.0254f / 1852f;
		if ( u == "mach" ) return 0.0254f / 295f;
		if ( u == null || u.Length < 3 ) return 0f;
		float scale = LengthFactor( u.Substring( 0, u.Length - 2 ) );
		if ( u.EndsWith( "/s" ) ) return scale;
		if ( u.EndsWith( "/m" ) ) return scale * 60f;
		if ( u.EndsWith( "/h" ) ) return scale * 3600f;
		return 0f;
	}

	public float Factor( string from, string to )
	{
		if ( LengthFactor( from ) > 0f ) return LengthFactor( to ) / LengthFactor( from );
		if ( MassFactor( from ) > 0f ) return MassFactor( to ) / MassFactor( from );
		if ( SpeedFactor( from ) > 0f ) return SpeedFactor( to ) / SpeedFactor( from );
		return 0f;
	}

	public override float Evaluate( float dt )
	{
		string from = FromUnit != null && FromUnit.Active ? FromUnit.Text : From;
		string to = ToUnit != null && ToUnit.Active ? ToUnit.Text : To;
		if ( from != _from || to != _to )
		{
			_from = from;
			_to = to;
			_factor = Factor( from, to );
		}
		return Value * _factor;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "FromUnit", SWLink.Text ) ) FromUnit = p.Source as SWTextSource;
		if ( p.Link( "ToUnit", SWLink.Text ) ) ToUnit = p.Source as SWTextSource;
		if ( p.Number( "Value" ) ) Value = p.Value;
	}
}
