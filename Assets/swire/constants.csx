[Icon( "swap_horiz" ), Title( "Wire Dual Input" )]
public sealed class SWDualInput : SWInput
{
	public override string DeviceName => "Dual Input";
	[Property, ClientEditable] public float PositiveValue { get; set; } = 1f;
	[Property, ClientEditable] public float NegativeValue { get; set; } = -1f;
	[Property, ClientEditable] public float OffValue { get; set; }

	public float Level( float input )
	{
		float end = input > 0f ? PositiveValue : NegativeValue;
		return OffValue + (end - OffValue) * MathF.Abs( input );
	}

	public override float Evaluate( float dt ) => Level( base.Evaluate( dt ) );
}

[Icon( "pin" ), Title( "Wire Value Bank" )]
public sealed class SWConstants : SWTextSource
{
	public override string DeviceName => "Value Bank";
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
	}
}
