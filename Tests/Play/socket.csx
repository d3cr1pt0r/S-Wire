// SWPlaceSocket SWSocketDevice
Spawn( "SWPlacePlug", -62, 0 );
Spawn( "SWPlaceArray", -65, 24 );
Spawn( "SWPlaceDhdd", -65, -24 );
var peer = scene.GetAllComponents<SWPlug>().First();
var source = scene.GetAllComponents<SWArray>().First( x => x.DeviceName == "Array Gate" );
var dest = scene.GetAllComponents<SWDupeDrive>().First();
peer.Channel = 60;
peer.ArrayInput = false;
peer.JoinDistance = 99;
float releasedAt = 0;
// SOURCES
place.Channel = 60;
place.JoinDistance = 99;
place.ArrayInput = false;
// PREVIEW
place.ArrayInput = true;
Verify( help, place );
place.ArrayInput = false;
Verify( help, place );
Expect( !d.ArrayInput, "preview" );
// ACTIONS
if ( n == 40 )
{
	Link( d, "Eject", c, "Out", true );
	Link( lamp, "A", d, "Connected" );
	Link( d, "A", b );
	Link( peer, "H", a );
	Link( sink, "A", d, "H" );
}
if ( n == 60 )
{
	Expect( peer.Lines[0].Value == 4 && sink.A == 1 && lamp.A == 1, "letters" );
	place.ArrayInput = true;
	Apply();
}
if ( n == 111 )
{
	Expect( peer.Lines[0].Value == 0 && !sink.Wired( "A" ) && !d.Wired( "A" ) && lamp.A == 1 && Lines() == 3, "attached" );
	Verify( Help( Tab() ), d );
	source.WriteCell( 1, 4 );
	Link( d, "In", source, "Array" );
	Link( dest, "Data", d, "Out" );
}
if ( n == 145 )
{
	Expect( peer.Lines[0].Value == 4 && dest.Read( 8 ) == 1, "mixed" );
	peer.ArrayInput = true;
	Link( peer, "In", source, "Array" );
	source.WriteCell( 11, 92 );
}
if ( n == 158 )
{
	Expect( dest.Read( 11 ) == 92 && peer.NumericArray.Count == 11 && peer.NumericArray[10] == 92, "array pair" );
	c.Value = 1;
}
if ( n == 176 )
{
	Expect( lamp.A == 0 && peer.Lines[0].Value == 0 && dest.CountUsed == 0, "ejection" );
	c.Value = 0;
	releasedAt = Time.Now;
}
if ( n == 204 )
{
	// Allow a full 100 ms pairing scan plus signal propagation at high FPS.
	if ( Time.Now - releasedAt < 0.2f ) { n--; return; }
	Log.Info( "PortPlay reattach after " + (Time.Now - releasedAt) + " s, Connected " + lamp.A );
	Expect( lamp.A == 1 && dest.Read( 11 ) == 92, "reattach" );
	var tab = Tab();
	tab.Descendants.OfType<Sandbox.UI.SwitchControl>().First().Value = false;
	Verify( Help( tab ), d );
}
if ( n == 219 )
{
	Expect( !d.ArrayInput && !dest.Wired( "Data" ) && SWCable.At( d, "Eject" ).Anchors.Count == 1, "remove array" );
	Link( d, "A", b );
}
if ( n == 241 ) Expect( peer.NumericArray[0] == 4 && d.Lines[0].Value == 4, "reverse mixed" );
if ( n == 273 ) Expect( !peer.Peer.IsValid() && peer.NumericArray.Count == 0, "peer loss" );
