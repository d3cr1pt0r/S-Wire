
void CheckWorld( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var camera = new GameObject().AddComponent<CameraComponent>();
			camera.WorldPosition = new Vector3( -200f, 0f, 35f );
			var disk = GameObject.Clone( "swire/memory/cd_disk.prefab" );
			disk.GetComponent<Rigidbody>().MotionEnabled = false;
			disk.WorldPosition = Vector3.Up * 50f;
			var color = new GameObject().AddComponent<SWColorer>();
			color.Fire = 1f;
			color.Red = 51f;
			t.Near( color.Evaluate( 0.02f ), 1f, "colorer sees prop" );
			t.Near( color.R.Value, 51f, "colorer read back" );
			var material = new GameObject().AddComponent<SWMaterial>();
			material.Surface = SWSurface.White;
			material.Paint();
			t.Near( material.Evaluate( 0.02f ), 1f, "apply material" );
			var caption = new GameObject().AddComponent<SWConstants>();
			caption.Message = "restore";
			caption.Evaluate( 0.02f );
			SWCable.Connect( caption, "String", material, "Material" );
			material.Paint();
			t.Check( material.Evaluate( 0.02f ) == 1f && disk.GetComponentInChildren<ModelRenderer>().MaterialOverride == null, "value bank selects default material" );
			var paint = new GameObject().AddComponent<SWPainter>();
			SWCable.Connect( caption, "String", paint, "Decal" );
			t.Check( paint.Decal == caption, "painter accepts text sources" );
			paint.Paint();
			t.Near( paint.Evaluate( 0.02f ), 1f, "stamp prop" );
			paint.Clear();
			t.Near( paint.Evaluate( 0.02f ), 0f, "clear stamps" );
			var console = GameObject.Clone( "swire/media/consolescreen.prefab" ).GetComponent<SWConsole>();
			console.CharX = 29f;
			console.CharY = 17f;
			console.Char = 65f;
			console.CharParam = 82f;
			console.Clk();
			console.Evaluate( 0.02f );
			t.Check( console.Page[556] == 'A' && console.Read( 1079f ) == 82f, "last console cell" );
			t.Check( console.Lens.IsValid() && (int)console.Colors[1078] == 65 + 82, "console foreground" );
			console.WriteCell( 2038f, 1f );
			t.Check( console.Read( 1018f ) == 65f && console.Read( 1019f ) == 82f && console.Read( 1078f ) == 0f, "scroll up with attributes" );
			console.WriteCell( 2037f, -1f );
			t.Near( console.Read( 1016f ), 65f, "scroll left" );
			console.WriteCell( 2032f, 27f );
			console.WriteCell( 2019f, 0f );
			t.Near( console.Read( 1016f ), 65f, "viewport protects outside cells" );
			console.WriteCell( 2040f, 28f );
			t.Near( console.Read( 1016f ), 0f, "clear column" );
			console.WriteCell( 2042f, 123f );
			console.WriteCell( 2045f, 1078f );
			console.WriteCell( 2046f, 1f );
			console.Clk();
			console.Evaluate( 0.2f );
			t.Check( console.Cursor.x == 539f && (int)console.Colors[1079] == 65 + 123, "cursor and background" );
			console.WriteCell( 2041f, 1f );
			t.Near( console.Read( 1078f ), 0f, "console reset" );
			var pointer = new GameObject().AddComponent<SWLaserReceiver>();
			pointer.Point( Vector3.Up * 22f );
			t.Near( pointer.Calculate( 0.02f ).z, 22f, "pointer sample" );
			pointer.Calculate( 0.4f );
			t.Near( pointer.ActiveSignal.Value, 0f, "pointer timeout" );
			var grid = new GameObject().AddComponent<SWHoloGrid>();
			grid.WorldPosition = Vector3.Up * 80f;
			var holo = new GameObject().AddComponent<SWHolo>();
			SWCable.Connect( grid, "Grid", holo, "Grid" );
			holo.Z = 20f;
			holo.LineBeam = 1f;
			holo.GroundBeam = 1f;
			holo.Evaluate( 0.02f );
			t.Near( holo.Point.z, 100f, "grid local coordinates" );
			grid.UseGPS = 1f;
			holo.Evaluate( 0.02f );
			t.Near( holo.Point.z, 20f, "grid global coordinates" );
			var trail = new GameObject().AddComponent<SWTrail>();
			trail.Set = 1f;
			var fx = new GameObject().AddComponent<SWEffects>();
			fx.On = 1f;
			fx.Effect = 1f;
			var timer = new GameObject().AddComponent<SWTimedPop>();
			timer.Delay = 0.05f;
			timer.Begin();
			var balloon = GameObject.Clone( "swire/mechanics/balloondeployer.prefab" ).GetComponent<SWBalloon>();
			balloon.WorldPosition = Vector3.Right * 150f;
			balloon.GetComponent<Rigidbody>().MotionEnabled = false;
			balloon.Deploy();
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( balloon.Balloon.IsValid() && balloon.Balloon.GetComponent<SpringJoint>().Body == balloon.GameObject, "deploy tethered balloon" );
			t.Check( fx.Sequence == 1 && timer.Sequence == 1, "effects fire once" );
			t.Check( scene.GetAllComponents<TrailRenderer>().Count() >= 2, "trails created locally" );
			var spawner = new GameObject().AddComponent<SWSpawner>();
			spawner.Support = balloon.Balloon;
			spawner.Spawn();
			t.Near( spawner.Evaluate( 0.02f ), 1f, "spawn marked model" );
			spawner.Spawn();
			t.Near( spawner.Evaluate( 0.02f ), 1f, "spawn cooldown" );
			spawner.Undo();
			t.Near( spawner.Evaluate( 0.02f ), 0f, "spawn undo" );
			balloon.Retract();
			t.Check( !balloon.Balloon.IsValid(), "retract balloon" );
			trail.Enabled = false;
			holo.Enabled = false;
			for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
			t.Check( scene.GetAllComponents<TrailRenderer>().Count() == 0, "trails cleaned up" );
		}
	}
	finally { scene.Destroy(); }
}
