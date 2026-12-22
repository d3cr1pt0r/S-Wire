void CheckHoloGrid( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceHologrid>();
			var obj = tool.Build( new GameObject(), Transform.Zero, true, true, tool.Settings() );
			var grid = obj.GetComponent<SWHoloGrid>();
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var preview = panel.AddChild<SWHelp>();
			var live = panel.AddChild<SWHelp>();
			preview.Bind( tool.ToolId, tool, "Setup" );
			live.Bind( tool.ToolId, grid, "Inputs" );
			t.Check( SWLimits.Get("max_hologrid") == 20 && grid.BodyId == 304 && tool.ModelId == 304 &&
				!grid.WorldMode && SWTipText.Body(grid) == "(Local)", "Holo Grid defaults and tip" );
			grid.Contact( obj.WorldPosition, true );
			grid.Contact( obj.WorldPosition, true );
			grid.Contact( obj.WorldPosition, false );
			t.Check( grid.WorldMode && SWTipText.Body(grid) == "(GPS)", "Use toggles once per press" );
			live.Tick();
			t.Check( live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.StartsWith("GPS mode") ) &&
				preview.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.StartsWith("Local mode") ), "inspector follows Use independently of Q" );
			tool.Copy( grid );
			preview.Tick();
			t.Check( preview.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.StartsWith("GPS mode") ), "Q follows GPS copy" );
			t.Check( tool.StartGPS, "copy current GPS mode" );
			tool.StartGPS = false;
			tool.Build( obj, Transform.Zero, false, false, tool.Settings() );
			t.Check( !grid.WorldMode, "local update replaces Use" );
			tool.StartGPS = true;
			tool.Build( obj, Transform.Zero, false, false, tool.Settings() );
			t.Check( grid.WorldMode, "GPS update" );
			t.Check( !tool.Build( obj, Transform.Zero, false, false, "{\"StartGPS\":0}" ).IsValid() &&
				grid.WorldMode, "reject malformed GPS option without editing" );
			var value = new GameObject().AddComponent<SWValue>();
			value.Value = 0;
			SWCable.Connect( value, "Out", grid, "UseGPS" );
			t.Check( !grid.WorldMode, "initial zero overrides GPS" );
			SWCable.Unlink( grid, "UseGPS" );
			t.Check( !grid.WorldMode, "disconnect stays local" );
			var gps = SWCable.Connect( value, "Out", grid, "UseGPS" );
			grid.Contact( obj.WorldPosition, true );
			grid.Contact( obj.WorldPosition, false );
			for ( int i=0; i<5; i++ ) scene.GameTick(0.02);
			t.Check( grid.WorldMode && grid.Out.Value == 1 && SWCable.At(grid,"UseGPS") == gps, "steady zero preserves manual GPS" );
			SWCable.Unlink( grid, "UseGPS" );
			t.Check( !grid.WorldMode, "disconnect zero after manual toggle" );
			gps = SWCable.Connect( value, "Out", grid, "UseGPS" );
			value.Out.Emit( value, -1 );
			t.Check( grid.WorldMode && gps.IsValid(), "negative GPS input" );
			grid.Contact( obj.WorldPosition, true );
			grid.Contact( obj.WorldPosition, false );
			value.Out.Emit( value, -1 );
			t.Check( !grid.WorldMode, "steady negative preserves manual local" );
			value.Out.Emit( value, -2 );
			t.Check( grid.WorldMode, "changed negative selects GPS" );
			tool.StartGPS = false;
			tool.Build( obj, Transform.Zero, false, false, tool.Settings() );
			value.Out.Emit( value, -2 );
			t.Check( !grid.WorldMode && SWCable.At(grid,"UseGPS") == gps, "settings override a steady input without disconnecting it" );
			value.Out.Emit( value, 1 );
			t.Check( grid.WorldMode, "next input change overrides settings" );
			SWCable.Unlink( grid, "UseGPS" );
			t.Check( !grid.WorldMode, "disconnect resets GPS" );
			var marker = new GameObject().AddComponent<SWMarker>();
			var prop = new GameObject();
			marker.Support = prop;
			prop.WorldPosition = Vector3.Up * 30;
			prop.WorldRotation = Rotation.FromYaw(90);
			var emitter = new GameObject().AddComponent<SWHolo>();
			SWCable.Connect( grid, "Grid", emitter, "Grid" );
			SWCable.Connect( marker, "Entity", grid, "Reference" );
			var pos = Vector3.Forward * 12;
			emitter.RefreshFrame();
			t.Near( (emitter.Project(pos,false) - prop.WorldTransform.PointToWorld(pos)).Length, 0, "rotated reference" );
			grid.Contact( obj.WorldPosition, true );
			grid.Contact( obj.WorldPosition, false );
			emitter.RefreshFrame();
			t.Check( emitter.Project(pos,false) == pos, "GPS bypasses reference" );
			prop.WorldPosition += Vector3.Up * 15;
			grid.Contact( obj.WorldPosition, true );
			grid.Contact( obj.WorldPosition, false );
			emitter.RefreshFrame();
			t.Near( (emitter.Project(pos,false) - prop.WorldTransform.PointToWorld(pos)).Length, 0, "return to moved reference" );
			SWCable.Unlink( grid, "Reference" );
			emitter.RefreshFrame();
			t.Near( (emitter.Project(pos,false) - obj.WorldTransform.PointToWorld(pos)).Length, 0, "no reference uses grid" );
			obj.Destroy();
			var root = new GameObject();
			var child = new GameObject();
			child.Parent = root;
			var savedGrid = root.AddComponent<SWHoloGrid>();
			var savedMarker = child.AddComponent<SWMarker>();
			savedMarker.Support = child;
			SWCable.Connect( savedMarker, "Entity", savedGrid, "Reference" );
			savedGrid.Contact( Vector3.Zero, true );
			savedGrid.Contact( Vector3.Zero, false );
			var saved = root.Serialize().ToJsonString();
			root.Destroy();
			scene.GameTick(0.02);
			var restored = new GameObject();
			restored.Deserialize( Json.ParseToJsonObject(saved) );
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			var loaded = restored.GetComponent<SWHoloGrid>();
			t.Check( loaded.WorldMode && loaded.Wired("Reference") && SWDevice.Resolve(loaded.Reference) == restored.Children.First(),
				"grid reload retains Use and remaps Reference" );
			foreach ( int level in new int[] { 0, 1 } )
			{
				var pair = new GameObject();
				var device = pair.AddComponent<SWHoloGrid>();
				var source = new GameObject();
				source.Parent = pair;
				var signal = source.AddComponent<SWValue>();
				signal.Value = level;
				SWCable.Connect( signal, "Out", device, "UseGPS" );
				for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
				device.Contact( Vector3.Zero, true );
				device.Contact( Vector3.Zero, false );
				var data = pair.Serialize().ToJsonString();
				pair.Destroy();
				scene.GameTick(0.02);
				var copy = new GameObject();
				copy.Deserialize( Json.ParseToJsonObject(data) );
				for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
				var result = copy.GetComponent<SWHoloGrid>();
				t.Check( result.Wired("UseGPS") && result.WorldMode == (level == 0), "restore manual mode over steady " + level );
				var restoredSignal = copy.Children.First().GetComponent<SWValue>();
				restoredSignal.Value = level + 1;
				for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
				t.Check( result.WorldMode, "restored input still follows changes" );
				restoredSignal.Value = 0;
				for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
				t.Check( !result.WorldMode, "restored input returns to local" );
			}
		}
	}
	finally { scene.Destroy(); }
}
