// SWPlaceSpeed SWSpeedometer
place.LocalAxes = false;
place.Angular = true;
// PREVIEW
for ( int i = 0; i < 5; i++ )
{
	place.LocalAxes = (i & 1) != 0;
	place.Angular = (i & 2) != 0;
	Verify( help, place );
	Expect( !d.LocalAxes && d.Angular, "preview" );
}
// ACTIONS
if ( n == 43 )
{
	Link( lamp, "A", d, "AngVel_Y", true );
	Link( sink, "A", d, "KPH" );
}
if ( n == 60 )
{
	place.LocalAxes = place.Angular = true;
	Apply();
}
if ( n == 110 )
{
	Expect( Lines() == 1 && SWCable.At( lamp, "A" ).Anchors.Count == 1 && !sink.Wired( "A" ), "survivor" );
	Link( sink, "A", d, "Y" );
	d.Body.MotionEnabled = true;
	d.Body.Gravity = false;
	d.Body.Velocity = d.WorldRotation.Forward * 50;
	d.Body.AngularVelocity = d.WorldRotation.Up;
}
if ( n == 127 )
{
	Expect( MathF.Abs( lamp.A - 57.3f ) < 5 && MathF.Abs( sink.A - 50 ) < 5, "moving and rotating " + sink.A + " " + lamp.A );
	var tab = Tab();
	var help = Help( tab );
	var switches = tab.Descendants.OfType<Sandbox.UI.SwitchControl>().ToList();
	for ( int i = 0; i < 5; i++ )
	{
		switches[0].Value = (i & 1) != 0;
		switches[1].Value = (i & 2) != 0;
		Verify( help, d );
		Expect( d.LocalAxes == ((i & 1) != 0) && d.Angular == ((i & 2) != 0), "inspector" );
	}
}
if ( n == 162 )
{
	Expect( Lines() == 0, "retired" );
	Link( sink, "A", d, "KPH" );
}
if ( n == 200 ) Expect( sink.A > 0 && Lines() == 1, "speed" );
