// SWPlaceCalendar SWCalendar
place.Operation = SWCalendarOp.ServerTime;
// PREVIEW
for ( int i = 0; i <= 4; i++ )
{
	tab.PickGate( place.ToolId, i % 4 );
	Verify( help, place );
	Expect( d.Operation == SWCalendarOp.ServerTime, "preview" );
}
// ACTIONS
if ( n == 40 )
{
	a.Value = -1;
	b.Value = 3723;
	c.Value = 741738;
	Link( d, "Clk", a );
	Link( sink, "A", d, "Out", true );
	Link( lamp, "A", d );
}
if ( n == 60 )
{
	Expect( sink.A > 0 && lamp.A > 0 && Lines() == 3, "server" );
	place.Operation = SWCalendarOp.OsTime;
	Apply();
}
if ( n == 110 )
{
	Expect( !d.Wired( "Clk" ) && Lines() == 2 && sink.A >= 0 && sink.A < 86400 && SWCable.At( sink, "A" ).Anchors.Count == 1, "OS Time" );
	var tab = Tab();
	var help = Help( tab );
	Choose( tab, "OsDate" );
	Verify( help, d );
}
if ( n == 134 )
{
	Expect( sink.A > 700000 && d.Out.Connections.Count == 2, "OS Date" );
	Choose( Tab(), "TimeDateDecoder" );
	Verify( Help( Tab() ), d );
}
if ( n == 150 )
{
	Expect( !sink.Wired( "A" ) && !lamp.Wired( "A" ) && d.Out.Connections.Count == 0 && Lines() == 0, "fan-out" );
	Link( d, "Time", b );
	Link( d, "Date", c );
	Link( sink, "A", d, "Hours" );
	Link( lamp, "A", d, "Day" );
}
if ( n == 184 )
{
	Expect( sink.A == 1 && lamp.A == 222 && d.Minutes.Value == 2 && d.Seconds.Value == 3 && d.Year.Value == 2026, "decoder" );
	Choose( Tab(), "ServerTime" );
	Verify( Help( Tab() ), d );
}
if ( n == 205 )
{
	Expect( Lines() == 0 && !d.Wired( "Clk" ) && !sink.Wired( "A" ), "reverse" );
	Link( d, "Clk", a );
	Link( sink, "A", d );
}
if ( n == 230 ) Expect( sink.A > 0, "rewired" );
