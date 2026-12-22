void CheckDigitalScreen( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var gun = new GameObject().AddComponent<Toolgun>();
			gun.CreateToolComponents();
			gun.SetToolMode( "SWPlaceDigital" );
			var tool = gun.GetMode<SWPlaceDigital>();
			t.Check( tool.PixelWidth == 32 && tool.PixelHeight == 16 && tool.ScreenScale == 1f, "digital defaults" );
			var tx = new Transform( Vector3.Zero, Rotation.Identity );
			tool.PixelWidth = 16;
			tool.PixelHeight = 32;
			tool.RGB = true;
			var d = tool.Build( new GameObject(), tx, false, false, tool.Settings() ).GetComponent<SWDigital>();
			d.GetComponent<Rigidbody>().MotionEnabled = false;
			d.Evaluate( 0.2f );
			var box = d.GetComponent<BoxCollider>();
			var lens = d.Lens.GameObject;
			t.Check( d.Lens.MaterialOverride.ShaderName == "shaders/swire_digital.shader", "digital point sampler material" );
			t.Check( d.Read( 1048573 ) == 16 && d.Read( 1048572 ) == 32, "tool resolution in memory" );
			t.Near( lens.LocalScale.y / lens.LocalScale.x, 0.5f, "portrait square pixels" );
			t.Near( tool.Depth, box.Scale.x, "portrait preview depth" );
			t.Near( tool.Span, d.Case.GameObject.LocalScale.y * d.Case.Model.Bounds.Size.y, "portrait preview width" );
			d.WriteCell( 511, 1193046 );
			d.WriteCell( 1048573, 16 );
			d.Evaluate( 0.2f );
			scene.GameTick( 0.02 );
			tool.Aspect = SWDigitalAspect.Wide;
			tool.ScreenScale = 4f;
			tool.Build( d.GameObject, tx, false, false, tool.Settings() );
			d.Evaluate( 0.2f );
			t.Near( lens.LocalScale.y / lens.LocalScale.x, 16f / 9f, "aspect override" );
			t.Near( box.Scale.y, 74f * 28f / 26.7f, "screen scale enlarges collider" );
			t.Near( box.Scale.z, 0.64f, "screen scale keeps thickness" );
			t.Near( box.Scale.x, tool.Depth, "scaled preview depth" );
			t.Near( d.Case.GameObject.LocalScale.y * d.Case.Model.Bounds.Size.y, tool.Span, "scaled preview width" );
			t.Check( d.FramePixel( 511 ) == 1193046 && d.Read( 511 ) == 1193046, "shape change preserves image" );
			tool.PixelWidth = 32;
			tool.PixelHeight = 16;
			tool.Build( d.GameObject, tx, false, false, tool.Settings() );
			d.Evaluate( 0.2f );
			scene.GameTick( 0.02 );
			t.Check( d.FramePixel( 511 ) == 0 && d.Read( 511 ) == 0, "resolution swap clears image" );

			d.WriteCell( 1048573, 900 );
			d.WriteCell( 1048572, 0 );
			tool.ScreenScale = 1f;
			tool.Aspect = SWDigitalAspect.Square;
			tool.Copy( d );
			t.Check( tool.PixelWidth == 512 && tool.PixelHeight == 1, "copy clamped register dimensions" );
			t.Check( tool.ScreenScale == 4f && tool.Aspect == SWDigitalAspect.Wide, "copy screen shape" );
			tool.PixelHeight = 512;
			tool.Aspect = SWDigitalAspect.MatchResolution;
			tool.Build( d.GameObject, tx, false, false, tool.Settings() );
			d.WriteCell( 1048574, 16711680 );
			d.WriteCell( 262143, 255 );
			d.Evaluate( 0.2f );
			scene.GameTick( 0.02 );
			t.Near( lens.LocalScale.x, lens.LocalScale.y, "square screen" );
			t.Check( d.Tiles.Count == 1 && d.FramePixel( 262143 ) == 255 && !d.WriteCell( 262144, 1 ), "one tile at last 512 x 512 pixel" );

			// Look straight down on the active area. At 4x scale its side is 74 units.
			var camera = new GameObject().AddComponent<CameraComponent>();
			camera.WorldPosition = new Vector3( 0, 0, 30 );
			camera.WorldRotation = Rotation.LookAt( Vector3.Down, Vector3.Forward );
			camera.Orthographic = true;
			camera.OrthographicHeight = 74f;
			camera.ZNear = 0.5f;
			camera.ZFar = 100f;
			camera.EnablePostProcessing = false;
			camera.DisableAntiAliasing = true;
			scene.GameTick( 0.02 );
			using ( var image = new Bitmap( 512, 512 ) )
			{
				camera.RenderToBitmap( image, false );
				t.Check( image.GetPixel( 511, 511 ).b > 0.99f && image.GetPixel( 510, 511 ).r > 0.99f, "render last pixel at full resolution" );
				foreach ( int id in new int[]{505,508,519,500} )
				{
					d.Housing=id;
					d.RefreshBody();
					camera.OrthographicHeight=d.ScreenFace.Face.x;
					// Submit the new model and camera bounds before sampling the resized view.
					for ( int frame=0;frame<3;frame++ )
					{
						scene.GameTick(0.02);
						camera.RenderToBitmap(image,false);
					}
					t.Check(image.GetPixel(0,0).r>0.99f && image.GetPixel(511,0).r>0.99f &&
						image.GetPixel(0,511).r>0.99f && image.GetPixel(511,511).b>0.99f &&
						d.Read(511*512+511)==255,"digital corners survive housing swap "+id);
				}
				d.WriteCell( 262142, 65280 );
				d.Evaluate( 0.2f );
				scene.GameTick( 0.02 );
				camera.RenderToBitmap( image, false );
				t.Check( image.GetPixel( 511, 511 ).b > 0.99f && image.GetPixel( 510, 511 ).g > 0.99f, "next update retains other pixels in tile" );
				d.WriteCell( 1048574, 16711680 );
				d.Evaluate( 0.2f );
				scene.GameTick( 0.02 );
				camera.RenderToBitmap( image, false );
				t.Check( d.Tiles.Count == 0 && image.GetPixel( 511, 511 ).r > 0.99f, "refill removes tile" );

				d.WriteCell( 1048569, 1 );
				d.WriteCell( 1048574, 16744449 );
				d.Evaluate( 0.2f );
				t.Check( d.FramePixel( 262143 ) == 16744449 && d.Read( 786430 ) == 128 && d.Read( 786431 ) == 1 && !d.WriteCell( 786432, 255 ), "maximum separate RGB channels" );
				d.WriteCell( 1048573, 4 );
				d.WriteCell( 1048572, 4 );
				t.Near( d.Read( 1048569 ), 1f, "register resize keeps color mode" );
				d.WriteCell( 1048569, 2 );
				for ( int i = 0; i < 16; i++ ) d.WriteCell( i, i % 4 < 2 ? 16711680 : 255 );
				d.Evaluate( 0.2f );
				scene.GameTick( 0.02 );
				camera.RenderToBitmap( image, false );
				var left = image.GetPixel( 255, 256 );
				var right = image.GetPixel( 256, 256 );
				t.Check( left.r > 0.99f && left.b < 0.01f && right.b > 0.99f && right.r < 0.01f, "no interpolation across magnified red/blue boundary" );
			}
		}
	}
	finally { scene.Destroy(); }
}
