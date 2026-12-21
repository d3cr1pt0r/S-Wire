// SWPlaceMeasure SWMeasure
Spawn( "SWPlaceVector", -65, 14 );
var left = scene.GetAllComponents<SWVector>().Last();
left.Offset = new Vector3( 3, 4, 0 );
Spawn( "SWPlaceVector", -65, -14 );
var right = scene.GetAllComponents<SWVector>().Last();
right.Offset = Vector3.Forward;
// SOURCES
place.Operation = SWMeasureOp.Dot;
// PREVIEW
for ( int i = 0; i <= 11; i++ )
{
	tab.PickGate( place.ToolId, i % 11 );
	Verify( help, place );
	Expect( d.Operation == SWMeasureOp.Dot, "preview" );
}
// ACTIONS
if ( n == 46 )
{
	Link( d, "A", left, "Vector", true );
	Link( d, "B", right, "Vector" );
	Link( sink, "A", d );
	Link( lamp, "A", d );
}
if ( n == 60 )
{
	Expect( sink.A == 3 && lamp.A == 3 && Lines() == 4, "dot" );
	place.Operation = SWMeasureOp.Length;
	Apply();
	right.Offset = Vector3.Forward * 2;
}
if ( n == 114 )
{
	Expect( !d.Wired( "B" ) && d.B == null && Lines() == 3 && sink.A == 5 && lamp.A == 5, "length" );
	var tab = Tab();
	var help = Help( tab );
	for ( int i = 10; i >= 1; i-- )
	{
		Choose( tab, ((SWMeasureOp)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Operation == i, "operation " + i );
	}
}
if ( n == 158 )
{
	Expect( sink.A == 0 && SWCable.At( d, "A" ).Anchors.Count == 1, "retained bend" );
	Link( d, "B", right, "Vector" );
}
if ( n == 208 ) Expect( sink.A == 6 && lamp.A == 6 && Lines() == 4, "rewired" );
