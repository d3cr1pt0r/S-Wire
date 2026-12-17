// Verify the lens as well as memory. A failed OnUpdate leaves a white screen
// even when the chip is writing the right characters to Page.
void CheckConsoleScreen( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var screen = GameObject.Clone( "swire/media/consolescreen.prefab" ).GetComponent<SWConsole>();
			screen.GetComponent<Rigidbody>().MotionEnabled = false;
			var chip = new GameObject().AddComponent<SW2Chip>();
			chip.WorldPosition = Vector3.Right * 50;
			var camera = new GameObject().AddComponent<CameraComponent>();
			camera.WorldPosition = new Vector3( 0.6f, 0, 30 );
			camera.WorldRotation = Rotation.LookAt( Vector3.Down, Vector3.Forward );
			camera.Orthographic = true;
			camera.OrthographicHeight = 10.4f;
			camera.ZNear = 0.5f;
			camera.ZFar = 100f;
			camera.EnablePostProcessing = false;
			camera.DisableAntiAliasing = true;
			scene.GameTick( 0.02 );

			string source = "[Input] Wirelink Screen; [Local] int X; void OnStart(){ Interval(150); }"
				+ "void OnInterval(){ if(!Screen.IsValid()) return; string msg=\"HELLO WIRE!\"; Screen[2039]=8;"
				+ "for(int i=0;i<msg.Length;i++){ int a=2*(30*8+X+i); Screen[a]=msg.ToByte(i+1); Screen[a+1]=90; }"
				+ "X++; if(X+msg.Length>30) X=0; }";
			t.Check( chip.Upload( source ), "compile scrolling console text" );
			for ( int i = 0; i < 9; i++ ) scene.GameTick( 0.02 );
			t.Check( SWCable.Connect( screen, "Memory", chip, "Screen" ) != null, "connect running E2 to console" );
			using ( var image = new Bitmap( 600, 342 ) )
			{
				// One L stays in the same cell. Updating its neighbor must not erase it.
				foreach ( var expected in new string[] { "HELLO WIRE! ", " HELLO WIRE!" } )
				{
					for ( int i = 0; i < 20 && screen.Page.Substring( 8 * 31, 12 ) != expected; i++ )
						scene.GameTick( 0.02 );
					t.Check( chip.Problem == "" && screen.Page.Substring( 8 * 31, 12 ) == expected, "scroll console row" );
					camera.RenderToBitmap( image, false );
					t.Check( image.GetPixel( 300, 30 ).g < 0.1f, "console black background" );
					for ( int col = 0; col < expected.Length; col++ )
					{
						int green = 0;
						for ( int y = 152; y < 171; y++ )
							for ( int x = col * 20; x < (col + 1) * 20; x++ )
							{
								var pixel = image.GetPixel( x, y );
								if ( pixel.g > 0.3f && pixel.r < 0.2f && pixel.b < 0.2f ) green++;
							}
						t.Check( expected[col] == ' ' ? green == 0 : green > 5, "console glyph at column " + col );
					}
				}
			}
		}
	}
	finally { scene.Destroy(); }
}
