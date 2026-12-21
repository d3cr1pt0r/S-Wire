[Icon( "swap_horiz" ), Title( "Wire Dual Input" )]
public sealed class SWDualInput : SWInput
{
	public override string DeviceName => "Dual Input";
	[Property, ClientEditable] public float PositiveValue { get; set; } = 1f;
	[Property, ClientEditable] public float NegativeValue { get; set; } = -1f;
	public override void OnControl()
	{
		if ( ToggleMode ) { base.OnControl(); return; }
		if ( Positive.Pressed() ) HeldInput = 1f;
		else if ( Negative.Pressed() ) HeldInput = -1f;
		else if ( Positive.Released() || Negative.Released() ) HeldInput = 0f;
		else if ( HeldInput != 0f ) HeldInput = HeldInput > 0f ? Positive.GetAnalog() : -Negative.GetAnalog();
	}

	public float Level( float input )
	{
		float end = input > 0f ? PositiveValue : NegativeValue;
		return OffValue + (end - OffValue) * MathF.Abs( input );
	}

	public override float Evaluate( float dt ) => Level( HeldInput * Scale );
}

public enum SWConstantKind { Number, Vector, Angle, Text }

[Icon( "pin" ), Title( "Wire Value Bank" )]
public sealed class SWConstants : SWTextSource
{
	public override string DeviceName => "Value Bank";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Description( "Enter labels for A through H separated by commas." )] public string OutputNames { get; set; } = "";
	[Property, ClientEditable] public Vector3 VectorValue { get; set; }
	[Property, ClientEditable, Title( "Angle (pitch, yaw, roll)" )] public Vector3 AngleValue { get; set; }
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	SWConstantKind _type1;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 1" )] public SWConstantKind Type1
	{
		get => _type1;
		set
		{
			if ( _type1 == value || (int)value < 0 || (int)value > 3 ) return;
			var old = BeforePortEdit();
			_type1 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	string _value1 = "0";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 1" ), Description( "For vectors enter X,Y,Z. For angles enter pitch,yaw,roll. Leave blank for an unused output." )] public string Value1
	{
		get => _value1;
		set
		{
			if ( _value1 == value ) return;
			var old = BeforePortEdit();
			_value1 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	SWConstantKind _type2;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 2" )] public SWConstantKind Type2
	{
		get => _type2;
		set
		{
			if ( _type2 == value || (int)value < 0 || (int)value > 3 ) return;
			var old = BeforePortEdit();
			_type2 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	string _value2 = "";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 2" ), Description( "For vectors enter X,Y,Z. For angles enter pitch,yaw,roll. Leave blank for an unused output." )] public string Value2
	{
		get => _value2;
		set
		{
			if ( _value2 == value ) return;
			var old = BeforePortEdit();
			_value2 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	SWConstantKind _type3;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 3" )] public SWConstantKind Type3
	{
		get => _type3;
		set
		{
			if ( _type3 == value || (int)value < 0 || (int)value > 3 ) return;
			var old = BeforePortEdit();
			_type3 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	string _value3 = "";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 3" ), Description( "For vectors enter X,Y,Z. For angles enter pitch,yaw,roll. Leave blank for an unused output." )] public string Value3
	{
		get => _value3;
		set
		{
			if ( _value3 == value ) return;
			var old = BeforePortEdit();
			_value3 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	SWConstantKind _type4;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 4" )] public SWConstantKind Type4
	{
		get => _type4;
		set
		{
			if ( _type4 == value || (int)value < 0 || (int)value > 3 ) return;
			var old = BeforePortEdit();
			_type4 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}
	string _value4 = "";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 4" ), Description( "For vectors enter X,Y,Z. For angles enter pitch,yaw,roll. Leave blank for an unused output." )] public string Value4
	{
		get => _value4;
		set
		{
			if ( _value4 == value ) return;
			var old = BeforePortEdit();
			_value4 = value;
			if ( old != null ) OutputsChanged( old );
		}
	}

	SWConstantKind[] _types = new SWConstantKind[4];
	string[] _sources = new string[4];
	string[] _strings = new string[4];
	SWLink[] _kinds = new SWLink[4];
	SWOutput[] _numbers = new SWOutput[4];
	Vector3[] _vectors = new Vector3[4];
	float[] _values = new float[4];
	string SourceAt( int i ) => i==0 ? Value1 : i==1 ? Value2 : i==2 ? Value3 : Value4;
	float Parse( string value )
	{
		float parsed;
		return float.TryParse(value.Trim(),out parsed) ? SWMath.Clean(parsed) : 0f;
	}
	// Legacy values use a type prefix. A literal text value may itself contain colons.
	public static SWConstantKind EffectiveKind( SWConstantKind type, string source )
	{
		if ( type != SWConstantKind.Number || string.IsNullOrEmpty( source ) ) return type;
		int colon = source.IndexOf( ':' );
		if ( colon < 0 ) return type;
		switch ( source.Substring( 0, colon ).Trim().ToLowerInvariant() )
		{
			case "vector": return SWConstantKind.Vector;
			case "angle": return SWConstantKind.Angle;
			case "string": return SWConstantKind.Text;
		}
		return type;
	}
	void RefreshSlot( int i )
	{
		var source = SourceAt(i) ?? "";
		var type = i==0 ? Type1 : i==1 ? Type2 : i==2 ? Type3 : Type4;
		if ( source == _sources[i] && type == _types[i] ) return;
		_sources[i] = source;
		_types[i] = type;
		type = EffectiveKind( type, source );
		string value = SWText.Clip( source.Substring( _types[i] == SWConstantKind.Number ? source.IndexOf( ':' ) + 1 : 0 ), 256 );
		_strings[i] = value;
		_kinds[i] = type == SWConstantKind.Vector ? SWLink.Vector : type == SWConstantKind.Angle ? SWLink.Angle : type == SWConstantKind.Text ? SWLink.Text : SWLink.Number;
		if ( _kinds[i] == SWLink.Number ) _values[i] = Parse(value);
		if ( _kinds[i] == SWLink.Vector || _kinds[i] == SWLink.Angle )
		{
			var parts = value.Split(',');
			_vectors[i] = parts.Length==3 ? new Vector3(Parse(parts[0]),Parse(parts[1]),Parse(parts[2])) : Vector3.Zero;
		}
	}
	protected override int Layout
	{
		get
		{
			int id=0;
			for ( int i=0; i<4; i++ )
			{
				RefreshSlot(i);
				id = id*32 + (string.IsNullOrWhiteSpace(_sources[i]) ? 0 : (int)_kinds[i]+1);
			}
			return id;
		}
	}
	public string TextAt( int slot ) => slot>=3 && slot<=6 ? _strings[slot-3] : "";
	public override Vector3 PositionAt( int slot ) => slot>=3 && slot<=6 ? _vectors[slot-3] : slot==1 ? VectorValue : AngleValue;
	string _names;
	string[] _labels;
	// Display labels never change the saved A-H socket identifiers.
	public string Label( string pin )
	{
		if ( string.IsNullOrEmpty( OutputNames ) || pin.Length != 1 ) return pin;
		if ( OutputNames != _names )
		{
			_names = OutputNames;
			_labels = SWText.Clip( _names, 256 ).Split( ',' );
		}
		int index = "ABCDEFGH".IndexOf( pin );
		if ( index < 0 || index >= _labels.Length || string.IsNullOrWhiteSpace( _labels[index] ) ) return pin;
		return pin + " " + SWText.Clip( _labels[index].Trim(), 20 );
	}
	[Property, ClientEditable] public float ValueA { get; set; } = 1f;
	[Property, ClientEditable] public float ValueB { get; set; } = 2f;
	[Property, ClientEditable] public float ValueC { get; set; } = 3f;
	[Property, ClientEditable] public float ValueD { get; set; } = 4f;
	[Property, ClientEditable] public float ValueE { get; set; } = 5f;
	[Property, ClientEditable] public float ValueF { get; set; } = 6f;
	[Property, ClientEditable] public float ValueG { get; set; } = 7f;
	[Property, ClientEditable] public float ValueH { get; set; } = 8f;
	[Property, ClientEditable] public string Message { get; set; } = "Wire";
	public SWOutput A { get; set; } = new SWOutput();
	public SWOutput B { get; set; } = new SWOutput();
	public SWOutput C { get; set; } = new SWOutput();
	public SWOutput D { get; set; } = new SWOutput();
	public SWOutput E { get; set; } = new SWOutput();
	public SWOutput F { get; set; } = new SWOutput();
	public SWOutput G { get; set; } = new SWOutput();
	public SWOutput H { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		for ( int i=0; i<4; i++ )
		{
			RefreshSlot(i);
			if ( _numbers[i]!=null ) Send(_numbers[i],_kinds[i]==SWLink.Number ? _values[i] : 0);
		}
		Text = SWText.Clip( Message, 256 );
		Send( A, ValueA );
		Send( B, ValueB );
		Send( C, ValueC );
		Send( D, ValueD );
		Send( E, ValueE );
		Send( F, ValueF );
		Send( G, ValueG );
		Send( H, ValueH );
		return ValueA;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		foreach ( var number in _numbers ) Send( number, 0 );
		Send( A, 0f );
		Send( B, 0f );
		Send( C, 0f );
		Send( D, 0f );
		Send( E, 0f );
		Send( F, 0f );
		Send( G, 0f );
		Send( H, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Registering )
		{
			for ( int i=0; i<4; i++ )
			{
				RefreshSlot(i);
				if ( string.IsNullOrWhiteSpace(_sources[i]) ) continue;
				string name = "Value"+(i+1).ToString();
				if ( _kinds[i]==SWLink.Number )
				{
					if ( _numbers[i]==null ) _numbers[i]=new SWOutput();
					p.Output(name,_numbers[i]);
				}
				else p.Reference(name,_kinds[i],i+3);
			}
		}
		p.Output( "A", A );
		p.Output( "B", B );
		p.Output( "C", C );
		p.Output( "D", D );
		p.Output( "E", E );
		p.Output( "F", F );
		p.Output( "G", G );
		p.Output( "H", H );
		p.Reference( "String", SWLink.Text );
		p.Reference( "Vector", SWLink.Vector, 1 );
		p.Reference( "Angle", SWLink.Angle, 2 );
	}
}
