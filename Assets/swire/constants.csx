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

[Icon( "pin" ), Title( "Wire Value Bank" )]
public sealed class SWConstants : SWTextSource
{
	public override string DeviceName => "Value Bank";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public string OutputNames { get; set; } = "";
	[Property, ClientEditable] public Vector3 VectorValue { get; set; }
	[Property, ClientEditable, Title( "Angle (pitch, yaw, roll)" )] public Vector3 AngleValue { get; set; }
	public override Vector3 PositionAt( int slot ) => slot == 1 ? VectorValue : AngleValue;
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
