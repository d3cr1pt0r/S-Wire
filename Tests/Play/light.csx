// SWPlaceLight SWLight
Spawn( "SWPlaceVector", -65, 0 );
var rgb = scene.GetAllComponents<SWVector>().First();
rgb.Offset = new Vector3( 255,0,0 );
var camera = new GameObject().AddComponent<CameraComponent>();
camera.IsMainCamera = false;
camera.ZNear = 0.1f;
camera.FieldOfView = 50;
var bitmap = new Bitmap( 64,64 );
Color LightPixel( SWLight light )
{
	var face = light.GetComponentInChildren<SpriteRenderer>();
	camera.WorldPosition = face.WorldPosition + light.WorldRotation.Up * 30;
	camera.WorldRotation = Rotation.LookAt( light.WorldRotation.Down, light.WorldRotation.Forward );
	camera.RenderToBitmap( bitmap );
	var color = bitmap.GetPixel( 32,32 );
	Log.Info( "PortPlay light pixel " + color );
	return color;
}
// SOURCES
place.Glow = true;
place.Radiant = false;
place.Directional = false;
place.SpriteSize = 32;
// PREVIEW
place.Glow = false;
Verify( help, place );
place.Glow = true;
Verify( help, place );
Expect( d.Glow, "preview" );
// ACTIONS
if ( n == 41 )
{
	c.Value = 128;
	Link( d, "On", a );
	Link( d, "RGB", rgb, "Vector", true );
	Link( d, "GlowBrightness", b );
	Link( d, "GlowSize", c );
}
if ( n == 61 )
{
	var glow = d.GetComponentsInChildren<PointLight>(true).First( x => x.GameObject.Name == "Wire glow" );
	var sprite = d.GetComponentInChildren<SpriteRenderer>();
	Expect( sprite.Active && sprite.Texture.Width == 128 && sprite.Size.x == 32 && sprite.Color.r == 1 && glow.Active && glow.LightColor.r == 4 && glow.Radius == 128, "red sprite and glow" );
	var pixel = LightPixel( d );
	Expect( pixel.r > pixel.b + 0.1f, "red sprite rendered" );
	place.Glow = false;
	Apply();
	rgb.Offset = new Vector3( 0,0,255 );
}
if ( n == 116 )
{
	var tab = Tab();
	var help = Help( tab );
	Verify( help, d );
	Expect( !d.Wired( "GlowBrightness" ) && !d.Wired( "GlowSize" ) && !d.GetComponentsInChildren<PointLight>(true).Any(x => x.Active) && d.GetComponentInChildren<SpriteRenderer>().Color.b == 1 && Lines() == 2 && SWCable.At( d, "RGB" ).Anchors.Count == 1, "retained blue" );
	var pixel = LightPixel( d );
	Expect( pixel.b > pixel.r + 0.1f, "blue sprite rendered" );
	bitmap.Dispose();
	camera.GameObject.Destroy();
	tab.Descendants.OfType<Sandbox.UI.SwitchControl>().ElementAt(1).Value = true;
	Verify( help, d );
	Expect( d.Glow, "inspector" );
}
if ( n == 150 )
{
	Expect( d.GlowRadius == Math.Clamp( place.Distance, 0, 1024 ) && d.GlowIntensity == Math.Clamp( place.Brightness, 0, 10 ), "preset fallback" );
	Link( d, "GlowSize", c );
	c.Value = 51;
}
if ( n == 195 ) Expect( d.GlowRadius == 51 && Lines() == 3, "rewire" );
