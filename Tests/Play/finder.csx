// SWPlaceTargetFinder SWFinder
Spawn( "SWPlaceLocator", 64, 15 );
Spawn( "SWPlaceLocator", 64, -20 );
Spawn( "SWPlaceLocator", 89, 0 );
Spawn( "SWPlaceBeacon", -64, 22 );
var sensor = scene.GetAllComponents<SWBeacon>().First();
// SOURCES
place.Locators = true;
place.Players = false;
place.HighlightTargets = true;
place.ScanInterval = 0.1f;
place.MaxTargets = 2;
// PREVIEW
foreach ( int count in new[] { 1, 10, 2 } )
{
	place.MaxTargets = count;
	Verify( help, place );
	Expect( d.MaxTargets == 2, "preview" );
}
// ACTIONS
if ( n == 40 )
{
	Link( d, "Hold", c, "Out", true );
	Link( d, "2-NextTarget", c );
	Link( d, "2-HoldTarget", a );
	Link( sensor, "Target", d, "2" );
	Link( lamp, "A", d, "2" );
	Link( sink, "A", d, "1" );
}
if ( n == 60 )
{
	Expect( lamp.A == 1 && sink.A == 1 && sensor.Target.IsValid() && d.Highlights.Count == 2, "selected" );
	place.MaxTargets = 1;
	Apply();
}
if ( n == 114 )
{
	Expect( Lines() == 2 && !d.Wired( "2-HoldTarget" ) && !d.Wired( "2-NextTarget" ) && !lamp.Wired( "A" ) && !sensor.Target.IsValid() && !scene.GetAllComponents<SWChannelSource>().Any() && d.Highlights.Count == 1, "retired" );
	var tab = Tab();
	var help = Help( tab );
	foreach ( int count in new[] { 2, 1, 2 } )
	{
		tab.Descendants.OfType<Sandbox.UI.SliderControl>().First().Value = count;
		Verify( help, d );
		Expect( d.MaxTargets == count, "inspector" );
	}
}
if ( n == 163 )
{
	Expect( d.EntityAt( 2 ).IsValid() && !lamp.Wired( "A" ) && SWCable.At( d, "Hold" ).Anchors.Count == 1, "reacquired" );
	Link( sensor, "Target", d, "2_Pos" );
	Link( lamp, "A", d, "2" );
}
if ( n == 216 ) Expect( sensor.Magnitude.Value > 0 && lamp.A == 1 && Lines() == 4, "rewire" );
