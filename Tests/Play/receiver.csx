// SWPlaceTextreceiver SWTextReceiver
Spawn( "SWPlaceTextScreen", -75, 12 );
var display = scene.GetAllComponents<SWTextScreen>().First();
// SOURCES
place.LuaPatterns = true;
place.Matches = "go\n(%d+)";
place.Prefix = "";
place.IgnoreCase = true;
// PREVIEW
foreach ( string rules in new[] { "", "start", "go", "go\n(%d+)" } )
{
	place.Matches = rules;
	Verify( help, place );
	Expect( d.Matches == "go\n(%d+)", "preview" );
}
// ACTIONS
if ( n == 39 )
{
	Link( lamp, "A", d, "Match 2" );
	Link( sink, "A", d, "Match 1", true );
	Link( display, "Source", d, "Matches 2" );
	d.ReceiveFrom( "GO 42", player.GameObject );
}
if ( n == 62 )
{
	Expect( lamp.A == 1 && sink.A == 1 && display.Content == "42", "capture" );
	place.Matches = "win";
	Apply();
}
if ( n == 112 )
{
	d.Receive( "win 11" );
	Expect( !lamp.Wired( "A" ) && !display.Wired( "Source" ) && Lines() == 1 && sink.A == 1 && SWCable.At( sink, "A" ).Anchors.Count == 1, "retired" );
	var tab = Tab();
	var help = Help( tab );
	var sw = tab.Descendants.OfType<Sandbox.UI.SwitchControl>().Last();
	foreach ( bool mode in new[] { false, true } )
	{
		sw.Value = mode;
		Verify( help, d );
		Expect( d.LuaPatterns == mode, "mode" );
	}
	d.Matches = "[";
	d.Receive( "test" );
	Expect( d.TextAt( 25 ).Length > 0, "error" );
	d.Clear();
	d.Matches = "go\n(%d+)";
	Verify( help, d );
}
if ( n == 168 )
{
	Expect( !display.Wired( "Source" ) && lamp.A == 0, "reverse" );
	Link( lamp, "A", d, "Match 2" );
	Link( display, "Source", d, "Matches 2" );
	d.Receive( "go 7" );
}
if ( n == 221 ) Expect( lamp.A == 1 && display.Content == "7" && Lines() == 3, "rewire" );
