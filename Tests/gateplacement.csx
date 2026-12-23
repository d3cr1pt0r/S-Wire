// Wiremod 7d8a345, wire/tool_loader.lua LeftClick_PostMake and gmod_wire_gate.lua.
// Check the actual host settings before the editor harness installs isolated defaults.
void CheckLiveLimits( SWChecks t )
{
	var live = SWLimits.Current().Rules;
	var schema = new SWLimits().Rules;
	foreach ( var key in schema.Keys ) t.Check( live.ContainsKey( key ), "missing live limit " + key );
	foreach ( var key in live.Keys ) t.Check( schema.ContainsKey( key ), "obsolete live limit " + key );
}

// Exercise the entire placement path. Build alone skips configured limits,
// ownership, publication and the player's Undo stack.
void CheckGateRequests( SWChecks t, SWTab tab, Toolgun gun, GameObject support, Transform contact )
{
	var tree = tab.Descendants.OfType<SWGatePicker>().First().Tree;
	var listener = new GameObject().AddComponent<SWTestSpawnListener>();
	var policy = new SWLimits();
	var rows = tree.Roots.SelectMany( group => group.Gates ).ToList();
	int placed = 0, undone = 0;
	try
	{
		foreach ( var row in rows )
		{
			string label = row.Parent.Title + " / " + row.Title;
			tree.Select( row );
			tab.Tick();
			var mode = gun.GetCurrentMode() as SWPlacement;
			bool selected = mode.IsValid() && mode.IsGate && mode.ToolId == row.Tool && mode.GateIndex == row.Index;
			t.Check( selected, label + " equipped" );
			if ( !selected ) continue;

			int before = listener.Before, after = listener.After;
			listener.Created = null;
			mode.PlaceRequest( support, contact, 0, true, true, mode.Settings(), false, true );
			var chip = listener.Created;
			t.Check( listener.Before == before + 1 && listener.After == after + 1 && chip.IsValid(), label + " published once" );
			if ( !chip.IsValid() ) continue;
			placed++;
			var d = mode.Match( chip );
			var weld = chip.GetComponentInChildren<FixedJoint>();
			var owner = chip.GetComponent<Ownable>();
			t.Check( d.IsValid() && chip.Network.Active && owner.IsValid() && owner.Owner == Connection.Local &&
				SWCatalog.ToolFor( chip ) == row.Tool && weld.IsValid(), label + " owned and welded" );
			if ( d.IsValid() )
			{
				mode.GateIndex = 0;
				mode.Copy( d );
				t.Check( mode.GateIndex == row.Index && d.Pins().Outputs.Count > 0 &&
					!string.IsNullOrEmpty( SWGuide.Build( row.Tool, d ).Summary ), label + " configured action" );
				var batch = new List<GameObject> { chip };
				var rule = policy.Rules.Values.FirstOrDefault( r => r.Group == "Allowed gate categories" && r.Title == row.Parent.Title );
				t.Check( rule != null && policy.Allows( chip.Scene, Connection.Local, batch ), label + " allowed by default" );
				if ( rule != null )
				{
					rule.Value = 0;
					t.Check( !policy.Allows( chip.Scene, Connection.Local, batch ), label + " blocked by displayed category" );
					rule.Value = 1;
				}
			}
			Player.RunUndo( Connection.Local );
			support.Scene.GameTick( 0.02 );
			bool removed = !chip.IsValid() && !weld.IsValid() && support.IsValid();
			t.Check( removed, label + " Undo removes gate and weld only" );
			if ( removed ) undone++;
			else if ( chip.IsValid() ) chip.Destroy();
		}
	}
	finally { listener.GameObject.Destroy(); }
	Log.Info( "SWire gate actions " + rows.Count + " published " + placed + " undone " + undone );
	t.Check( placed == 229 && undone == placed, "entire gate picker placed and undone" );
}

