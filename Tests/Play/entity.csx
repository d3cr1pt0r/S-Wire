// SWPlaceEntityGate SWEntityGate
Spawn( "SWPlaceEmarker", -65, 14 );
var marker = scene.GetAllComponents<SWMarker>().Last();
Spawn( "SWPlaceVectorGate", -65, -14 );
var vector = scene.GetAllComponents<SWVectorGate>().Last();
vector.Operation = SWVectorOp.Identity;
Spawn( "SWPlaceTextScreen", 65, 0 );
var text = scene.GetAllComponents<SWTextScreen>().Last();
// SOURCES
place.Operation = SWEntityOp.Position;
// PREVIEW
for ( int i = 0; i <= 20; i++ )
{
	tab.PickGate( place.ToolId, i % 20 );
	Verify( help, place );
	Expect( d.Operation == SWEntityOp.Position, "preview" );
}
// ACTIONS
if ( n == 43 )
{
	marker.Support = a.GameObject;
	Link( d, "A", marker, "Entity", true );
	Link( vector, "A", d, "Vector" );
	Link( sink, "A", vector, "Magnitude" );
}
if ( n == 60 )
{
	Expect( d.Sample == a.WorldPosition && Lines() == 3, "position" );
	place.Operation = SWEntityOp.Name;
	Apply();
}
if ( n == 110 )
{
	Expect( vector.A == null && Lines() == 2 && SWCable.At( d, "A" ).Anchors.Count == 1, "name" );
	Link( text, "Source", d, "Name" );
}
if ( n == 150 )
{
	Expect( text.Source.Text == a.GameObject.Name, "name result" );
	var tab = Tab();
	var help = Help( tab );
	for ( int i = 19; i >= 0; i-- )
	{
		Choose( tab, ((SWEntityOp)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Operation == i, "operation " + i );
	}
	Link( vector, "A", d, "Vector" );
}
if ( n == 184 )
{
	Expect( vector.Sample == a.WorldPosition && text.Source == null, "restored" );
	a.GameObject.Destroy();
}
if ( n == 221 ) Expect( vector.Sample == Vector3.Zero, "target lost" );
