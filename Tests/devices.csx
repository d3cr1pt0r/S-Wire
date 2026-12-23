void CheckWireTab( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var player = GameObject.Clone( "prefabs/engine/player.prefab" );
			player.NetworkSpawn( true, Connection.Local );
			new GameObject().AddComponent<CameraComponent>();
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var menu = panel.AddChild<ToolsMenu>();
			t.Check( menu.Descendants.OfType<SWTab>().Count() == 1 && menu.Descendants.OfType<ToolsTab>().Count() == 1, "one addon tab alongside Tools" );
			var tabs = menu.TabBar.Tabs.ToList();
			menu.TabBar.SelectTab( tabs.First( x => x.UserData is SWTab ) );
			var tab = menu.Descendants.OfType<SWTab>().First();
			var list = tab.Descendants.OfType<SWComponentTree>().First();
			var sidebar = list.Tree;
			var filter = tab.Children.OfType<UIGroupedList>().First();
			var devices = list.Primary;
			var physics = sidebar.Roots.First( x => x.Title == "Physics" );
			var force = physics.Children.First( x => x.Title == "Force" );
			var thruster = devices["SWPlaceThruster"];
			t.Check( thruster.Parent == force && !sidebar.OpenItems.Any(), "nested tools start collapsed" );
			sidebar.Select( devices["SWPlaceGate"] );
			var gun = player.GetComponent<PlayerInventory>().GetWeapon<Toolgun>();
			t.Check( gun.IsValid() && gun.GetCurrentMode() is SWPlaceGate, "equip Gate from sidebar" );
			tab.Tick();
			sidebar.Select( physics );
			sidebar.Select( force );
			t.Check( sidebar.OpenItems.Contains( physics ) && sidebar.OpenItems.Contains( force )
				&& gun.GetCurrentMode() is SWPlaceGate, "opening nested branches keeps equipped tool" );
			sidebar.Select( physics );
			t.Check( !sidebar.OpenItems.Contains( physics ) && sidebar.OpenItems.Contains( force ), "closing a parent remembers nested choices" );
			sidebar.Select( physics );
			var saved = sidebar.OpenItems.ToList();
			filter.Filter = "  CAMERA CONTROLLER ";
			tab.Tick();
			t.Check( sidebar.Roots.Count() == 1 && sidebar.Roots.First().Title == "Vehicle Control"
				&& sidebar.Roots.First().Matches.First() == devices["SWPlaceCam"], "name search skips aliases" );
			filter.Filter = "detection";
			tab.Tick();
			t.Check( sidebar.Roots.First().Matches.Any( x => x.Tool == "SWPlaceWeight" ), "category search keeps alternate locations" );
			filter.Filter = "screens";
			tab.Tick();
			var visuals = sidebar.Roots.First();
			var screens = visuals.Matches.First();
			t.Check( visuals.Title == "Visuals" && screens.Title == "Screens" && screens.Matches.Count == screens.Count
				&& sidebar.OpenItems.Contains( visuals ) && sidebar.OpenItems.Contains( screens ), "folder search shows nested tools" );
			filter.Filter = "unmatched term";
			tab.Tick();
			t.Check( !sidebar.Roots.Any() && sidebar.Style.Display == Sandbox.UI.DisplayMode.None, "no results" );
			filter.Filter = null;
			tab.Tick();
			t.Check( sidebar.OpenItems.Count == saved.Count && saved.All( x => sidebar.OpenItems.Contains( x ) ), "restore browsing after search" );
			list.SetExpanded( true );
			t.Check( sidebar.OpenItems.Count == 21, "expand every nested category" );
			list.SetExpanded( false );
			t.Check( !sidebar.OpenItems.Any(), "collapse every nested category" );
			filter.Filter = "thruster";
			tab.Tick();
			sidebar.Select( thruster );
			tab.Tick();
			filter.Filter = "";
			tab.Tick();
			t.Check( gun.GetCurrentMode() is SWPlaceThruster && sidebar.OpenItems.Contains( physics )
				&& sidebar.OpenItems.Contains( force ), "reveal a tool picked in search" );
			var recycled = new Sandbox.UI.TreeRow();
			sidebar.OnRow( recycled, force );
			t.Check( recycled.HasClass( "current-group" ) && recycled.HasClass( "folder" ), "active folder" );
			sidebar.OnRow( recycled, thruster );
			t.Check( recycled.HasClass( "chosen" ) && !recycled.HasClass( "folder" ), "active device" );
			sidebar.OnRow( recycled, devices["SWPlaceWheel"] );
			t.Check( !recycled.HasClass( "chosen" ) && (recycled.UserData as Sandbox.UI.Label).Text == "", "pooled device row clears check" );
			recycled.Delete( true );
			var camAlias = visuals.Children.First( x => x.Tool == "SWPlaceCam" );
			sidebar.Select( camAlias );
			tab.Tick();
			t.Check( gun.GetCurrentMode() is SWPlaceCam && !sidebar.OpenItems.Contains( devices["SWPlaceCam"].Parent ), "alias keeps the clicked path" );
			sidebar.Select( devices["SWPlaceGate"] );
			tab.Tick();
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			var picker = tab.Descendants.OfType<SWGatePicker>().First();
			var tree = picker.Tree;
			var groups = tree.Roots.ToList();
			t.Check( groups.Count == 17 && groups.Sum( g => g.Gates.Count ) == 229, "all gate categories and operations" );
			var modes = gun.GameObject.GetComponents<SWPlacement>( true ).ToList();
			foreach ( var group in groups )
				foreach ( var item in group.Gates )
				{
					var mode = modes.First( m => m.ToolId == item.Tool );
					int originalIndex = mode.GateIndex;
					mode.GateIndex = item.Index;
					t.Check( mode.IsGate && mode.GateIndex == item.Index && (item.Tool == "SWPlaceGate" || !devices.ContainsKey( item.Tool )),
						"select gate only inside picker " + item.Title );
					var guide = SWGuide.Build( item.Tool, mode );
					t.Check( !string.IsNullOrWhiteSpace( guide.Summary ) && guide.Rows.Any( r => r.Page == "Setup" ),
						"guide for " + group.Title + " / " + item.Title );
					mode.GateIndex = originalIndex;
				}
			var logic = groups.First( g => g.Title == "Logic" );
			var unary = logic.Gates.First( x => x.Title == "NOT" );
			var selected = gun.GetMode<SWPlaceGate>();
			var original = groups.First( g => g.Gates.Any( x => x.Tool == selected.ToolId && x.Index == selected.GateIndex ) );
			t.Check( tree.OpenItems.Contains( original ), "current gate category starts open" );
			if ( tree.OpenItems.Contains( logic ) ) tree.Close( logic );
			tree.Select( logic );
			t.Check( tree.OpenItems.Contains( logic ) && gun.GetCurrentMode() == selected, "expand without changing tool" );
			tree.Select( logic );
			t.Check( !tree.OpenItems.Contains( logic ), "collapse a category" );
			tree.Open( logic );
			var before = tree.OpenItems.ToList();
			var search = picker.Descendants.OfType<Sandbox.UI.TextEntry>().First();
			search.Text = " AND ";
			picker.Tick();
			t.Check( logic.Matches.Count == 1 && logic.Matches[0].Title == "AND"
				&& tree.Roots.All( group => group.Matches.All( gate => gate.Title != "Random" ) ), "match gate words" );
			search.Text = "not";
			picker.Tick();
			t.Check( tree.Roots.Contains( logic ) && logic.Matches.Count == 1 && logic.Matches[0] == unary
				&& tree.Roots.All( group => group.Matches.Count != 0 && tree.OpenItems.Contains( group ) ), "grouped gate search" );
			search.Text = "clock";
			picker.Tick();
			t.Check( tree.Roots.Sum( g => g.Matches.Count( x => x.Tool == "SWPlaceClock" ) ) == 5, "old clock name finds waves" );
			search.Text = "missing search";
			picker.Tick();
			t.Check( !tree.Roots.Any() && tree.Style.Display == Sandbox.UI.DisplayMode.None, "empty tree search" );
			picker.ClearSearch();
			t.Check( before.Count == tree.OpenItems.Count && before.All( g => tree.OpenItems.Contains( g ) ), "restore branches on clear" );
			search.Text = "logic";
			picker.Tick();
			t.Check( tree.Roots.Count() == 1 && logic.Matches.Count == logic.Gates.Count, "category name includes every child" );
			tree.Select( unary );
			tab.Tick();
			t.Check( tab.Descendants.OfType<SWGatePicker>().First() == picker && search.Text == "logic", "keep tree and query when port types change" );
			var row = new Sandbox.UI.TreeRow();
			tree.OnRow( row, logic );
			t.Check( row.HasClass( "current-group" ) && row.Text == "Logic", "active group" );
			tree.OnRow( row, unary );
			t.Check( row.HasClass( "chosen" ) && row.Text == "NOT" && !row.HasClass( "category" ), "selected gate" );
			tree.OnRow( row, logic.Gates.First( g => g.Title == "AND" ) );
			t.Check( !row.HasClass( "chosen" ) && (row.UserData as Sandbox.UI.Label).Text == "", "recycled rows clear old highlight" );
			row.Delete( true );
			picker.Reveal();
			t.Check( search.Text == "" && tree.OpenItems.Contains( logic ), "show the selected gate" );
			var tool = gun.GetMode<SWPlaceFunction>();
			t.Check( gun.GetCurrentMode() == tool && tool.Operation == SWUnaryOp.Not && tool.Name == "Wire Gate", "switch to unary operation" );
			var obj = tool.Build( new GameObject(), new Transform( Vector3.Zero, Rotation.Identity ), false, true, tool.Settings() );
			t.Check( obj.GetComponent<SWFunction>().Operation == SWUnaryOp.Not, "place from gate chooser" );
			t.Check( tab.Inspect( obj ), "inspect selected gate" );
			var help = tab.Descendants.OfType<SWHelp>().First();
			help.Toggle();
			help.Toggle();
			tab.Inspect( obj );
			t.Check( tab.Descendants.OfType<SWHelp>().Count() == 1 && panel.Descendants.OfType<SWHelp>().Count() == 1, "help stays in the S&Wire tab" );
			sidebar.Select( devices["SWPlaceRanger"] );
			tab.Tick();
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			t.Check( tab.Descendants.OfType<SWModelTile>().Any( x => x.ModelId == 300 && x.HasClass("selected") ), "ranger enters correct model page" );
			sidebar.Select( devices["SWPlaceNumpad"] );
			tab.Tick();
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			t.Check( tab.Descendants.OfType<SWModelTile>().Count( x => x.ModelId == 313 && x.HasClass("selected") ) == 1
				&& gun.GetMode<SWPlaceKeyboard>().ModelId == 312, "Numpad and Keyboard use their own equipment models" );
			t.Check( !gun.GetMode<SWPlaceDataplug>().Attach && gun.GetMode<SWPlaceDatasocket>().Attach, "socket mounts and plug moves" );
			foreach ( string id in new string[] { "SWWiringTool", "SWDebugger", "SWPointer", "SWPlaceGate" } )
			{
				sidebar.Select( devices[id] );
				tab.Tick();
				tab.Descendants.OfType<UISheet>().First().Rebuild();
				t.Check( tab.Descendants.OfType<SWGatePicker>().Count() == (id == "SWPlaceGate" ? 1 : 0), "tree lifecycle " + id );
			}
		}
	}
	finally { scene.Destroy(); }
}

