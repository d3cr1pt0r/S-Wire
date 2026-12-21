// SWPlaceVectorGate SWVectorGate
Spawn( "SWPlaceVector", -65, 14 );
var left = scene.GetAllComponents<SWVector>().Last();
left.Offset = new Vector3( 3, 4, 0 );
Spawn( "SWPlaceVector", -65, -14 );
var right = scene.GetAllComponents<SWVector>().Last();
right.Offset = new Vector3( 1, 2, 0 );
// SOURCES
place.Operation = SWVectorOp.Clamp;
// PREVIEW
for ( int i = 0; i <= 35; i++ )
{
	tab.PickGate( place.ToolId, i % 35 );
	Verify( help, place );
	Expect( d.Operation == SWVectorOp.Clamp, "preview" );
}
// ACTIONS
if ( n == 44 )
{
	Link( d, "A", left, "Vector", true );
	Link( d, "Min", c );
	Link( d, "Max", b );
	Link( sink, "A", d, "Magnitude" );
	Link( lamp, "A", d, "X" );
}
if ( n == 60 )
{
	Expect( sink.A == 5 && lamp.A == 3 && Lines() == 5, "numbers" );
	place.Operation = SWVectorOp.ClampVectors;
	Apply();
}
if ( n == 110 )
{
	Expect( !d.Wired( "Min" ) && !d.Wired( "Max" ) && Lines() == 3 && SWCable.At( d, "A" ).Anchors.Count == 1, "vectors" );
	Link( d, "Max", right, "Vector" );
}
if ( n == 134 )
{
	Expect( lamp.A == 1 && d.Sample.y == 2, "component bounds" );
	var tab = Tab();
	var help = Help( tab );
	for ( int i = 34; i >= 0; i-- )
	{
		Choose( tab, ((SWVectorOp)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Operation == i, "operation " + i );
	}
	Choose( tab, "RandomUnit" );
}
if ( n == 158 )
{
	Expect( Lines() == 0 && !sink.Wired( "A" ) && !d.Wired( "A" ), "reverse" );
	Link( sink, "A", d, "Magnitude" );
}
if ( n == 202 )
{
	Expect( MathF.Abs( sink.A - 1 ) < 0.0001f, "random" );
	Choose( Tab(), "Clamp" );
	Link( d, "A", left, "Vector" );
	Link( d, "Max", b );
}
if ( n == 232 ) Expect( sink.A == 5, "rewired" );
