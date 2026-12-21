// SWPlaceRanger SWRanger
Spawn( "SWPlaceTextScreen", -75, 12 );
Spawn( "SWPlaceMeasure", -75, -16 );
Spawn( "SWPlaceEmarker", 75, 12 );
var message = scene.GetAllComponents<SWTextScreen>().First();
var measure = scene.GetAllComponents<SWMeasure>().First();
var marker = scene.GetAllComponents<SWMarker>().First();
// SOURCES
place.ShowLaser = false;
place.OutputMotion = place.OutputColour = place.OutputSteamId = place.OutputIds = place.OutputDistance = true;
place.Distance = 100;
// PREVIEW
foreach ( bool enabled in new[] { false, true } )
{
	place.OutputMotion = place.OutputColour = place.OutputSteamId = enabled;
	Verify( help, place );
	Expect( d.OutputMotion, "preview" );
}
// ACTIONS
if ( n == 39 )
{
	b.WorldPosition = d.WorldPosition + d.WorldRotation.Up * 54;
	Link( d, "X", c, "Out", true );
	Link( marker, "Ranger", d, "RangerData" );
	Link( sink, "A", d, "Hit" );
	Link( lamp, "A", d, "Vel X" );
	Link( measure, "A", d, "Col RGB" );
	Link( message, "Source", d, "SteamID" );
}
if ( n == 61 )
{
	Expect( sink.A == 1 && marker.Marked.IsValid() && Lines() == 6, "contact" );
	place.OutputMotion = place.OutputColour = place.OutputSteamId = false;
	Apply();
}
if ( n == 110 )
{
	Expect( Lines() == 3 && !lamp.Wired( "A" ) && !message.Wired( "Source" ) && !measure.Wired( "A" ) && SWCable.At( d, "X" ).Anchors.Count == 1, "cleanup" );
	var tab = Tab();
	var help = Help( tab );
	var switches = tab.Descendants.OfType<Sandbox.UI.SwitchControl>().ToList();
	for ( int i = 5; i < 15; i++ )
	{
		switches[i].Value = false;
		Verify( help, d );
		switches[i].Value = true;
		Verify( help, d );
	}
	Expect( d.OutputMotion && d.OutputIds && d.OutputColour && d.OutputSteamId, "inspector" );
	d.Distance = 10;
}
if ( n == 161 )
{
	Expect( sink.A == 0 && !marker.Marked.IsValid() && d.PositionAt( 4 ).x == 255, "miss" );
	Link( lamp, "A", d, "Vel X" );
	Link( measure, "A", d, "Col RGB" );
	Link( message, "Source", d, "SteamID" );
}
if ( n == 219 ) Expect( Lines() == 6 && lamp.A == 0, "rewire" );
