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

// Keep independent property names for inspector edits, tool presets and older saves.
public sealed class SWConstantSlots
{
	public const int Count = 20;
	SWConstantKind[] _types = new SWConstantKind[Count];
	string[] _values = new string[Count];
	public int Revision { get; private set; }
	public SWConstantKind TypeAt( int i ) => _types[i];
	public string SourceAt( int i ) => _values[i] ?? (i == 0 ? "0" : "");

	public void Set( int i, SWConstantKind type, string source )
	{
		_types[i] = type;
		_values[i] = source;
		Revision++;
	}
}

[Icon( "pin" ), Title( "Wire Constant Value" )]
public sealed class SWConstants : SWTextSource
{
	public override string DeviceName => "Constant Value";
	[Property, ClientEditable, Title( "Value (A and Out)" )] public float ValueA { get; set; } = 1f;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Description( "Enter labels for A through H separated by commas." )] public string OutputNames { get; set; } = "";
	[Property, ClientEditable] public Vector3 VectorValue { get; set; }
	[Property, ClientEditable, Title( "Angle (pitch, yaw, roll)" )] public Vector3 AngleValue { get; set; }
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	public SWConstantSlots Slots { get; private set; } = new SWConstantSlots();
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 1" )] public SWConstantKind Type1
	{
		get => Slots.TypeAt( 0 );
		set => SetSlot( 0, value, Value1 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 1" )] public string Value1
	{
		get => Slots.SourceAt( 0 );
		set => SetSlot( 0, Type1, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 2" )] public SWConstantKind Type2
	{
		get => Slots.TypeAt( 1 );
		set => SetSlot( 1, value, Value2 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 2" )] public string Value2
	{
		get => Slots.SourceAt( 1 );
		set => SetSlot( 1, Type2, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 3" )] public SWConstantKind Type3
	{
		get => Slots.TypeAt( 2 );
		set => SetSlot( 2, value, Value3 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 3" )] public string Value3
	{
		get => Slots.SourceAt( 2 );
		set => SetSlot( 2, Type3, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 4" )] public SWConstantKind Type4
	{
		get => Slots.TypeAt( 3 );
		set => SetSlot( 3, value, Value4 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 4" )] public string Value4
	{
		get => Slots.SourceAt( 3 );
		set => SetSlot( 3, Type4, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 5" )] public SWConstantKind Type5
	{
		get => Slots.TypeAt( 4 );
		set => SetSlot( 4, value, Value5 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 5" )] public string Value5
	{
		get => Slots.SourceAt( 4 );
		set => SetSlot( 4, Type5, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 6" )] public SWConstantKind Type6
	{
		get => Slots.TypeAt( 5 );
		set => SetSlot( 5, value, Value6 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 6" )] public string Value6
	{
		get => Slots.SourceAt( 5 );
		set => SetSlot( 5, Type6, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 7" )] public SWConstantKind Type7
	{
		get => Slots.TypeAt( 6 );
		set => SetSlot( 6, value, Value7 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 7" )] public string Value7
	{
		get => Slots.SourceAt( 6 );
		set => SetSlot( 6, Type7, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 8" )] public SWConstantKind Type8
	{
		get => Slots.TypeAt( 7 );
		set => SetSlot( 7, value, Value8 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 8" )] public string Value8
	{
		get => Slots.SourceAt( 7 );
		set => SetSlot( 7, Type8, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 9" )] public SWConstantKind Type9
	{
		get => Slots.TypeAt( 8 );
		set => SetSlot( 8, value, Value9 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 9" )] public string Value9
	{
		get => Slots.SourceAt( 8 );
		set => SetSlot( 8, Type9, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 10" )] public SWConstantKind Type10
	{
		get => Slots.TypeAt( 9 );
		set => SetSlot( 9, value, Value10 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 10" )] public string Value10
	{
		get => Slots.SourceAt( 9 );
		set => SetSlot( 9, Type10, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 11" )] public SWConstantKind Type11
	{
		get => Slots.TypeAt( 10 );
		set => SetSlot( 10, value, Value11 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 11" )] public string Value11
	{
		get => Slots.SourceAt( 10 );
		set => SetSlot( 10, Type11, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 12" )] public SWConstantKind Type12
	{
		get => Slots.TypeAt( 11 );
		set => SetSlot( 11, value, Value12 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 12" )] public string Value12
	{
		get => Slots.SourceAt( 11 );
		set => SetSlot( 11, Type12, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 13" )] public SWConstantKind Type13
	{
		get => Slots.TypeAt( 12 );
		set => SetSlot( 12, value, Value13 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 13" )] public string Value13
	{
		get => Slots.SourceAt( 12 );
		set => SetSlot( 12, Type13, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 14" )] public SWConstantKind Type14
	{
		get => Slots.TypeAt( 13 );
		set => SetSlot( 13, value, Value14 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 14" )] public string Value14
	{
		get => Slots.SourceAt( 13 );
		set => SetSlot( 13, Type14, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 15" )] public SWConstantKind Type15
	{
		get => Slots.TypeAt( 14 );
		set => SetSlot( 14, value, Value15 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 15" )] public string Value15
	{
		get => Slots.SourceAt( 14 );
		set => SetSlot( 14, Type15, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 16" )] public SWConstantKind Type16
	{
		get => Slots.TypeAt( 15 );
		set => SetSlot( 15, value, Value16 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 16" )] public string Value16
	{
		get => Slots.SourceAt( 15 );
		set => SetSlot( 15, Type16, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 17" )] public SWConstantKind Type17
	{
		get => Slots.TypeAt( 16 );
		set => SetSlot( 16, value, Value17 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 17" )] public string Value17
	{
		get => Slots.SourceAt( 16 );
		set => SetSlot( 16, Type17, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 18" )] public SWConstantKind Type18
	{
		get => Slots.TypeAt( 17 );
		set => SetSlot( 17, value, Value18 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 18" )] public string Value18
	{
		get => Slots.SourceAt( 17 );
		set => SetSlot( 17, Type18, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 19" )] public SWConstantKind Type19
	{
		get => Slots.TypeAt( 18 );
		set => SetSlot( 18, value, Value19 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 19" )] public string Value19
	{
		get => Slots.SourceAt( 18 );
		set => SetSlot( 18, Type19, value );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Type 20" )] public SWConstantKind Type20
	{
		get => Slots.TypeAt( 19 );
		set => SetSlot( 19, value, Value20 );
	}
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Value 20" )] public string Value20
	{
		get => Slots.SourceAt( 19 );
		set => SetSlot( 19, Type20, value );
	}

	string[] _strings = new string[SWConstantSlots.Count];
	SWLink[] _kinds = new SWLink[SWConstantSlots.Count];
	SWOutput[] _numbers = new SWOutput[SWConstantSlots.Count];
	Vector3[] _vectors = new Vector3[SWConstantSlots.Count];
	float[] _values = new float[SWConstantSlots.Count];
	int _portRevision;
	protected override int Layout => _portRevision;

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
	void SetSlot( int i, SWConstantKind type, string source )
	{
		source = source ?? "";
		if ( !Enum.IsDefined( type ) || (Slots.TypeAt( i ) == type && Slots.SourceAt( i ) == source) ) return;
		var kind = EffectiveKind( type, source );
		// Twenty slots cannot be packed into the old 32-bit layout key.
		bool changed = string.IsNullOrWhiteSpace( Slots.SourceAt( i ) ) != string.IsNullOrWhiteSpace( source )
			|| kind != EffectiveKind( Slots.TypeAt( i ), Slots.SourceAt( i ) );
		var previous = changed ? BeforePortEdit() : null;
		Slots.Set( i, type, source );
		if ( changed ) _portRevision++;
		string value = SWText.Clip( source.Substring( type == SWConstantKind.Number ? source.IndexOf( ':' ) + 1 : 0 ), 256 );
		_strings[i] = value;
		_kinds[i] = kind == SWConstantKind.Vector ? SWLink.Vector : kind == SWConstantKind.Angle ? SWLink.Angle : kind == SWConstantKind.Text ? SWLink.Text : SWLink.Number;
		if ( _kinds[i] == SWLink.Number ) _values[i] = Parse(value);
		if ( _kinds[i] == SWLink.Vector || _kinds[i] == SWLink.Angle )
		{
			var parts = value.Split(',');
			_vectors[i] = parts.Length==3 ? new Vector3(Parse(parts[0]),Parse(parts[1]),Parse(parts[2])) : Vector3.Zero;
		}
		if ( previous != null ) OutputsChanged( previous );
	}

	public string TextAt( int slot ) => slot >= 3 && slot < 3 + SWConstantSlots.Count ? _strings[slot-3] : "";
	public override Vector3 PositionAt( int slot ) => slot >= 3 && slot < 3 + SWConstantSlots.Count ? _vectors[slot-3] : slot==1 ? VectorValue : AngleValue;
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
		for ( int i = 0; i < SWConstantSlots.Count; i++ )
		{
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
			for ( int i = 0; i < SWConstantSlots.Count; i++ )
			{
				if ( string.IsNullOrWhiteSpace(Slots.SourceAt( i )) ) continue;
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
