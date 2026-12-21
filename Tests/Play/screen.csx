// SWPlaceScreen SWScreen
place.TwoRows = true;
place.Caption = "Load";
place.SecondLabel = "Spare";
place.RoundDown = true;
// PREVIEW
foreach ( bool rows in new[] { false, true, false } )
{
	place.TwoRows = rows;
	place.SecondLabel = rows ? "Fuel" : "Spare";
	Verify( help, place );
	Expect( d.TwoRows && d.SecondLabel == "Spare", "preview" );
}
// ACTIONS
if ( n == 39 )
{
	a.Value = -1.2f;
	Link( d, "A", a, "Out", true );
	Link( d, "B", b );
	Link( d, "Hold", c );
}
if ( n == 54 )
{
	Expect( d.First == -2 && d.Second == 4 && d.Display.Text.Contains( "Spare" ), "two rows" );
	c.Value = 1;
}
if ( n == 62 )
{
	Apply();
	a.Value = 12;
	b.Value = 17;
}
if ( n == 113 )
{
	Expect( Lines() == 2 && d.First == -2 && d.B == 0 && d.Second == 0 && !d.Display.Text.Contains( "Spare" ) && SWCable.At( d, "A" ).Anchors.Count == 1, "held" );
	var tab = Tab();
	var help = Help( tab );
	var sw = tab.Descendants.OfType<Sandbox.UI.SwitchControl>().Last();
	foreach ( bool rows in new[] { true, false, true } )
	{
		sw.Value = rows;
		Verify( help, d );
		Expect( d.TwoRows == rows && !d.Wired( "B" ), "inspector" );
	}
	c.Value = 0;
}
if ( n == 165 )
{
	Expect( d.First == 12 && d.Second == 0, "release" );
	Link( d, "B", b );
}
if ( n == 207 ) Expect( d.Second == 17 && Lines() == 3, "rewire" );
