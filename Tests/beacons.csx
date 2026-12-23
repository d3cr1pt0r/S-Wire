void CheckBeacons( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var one = SWMounted( "swire/sensors/waypoint.prefab", 0f, 0f ).GetComponent<SWWaypoint>();
			var two = SWMounted( "swire/sensors/waypoint.prefab", 200f, 0f ).GetComponent<SWWaypoint>();
			var placement = new GameObject().AddComponent<SWPlaceWaypoint>();
			t.Check( placement.Range == 150f && !placement.AutoLink && placement.CreateFlat && !placement.MountToWorld, "Waypoint placement defaults" );
			t.Check( string.Join( ",", SWModel.Choices(placement).Select( id => SWModel.Name(id) ) ) == "Powerbox,Range sensor,Siren" &&
				one.BodyId == SWModel.Powerbox && !one.GetComponentInChildren<ModelRenderer>().Model.IsError, "Waypoint models" );
			var tab = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<SWTab>();
			tab.Present( placement );
			var menu = tab.Descendants.OfType<UISheet>().First( x => x.Target == placement );
			menu.Tick();
			foreach ( var sheet in menu.Descendants.OfType<UISheet>().ToList() ) sheet.Tick();
			var rows = menu.Descendants.OfType<UISheetRow>().ToList();
			var labels = rows.Select( row => row.Children.OfType<Sandbox.UI.Label>().First().Text ).ToList();
			t.Check( rows.Count == 3 && labels.Contains( "Range" ) && labels.Contains( "Create Flat to Surface" ) &&
				labels.Contains( "Auto-link previous" ), "Waypoint Q settings " + string.Join( ",", labels ) );
			var autoRow = rows.First( row => row.Children.OfType<Sandbox.UI.Label>().First().Text == "Auto-link previous" );
			var toggle = autoRow.Descendants.OfType<SwitchControl>().Single();
			toggle.Value = true;
			t.Check( placement.AutoLink, "Waypoint Q toggle enables automatic linking" );
			toggle.Value = false;
			t.Check( !placement.AutoLink, "Waypoint Q toggle disables automatic linking" );
			placement.Housing = 300;
			placement.Range = 32;
			placement.Build( one.GameObject, Transform.Zero, true, false, placement.Settings() );
			t.Check( one.Range == 32 && one.BodyId == SWModel.Powerbox, "Waypoint update changes only range" );
			t.Check( placement.Build( one.GameObject, Transform.Zero, true, false, "{\"Range\":2001}" ) == null && one.Range == 32, "Waypoint rejects out of range edit" );
			two.Range = 32f;
			t.Check( one.ToggleLink(two.GameObject) && two.ToggleLink(one.GameObject), "join waypoints directly" );
			t.Check( one.Waypoints.Items.Values.Count == 2 && two.Waypoints == one.Waypoints, "circular waypoint routes are bounded" );
			var a = SWMounted( "swire/sensors/beacon.prefab", 25f, 0f ).GetComponent<SWBeacon>();
			var b = SWMounted( "swire/sensors/beacon.prefab", 60f, 0f ).GetComponent<SWBeacon>();
			a.LocalAxes = b.LocalAxes = false;
			a.LinkBeacon( one );
			b.LinkBeacon( one );
			b.WorldPosition = Vector3.Forward * 32;
			b.Calculate( .04f );
			t.Check( b.ActiveBeacon == one.GameObject, "Waypoint range excludes the exact boundary" );
			b.WorldPosition = Vector3.Forward * 60;
			a.OutputVelocity = true;
			var moving = two.GetComponent<Rigidbody>();
			moving.MotionEnabled = true;
			moving.Velocity = Vector3.Forward * 8;
			t.Near( a.Calculate( .04f ).x, -25, "arrival returns previous point" );
			t.Near( BeaconValue( a, "Velocity_X" ), 8, "arrival reads successor velocity" );
			moving.MotionEnabled = false;
			var trigger = SWMounted( "swire/sensors/trigger.prefab", 400f, 0f ).GetComponent<SWTrigger>();
			var marker = SWMounted( "swire/sensors/locator.prefab", 400f, 32f ).GetComponent<SWLocator>();
			var edges = new GameObject().AddComponent<SWCounter>();
			var entered = new GameObject().AddComponent<SWEntityProbe>();
			var exited = new GameObject().AddComponent<SWEntityProbe>();
			t.Check( SWCable.Connect( trigger, "Entered", entered, "Entity" ).IsValid(), "trigger entered entity" );
			t.Check( SWCable.Connect( trigger, "Exited", exited, "Entity" ).IsValid(), "trigger exited entity" );
			SWCable.Connect( trigger, "Enter Pulse", edges, "Increment" );
			SWCable.Connect( trigger, "Exit Pulse", edges, "Decrement" );
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( a.Sample.x, 175f, "first beacon advanced" );
			t.Near( b.Sample.x, -60f, "second beacon unchanged" );
			t.Near( marker.Sample.x, 400f, "locator world position" );
			t.Near( trigger.Reading, 1f, "trigger count" );
			t.Check( trigger.Marked == marker.GameObject, "indexed trigger entity" );
			t.Near( edges.Reading, 1f, "trigger entry" );
			marker.WorldPosition = new Vector3( 600, 0, 0 );
			a.WorldPosition = new Vector3( 175, 0, 0 );
			b.LinkBeacon( marker );
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( a.Sample.x, -175f, "circular route" );
			t.Near( b.Sample.x, 540f, "retarget to locator" );
			t.Near( trigger.Reading, 0f, "empty trigger" );
			t.Check( trigger.Marked == null, "trigger clears entity" );
			t.Near( edges.Reading, 0f, "trigger exit" );
			t.Near( entered.Sample.x, 600f, "last entered object persists" );
			t.Near( exited.Sample.x, 600f, "last exited object persists" );

			// A preview must read the same sampled box, without adding ports or cables.
			var pins = trigger.Pins();
			string inputs = "", outputs = "";
			foreach ( var pin in pins.Inputs ) inputs += pin.Name + "|";
			foreach ( var pin in pins.Outputs ) outputs += pin.Name + "|";
			t.Check( inputs == "Size|Index|Offset|Filter|Owneronly|" &&
				outputs == "Out|Entity|EntCount|Entities|Entered|Exited|Enter Pulse|Exit Pulse|", "trigger port contract" );
			t.Check( !trigger.CanPreview( Connection.Local ) && !trigger.CanPreview( null ), "unowned trigger stays hidden" );
			Ownable.Set( trigger.GameObject, Connection.Local );
			t.Check( trigger.CanPreview( Connection.Local ), "placer sees trigger" );
			var size = new GameObject().AddComponent<SWVector>();
			var offset = new GameObject().AddComponent<SWVector>();
			var enabled = new GameObject().AddComponent<SWValue>();
			size.Offset = new Vector3( -128f, 0f, 1200f );
			offset.Offset = Vector3.Forward * 100f;
			trigger.WorldRotation = Rotation.FromYaw( 90f );
			var cable = SWCable.Connect( size, "Vector", trigger, "Size" );
			SWCable.Connect( offset, "Vector", trigger, "Offset" );
			SWCable.Connect( enabled, "Out", trigger, "Filter" );
			SWCable.Connect( enabled, "Out", trigger, "Owneronly" );
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			var zone = trigger.ZoneBounds;
			t.Near( (zone.Size - new Vector3( 128f, 0.2f, 1000f )).Length, 0f, "zone clamps full world-axis dimensions" );
			t.Near( (zone.Center - trigger.WorldPosition - Vector3.Left * 100f).Length, 0f, "zone rotates only local offset" );
			t.Check( trigger.ZoneFilter == SWTriggerFilter.Players && trigger.ZoneOwnerOnly, "preview follows wired filters" );
			trigger.DrawZone();
			t.Check( trigger.GameObject.GetComponents<SWCable>().Count() == 4 && SWCable.At( trigger, "Size" ) == cable, "preview leaves cables intact" );
			foreach ( var pin in pins.Inputs ) SWCable.Unlink( trigger, pin.Name );
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Check( trigger.ZoneBounds.Size == Vector3.One * 64f && trigger.ZoneBounds.Center == trigger.WorldPosition &&
				trigger.ZoneFilter == SWTriggerFilter.All && !trigger.ZoneOwnerOnly, "zone reverts after disconnect" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckFinder( SWChecks t )
{
	CheckFinderPlacement( t );
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var finder = new GameObject().AddComponent<SWFinder>();
			var marker = new GameObject().AddComponent<SWMarkerList>();
			var beacon = new GameObject().AddComponent<SWBeacon>();
			var probe = new GameObject().AddComponent<SWEntityProbe>();
			var control = new GameObject().AddComponent<SWValue>();
			var a = SWMounted( "swire/sensors/locator.prefab", 80f, 0f );
			var b = SWMounted( "swire/sensors/locator.prefab", 140f, 0f );
			var c = SWMounted( "swire/sensors/locator.prefab", 200f, 0f );
			t.Check( finder.NPCs && !finder.Props && !finder.Players && finder.PaintTarget, "Wiremod finder starts with NPC tracking and painting" );
			t.Check( finder.Radius == 1000 && finder.MinRange == 1 && finder.MaxBogeys == 1, "Wiremod finder limits and period" );
			t.Check( SWFinder.SteamId( 76561197960265731UL ) == "STEAM_0:1:1", "Steam ID account conversion" );
			t.Check( SWTipText.Body( finder ) == "No Target", "empty finder overlay" );
			finder.Props = false;
			finder.Locators = true;
			var next = new GameObject().AddComponent<SWValue>();
			var release = new GameObject().AddComponent<SWValue>();
			release.Value = 0f;
			next.Value = 0f;
			SWCable.Connect( next, "Out", finder, "1-NextTarget" );
			SWCable.Connect( release, "Out", finder, "1-HoldTarget" );
			void Cycle() { next.Out.Emit( next, 0f ); next.Out.Emit( next, 1f ); }
			void Unlock() { release.Out.Emit( release, 1f ); release.Out.Emit( release, 0f ); }
			finder.TickFinder( 1f );
			finder.TickFinder( 0.9f );
			Cycle();
			t.Check( finder.Marked == a, "first scan consumed the only bogey" );
			finder.TickFinder( 0.11f );
			Cycle();
			t.Check( finder.Marked == b, "next scan populated the spare" );
			finder.Radius = 100;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == b, "NextTarget holds beyond range" );
			Unlock();
			finder.TickFinder( 1f );
			t.Check( finder.Marked == a, "release automatic hold" );
			finder.Radius = 1000;
			var ignored = new GameObject().AddComponent<SWArray>();
			ignored.ArrayValue = SW2Value.Zero( "r" );
			ignored.ArrayValue.Items.Store( "0", SW2Value.Entity( a ), true );
			t.Check( SWCable.Connect( ignored, "Array", finder, "Ignore" ).IsValid(), "Ignore accepts E2 arrays" );
			finder.TickFinder( 1f );
			t.Check( finder.Marked == b, "E2 ignore skips closest" );
			SWCable.Unlink( finder, "Ignore" );
			finder.MaxBogeys = 0;
			finder.ResetSelection();
			finder.TickFinder( 1f );
			Cycle();
			t.Check( finder.Marked == a, "zero bogeys clamps to channel count" );
			finder.MaxBogeys = 3;
			finder.ResetSelection();
			finder.TickFinder( 1f );
			Cycle();
			t.Check( finder.Marked == b, "explicit extra bogeys allow immediate cycling" );
			Cycle();
			t.Check( finder.Marked == a, "second pulse uses the next index in the rotated list" );
			finder.MaxBogeys = 1;
			finder.MaxTargets = 2;
			SWCable.Connect( finder, "2", beacon, "Target" );
			SWCable.Connect( finder, "2_Ent", probe, "Entity" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( finder.Marked == a && finder.EntityAt( 2 ) == b, "finder ranks nearest two" );
			t.Near( probe.Sample.x, 140f, "channel entity provider" );
			t.Near( beacon.Magnitude.Value, 140f, "beacon tracks second channel" );
			var second = new GameObject().AddComponent<SWBeacon>();
			t.Check( SWCable.Connect( finder, "2", second, "Target" ).IsValid(), "numbered target carries both a flag and a beacon" );
			t.Near( second.Calculate(0.02f).y, 140f, "numbered beacon uses the selected target" );
			var provider = second.Target;
			second.OutputWorld = true;
			second.OutputDistance = false;
			second.OutputAngles = true;
			second.OutputWorld = false;
			t.Check( second.Target == provider && second.Wired( "Target" ) && second.Calculate( 0.02f ).y == 140f &&
				scene.GetAllComponents<SWChannelSource>().Count() == 3, "Beacon edits retain numbered Finder channel without duplicate helpers" );
			SWCable.Unlink( second, "Target" );
			t.Check( second.ToggleLink(a) && second.Calculate(0.02f).y == 80f, "direct locator link" );
			t.Check( second.LocalAxes, "Beacon defaults to local axes" );
			t.Near( second.Calculate(0.02f).y, 80f, "local beacon Y is forward" );
			second.WorldRotation = Rotation.FromYaw(90f);
			t.Near( second.Calculate(0.02f).x, 80f, "local beacon X is right" );
			t.Near( second.Bearing.Value, 90f, "bearing positive to the right" );
			t.Check( second.ToggleLink(a) && second.Target == a.GetComponent<SWLocator>(), "reselecting the same locator keeps tracking" );
			second.LinkBeacon( null );
			t.Check( second.Calculate(0.02f) == Vector3.Zero, "unlink stops tracking" );
			SWCable.Connect( control, "Out", finder, "2-HoldTarget" );
			control.Out.Emit( control, 1f );
			c.WorldPosition = Vector3.Forward * 40f;
			scene.GameTick( 0.04 );
			finder.TickFinder( 1f );
			t.Check( finder.EntityAt( 2 ) == b && finder.Marked == a, "hold one channel" );
			control.Out.Emit( control, 0f );
			finder.TickFinder( 1f );
			t.Check( finder.Marked == a && finder.EntityAt( 2 ) == c, "release replaces farther channel" );
			Cycle();
			t.Check( finder.Marked == b, "cycle skips targets on other channels" );
			marker.Items.Add( b );
			t.Check( SWCable.Connect( marker, "Entities", finder, "Ignore" ).IsValid(), "finder list filter" );
			var ranger = new GameObject().AddComponent<SWRanger>();
			t.Check( SWCable.Connect( marker, "Entities", ranger, "Ignore" ).IsValid(), "ranger list filter" );
			finder.TickFinder( 1f );
			t.Check( finder.Marked == b, "ignore does not break held channel" );
			Unlock();
			finder.TickFinder( 1f );
			t.Check( finder.Marked == a, "marker ignore list" );
			finder.MaxTargets = 1;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == c && finder.EntityAt( 2 ) == null, "resize channel set" );
			t.Check( beacon.Calculate( 0.02f ) == Vector3.Zero, "no offset to missing channel" );
			finder.MinRange = 50f;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == a, "finder minimum range" );
			SWCable.Unlink( beacon, "Target" );
			SWCable.Unlink( probe, "Entity" );
			scene.GameTick( 0.02 );
			t.Check( !scene.GetAllComponents<SWChannelSource>().Any(), "channel providers cleaned up" );
			var player = GameObject.Clone( "prefabs/engine/player.prefab" );
			player.WorldPosition = Vector3.Forward * 100f;
			finder.Locators = false;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == null, "players opt in" );
			finder.Players = true;
			finder.PlayerNames = "no match";
			finder.TickFinder( 1f );
			t.Check( finder.Marked == null, "exclude unlisted players" );
			finder.PlayerNames = "";
			finder.PaintTarget = true;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == player && finder.Acquired, "player target without a prop body" );
			var skin = player.GetComponentInChildren<SkinnedModelRenderer>();
			finder.PlayerColor = skin.Tint;
			finder.CheckPlayerColor = true;
			finder.TickFinder( 1f );
			t.Check( !finder.Acquired, "default color mode excludes matching players" );
			finder.TargetPlayerColor = true;
			finder.CheckBuddyList = true;
			finder.OnBuddyList = true;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == player && finder.Painted.Count == 0, "matching player without CPPI, protected from painting" );
			finder.CheckPlayerColor = false;
			finder.CheckBuddyList = false;
			var lamp = new GameObject().AddComponent<SWIndicator>();
			SWCable.Connect( finder, "1", lamp, "A" );
			t.Check( lamp.A == 1f, "numbered flag high" );
			var visitor = GameObject.Clone( "prefabs/engine/player.prefab" );
			visitor.WorldPosition = Vector3.Left * 75f;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == visitor, "closer player replaces first" );
			finder.TickFinder( 1f );
			finder.Hold = 1f;
			t.Check( SWTipText.Body( finder ) == "Target Acquired - Locked", "locked finder overlay" );
			player.WorldPosition = Vector3.Forward * 55f;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == visitor, "hold despite new closest player" );
			Cycle();
			t.Check( finder.Marked == player, "cycle between players" );
			var volume = new GameObject().AddComponent<SWTrigger>();
			volume.Dimensions = Vector3.One * 256f;
			volume.Filter = SWTriggerFilter.Players;
			t.Check( volume.Evaluate( 0.2f ) == 2f && volume.Entities.Contains( visitor ) && volume.Entities.Contains( player ), "trigger identifies both players" );
			visitor.WorldPosition = Vector3.Left * (finder.Radius + 100f);
			t.Check( volume.Evaluate( 0.2f ) == 1f && volume.EntityAt( 2 ) == visitor, "trigger reports exiting player" );
			player.WorldPosition = Vector3.Forward * (finder.Radius + 150f);
			finder.TickFinder( 1f );
			t.Check( finder.Marked == player, "global hold across range" );
			finder.Hold = 0f;
			Unlock();
			finder.TickFinder( 1f );
			t.Check( finder.Marked == null && !finder.Acquired, "lose player on release" );
			t.Check( lamp.A == 0f && finder.Painted.Count == 0, "empty finder clears flag and paint" );
			finder.Locators = true;
			finder.TickFinder( 1f );
			t.Check( finder.Marked == a, "locator back in range" );
			a.Destroy();
			scene.GameTick( 0.02 );
			finder.TickFinder( 1f );
			t.Check( !finder.Acquired && lamp.A == 0f, "deleted target cleared, ignored and too-close contacts excluded" );
		}
	}
	finally { scene.Destroy(); }
}