void CheckDevices( SWChecks t )
{
	CheckWireTab( t );
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var socket = GameObject.Clone( "swire/connectors/datasocket.prefab" ).GetComponent<SWDataSocket>();
			socket.GetComponent<Rigidbody>().MotionEnabled = false;
			socket.WorldRotation = Rotation.LookAt( Vector3.Up, Vector3.Left );
			var plug = GameObject.Clone( "swire/connectors/dataplug.prefab" ).GetComponent<SWDataPlug>();
			// Exercise pull-to-release inside a deliberately wide capture radius.
			socket.WeldOnPlug = false;
			plug.JoinDistance = socket.JoinDistance = 28f;
			plug.WorldPosition = socket.Seat + Vector3.Left * 8f;
			var body = plug.GetComponent<Rigidbody>();
			body.Gravity = false;
			var bank = new GameObject().AddComponent<SWDataStore>();
			SWCable.Connect( bank, "Memory", socket, "Memory" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( plug.Seated && plug.WriteCell( 2, 17 ) && bank.Read( 2 ) == 17, "dock and use memory" );
			t.Check( (plug.WorldPosition - socket.Seat).Length < 0.3f && plug.WorldRotation.Up.Dot( Vector3.Left ) > 0.99f, "plug seated along socket normal" );
			plug.WorldPosition = socket.Seat + Vector3.Left * 9f;
			for ( int i = 0; i < 12; i++ ) scene.GameTick( 0.02 );
			t.Check( !plug.Seated && !plug.WriteCell( 2, 55 ) && socket.Connected.Value == 0f, "pull free inside join radius" );
			plug.WorldPosition = Vector3.Left * 90f;
			scene.GameTick( 0.04 );
			plug.WorldPosition = socket.Seat + Vector3.Left * 10f;
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( plug.Seated, "return to reconnect" );
			var eject = new GameObject().AddComponent<SWValue>();
			SWCable.Connect( eject, "Out", socket, "Eject" );
			for ( int i = 0; i < 5; i++ ) scene.GameTick( 0.02 );
			t.Check( !plug.Seated && !plug.Peer.IsValid() && body.Velocity.Dot( Vector3.Left ) > 1f, "eject imparts outward velocity" );

			var lever = GameObject.Clone( "swire/controls/lever.prefab" ).GetComponent<SWLever>();
			lever.WorldPosition = Vector3.Forward * 100f;
			lever.GetComponent<Rigidbody>().MotionEnabled = false;
			lever.MinAngle = -30f;
			lever.MaxAngle = 60f;
			lever.Minimum = -10f;
			lever.Maximum = 20f;
			lever.SetValue( 20f );
			for ( int i = 0; i < 60; i++ ) scene.GameTick( 0.02 );
			t.Check( lever.Handle.WorldRotation.Up.Dot( Vector3.Right ) > 0.8f && MathF.Abs( lever.Angle.Value - 60f ) < 1f, "lever physical travel" );
			lever.Contact( lever.WorldPosition, true );
			lever.Contact( lever.WorldPosition, false );
			for ( int i = 0; i < 65; i++ ) scene.GameTick( 0.02 );
			float stopped = lever.Angle.Value;
			lever.Handle.AngularVelocity = Vector3.Forward * 3f;
			for ( int i = 0; i < 30; i++ ) scene.GameTick( 0.02 );
			t.Check( MathF.Abs( stopped - 15f ) < 1f && MathF.Abs( stopped - lever.Angle.Value ) < 0.2f && MathF.Abs(lever.Position.Value - 5f) < 0.4f, "lever holds released position" );

			var tablet = GameObject.Clone( "swire/controls/graphics_tablet.prefab" ).GetComponent<SWTablet>();
			tablet.GetComponent<Rigidbody>().MotionEnabled = false;
			tablet.WorldPosition = Vector3.Backward * 100f;
			tablet.Width = 55f;
			tablet.Height = 36f;
			scene.GameTick( 0.04 );
			t.Near( tablet.GetComponent<BoxCollider>().Scale.x, 36f, "tablet height collider" );
			t.Near( tablet.Glass.GameObject.LocalScale.y * 50f, 55f*26.7f/28f, "tablet surface width" );
			tablet.Contact( tablet.WorldTransform.PointToWorld( new Vector3( 36f*14.7f/32f, -55f*26.7f/56f, 0.64f ) ), true );
			t.Check( tablet.CursorX > 0.999f && tablet.CursorY < 0.001f, "tablet top right after resize" );

			var ranger = GameObject.Clone( "swire/sensors/ranger.prefab" ).GetComponent<SWRanger>();
			ranger.GetComponent<Rigidbody>().MotionEnabled = false;
			ranger.WorldPosition = tablet.WorldPosition + Vector3.Up * 40f;
			ranger.WorldRotation = Rotation.LookAt( Vector3.Forward, Vector3.Down );
			scene.GameTick( 0.04 );
			t.Check( ranger.HitObject == tablet.GameObject && MathF.Abs( ranger.BeamOffset.Length - 39.36f ) < 0.1f, "laser ends at actual hit" );
			ranger.ShowLaser = false;
			scene.GameTick( 0.04 );
			t.Check( ranger.BeamOffset == Vector3.Zero && ranger.HitObject == tablet.GameObject, "laser is optional" );
			var finder = new GameObject().AddComponent<SWFinder>();
			finder.Shape = SWFindShape.Cone;
			finder.Radius = 72f;
			scene.GameTick( 0.04 );
			t.Near( finder.BeamOffset.z, 72f, "cone centerline follows the search radius" );
			finder.Shape = SWFindShape.Sphere;
			scene.GameTick( 0.04 );
			t.Check( finder.BeamOffset == Vector3.Zero, "undirected search clears the beam" );
			var panel = SWTestPrefab( "swire/controls/keypad.prefab" );
			var pad = panel.GetComponent<SWKeypad>();
			pad.GetComponent<Rigidbody>().MotionEnabled = false;
			pad.WorldPosition = Vector3.Right * 100f;
			pad.WorldRotation = Rotation.LookAt( Vector3.Up, Vector3.Forward );
			scene.GameTick( 0.04 );
			string keys = "123456789*0#";
			for ( int i = 0; i < keys.Length; i++ )
			{
				var cap = pad.GameObject.Children.First( x => x.Name == "Key" + i );
				var hit = scene.Trace.FromTo( cap.WorldPosition + Vector3.Forward * 15f, cap.WorldPosition - Vector3.Forward ).Run();
				pad.Contact( hit.EndPosition, true );
				scene.GameTick( 0.02 );
				t.Check( hit.GameObject == panel && pad.KeyAt( pad.CursorX, pad.CursorY ) == keys.Substring( i, 1 ), "keypad trace key " + i );
				t.Check( cap.LocalPosition.z < 2.7f && (pad.Flash & (1 << i)) != 0, "key depression " + i );
				if ( i == 0 ) t.Check( pad.Display.Text == "1", "keypad LCD" );
				pad.Contact( hit.EndPosition, false );
			}
			t.Check( pad.KeyAt( 4f/keys.Length, 0.1f ) == "" && pad.KeyAt( 0.5f, -0.2f ) == "", "no ghost key on bezel or gap" );
			CheckNumpad( t, scene );
		}
	}
	finally { scene.Destroy(); }
}

