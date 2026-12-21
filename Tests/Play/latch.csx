// SWPlaceLatch SWLatch
place.Mode = SWLatchMode.ToggleWhile;
// PREVIEW
for ( int i = 0; i <= 6; i++ )
{
	place.Mode = (SWLatchMode)(i % 6);
	Verify( help, place );
	Expect( d.Mode == SWLatchMode.ToggleWhile, "isolated Q" );
}
// ACTIONS
if ( n == 46 )
{
	Link( sink, "A", d );
	Link( lamp, "A", d );
	Link( d, "OnValue", b );
	Link( d, "OffValue", c );
	Link( d, "While", a );
	Link( d, "Clk", a, "Out", true );
}
if ( n == 60 )
{
	Expect( sink.A == 4 && lamp.A == 4 && Lines() == 6, "enabled" );
	place.Mode = SWLatchMode.Toggle;
	Apply();
}
if ( n == 116 )
{
	var tab = Tab();
	var help = Help( tab );
	Expect( !d.Wired( "While" ) && Lines() == 5 && sink.A == 4 && SWCable.At( d, "Clk" ).Anchors.Count == 1, "held Clk" );
	for ( int i = 5; i >= 0; i-- )
	{
		Choose( tab, ((SWLatchMode)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Mode == i, "inspector " + i );
	}
	a.Value = 0;
}
if ( n == 140 ) { Link( d, "Data", b ); Link( d, "Clk", a ); }
if ( n == 154 ) a.Value = 1;
if ( n == 170 ) b.Value = 7;
if ( n == 190 ) { Expect( sink.A == 4, "edge" ); Choose( Tab(), "Transparent" ); }
if ( n == 215 ) Expect( sink.A == 7 && lamp.A == 7 && Lines() == 4, "transparent" );
