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
			t.Check( tabs[0].UserData is ToolsTab && tabs[1].UserData is SWTab, "S&Wire sits next to Tools" );
			menu.TabBar.SelectTab( tabs[1] );
			var tab = menu.Descendants.OfType<SWTab>().First();
			var list = tab.Descendants.OfType<UIGroupedList>().First();
			int gates = 0;
			foreach ( var group in list.Groups )
				foreach ( var item in group.Items )
				{
					if ( item.Title == "Gate" ) gates++;
					t.Check( item.Title != "Quadratic" && item.Title != "NOT" && item.Title != "AND" && item.Title != "If", "single gate entry" );
				}
			t.Check( gates == 1, "one Gate" );
			list.OnSelect( "SWPlaceGate" );
			var gun = player.GetComponent<PlayerInventory>().GetWeapon<Toolgun>();
			t.Check( gun.IsValid() && gun.GetCurrentMode() is SWPlaceGate, "equip Gate from sidebar" );
			tab.Tick();
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			var picker = tab.Descendants.OfType<SWGatePicker>().First();
			var tree = picker.Tree;
			var groups = tree.Roots.ToList();
			t.Check( groups.Count == 11 && groups.Sum( g => g.Gates.Count ) == 139, "all gate categories and operations" );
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
			SWHelp.Attach( panel, obj );
			SWHelp.Attach( panel, obj );
			t.Check( panel.Children.OfType<SWHelp>().Count() == 1, "only one help section" );
			SWHelp.Attach( panel, null );
			t.Check( !panel.Children.OfType<SWHelp>().Any(), "clear help on deselection" );
			list.OnSelect( "SWPlaceRanger" );
			tab.Tick();
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			t.Check( tab.Descendants.OfType<SWModelTile>().Any( x => x.ModelId == 300 && x.HasClass("selected") ), "ranger enters correct model page" );
			t.Check( !gun.GetMode<SWPlaceDataplug>().Attach && gun.GetMode<SWPlaceDatasocket>().Attach, "socket mounts and plug moves" );
			foreach ( string id in new string[] { "SWWiringTool", "SWDebugger", "SWPointer", "SWPlaceGate" } )
			{
				list.OnSelect( id );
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
			t.Near( tablet.Glass.GameObject.LocalScale.y * 50f, 53.5f, "tablet surface width" );
			tablet.Contact( tablet.WorldTransform.PointToWorld( new Vector3( 16.8f, -26.75f, 2.9f ) ), true );
			t.Check( tablet.CursorX > 0.999f && tablet.CursorY < 0.001f, "tablet top right after resize" );

			var ranger = GameObject.Clone( "swire/sensors/ranger.prefab" ).GetComponent<SWRanger>();
			ranger.GetComponent<Rigidbody>().MotionEnabled = false;
			ranger.WorldPosition = tablet.WorldPosition + Vector3.Up * 40f;
			ranger.WorldRotation = Rotation.LookAt( Vector3.Forward, Vector3.Down );
			scene.GameTick( 0.04 );
			t.Check( ranger.HitObject == tablet.GameObject && MathF.Abs( ranger.BeamOffset.Length - 37.1f ) < 0.1f, "laser ends at actual hit" );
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
			foreach ( string name in new string[] { "keypad", "numpad" } )
			{
				// Inspect the saved layout even when the editor caches an older prefab.
				var layout = Json.ParseToJsonObject( FileSystem.Mounted.ReadAllText( "swire/controls/" + name + ".prefab" ) );
				var panel = new GameObject();
				panel.Deserialize( layout["RootObject"].AsObject() );
				var pad = panel.GetComponent<SWKeySurface>();
				pad.GetComponent<Rigidbody>().MotionEnabled = false;
				pad.WorldPosition = Vector3.Right * (name == "keypad" ? 100f : 200f);
				pad.WorldRotation = Rotation.LookAt( Vector3.Up, Vector3.Forward );
				scene.GameTick( 0.04 );
				string keys = name == "keypad" ? "123456789*0#" : "123+456-789*0.E/";
				for ( int i = 0; i < keys.Length; i++ )
				{
					if ( keys[i] == ' ' ) continue;
					var cap = pad.GameObject.Children.First( x => x.Name == "Key" + i );
					var hit = scene.Trace.FromTo( cap.WorldPosition + Vector3.Forward * 15f, cap.WorldPosition - Vector3.Forward ).Run();
					pad.Contact( hit.EndPosition, true );
					scene.GameTick( 0.02 );
					t.Check( hit.GameObject == pad.GameObject && pad.KeyAt( pad.CursorX, pad.CursorY ) == keys.Substring( i, 1 ), name + " trace key " + i );
					t.Check( cap.LocalPosition.z < 2.7f && (pad.Flash & (1 << i)) != 0, "key depression " + i );
					if ( i == 0 ) t.Check( pad.Display.Text == "1", name + " LCD" );
					pad.Contact( hit.EndPosition, false );
				}
				t.Check( pad.KeyAt( 4f/keys.Length, 0.1f ) == "" && pad.KeyAt( 0.5f, -0.2f ) == "", "no ghost key on bezel or gap" );
			}
		}
	}
	finally { scene.Destroy(); }
}