void CheckGatePlacement( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var avatar = GameObject.Clone( "prefabs/engine/player.prefab" );
			avatar.NetworkSpawn( true, Connection.Local );
			avatar.GetComponent<Rigidbody>().MotionEnabled = false;
			new GameObject().AddComponent<CameraComponent>();
			var tab = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<SWTab>();
			var menu = tab.Descendants.OfType<SWComponentTree>().First();
			menu.Tree.Select( menu.Primary["SWPlaceGate"] );
			tab.Tick();
			var gun = avatar.GetComponent<PlayerInventory>().GetWeapon<Toolgun>();
			var support = RamProp( avatar.WorldPosition + Vector3.Up * 150, false );
			var contact = new Transform( Vector3.Up * 4, Rotation.LookAt( Vector3.Up ) );
			CheckGateRequests( t, tab, gun, support, contact );
			// A refused placement must not strand an unpublished chip or bury
			// the previous successful placement under another Undo entry.
			var limits = SWLimits.Current();
			var original = limits.Rules;
			try
			{
				limits.Rules = new SWLimits().Rules;
				var rules = limits.Rules;
				var listener = new GameObject().AddComponent<SWTestSpawnListener>();
				gun.SetToolMode( "SWPlaceServerinfo" );
				var server = gun.GetMode<SWPlaceServerinfo>();
				server.Operation = SWServerOp.Combined;
				void Place( SWPlacement mode )
				{
					mode.PlaceRequest( support, contact, 0, true, true, mode.Settings(), false, true );
					scene.GameTick( 0.02 );
				}
				Place( server );
				var first = listener.Created;
				t.Check( first.IsValid() && listener.After == 1, "Server Info before refused placements" );
				if ( !first.IsValid() ) return;
				var report = first.GetComponent<SWServer>();
				var meter = new GameObject().AddComponent<SWIndicator>();
				var sign = new GameObject().AddComponent<SWTextScreen>();
				var number = SWCable.Connect( report, "Players", meter, "A" );
				var text = SWCable.Connect( report, "ServerName", sign, "Source" );
				for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
				t.Check( number.IsValid() && text.IsValid() && meter.A == Connection.All.Count && sign.Source == report &&
					sign.Content == SWText.Clip( Networking.ServerName, 128 ), "Server Info wired before Undo" );
				rules["limit_host"].Value = 1;
				rules["max_serverinfo"].Value = 1;
				Place( server );
				t.Check( listener.After == 1 && scene.GetAllComponents<SWServer>().Count() == 1, "Server Info quota" );
				rules["limit_host"].Value = 0;
				rules["gate_server"].Value = 0;
				Place( server );
				t.Check( listener.After == 1 && scene.GetAllComponents<SWServer>().Count() == 1, "disabled Server category" );
				rules.Remove( "gate_server" );
				Place( server );
				t.Check( listener.After == 1 && scene.GetAllComponents<SWServer>().Count() == 1, "missing Server rule leaves no untracked chip" );
				rules["gate_highspeed"].Value = 0;
				gun.SetToolMode( "SWPlaceReadPort" );
				Place( gun.GetMode<SWPlaceReadPort>() );
				gun.SetToolMode( "SWPlaceWritePort" );
				Place( gun.GetMode<SWPlaceWritePort>() );
				t.Check( listener.After == 1 && !scene.GetAllComponents<SWReadPort>().Any() &&
					!scene.GetAllComponents<SWWritePort>().Any(), "disabled Highspeed leaves no untracked ports" );
				Player.RunUndo( Connection.Local );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( !first.IsValid() && support.IsValid(), "Undo after denied requests" );
				t.Check( meter.IsValid() && sign.IsValid() && !number.IsValid() && !text.IsValid() &&
					!meter.Wired( "A" ) && !sign.Wired( "Source" ), "Server Info Undo releases both receivers" );
			}
			finally { limits.Rules = original; }
		}
	}
	finally { scene.Destroy(); }
}
