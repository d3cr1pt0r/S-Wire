// SWPlaceMulti SWMulti
place.Operation = SWFold.Select;
// PREVIEW
for ( int i = 0; i <= 12; i++ )
{
	tab.PickGate( place.ToolId, i % 12 );
	Verify( help, place );
	Expect( d.Operation == SWFold.Select, "preview" );
}
// ACTIONS
if ( n == 38 ) a.Value = 8;
if ( n == 46 )
{
	Link( d, "Choice", a );
	Link( d, "B", c );
	Link( d, "H", b, "Out", true );
	Link( sink, "A", d );
	Link( lamp, "A", d );
}
if ( n == 60 )
{
	Expect( sink.A == 4 && lamp.A == 4 && Lines() == 5, "Select H" );
	place.Operation = SWFold.Average;
	Apply();
}
if ( n == 114 )
{
	Expect( !d.Wired( "Choice" ) && a.Out.Connections.Count == 0 && Lines() == 4 && sink.A == 2 && lamp.A == 2, "average" );
	var tab = Tab();
	var help = Help( tab );
	for ( int i = 0; i < 12; i++ )
	{
		Choose( tab, ((SWFold)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Operation == i, "operation " + i );
	}
	a.Value = 8.5f;
}
if ( n == 158 )
{
	Expect( sink.A == 0 && SWCable.At( d, "H" ).Anchors.Count == 1, "retained bend" );
	Link( d, "Choice", a );
}
if ( n == 208 ) Expect( sink.A == 4 && lamp.A == 4 && Lines() == 5, "rewired" );
