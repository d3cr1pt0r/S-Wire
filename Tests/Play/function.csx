// SWPlaceFunction SWFunction
place.Operation = SWUnaryOp.Sqrt;
// PREVIEW
for ( int i = 0; i <= 28; i++ )
{
	tab.PickGate( place.ToolId, i % 28 );
	Verify( help, place );
	Expect( d.Operation == SWUnaryOp.Sqrt, "preview" );
}
// ACTIONS
if ( n == 46 )
{
	Link( d, "A", b );
	Link( sink, "A", d, "Out", true );
	Link( lamp, "A", d );
}
if ( n == 60 )
{
	Expect( sink.A == 2 && lamp.A == 2 && Lines() == 3, "sqrt" );
	place.Operation = SWUnaryOp.Pi;
	Apply();
}
if ( n == 114 )
{
	Expect( !d.Wired( "A" ) && b.Out.Connections.Count == 0 && Lines() == 2 && sink.A == MathF.PI && lamp.A == MathF.PI, "constant" );
	var tab = Tab();
	var help = Help( tab );
	for ( int i = 27; i >= 0; i-- )
	{
		Choose( tab, ((SWUnaryOp)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Operation == i, "operation " + i );
	}
	b.Value = 7;
}
if ( n == 158 )
{
	Expect( sink.A == 0 && SWCable.At( sink, "A" ).Anchors.Count == 1, "retained bend" );
	Link( d, "A", b );
}
if ( n == 208 ) Expect( sink.A == 7 && lamp.A == 7 && Lines() == 3, "rewired" );
