// SWPlaceAngleGate SWAngleGate
Spawn( "SWPlaceAngleGate", -65, 14 );
var source = scene.GetAllComponents<SWAngleGate>().Last();
source.Operation = SWAngleOp.Compose;
source.Yaw = 90;
Spawn( "SWPlaceVectorGate", -65, -14 );
var vector = scene.GetAllComponents<SWVectorGate>().Last();
vector.Operation = SWVectorOp.Identity;
// SOURCES
place.Operation = SWAngleOp.Compose;
// PREVIEW
for ( int i = 0; i <= 21; i++ )
{
	tab.PickGate( place.ToolId, i % 21 );
	Verify( help, place );
	Expect( d.Operation == SWAngleOp.Compose, "preview" );
}
// ACTIONS
if ( n == 44 )
{
	Link( d, "Pitch", c );
	Link( d, "Yaw", b );
	Link( d, "Roll", a );
}
if ( n == 60 )
{
	Expect( d.Sample.y == 4 && Lines() == 3, "compose" );
	place.Operation = SWAngleOp.Decompose;
	Apply();
}
if ( n == 110 )
{
	Expect( !d.Wired( "Yaw" ) && Lines() == 0 && b.Out.Connections.Count == 0, "direction reversal" );
	Link( d, "A", source, "Angle", true );
	Link( sink, "A", d, "Yaw" );
	Link( lamp, "A", d, "Yaw" );
}
if ( n == 134 )
{
	Expect( sink.A == 90 && lamp.A == 90, "decompose" );
	Choose( Tab(), "Directions" );
	Link( vector, "A", d, "Forward" );
}
if ( n == 158 )
{
	Expect( Lines() == 2 && !sink.Wired( "A" ) && vector.Sample.y > 0.99f && SWCable.At( d, "A" ).Anchors.Count == 1, "basis" );
	var tab = Tab();
	var help = Help( tab );
	for ( int i = 20; i >= 0; i-- )
	{
		Choose( tab, ((SWAngleOp)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Operation == i, "operation " + i );
	}
	Choose( tab, "Compose" );
	Link( d, "Yaw", a );
}
if ( n == 212 ) Expect( d.Sample.y == 1 && Lines() == 1, "rewired" );
