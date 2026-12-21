// SWPlaceValues SWConstants
Spawn( "SWPlaceMeasure", -66, 14 );
var meter = scene.GetAllComponents<SWMeasure>().First();
meter.Operation = SWMeasureOp.Length;
// SOURCES
place.Type1 = SWConstantKind.Number;
place.Value1 = "9";
place.ValueA = 1;
// PREVIEW
for ( int i = 0; i <= 4; i++ )
{
	place.Type1 = (SWConstantKind)(i % 4);
	place.OutputNames = "speed, torque";
	Verify( help, place );
	Expect( d.Type1 == SWConstantKind.Number, "preview" );
}
// ACTIONS
if ( n == 43 )
{
	Link( lamp, "A", d, "Value1" );
	Link( sink, "A", d, "Value1" );
	Link( sink, "Hold", d, "A", true );
}
if ( n == 61 )
{
	Expect( lamp.A == 9 && sink.A == 9, "number" );
	place.Type1 = SWConstantKind.Vector;
	place.Value1 = "3,4,0";
	Apply();
}
if ( n == 113 )
{
	Expect( Lines() == 1 && !lamp.Wired( "A" ) && !sink.Wired( "A" ) && SWCable.At( sink, "Hold" ).Anchors.Count == 1, "fanout" );
	Link( meter, "A", d, "Value1" );
}
if ( n == 150 )
{
	Expect( meter.Out.Value == 5, "vector" );
	var tab = Tab();
	var help = Help( tab );
	foreach ( var kind in new[] { SWConstantKind.Angle, SWConstantKind.Text, SWConstantKind.Vector, SWConstantKind.Number } )
	{
		Choose( tab, kind.ToString() );
		Verify( help, d );
		Expect( d.Type1 == kind && !meter.Wired( "A" ), "inspector" );
	}
	d.Value1 = "12";
}
if ( n == 186 )
{
	Expect( Lines() == 1, "reverse" );
	Link( lamp, "A", d, "Value1" );
}
if ( n == 226 ) Expect( lamp.A == 12 && Lines() == 2, "rewire" );