// Tool preferences can supply values outside the slider bounds before the first edit.
void CheckFinderPlacement( SWChecks t )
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
			var inv = avatar.GetComponent<PlayerInventory>();
			inv.SetToolMode( "SWPlaceTargetFinder" );
			var gun = inv.GetWeapon<Toolgun>();
			var tool = gun.GetMode<SWPlaceTargetFinder>();
			var support = RamProp( avatar.WorldPosition + Vector3.Up * 150, false );
			var contact = new Transform( Vector3.Up * 4, Rotation.LookAt( Vector3.Up ) );
			var listener = new GameObject().AddComponent<SWTestSpawnListener>();
			t.Check( tool.Active, "finder tool equipped" );
			tool.MinRange = 0;
			tool.Radius = 512;
			tool.Players = true;
			tool.NPCs = false;
			tool.PlaceRequest( support, contact, 0, true, false, tool.Settings(), false );
			var obj = listener.Created;
			t.Check( listener.Before == 1 && listener.After == 1 && obj.IsValid(), "finder placement with zero minimum publishes once" );
			if ( !obj.IsValid() ) return;
			var finder = obj.GetComponent<SWFinder>();
			var weld = obj.GetComponentInChildren<FixedJoint>();
			t.Check( tool.MinRange == 1 && finder.MinRange == 1 && finder.Radius == 512 && finder.Players && !finder.NPCs, "finder range bounded before placement" );
			t.Check( obj.Network.Active && obj.GetComponent<Ownable>().Owner == Connection.Local && weld.IsValid(), "finder owned and welded" );
			tool.Radius = 12000;
			tool.PlaceRequest( obj, Transform.Zero, 0, true, false, tool.Settings(), false );
			t.Check( finder.Radius == 10000 && listener.After == 1, "finder upper range bounded on update" );
			Player.RunUndo( Connection.Local );
			scene.GameTick( 0.02 );
			t.Check( !obj.IsValid() && !weld.IsValid() && support.IsValid(), "undo removes finder and weld only" );
		}
	}
	finally { scene.Destroy(); }
}
