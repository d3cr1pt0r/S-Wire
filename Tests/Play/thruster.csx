// SWPlaceVthruster SWVectorThruster
inventory.SetToolMode( place.ToolId );
var oldHousing = place.Housing;
var oldForce = place.Force;
var oldForceMin = place.ForceMin;
var oldForceMax = place.ForceMax;
var oldBidirectional = place.Bidirectional;
var oldAboveWater = place.AboveWater;
var oldUnderwater = place.Underwater;
var oldExhaust = place.Exhaust;
var oldThrustSound = place.ThrustSound;
var oldAxes = place.Axes;
var oldAngleInputs = place.AngleInputs;
var oldUseMagnitude = place.UseMagnitude;
void RestoreJet()
{
	place.Housing = oldHousing;
	place.Force = oldForce;
	place.ForceMin = oldForceMin;
	place.ForceMax = oldForceMax;
	place.Bidirectional = oldBidirectional;
	place.AboveWater = oldAboveWater;
	place.Underwater = oldUnderwater;
	place.Exhaust = oldExhaust;
	place.ThrustSound = oldThrustSound;
	place.Axes = oldAxes;
	place.AngleInputs = oldAngleInputs;
	place.UseMagnitude = oldUseMagnitude;
}
// SOURCES
place.ForceMin = 0f;
place.ForceMax = 10000f;
place.Bidirectional = place.AboveWater = place.Underwater = true;
place.Housing = 336;
place.Exhaust = SWThrustEffect.Fire;
place.Force = 1500f;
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
	RestoreJet();
	Link( d, "Mul", a, "Out", true );
	Link( d, "X", b );
}
if ( n == 59 )
{
	Expect( d.Running && d.AppliedForce == 75000 && d.ExhaustAxis.x > 0.99f && d.GetComponentInChildren<ParticleEffect>( true ).IsValid(), "positive load" );
	try
	{
		place.Force = 1500f;
		place.ForceMin = 0f;
		place.ForceMax = 10000f;
		place.AboveWater = true;
		place.Housing = 336;
		place.Axes = SWThrustSpace.World;
		place.UseMagnitude = false;
		place.AngleInputs = true;
		Apply();
	}
	finally { RestoreJet(); }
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
	tab.Descendants.OfType<Sandbox.UI.SwitchControl>().ElementAt( 3 ).Value = false;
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
	// Isolate the load from the map and the five nearby fixture devices.
	// The production force and direction were checked on the frozen body.
	d.Force = 5;
	d.Body.MotionEnabled = true;
	d.Body.Gravity = false;
	foreach ( var shape in d.Body.PhysicsBody.Shapes ) shape.EnableSolidCollisions = false;
	d.Body.Velocity = Vector3.Zero;
	d.Body.AngularVelocity = Vector3.Zero;
}
if ( n == 231 )
{
	Log.Info( "PortPlay jet velocity " + d.Body.Velocity + " load " + d.AppliedForce );
	Expect( d.Body.Velocity.z < -0.1f && d.Body.Velocity.Normal.Dot(Vector3.Down) > 0.999f &&
		MathF.Abs(d.AppliedForce-250) < 0.01f, "free body accelerates against exhaust" );
	d.AngleInputs = true;
	d.Body.Velocity = Vector3.Zero;
}
if ( n == 247 )
{
	Log.Info( "PortPlay jet coast " + d.Body.Velocity );
	Expect( d.Body.Velocity.Length < 0.1f && d.AppliedForce == 0 && !d.Running && d.Wired( "Mul" ), "no residual acceleration" );
}
