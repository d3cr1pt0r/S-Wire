// SWPlaceHoloemitter SWHolo
Spawn( "SWPlaceHologrid", -68, 0 );
var grid = scene.GetAllComponents<SWHoloGrid>().First();
grid.StartGPS = false;
Spawn( "SWPlaceHologrid", 68, 0 );
var direct = scene.GetAllComponents<SWHoloGrid>().First( x => x != grid );
direct.StartGPS = false;
// SOURCES
place.KeepLatestDot = false;
// PREVIEW
place.KeepLatestDot = true;
Verify( help, place );
place.KeepLatestDot = false;
Verify( help, place );
Expect( !d.KeepLatestDot, "preview" );
// ACTIONS
if ( n == 41 )
{
	b.Value = 50;
	Link( d, "Local", a );
	Link( d, "Z", b, "Out", true );
	Link( sink, "A", d );
}
if ( n == 58 ) Apply();
if ( n == 112 )
{
	Expect( (d.Point - d.WorldTransform.PointToWorld( Vector3.Up * 50 )).Length < 0.1f, "initial" );
	Verify( Help( Tab() ), d );
	inventory.SetToolMode( place.ToolId );
	place.LinkRequest( d, direct.GameObject, null, false );
}
if ( n == 132 )
{
	Verify( Help( Tab() ), d );
	Expect( !d.Wired( "Local" ) && Lines() == 2 && (d.Point - direct.Project( Vector3.Up * 50 )).Length < 0.1f, "direct" );
	Link( d, "Grid", grid, "Grid" );
}
if ( n == 152 )
{
	inventory.SetToolMode( place.ToolId );
	place.LinkRequest( d, null, null, true );
}
if ( n == 168 )
{
	Expect( (d.Point - grid.Project( Vector3.Up * 50 )).Length < 0.1f, "fallback" );
	grid.UseGPS = 1;
}
if ( n == 183 )
{
	Verify( Help( Tab() ), d );
	Expect( d.FrameMode == 3 && d.Point.z == 50 && sink.A == 1, "GPS" );
	grid.GameObject.Destroy();
}
if ( n == 203 )
{
	Verify( Help( Tab() ), d );
	Expect( !d.Wired( "Grid" ) && !d.Wired( "Local" ) && d.FrameMode == 0 && SWCable.At( d, "Z" ).Anchors.Count == 1, "restore" );
	Link( d, "Local", c );
}
if ( n == 228 ) Expect( d.Point.z == 50 && Lines() == 3, "world" );
