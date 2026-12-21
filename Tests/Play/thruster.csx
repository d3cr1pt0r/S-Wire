// SWPlaceVthruster SWVectorThruster
place.Force = 1500;
place.AngleInputs = false;
place.Axes = SWThrustSpace.World;
place.UseMagnitude = false;
place.ThrustSound = SWThrustSound.Rocket;
// PREVIEW
for ( int i = 0; i < 12; i++ )
{
	place.AngleInputs = (i & 1) != 0;
	place.Axes = (SWThrustSpace)(i / 4);
	place.UseMagnitude = (i & 2) != 0;
	Verify( help, place );
	Expect( !d.AngleInputs, "preview" );
}
// ACTIONS
if ( n == 38 )
{
	Link( d, "Mul", a, "Out", true );
	Link( d, "X", b );
}
if ( n == 59 )
{
	Expect( d.Running && d.AppliedForce == 75000 && d.ExhaustAxis.x > 0.99f && d.GetComponentInChildren<ParticleEffect>( true ).IsValid(), "positive load" );
	place.Axes = SWThrustSpace.World;
	place.UseMagnitude = false;
	place.AngleInputs = true;
	Apply();
}
if ( n == 111 )
{
	Expect( !d.Running && !d.Wired( "X" ) && !d.GetComponentInChildren<ParticleEffect>( true ).IsValid() && Lines() == 1, "idle" );
	Verify( Help( Tab() ), d );
	Link( d, "Yaw", c );
}
if ( n == 150 )
{
	Expect( d.Running && d.ExhaustAxis.x > 0.99f, "wired zero" );
	var tab = Tab();
	var help = Help( tab );
	tab.Descendants.OfType<Sandbox.UI.SwitchControl>().ElementAt( 1 ).Value = false;
	Verify( help, d );
	Expect( !d.AngleInputs, "inspector" );
}
if ( n == 179 )
{
	Expect( !d.Running && Lines() == 1 && SWCable.At( d, "Mul" ).Anchors.Count == 1, "reverse edit" );
	Link( d, "Z", a );
}
if ( n == 220 ) Expect( d.Running && d.ExhaustAxis.z > 0.99f, "rewire" );
if ( n == 221 )
{
	d.Body.MotionEnabled = true;
	d.Body.Gravity = false;
	d.Body.Velocity = Vector3.Zero;
}
if ( n == 231 )
{
	Log.Info( "PortPlay jet velocity " + d.Body.Velocity );
	Expect( d.Body.Velocity.z < -0.1f, "free body accelerates against exhaust" );
	d.AngleInputs = true;
	d.Body.Velocity = Vector3.Zero;
}
if ( n == 247 )
{
	Log.Info( "PortPlay jet coast " + d.Body.Velocity );
	Expect( d.Body.Velocity.Length < 0.1f && d.AppliedForce == 0 && !d.Running && d.Wired( "Mul" ), "no residual acceleration" );
}
