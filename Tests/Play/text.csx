// SWPlaceText SWText
Spawn( "SWPlaceText", -64, 0 );
var source = scene.GetAllComponents<SWText>().Last();
source.Operation = SWTextOp.Literal;
source.Literal = "Wire";
Spawn( "SWPlaceTextScreen", 64, 24 );
var left = scene.GetAllComponents<SWTextScreen>().Last();
Spawn( "SWPlaceTextScreen", 64, -24 );
var right = scene.GetAllComponents<SWTextScreen>().Last();
// SOURCES
place.Operation = SWTextOp.Upper;
// PREVIEW
for ( int i = 0; i <= 20; i++ )
{
	tab.PickGate( place.ToolId, i % 20 );
	Verify( help, place );
	Expect( d.Operation == SWTextOp.Upper, "preview" );
}
// ACTIONS
if ( n == 43 )
{
	Link( d, "A", source, "String", true );
	Link( left, "Source", d, "String" );
	Link( right, "Source", d, "String" );
}
if ( n == 60 )
{
	Expect( d.Text == "WIRE" && left.Source == d && right.Source == d && Lines() == 3, "upper" );
	place.Operation = SWTextOp.Length;
	Apply();
}
if ( n == 110 )
{
	Expect( left.Source == null && right.Source == null && Lines() == 1 && d.Out.Value == 4 && SWCable.At( d, "A" ).Anchors.Count == 1, "length" );
	Link( sink, "A", d );
	Link( lamp, "A", d );
}
if ( n == 136 )
{
	Expect( sink.A == 4 && lamp.A == 4, "numeric receivers" );
	var tab = Tab();
	var help = Help( tab );
	for ( int i = 19; i >= 0; i-- )
	{
		Choose( tab, ((SWTextOp)i).ToString() );
		Verify( help, d );
		Expect( (int)d.Operation == i, "operation " + i );
	}
	Choose( tab, "Upper" );
}
if ( n == 158 )
{
	Expect( Lines() == 0 && !sink.Wired( "A" ) && !d.Wired( "A" ), "reverse" );
	Link( d, "A", source, "String" );
	Link( left, "Source", d, "String" );
}
if ( n == 222 ) Expect( left.Content == "WIRE" && Lines() == 2, "rewired" );
