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
			camera.WorldPosition = new Vector3( 0, 0, 30 );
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
			chip.GameObject.Destroy();
			// Same camera, same H immediately below and right of the lens center.
			using ( var view = new Bitmap( 600, 342 ) )
			{
				int original = 0;
				foreach ( int width in new int[] { 30, 120, 120 } )
				{
					screen.Columns = width;
					screen.Rows = width == 30 ? 18 : 60;
					screen.ClearPage();
					screen.CharX = width / 2;
					screen.CharY = screen.Rows / 2;
					screen.Char = 72;
					screen.CharParam = 90;
					screen.Clk();
					screen.Evaluate( 0.2f );
					scene.GameTick( 0.02 );
					camera.RenderToBitmap( view, false );
					int ink = 0;
					for ( int y = 160; y < 220; y++ )
						for ( int x = 290; x < 350; x++ )
							if ( view.GetPixel( x, y ).g > 0.3f ) ink++;
					if ( width == 30 ) original = ink;
					else if ( screen.FontSize == 16 )
					{
						t.Check( original > 5 && Math.Abs( ink - original ) <= original * 0.1f, "same physical glyph at maximum grid" );
						t.Near( screen.Lens.GameObject.LocalScale.x * 50f, 74f, "120 column lens width" );
						t.Near( screen.Lens.GameObject.LocalScale.y * 50f, 10.4f * 60 / 18, "60 row lens height" );
						screen.FontSize = 32;
					}
					else t.Check( ink > original * 2, "larger character size enlarges rendered glyph" );
				}
			}
			CheckConsoleGrid( t, screen );
			var gun = new GameObject().AddComponent<Toolgun>();
			gun.CreateToolComponents();
			gun.SetToolMode( "SWPlaceConsolescreen" );
			var tool = gun.GetMode<SWPlaceConsolescreen>();
			t.Check( tool.Columns == 30 && tool.Rows == 18 && tool.FontSize == 16, "console defaults" );
			tool.Columns = 80;
			tool.Rows = 25;
			tool.FontSize = 12;
			var tx = new Transform( Vector3.Zero, Rotation.Identity );
			tool.Build( screen.GameObject, tx, false, false, tool.Settings() );
			screen.WriteCell( 2048, 65 );
			screen.Evaluate( 0.2f );
			scene.GameTick( 0.02 );
			t.Check( screen.Page.Length == 2024 && screen.FontSize == 12, "console placement settings" );
			t.Near( screen.GetComponent<BoxCollider>().Scale.x, tool.Depth, "console preview depth" );
			t.Near( screen.Case.GameObject.LocalScale.y * screen.Case.Model.Bounds.Size.y, tool.Span, "console preview width" );
			t.Near( tool.Span, 80 * (18.5f / 30f) * 0.75f * (28f / 26.7f), "console width at size 12" );
			t.Near( tool.Depth, 25 * (10.4f / 18f) * 0.75f * (16f / 14.7f), "console height at size 12" );
			screen.FontSize = 24;
			screen.Evaluate( 0.2f );
			tool.Copy( screen );
			t.Check( tool.FontSize == 24 && screen.Page[0] == 'A', "console size preserves text and copies" );
			t.Near( screen.GetComponent<BoxCollider>().Scale.y, tool.Span, "console collider follows character size" );
			var writer = new GameObject().AddComponent<SW2Chip>();
			t.Check( writer.Upload( "[Input] Wirelink Screen; void OnTick(){ if(!Screen.IsValid()) return;"
				+ "Screen[10]=Screen.WriteString(1999,\"abc\"); Screen[12]=Screen.WriteString(2041,\"clear\");"
				+ "Screen[14]=Screen.WriteString(6047,\"end\"); }" ), "compile console block writes" );
			SWCable.Connect( screen, "Memory", writer, "Screen" );
			for ( int i = 0; i < 5; i++ ) scene.GameTick( 0.02 );
			t.Check( screen.Read( 10 ) == 1 && screen.Read( 1999 ) == 97, "stop at legacy page boundary" );
			t.Check( screen.Read( 12 ) == 0 && screen.Read( 0 ) == 65, "block writes cannot clear the screen" );
			t.Check( screen.Read( 14 ) == 1 && screen.Read( 6047 ) == 101, "stop at end of extended page" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckConsoleGrid( SWChecks t, SWConsole screen )
{
	screen.Columns = 2;
	screen.Rows = 1;
	screen.WriteCell( 2048, 65 );
	screen.WriteCell( 2051, 999 );
	foreach ( float bad in new float[] { -1f, 0.5f, 4f, 1999f, 2000f, 2021f, 2052f, 10000000f, float.NaN, float.PositiveInfinity } )
		t.Check( !screen.WriteCell( bad, 7 ) && screen.Read( bad ) == 0f, "console rejects unmapped address " + bad );
	t.Check( !screen.WriteCell( 2045, 2052 ) && !screen.WriteCell( 2039, -0.5f ), "invalid cursor and row" );
	screen.Evaluate( 0.2f );
	t.Check( screen.Page == "A " && screen.Read( 3 ) == 999, "invalid writes preserve both ends" );
	screen.Columns = 150;
	screen.Rows = 75;
	screen.CharX = 119;
	screen.CharY = 59;
	screen.Char = 90;
	screen.CharParam = 900;
	screen.Clk();
	int last = 2048 + 2 * (120 * 60 - 1);
	t.Check( screen.Read( 2023 ) == 120 && screen.Read( 2024 ) == 60, "console grid limits" );
	t.Check( screen.Read( last ) == 90 && screen.Read( last + 1 ) == 900 && !screen.WriteCell( last + 2, 1 ), "extended console boundary" );
	screen.WriteCell( 2045, last );
	screen.WriteCell( 2046, 1 );
	screen.WriteCell( 2048, 65 );
	screen.WriteCell( 1999, 123 );
	screen.WriteCell( 4048, 66 );
	screen.Evaluate( 0.2f );
	t.Check( screen.Read( 0 ) == 65 && screen.Read( 4047 ) == 123 && screen.Read( 4048 ) == 66, "legacy aliases and register boundary" );
	t.Check( screen.Page.Length == 7259 && screen.Page[7258] == 'Z' && screen.Cursor.x == 7199, "extended console cursor and page" );
	screen.WriteCell( 2038, 1 );
	t.Check( screen.Read( last - 240 ) == 90 && screen.Read( last - 239 ) == 900, "extended scroll" );
	screen.WriteCell( 2040, 119 );
	t.Check( screen.Read( last - 240 ) == 0 && screen.Read( last - 239 ) == 0, "extended column clear" );
	screen.Columns = 0;
	screen.Rows = 0;
	screen.Evaluate( 0.2f );
	t.Check( screen.Page == " " && screen.Cursor.x == -1 && screen.Read( 2032 ) == 0 && screen.Read( 2034 ) == 0, "resize resets console viewport and cursor" );
}
