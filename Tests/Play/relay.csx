// SWPlaceRelay SWRelay
place.Poles = place.Throws = 2;
// PREVIEW
for ( int i = 0; i < 5; i++ )
{
	place.Poles = (i & 1) + 1;
	place.Throws = ((i >> 1) & 1) + 1;
	Verify( help, place );
	Expect( d.Poles == 2 && d.Throws == 2, "preview" );
}
// ACTIONS
if ( n == 41 )
{
	Link( d, "Switch", a );
	Link( d, "1A", b, "Out", true );
	Link( d, "2A", c );
	Link( d, "1B", a );
	Link( sink, "A", d, "A" );
	Link( sink, "Hold", d, "B" );
	Link( lamp, "A", d, "B" );
}
if ( n == 61 )
{
	Expect( sink.A == 4 && lamp.A == 1 && Lines() == 7, "routed" );
	place.Throws = 1;
	place.Poles = 2;
	Apply();
}
if ( n == 112 )
{
	Expect( Lines() == 6 && !d.Wired( "2A" ) && lamp.A == 1, "moved" );
	var tab = Tab();
	var help = Help( tab );
	tab.Descendants.OfType<Sandbox.UI.SliderControl>().First().Value = 1;
	Verify( help, d );
	c.Value = 9;
}
if ( n == 146 )
{
	Expect( d.Poles == 1 && !lamp.Wired( "A" ) && !sink.Wired( "Hold" ) && Lines() == 3 && SWCable.At( d, "1A" ).Anchors.Count == 1, "B fanout" );
	var tab = Tab();
	tab.Descendants.OfType<Sandbox.UI.SliderControl>().First().Value = 2;
	tab.Descendants.OfType<Sandbox.UI.SliderControl>().Skip( 1 ).First().Value = 2;
	Verify( Help( tab ), d );
	a.Value = 2;
}
if ( n == 180 )
{
	Expect( sink.A == 0 && !d.Wired( "2A" ), "reverse" );
	Link( d, "2A", c );
}
if ( n == 218 ) Expect( sink.A == 9 && Lines() == 4, "rewire" );
