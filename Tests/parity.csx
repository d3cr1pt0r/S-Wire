void CheckWorkshopControls( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var bankTool = new GameObject().AddComponent<SWPlaceValues>();
			bankTool.Type1 = SWConstantKind.Vector;
			bankTool.Value1 = "255,128,0";
			bankTool.Type2 = SWConstantKind.Vector;
			bankTool.Value2 = "0,32,255";
			bankTool.Type3 = SWConstantKind.Text;
			bankTool.Value3 = "hello:world";
			bankTool.Value4 = "42";
			var values = bankTool.Build(new GameObject(),Transform.Zero,true,true,bankTool.Settings()).GetComponent<SWConstants>();
			bankTool.Type1 = SWConstantKind.Number;
			bankTool.Copy(values);
			t.Check( bankTool.Type1 == SWConstantKind.Vector && bankTool.Type3 == SWConstantKind.Text, "copy typed bank" );
			var pixel = new GameObject().AddComponent<SWPixel>();
			var light = GameObject.Clone( "swire/outputs/light.prefab" ).GetComponent<SWLight>();
			light.Brightness = 1f;
			light.StartOn = true;
			var display = new GameObject().AddComponent<SWTextScreen>();
			var number = new GameObject().AddComponent<SWPixel>();
			SWCable.Connect( values, "Value1", pixel, "Color" );
			SWCable.Connect( values, "Value2", light, "RGB" );
			SWCable.Connect( values, "Value3", display, "Source" );
			SWCable.Connect( values, "Value4", number, "Red" );
			for ( int i=0; i<10; i++ ) scene.GameTick( 0.02 );
			t.Near( pixel.Pixel.g, 128f/255f, "first typed vector on pixel" );
			t.Near( light.Beam.g, 32f/255f, "independent second typed vector on light" );
			t.Check( display.Content == "hello:world", "typed string preserves colon" );
			t.Near( number.Red, 42f, "typed number" );
			var legacy = SWCable.At( light, "RGB" );
			bankTool.Type2 = SWConstantKind.Number;
			bankTool.Value2 = "Vector:128,0,64"; // older save format
			bankTool.Build( values.GameObject, Transform.Zero, false, false, bankTool.Settings() );
			t.Check( SWCable.At( light, "RGB" ) == legacy, "final legacy type remains vector" );
			SWSendLevel( number, "PackedRGB", 0x112233 );
			t.Check( number.Red == 17 && number.Green == 34 && number.Blue == 51, "packed pixel channels" );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Near( light.Beam.b, 64f/255f, "live typed channel edit" );

			var camera = SWTestPrefab( "swire/media/rt_camera.prefab" ).GetComponent<SWRenderCamera>();
			var cameraTool = new GameObject().AddComponent<SWPlaceRtCamera>();
			t.Check( camera.BodyId == 429 && cameraTool.ModelId == 429 && SWModel.Choices(cameraTool).Length == 2, "RT camera model choices" );
			foreach ( int id in SWModel.Choices(cameraTool) )
			{
				cameraTool.Housing = id;
				t.Check( cameraTool.Build(camera.GameObject,Transform.Zero,false,false,cameraTool.Settings()) == camera.GameObject && camera.BodyId == id, "apply camera model "+id );
				var box = camera.GetComponent<BoxCollider>();
				var lens = camera.Feed.Camera;
				t.Check( box.Scale == SWModel.CameraSize(id) && lens.LocalPosition.z > box.Scale.z && lens.LocalRotation.Forward.z > 0.999f, "RT lens outside case "+id );
				t.Check( camera.GameObject.Tags.Has("camera_entity") && camera.GetComponentInChildren<ModelRenderer>().RenderType == ModelRenderer.ShadowRenderType.Off, "RT camera collision group and shadow" );
				cameraTool.Housing = 0;
				cameraTool.Copy(camera);
				t.Check( cameraTool.ModelId == id, "copy RT housing "+id );
			}
			var options = new SWRTOptions();
			t.Check( options.Width == 512 && options.Height == 512 && options.HDR && options.Filter == SWRTFilter.Anisotropic && options.Slowdown == 0.8f && options.RenderRange == 512, "personal RT defaults" );
			var clock = options.Schedule;
			clock.Advance(1,0.8f);
			clock.Observe();
			clock.Observe();
			clock.Advance(2,0.8f);
			t.Check( clock.Render, "two observed cameras render together" );
			clock.Observe();
			clock.Observe();
			clock.Advance(3,0.8f);
			t.Check( !clock.Render, "two cameras skip one frame at 0.8" );
			clock.Advance(4,0f);
			t.Check( clock.Render, "zero slowdown" );
			var screen = SWTestPrefab( "swire/media/rt_screen.prefab" ).GetComponent<SWRenderScreen>();
			t.Check( screen.ToggleLink( camera.GameObject ) && !screen.ToggleLink( values.GameObject ), "direct link requires camera" );
			scene.GameTick( 0.02 );
			t.Check( !camera.Live && camera.RequestPicture() == null && camera.LensFov == 80, "RT camera starts off" );
			t.Check( !screen.StartActive && !screen.SourceCamera.IsValid() && screen.Crop == Vector3.One && screen.Scroll == Vector3.Zero, "RT screen starts off with full picture" );
			var level = new GameObject().AddComponent<SWValue>();
			level.Value = -1;
			foreach ( var key in new string[] { "Active", "Scale X", "Scroll Y" } ) SWCable.Connect( level, "Out", screen, key );
			SWCable.Connect( level, "Out", camera, "Active" );
			SWCable.Connect( level, "Out", camera, "FOV" );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( camera.Live && camera.LensFov == 10, "negative enables camera and clamps FOV" );
			t.Check( screen.SourceCamera == camera.GameObject && screen.Crop.x == -1 && screen.Scroll.y == -1, "negative enables screen and mirrors image" );
			t.Near( screen.PictureScale().y, 22.9f/23.1f, "Wiremod big monitor ratio" );
			screen.Housing = SWScreenFit.Landscape;
			scene.GameTick(0.02);
			var glass = SWScreenFit.Body(SWScreenFit.Landscape);
			t.Near( screen.PictureScale().y, glass.Height / glass.Width, "vertical span follows glass" );
			options.Width = 128;
			options.Height = 192;
			options.HDR = false;
			var texture = camera.RequestPicture(options);
			t.Check( texture != null && texture.Width == 128 && texture.Height == 192 && camera.RequestPicture(options) == texture, "shared RT resolution" );
			options.HDR = true;
			options.Height = 256;
			var hdr = camera.RequestPicture(options);
			t.Check( hdr != null && hdr != texture && hdr.Height == 256, "HDR rebuild" );
			level.Value = 150;
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( camera.Live && camera.LensFov == 120, "RT upper FOV" );
			t.Check( screen.Scroll.y == 150 && screen.Crop.x == 150, "unrestricted RT framing" );
			level.Value = 42;
			screen.Effect = SWMonitorEffect.Projector;
			SWCable.Connect( level, "Out", screen, "Param NoiseScale" );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( camera.LensFov == 42 && screen.Noise == 42 && screen.Crop.x == 42, "RT live inputs before disconnect" );
			SWCable.Unlink( screen, "Param NoiseScale" );
			SWCable.Unlink( screen, "Scale X" );
			SWCable.Unlink( camera, "FOV" );
			scene.GameTick(0.04);
			t.Check( camera.LensFov == 10, "FOV disconnect delivers zero and clamps" );
			level.Value = 0;
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( !camera.Live && camera.RequestPicture() == null, "zero disables RT camera" );

			t.Check( !screen.SourceCamera.IsValid() && screen.Crop.x == 0, "zero disables screen and preserves zero scale" );
			t.Check( screen.Crop.x == 0 && screen.Crop.y == 1 && screen.Noise == 0, "disconnect delivers zero, untouched axis keeps default" );
			var pair = new GameObject();
			var monitor = GameObject.Clone("swire/media/rt_screen.prefab").GetComponent<SWRenderScreen>();
			var video = GameObject.Clone("swire/media/rt_camera.prefab").GetComponent<SWRenderCamera>();
			monitor.GameObject.Parent = pair;
			video.GameObject.Parent = pair;
			monitor.Housing = 535;
			monitor.Effect = SWMonitorEffect.Hologram;
			video.Housing = 430;
			video.FieldOfView = 58;
			video.StartActive = true;
			monitor.StartActive = true;
			SWCable.Connect(video,"Video",monitor,"Camera");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			var serialized = pair.Serialize().ToJsonString();
			pair.Destroy();
			scene.GameTick(0.02);
			var restored = new GameObject();
			restored.Deserialize(Json.ParseToJsonObject(serialized));
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			var savedMonitor = restored.GetComponentInChildren<SWRenderScreen>();
			var savedVideo = restored.GetComponentInChildren<SWRenderCamera>();
			t.Check(savedMonitor.BodyId==535 && savedMonitor.Effect==SWMonitorEffect.Hologram && savedVideo.BodyId==430 && savedVideo.LensFov==58,"RT housings and settings survive reload");
			t.Check(savedMonitor.Wired("Camera") && savedMonitor.SourceCamera==savedVideo.GameObject && savedVideo.Live,"restored RT video cable");
			restored.Destroy();
			var a = new GameObject().AddComponent<SWRadio>();
			var b = new GameObject().AddComponent<SWRadio>();
			var c = new GameObject().AddComponent<SWRadio>();
			SWSendLevel( a, "1", 13 );
			SWSendLevel( b, "2", 24 );
			scene.GameTick( 0.04 );
			t.Near( SWPorts.Find( a, "2", true ).Port.Value, 24f, "simultaneous radio reception" );
			t.Near( SWPorts.Find( b, "1", true ).Port.Value, 13f, "simultaneous radio transmission" );
			SWSendLevel( c, "1", 17 );
			scene.GameTick( 0.04 );
			t.Near( SWPorts.Find( b, "1", true ).Port.Value, 17f, "new sender wins per signal" );
			t.Near( SWPorts.Find( a, "2", true ).Port.Value, 24f, "other line preserved" );
			SWSendLevel( c, "1", 0 );
			scene.GameTick( 0.04 );
			t.Near( SWPorts.Find( b, "1", true ).Port.Value, 0f, "radio handles a zero update" );

			var jet = GameObject.Clone( "swire/physics/thruster.prefab" ).GetComponent<SWThruster>();
			jet.WorldPosition = Vector3.Left*500;
			jet.Body.Gravity = false;
			jet.Force = 5f;
			var power = new GameObject().AddComponent<SWValue>();
			power.Value = -1;
			SWCable.Connect( power, "Out", jet, "A" );
			for ( int i=0; i<10; i++ ) scene.GameTick( 0.02 );
			t.Check( jet.Running && jet.Body.Velocity.z > 0, "negative scalar thrust reverses " + jet.ForceMin + " / " + jet.Body.Velocity );
			jet.Bidirectional = false;
			scene.GameTick( 0.04 );
			t.Check( !jet.Running, "unidirectional rejects negative input" );
			jet.Body.Velocity = Vector3.Zero;
			power.Value = 1;
			for ( int i=0; i<10; i++ ) scene.GameTick( 0.02 );
			t.Check( jet.Running && jet.Body.Velocity.z < 0, "positive scalar thrust into mounting surface" );
			jet.Enabled = false;
			var hover = GameObject.Clone( "swire/physics/hoverball.prefab" ).GetComponent<SWHover>();
			hover.WorldPosition = new Vector3(100,300,200);
			var body = hover.GetComponent<Rigidbody>();
			hover.Calculate(0.02f);
			t.Check( !body.Gravity && hover.TargetZ == 200f && body.MassOverride == 150f, "hoverball initializes on its own altitude" );
			SWSendLevel( hover, "ZVelocity", 2f );
			hover.Calculate(0.02f);
			t.Near( hover.TargetZ, 203f, "ZVelocity integrates target" );
			SWSendLevel( hover, "ZTarget", 240f );
			SWSendLevel( hover, "HoverMode", 0f );
			hover.Calculate(0.02f);
			t.Check( body.Gravity && body.MassOverride == 1f && hover.TargetZ == 240f, "released hoverball retains setpoint" );
			t.Near( SWPorts.Find( hover, "Distance", true ).Port.Value, 40f, "hoverball distance" );

			var plug = RamProp( Vector3.Left*300, true ).AddComponent<SWDataPlug>();
			var socket = RamProp( Vector3.Left*300, false ).AddComponent<SWDataSocket>();
			plug.WorldPosition = socket.Seat;
			socket.WeldOnPlug = true;
			socket.WeldStrength = 750f;
			plug.Evaluate( 0.02f );
			var weld = plug.GetComponent<FixedJoint>();
			t.Check( weld.IsValid() && weld.Body == socket.GameObject && weld.BreakForce == 750f, "data socket seats and welds the data plug" );
			SWSendLevel( socket, "Eject", 1f );
			t.Check( !weld.IsValid() && !plug.Peer.IsValid(), "data plug eject releases weld" );
			var freezer = new GameObject().AddComponent<SWFreezer>();
			var aBody = RamProp( Vector3.Forward*100, true ).GetComponent<Rigidbody>();
			var bBody = RamProp( Vector3.Forward*120, true ).GetComponent<Rigidbody>();
			freezer.ToggleLink( aBody.GameObject );
			freezer.ToggleLink( bBody.GameObject );
			freezer.Freeze( 1 );
			t.Check( !aBody.MotionEnabled && !bBody.MotionEnabled, "freeze both linked bodies" );
			freezer.ToggleLink( aBody.GameObject );
			freezer.Freeze( 1 );
			t.Check( aBody.MotionEnabled && !bBody.MotionEnabled, "unlink while frozen" );
			freezer.Enabled = false;
			t.Check( bBody.MotionEnabled, "disable frees remaining body" );
			var clutch = new GameObject().AddComponent<SWClutch>();
			t.Check( clutch.AddPair( aBody.GameObject, bBody.GameObject ) && !clutch.AddPair( bBody.GameObject, aBody.GameObject ), "direct clutch pair rejects duplicate" );
			clutch.Friction = 3;
			clutch.Evaluate( 0.02f );
			t.Check( clutch.PairCount == 1 && aBody.GetComponent<BallJoint>().Friction == 300, "direct clutch pair friction" );
			clutch.UnlinkProp( bBody.GameObject );
			clutch.Friction = 0;
			clutch.Evaluate( 0.02f );
			t.Check( !aBody.GetComponent<BallJoint>().IsValid() && clutch.PairCount == 0, "direct clutch pair unlink" );

			var x = new GameObject().AddComponent<SWDuplex>();
			var y = new GameObject().AddComponent<SWDuplex>();
			var z = new GameObject().AddComponent<SWDuplex>();
			x.Channel = y.Channel = z.Channel = 2;
			y.WorldPosition = Vector3.Left*20;
			z.WorldPosition = Vector3.Left*10;
			x.Evaluate( 1f );
			t.Check( x.Peer == z, "nearest partner" );
			z.WorldPosition = Vector3.Left*40;
			x.Evaluate( 1f );
			t.Check( x.Peer == y, "nearest partner changes when moved" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckPickerControls( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var support = new GameObject();
			var scalar = new GameObject().AddComponent<SWPlaceThruster>();
			var vector = new GameObject().AddComponent<SWPlaceVthruster>();
			var units = new GameObject().AddComponent<SWPlaceUnits>();
			var tools = new SWPlacement[] { scalar, vector, units, new GameObject().AddComponent<SWPlaceBalloondeployer>(),
				new GameObject().AddComponent<SWPlaceOutput>(), new GameObject().AddComponent<SWPlaceValues>(),
				new GameObject().AddComponent<SWPlaceTurret>() };
			int[] counts = new int[] { 2, 3, 2, 1, 1, 4, 1 };
			for ( int i=0; i<tools.Length; i++ )
			{
				var sheet = panel.AddChild<UISheet>();
				sheet.Target = tools[i];
				sheet.Rebuild();
				sheet.Descendants.OfType<UISheet>().First().Rebuild();
				var enums = sheet.Descendants.OfType<EnumControl>().Count();
				t.Check( enums >= counts[i], tools[i].ToolId + " dropdowns " + enums );
			}

			t.Check( scalar.Exhaust == SWThrustEffect.Fire && scalar.ThrustSound == SWThrustSound.Off &&
				vector.Exhaust == scalar.Exhaust && vector.ThrustSound == scalar.ThrustSound, "Wiremod thruster defaults" );
			vector.Axes = SWThrustSpace.LocalXYWorldZ;
			vector.Exhaust = SWThrustEffect.Smoke;
			vector.ThrustSound = SWThrustSound.Rocket;
			var v = vector.Build(support,Transform.Zero,true,true,vector.Settings()).GetComponent<SWVectorThruster>();
			t.Check( v.WorldZ && v.Exhaust == SWThrustEffect.Smoke && v.ThrustSound == SWThrustSound.Rocket, "vector thruster picker placement" );
			v.Axes = SWThrustSpace.World;
			vector.Copy(v);
			t.Check( !v.WorldZ && !v.LocalAxes && vector.Axes == SWThrustSpace.World, "copy world direction space" );
			v.GameObject.Destroy();

			var jet = scalar.Build(support,Transform.Zero,true,true,scalar.Settings()).GetComponent<SWThruster>();
			var power = new GameObject().AddComponent<SWValue>();
			power.Value = 1f;
			SWCable.Connect( power, "Out", jet, "A" );
			for ( int i=0; i<5; i++ )
			{
				scalar.Exhaust = (SWThrustEffect)i;
				scalar.ThrustSound = (SWThrustSound)i;
				scalar.Build(jet.GameObject, Transform.Zero,true,false,scalar.Settings());
				for ( int j=0; j<4; j++ ) scene.GameTick(0.02);
				t.Check( jet.Running && jet.Exhaust == scalar.Exhaust && jet.ThrustSound == scalar.ThrustSound, "update running thruster " + i );
				var fx = jet.GetComponentInChildren<ParticleEffect>(true);
				t.Check( fx.IsValid() == (i!=4) && (i==4 || jet.GetComponentsInChildren<ParticleEffect>(true).Any(x=>x.ParticleCount>0)), "thruster particles " + i + " " + jet.ActiveEffect );
				if ( i!=4 )
				{
					t.Check( GameResource.Load<SoundEvent>(jet.LoopPath) != null, "thruster sound " + jet.LoopPath );
					var handle = Sound.Play(jet.LoopPath,jet.WorldPosition);
					t.Check( handle.IsValid(), "thruster playback " + i );
					if ( handle.IsValid() ) handle.Stop();
				}
				else t.Check( jet.LoopPath == "" && jet.ActiveEffect == SWThrustEffect.Off, "silent and invisible selection" );
			}
			jet.ForceMin = 2f;
			scene.GameTick(0.04);
			t.Check( !jet.Running, "thrust below Force Min stays off" );
			var soundTool = new GameObject().AddComponent<SWPlaceSound>();
			var soundSheet = panel.AddChild<UISheet>();
			soundSheet.Target = soundTool;
			soundSheet.Rebuild();
			soundSheet.Descendants.OfType<UISheet>().First().Rebuild();
			t.Check( !soundSheet.Descendants.OfType<ResourceSelectControl>().Single().IsWideMode &&
				GameResource.Load<SoundEvent>(soundTool.SelectedSound) != null, "sound emitter picker with selected event" );
			soundTool.SelectedSound = SWModel.GunSound(401,"");
			var sound = soundTool.Build(support,Transform.Zero,true,true,soundTool.Settings()).GetComponent<SWSound>();
			scene.GameTick(0.04);
			t.Check( sound.EventPath == soundTool.SelectedSound, "emit selected sound" );
			soundTool.SelectedSound = null;
			soundTool.Build(sound.GameObject, Transform.Zero,true,false,soundTool.Settings());
			scene.GameTick(0.04);
			t.Check( sound.EventPath == "", "clear sound picker" );

			sound.SelectedSound = SWModel.GunSound(401,"");
			soundTool.Copy(sound);
			t.Check( soundTool.SelectedSound == SWModel.GunSound(401,""), "copy updates the sound picker" );

			var filterTool = new GameObject().AddComponent<SWPlaceTargetFinder>();
			t.Check( SWModel.Choices( filterTool ).Length == 2 && filterTool.ModelId == 310, "finder model menu" );
			filterTool.Housing = 430;
			t.Check( filterTool.ModelId == 310, "finder rejects camera housing" );
			var filters = panel.AddChild<UISheet>();
			filters.Target = filterTool;
			filters.Rebuild();
			filters.Descendants.OfType<UISheet>().First().Rebuild();
			t.Check( !filters.Descendants.OfType<ResourceSelectControl>().Single().IsWideMode, "target finder model filter picker" );
			var prop = RamProp(Vector3.Forward*120f,false);
			prop.AddComponent<ModelRenderer>().Model = SWModel.Stock(400);
			filterTool.Props = true;
			filterTool.PaintTarget = true;
			filterTool.PropModels = SWModel.Stock(400).ResourcePath;
			var finder = filterTool.Build(support,Transform.Zero,true,true,filterTool.Settings()).GetComponent<SWFinder>();
			for ( int i=0; i<10; i++ ) scene.GameTick(0.02);
			var paintedModel = prop.GetComponent<ModelRenderer>();
			t.Check( finder.Marked == prop && paintedModel.Tint == Color.Red, "selected prop model painted" );
			finder.PropModels = SWModel.Stock(401).ResourcePath;
			for ( int i=0; i<10; i++ ) scene.GameTick(0.02);
			finder.TickFinder( 1f );
			t.Check( !finder.Marked.IsValid() && paintedModel.Tint == Color.White, "other models excluded and tint restored" );
			finder.PropModels += "," + SWModel.Stock(400).ResourcePath;
			finder.TickFinder( 1f );
			t.Check( paintedModel.Tint == Color.Red, "model list" );
			paintedModel.Tint = Color.Blue;
			finder.ResetSelection();
			t.Check( paintedModel.Tint == Color.Blue, "preserve an intervening recolor" );
			finder.TickFinder( 1f );
			finder.Enabled = false;
			t.Check( paintedModel.Tint == Color.Blue, "disable restores target tint" );

			units.SourceUnit = SWUnit.MetersPerSecond;
			units.DestinationUnit = SWUnit.KilometersPerHour;
			var converter = units.Build(support,Transform.Zero,true,true,units.Settings()).GetComponent<SWUnits>();
			converter.Value = 10f;
			t.Near( converter.Evaluate(0.02f), 36f, "dropdown speed conversion" );
			converter.From = "lb";
			converter.To = "kg";
			units.Copy(converter);
			t.Check( units.SourceUnit == SWUnit.Pounds && units.DestinationUnit == SWUnit.Kilograms, "copy old unit codes" );
		}
	}
	finally { scene.Destroy(); }
}
