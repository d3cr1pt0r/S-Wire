// SWPlaceButton SWButton
place.Toggle = true;
place.OutputEntity = true;
place.OnValue = 1;
place.OffValue = 0;
// PREVIEW
for ( int i = 0; i <= 4; i++ )
{
	place.Toggle = (i & 1) != 0;
	place.OutputEntity = (i & 2) != 0;
	Verify( help, place );
	Expect( d.Toggle && d.OutputEntity, "preview" );
}
// ACTIONS
if ( n == 39 )
{
	Link( sink, "A", d, "Out", true );
	Link( lamp, "A", d, "EntID" );
	d.UseRequest( player, 1 );
}
if ( n == 51 )
{
	d.UseRequest( player, 0 );
	Expect( d.Pushed && d.EntityAt( 1 ) == player.GameObject && lamp.A != 0, "activator" );
	Link( d, "Set", a );
}
if ( n == 61 )
{
	Expect( d.Pushed && sink.A == 1 && Lines() == 3, "set" );
	place.Toggle = false;
	place.OutputEntity = false;
	Apply();
}
if ( n == 115 )
{
	Expect( !d.Wired( "Set" ) && !lamp.Wired( "A" ) && !d.Pushed && Lines() == 1 && SWCable.At( sink, "A" ).Anchors.Count == 1, "retired" );
	var tab = Tab();
	var help = Help( tab );
	var switches = tab.Descendants.OfType<Sandbox.UI.SwitchControl>().ToList();
	for ( int i = 0; i < 4; i++ )
	{
		switches[0].Value = (i & 1) != 0;
		switches[1].Value = i >= 2;
		Verify( help, d );
		Expect( d.Toggle == ((i & 1) != 0) && d.OutputEntity == (i >= 2), "inspector " + i );
	}
}
if ( n == 160 )
{
	Expect( !d.Wired( "Set" ) && !lamp.Wired( "A" ), "reverse" );
	Link( d, "Set", b );
}
if ( n == 205 ) Expect( sink.A == 1 && Lines() == 2, "rewired" );
