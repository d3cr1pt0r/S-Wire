// SWPlaceRadio SWRadio
Spawn( "SWPlaceRadio", -62, 0 );
var peer = scene.GetAllComponents<SWRadio>().First();
// SOURCES
place.Signals = 4;
place.Secure = false;
place.Channel = 1;
// PREVIEW
foreach ( int count in new[] { 1, 32, 4 } )
{
	place.Signals = count;
	Verify( help, place );
	Expect( d.Signals == 4, "preview" );
}
// ACTIONS
if ( n == 43 )
{
	Link( d, "Channel", a, "Out", true );
	Link( d, "1", c );
	Link( d, "4", b );
	Link( lamp, "A", d, "4" );
	Link( sink, "A", peer, "4" );
	peer.WriteCell( 3, 10 );
}
if ( n == 61 )
{
	Expect( lamp.A == 10 && sink.A == 4, "pair" );
	place.Signals = 1;
	Apply();
	b.Value = 8;
}
if ( n == 110 )
{
	Expect( !lamp.Wired( "A" ) && !d.Wired( "4" ) && Lines() == 3 && sink.A == 0 && SWCable.At( d, "Channel" ).Anchors.Count == 1, "both directions" );
	var tab = Tab();
	var help = Help( tab );
	foreach ( int count in new[] { 32, 1, 4 } )
	{
		tab.Descendants.OfType<Sandbox.UI.SliderControl>().First().Value = count;
		Verify( help, d );
		Expect( d.Signals == count && !d.Wired( "4" ), "inspector" );
	}
}
if ( n == 160 )
{
	Expect( sink.A == 0, "old source" );
	Link( d, "4", b );
	Link( lamp, "A", d, "4" );
	peer.WriteCell( 3, 14 );
}
if ( n == 214 ) Expect( sink.A == 8 && lamp.A == 14, "transmit" );
