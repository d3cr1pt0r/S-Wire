// SWPlaceRtScreen SWRenderScreen
Spawn( "SWPlaceRtCamera", -70, 0 );
Spawn( "SWPlaceVector", -65, 27 );
var camera = scene.GetAllComponents<SWRenderCamera>().First();
camera.StartActive = true;
camera.WorldRotation = Rotation.Identity;
var red = scene.GetAllComponents<SWVector>().First();
red.Offset = new Vector3( 1, 0, 0 );
var board = new GameObject().AddComponent<ModelRenderer>();
board.Model = Model.Load( "models/dev/box.vmdl" );
board.MaterialOverride = Material.Load( "materials/dev/primary_white_emissive.vmat" );
board.WorldPosition = camera.WorldPosition + Vector3.Up * 52;
var probe = new GameObject().AddComponent<CameraComponent>();
probe.IsMainCamera = false;
probe.FieldOfView = 50;
probe.ZNear = 0.1f;
var bitmap = new Bitmap( 64,64 );
Color Sample( SWRenderScreen screen )
{
	probe.WorldPosition = screen.Lens.WorldPosition + screen.WorldRotation.Up * 15;
	probe.WorldRotation = Rotation.LookAt( screen.WorldRotation.Down, screen.WorldRotation.Forward );
	probe.RenderToBitmap( bitmap );
	// The bent cyan cable crosses the upper left and centre of the glass.
	var color = bitmap.GetPixel( 32,43 );
	Log.Info( "PortPlay pixel " + screen.Effect + " " + color );
	return color;
}
// SOURCES
place.Effect = SWMonitorEffect.Display;
place.StartActive = false;
// PREVIEW
for ( int i = 0; i <= 10; i++ )
{
	place.Effect = (SWMonitorEffect)i;
	Verify( help, place );
	Expect( d.Effect == SWMonitorEffect.Display, "preview" );
}
// ACTIONS
if ( n == 40 )
{
	Link( d, "Camera", camera, "Video", true );
	foreach ( string key in new string[] { "Active","Scale X","Scale Y","Scroll X","Scroll Y" } ) Link( d, key, key.StartsWith( "Scroll" ) ? c : a );
	Link( d, "Param Color1", red, "Vector" );
	Link( d, "Param Color2", red, "Vector" );
	Link( d, "Param ColorPeriod", b );
}
if ( n == 60 )
{
	var pixel = Sample( d );
	Expect( pixel.r > 0.2f && pixel.g < 0.12f, "red display" );
	place.Effect = SWMonitorEffect.Hologram;
	Apply();
}
if ( n == 109 )
{
	Expect( Lines() == 9 && d.Wired( "Param Color1" ) && d.Wired( "Param Color2" ) && d.Period == 4, "keep typed" );
	Expect( Sample( d ).g < 0.1f, "hologram tint" );
	var tab = Tab();
	var help = Help( tab );
	Verify( help, d );
	Choose( tab, "Projector" );
	Verify( help, d );
}
if ( n == 137 )
{
	Expect( Lines() == 6 && !d.Wired( "Param Color1" ) && !d.Wired( "Param Color2" ) && !d.Wired( "Param ColorPeriod" ), "retire all" );
	Link( d, "Param NoiseScale", b );
}
if ( n == 154 )
{
	Expect( d.Noise == 4 && Lines() == 7, "projector" );
	Expect( Sample( d ).g > 0.1f, "projector feed" );
	Choose( Tab(), "Normal" );
	Verify( Help( Tab() ), d );
}
if ( n == 175 )
{
	var pixel = Sample( d );
	Expect( pixel.g > 0.3f && Lines() == 6 && !d.Wired( "Param NoiseScale" ) && SWCable.At( d, "Camera" ).Anchors.Count == 1, "normal image" );
}
if ( n >= 176 && n <= 209 && (n - 176) % 3 == 0 )
{
	int i = (n - 176) / 3;
	if ( i > 0 ) Sample( d );
	if ( i == 11 ) i = 5;
	Choose( Tab(), ((SWMonitorEffect)i).ToString() );
	Verify( Help( Tab() ), d );
	Expect( (int)d.Effect == i, "inspector" );
}
if ( n == 217 )
{
	Expect( d.Tint1.x == 0.99f && d.Period == 0.1f && Lines() == 6, "defaults" );
	Link( d, "Param Color1", red, "Vector" );
	a.Value = 0.5f;
	c.Value = 0.25f;
}
if ( n == 232 )
{
	Expect( d.Crop.x == 0.5f && d.Scroll.y == 0.25f && d.SourceCamera == camera.GameObject && Lines() == 7, "framing" );
	camera.StartActive = false;
}
if ( n == 248 )
{
	var pixel = Sample( d );
	Expect( !camera.Live && pixel.r < 0.1f && pixel.g < 0.1f && pixel.b < 0.1f, "black on camera loss" );
	// The editor may still have the probe in a queued GPU view. The isolated
	// Play scene owns it and the test card until Play stops.
	bitmap.Dispose();
}
