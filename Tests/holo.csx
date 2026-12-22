void CheckHoloEmitter( SWChecks t )
{
	var scene = new Scene();
	var interval = SWLimits.Current().Rules["emitter_ms"];
	int saved = interval.Value;
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceHoloemitter>();
			var obj = tool.Build( new GameObject(), Transform.Zero, true, true, tool.Settings() );
			var h = obj.GetComponent<SWHolo>();
			t.Check( interval.Default == 300 && SWLimits.Get("max_holoemitter") == 10 && h.BodyId == 300 &&
				!h.KeepLatestDot && h.MaxFadeTime == 5, "Wiremod emitter tool defaults" );
			// A saved tool cookie bypasses the slider's range when Sandbox restores it.
			tool.MaxFadeTime = 600;
			var restored = tool.Build( new GameObject(), Transform.Zero, true, true, tool.Settings() );
			t.Check( restored.IsValid() && restored.GetComponent<SWHolo>().MaxFadeTime == 5 &&
				tool.MaxFadeTime == 5, "old emitter default can still place" );
			if ( restored.IsValid() ) restored.Destroy();
			tool.MaxFadeTime = 240;
			t.Check( tool.MaxFadeTime == 100, "legacy custom cutoff fits slider" );
			tool.MaxFadeTime = 12.5f;
			t.Check( tool.MaxFadeTime == 12.5f, "valid cutoff preserved" );
			t.Check( !tool.Build( obj, Transform.Zero, false, false, "{\"MaxFadeTime\":601}" ).IsValid(),
				"host still rejects out-of-range packets" );
			tool.MaxFadeTime = 0;
			tool.KeepLatestDot = true;
			tool.Build( obj, Transform.Zero, false, false, tool.Settings() );
			tool.KeepLatestDot = false;
			tool.MaxFadeTime = 5;
			tool.Copy( h );
			t.Check( tool.KeepLatestDot && tool.MaxFadeTime == 0, "copy cutoff and latest dot" );
			obj.Destroy();
			h = new GameObject().AddComponent<SWHolo>();
			float[] initial = { 1, 0, 0, 0, 0, 255, 255, 255, 1, 0, 0, 1, 0, 1 };
			for ( int i=0; i<initial.Length; i++ ) t.Near( h.Read( i + 0.9f ), initial[i], "default register " + i );
			t.Check( !h.WriteCell(-0.2f,1) && !h.WriteCell(14,1), "invalid emitter registers" );
			interval.Value = 300;
			h.WriteCell( 1.9f, 10 );
			h.WriteCell( 2, 20 );
			h.WriteCell( 3, 30 );
			h.WriteCell( 4, -1 );
			h.WriteCell( 5, 33 );
			h.WriteCell( 6, 55 );
			h.WriteCell( 7, 77 );
			h.WriteCell( 8, 120 );
			h.WriteCell( 9, -1 );
			h.WriteCell( 10, -1 );
			h.WriteCell( 11, 3.129f );
			h.WriteCell( 0, 0 );
			h.WriteCell( 1, 40 );
			h.WriteCell( 9, 0 );
			h.WriteCell( 11, 110 );
			h.WriteCell( 0, 0 );
			h.Evaluate( 0.02f );
			t.Check( h.Count == 0 && h.Read(4) == 1 && h.Read(10) == 1 && h.Read(11) == 110, "staged registers, scheduled playback" );
			for ( int i=0; i<10; i++ ) scene.GameTick( 0.02 );
			t.Check( h.Count == 1 && h.SampleAt(0).Position == new Vector3(10,20,30) && h.SampleAt(0).Local &&
				h.SampleAt(0).Line && h.SampleAt(0).Ground && h.SampleAt(0).Ink == SWColor.Make(33,55,77,255) &&
				h.SampleAt(0).Size == 3.12f && h.SampleAt(0).Fade == 100, "first strobe snapshots and quantizes all data" );
			for ( int i=0; i<8; i++ ) scene.GameTick( 0.02 );
			t.Check( h.Count == 2 && h.SampleAt(1).Position.x == 40 && !h.SampleAt(1).Line && h.SampleAt(1).Size == 100, "second strobe in same step" );
			h.X = 41;
			h.WriteCell(12,-1);
			h.X = 42;
			t.Check( h.Evaluate(1) == 0 && h.Count == 0 && h.Read(12) == 1, "clear purges pending and visible dots" );
			h.WriteCell(12,0);
			interval.Value = 0;
			h.Evaluate(0.02f);
			t.Check( h.Count == 0, "release does not redraw" );
			h.WriteCell(13,0);
			h.FadeTime = 0;
			h.Size = 2;
			h.LineBeam = 1;
			h.X = 1;
			h.X = 1;
			h.FadeTime = 0.1f;
			h.Y = 2;
			h.FadeTime = 0;
			h.Z = 3;
			scene.GameTick(0.02);
			t.Check( h.Out.Value == 0 && h.Count == 3 && !h.Visible, "each changed axis draws while hidden" );
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Check( h.SampleAt(1).Alpha > 0.1f && h.SampleAt(1).Alpha < 0.7f, "partial linear alpha" );
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			h.WriteCell(13,-1);
			scene.GameTick(0.02);
			t.Check( h.Out.Value == 1 && h.Read(13) == 1 && h.Count == 2 && !h.SampleAt(0).Line, "no line across expiry gap" );
			h.MaxFadeTime = 0.05f;
			h.KeepLatestDot = true;
			scene.GameTick(0.02);
			t.Check( h.Count == 1 && h.SampleAt(0).Alpha == 1, "pinned dot survives cutoff" );
			h.Z = 4;
			scene.GameTick(0.02);
			t.Check( h.Count == 1 && h.SampleAt(0).Position.z == 4, "replacement releases old pinned dot" );
			h.KeepLatestDot = false;
			for ( int i=0; i<5; i++ ) scene.GameTick(0.02);
			t.Check( h.Count == 0, "zero fade still respects cutoff" );
			h.MaxFadeTime = 0;
			for ( int i=1; i<=SWHolo.Limit+2; i++ )
			{
				h.X = i+10;
				if ( i%512 == 0 ) h.Evaluate(0.02f);
			}
			h.Evaluate(0.02f);
			t.Check( h.Count == SWHolo.Limit && h.SampleAt(0).Position.x == 13, "history evicts oldest points" );
			h.Clear();
			var pos = new GameObject().AddComponent<SWVector>();
			SWCable.Connect( pos, "Vector", h, "Pos" );
			h.Clear();
			pos.Offset = new Vector3(6,7,8);
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			var axis = new GameObject().AddComponent<SWValue>();
			axis.Value = 17;
			axis.Out.Emit(axis,17);
			SWCable.Connect( axis, "Out", h, "X" );
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Check( h.Count == 2 && h.SampleAt(0).Position == pos.Offset && h.Read(1) == 17 && h.Read(2) == 7, "atomic Pos then one changed axis" );
			var draw = new GameObject().AddComponent<SWValue>();
			draw.Value = 0;
			SWCable.Connect( draw, "Out", h, "Draw" );
			draw.Out.Emit(draw);
			draw.Out.Emit(draw);
			scene.GameTick(0.02);
			t.Check( h.Count == 4 && h.SampleAt(3).Position == h.SampleAt(1).Position, "Draw repeats a stationary position" );
			h.Enabled = false;
			scene.GameTick(0.02);
			t.Check( !h.HasProjection, "projection cleanup" );

			var screen = new GameObject().AddComponent<SWHolo>();
			screen.ExposeWirelink = true;
			var chip = new GameObject().AddComponent<SW2Chip>();
			t.Check( chip.Upload( "[Input] Wirelink H; float done; void OnTick(){ if(done==0){ H[8]=0; H[11]=4; H[9]=1; H[5]=0; H[2]=-10; H[0]=1; H[5]=255; H[6]=0; H[9]=0; H[2]=10; H[0]=1; done=1; } }" ), "emitter wirelink program" );
			SWCable.Connect( screen, "Wirelink", chip, "H" );
			var cam = new GameObject().AddComponent<CameraComponent>();
			cam.WorldPosition = Vector3.Backward * 40;
			cam.Orthographic = true;
			cam.OrthographicHeight = 32;
			cam.EnablePostProcessing = false;
			cam.BackgroundColor = Color.Black;
			for ( int i=0; i<6; i++ ) scene.GameTick(0.02);
			t.Check( screen.Count == 2 && chip.Problem == "", "two Wirelink draws in a single chip tick " + chip.Problem );
			using ( var image = new Bitmap(256,256) )
			{
				cam.RenderToBitmap(image,false);
				var mid = image.GetPixel(128,128);
				t.Check( mid.g > 0.7f && mid.g > mid.r && mid.b > mid.r, "beam uses outgoing cyan style" );
				t.Check( image.GetPixel(48,128).r > 0.7f && image.GetPixel(48,128).b > 0.7f &&
					image.GetPixel(18,98).r < 0.1f, "magenta dot with transparent corners" );
				screen.Z = 8;
				scene.GameTick(0.02);
				cam.RenderToBitmap(image,false);
				t.Check( image.GetPixel(48,64).b > 0.7f && image.GetPixel(128,128).g > 0.7f, "late point extends a live projection" );
				screen.EnabledInput = 0;
				scene.GameTick(0.02);
				t.Check( !screen.HasProjection && screen.Count == 3, "hide without clearing the projection" );
				screen.EnabledInput = 1;
				scene.GameTick(0.02);
				cam.RenderToBitmap(image,false);
				t.Check( image.GetPixel(48,64).b > 0.7f, "show retained projection" );
				screen.Clear();
				scene.GameTick(0.02);
				cam.RenderToBitmap(image,false);
				t.Check( image.GetPixel(128,128).g < 0.1f, "clear removes beam from camera" );
			}
			t.Check( chip.Upload( new SW2Documents().Template("Holographic atom") ), "atom library upload " + chip.Problem );
			SWCable.Connect( screen, "Wirelink", chip, "H" );
			scene.GameTick(0.02);
			chip.Machine.Fire("OnUse");
			for ( int i=0; i<24; i++ ) scene.GameTick(0.02);
			t.Check( screen.Count == 112 && screen.SampleAt(0).Size == 7 && !screen.SampleAt(37).Line &&
				screen.SampleAt(111).Ground && chip.Problem == "", "three complete orbits on Use " + chip.Problem );
		}
	}
	finally { interval.Value = saved; scene.Destroy(); }
}
