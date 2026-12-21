// SWPlaceColorer SWColorer
place.OutputColour = false;
place.Length = 100;
// PREVIEW
foreach ( bool split in new[] { true, false } )
{
	place.OutputColour = split;
	Verify( help, place );
	Expect( !d.OutputColour, "preview" );
}
// ACTIONS
if ( n == 61 || n == 115 || n == 225 ) Log.Info( $"PortPlay {n} sink {sink.A} lamp {lamp.A} lines {Lines()} laser {d.ShowLaser}" );
if ( n == 39 )
{
	b.WorldPosition = d.WorldPosition + d.WorldRotation.Up * 54;
	Link( d, "R", a, "Out", true );
	Link( d, "Fire", a );
	Link( sink, "A", d );
	Link( lamp, "A", d );
}
if ( n == 61 )
{
	Expect( sink.A == 1 && Lines() == 5, "hit" );
	place.OutputColour = true;
	Apply();
}
if ( n == 115 )
{
	Expect( !lamp.Wired( "A" ) && !sink.Wired( "A" ) && Lines() == 3 && SWCable.At( d, "R" ).Anchors.Count == 1, "drop Out" );
	Link( sink, "A", d, "R" );
}
if ( n == 146 )
{
	Expect( sink.A == 1 && d.G.Value == 255, "paint" );
	b.WorldPosition += d.WorldRotation.Right * 110;
	d.Length = 12;
}
if ( n == 187 )
{
	Expect( sink.A == 255, "miss" );
	var tab = Tab();
	var help = Help( tab );
	var sw = tab.Descendants.OfType<Sandbox.UI.SwitchControl>().Last();
	foreach ( bool split in new[] { false, true, false } )
	{
		sw.Value = split;
		Verify( help, d );
		Expect( d.OutputColour == split && !sink.Wired( "A" ), "reverse" );
	}
	Link( sink, "A", d );
}
if ( n == 225 ) Expect( sink.A == 0 && Lines() == 4, "rewire" );
