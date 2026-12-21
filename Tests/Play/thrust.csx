// SWPlaceThruster SWThruster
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
}
// SOURCES
place.ForceMin = 0f;
place.ForceMax = 10000f;
place.Bidirectional = place.AboveWater = place.Underwater = true;
place.Housing = 336;
place.Force = 1500;
place.Exhaust = SWThrustEffect.Fire;
place.ThrustSound = SWThrustSound.Thruster;
// PREVIEW
Verify( help, place );
// ACTIONS
if ( n == 38 ) { RestoreJet(); Link( d, "A", a ); }
if ( n == 59 )
{
	Expect( d.Running && d.AppliedForce == 75000, "forward" );
	var fx = d.GetComponentInChildren<ParticleEffect>();
	Expect( fx.IsValid() && d.WorldTransform.PointToLocal( fx.WorldPosition ).z > 32, "outlet" );
	a.Value = -1;
}
if ( n == 111 )
{
	Expect( d.AppliedForce == -75000 && (d.GetComponentInChildren<ParticleEffect>().WorldPosition-d.WorldPosition).Length < 0.001f, "reversal" );
	a.Value = 0;
}
if ( n == 150 ) Expect( !d.Running && !d.GetComponentInChildren<ParticleEffect>().IsValid(), "idle" );