void CheckNumpad( SWChecks t, Scene scene )
{
	var tool = new GameObject().AddComponent<SWPlaceNumpad>();
	tool.MountToWorld = false; // Move the frozen housing directly to test its highlight.
	var wall = new GameObject();
	var tx = SWPlacement.Placement( Vector3.Right * 200f, Vector3.Forward, Vector3.Up, 0 );
	var model = Model.Load( "models/swire/beer/wiremod/numpad.vmdl" );
	tool.Preview( wall, tx );
	var preview = scene.GetAllComponents<ModelRenderer>().Single( m => m.Model == model );
	var obj = tool.Build( wall, tx, true, true, tool.Settings() );
	var pad = obj.GetComponent<SWNumpad>();
	var body = obj.GetComponentsInChildren<ModelRenderer>().Single();
	t.Check( pad.BodyId == 313 && body.Model == model && !pad.Display.IsValid() && !obj.GetComponentsInChildren<TextRenderer>().Any(), "Numpad has only the imported number pad" );
	t.Check( preview.WorldTransform == body.WorldTransform && body.WorldRotation.Forward.Dot( tx.Forward ) < -0.99f, "Numpad preview and placement face upright" );
	t.Check( obj.GetComponent<BoxCollider>().Scale == model.Bounds.Size, "Numpad collision fits the model" );
	tool.Enabled = false;
	scene.GameTick( 0.04 );
	string cells = " /*-789+456+123E00.E";
	for ( int i = 0; i < cells.Length; i++ )
	{
		var point = tx.PointToWorld( new Vector3( 3.48f - (i / 4) * 1.68f, 2.52f - (i % 4) * 1.68f, 0 ) );
		var hit = scene.Trace.FromTo( point + tx.Up * 10f, point ).Run();
		pad.Contact( hit.EndPosition, true );
		int key = "0123456789.E+-*/".IndexOf( cells[i] );
		t.Check( hit.GameObject == obj && pad.Evaluate( 0.02f ) == key, "Numpad printed cell " + i );
		t.Check( pad.Lit == (key < 0 ? 0 : 1 << key), "Numpad active key " + i );
		pad.Contact( hit.EndPosition, false );
		pad.Evaluate( 0.02f );
	}
	t.Check( pad.KeyAt( 0.25f, 0.9f ) == "0" && pad.KeyAt( 0.875f, 0.4f ) == "+" && pad.KeyAt( 0.875f, 0.8f ) == "E", "Numpad double keys have no gap" );
	t.Check( pad.KeyAt( 0.25f, 0.3f ) == "" && pad.KeyAt( 0f, 0.7f ) == "", "Numpad gaps and rim are inactive" );

	var source = new GameObject().AddComponent<SWValue>();
	SWCable.Connect( source, "Out", pad, "Enter" );
	for ( int i = 0; i < 12; i++ ) scene.GameTick( 0.02 );
	var outline = scene.GetAllComponents<LineRenderer>().Single( line => line.UseVectorPoints && line.VectorPoints.Count == 5 && line.VectorPoints.First() == line.VectorPoints.Last() );
	t.Check( pad.Lit == 1 << 11 && pad.Flash == 0, "wired Enter stays highlighted after the press ends" );
	var start = outline.VectorPoints.First();
	obj.WorldPosition += Vector3.Up * 10f;
	scene.GameTick( 0.04 );
	t.Near( (outline.VectorPoints.First() - start).Length, 10f, "Numpad highlight moves with its housing" );
	source.Value = 0f;
	scene.GameTick( 0.06 );
	t.Check( pad.Lit == 0 && !outline.IsValid(), "Numpad highlight clears on release" );
}
