void CheckBeacons( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var one = SWMounted( "swire/sensors/waypoint.prefab", 0f, 0f ).GetComponent<SWWaypoint>();
			var two = SWMounted( "swire/sensors/waypoint.prefab", 200f, 0f ).GetComponent<SWWaypoint>();
			t.Check( new GameObject().AddComponent<SWPlaceWaypoint>().Radius == 150f, "original waypoint radius" );
			one.Radius = two.Radius = 32f;
			t.Check( one.ToggleLink(two.GameObject) && two.ToggleLink(one.GameObject), "join waypoints directly" );
			t.Check( one.Entities.Count == 2 && two.Entities.Count == 2, "circular waypoint routes are bounded" );
			var a = SWMounted( "swire/sensors/beacon.prefab", 25f, 0f ).GetComponent<SWBeacon>();
			var b = SWMounted( "swire/sensors/beacon.prefab", 60f, 0f ).GetComponent<SWBeacon>();
			a.LocalAxes = b.LocalAxes = false;
			a.Target = one;
			b.Target = one;
			var arrivals = new GameObject().AddComponent<SWCounter>();
			SWCable.Connect( a, "Arrived", arrivals, "Increment" );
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
			t.Near( arrivals.Reading, 1f, "one arrival" );
			t.Near( marker.Sample.x, 400f, "locator world position" );
			t.Near( trigger.Reading, 1f, "trigger count" );
			t.Check( trigger.Marked == marker.GameObject, "indexed trigger entity" );
			t.Near( edges.Reading, 1f, "trigger entry" );
			marker.WorldPosition = new Vector3( 600, 0, 0 );
			a.WorldPosition = new Vector3( 175, 0, 0 );
			b.Target = marker;
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( a.Sample.x, -175f, "circular route" );
			t.Near( b.Sample.x, 540f, "retarget to locator" );
			t.Near( arrivals.Reading, 2f, "second arrival" );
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
			t.Check( finder.NPCs && !finder.Props && !finder.Players && finder.HighlightTargets, "Wiremod finder starts with NPC tracking and painting" );
			t.Check( finder.Radius == 1000 && finder.MinRange == 1 && finder.MaxCandidates == 1 && finder.ScanInterval == 1f, "Wiremod finder limits and period" );
			finder.ScanInterval = 0.15f;
			finder.Props = false;
			finder.Locators = true;
			finder.MaxTargets = 2;
			SWCable.Connect( finder, "2_Pos", beacon, "Target" );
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
			finder.Calculate( 0.3f );
			t.Check( finder.EntityAt( 2 ) == b && finder.Marked == a, "hold one channel" );
			control.Out.Emit( control, 0f );
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == a && finder.EntityAt( 2 ) == c, "release replaces farther channel" );
			finder.Next();
			t.Check( finder.Marked == b, "cycle skips targets on other channels" );
			marker.Items.Add( b );
			t.Check( SWCable.Connect( marker, "Entities", finder, "Ignore" ).IsValid(), "finder list filter" );
			var ranger = new GameObject().AddComponent<SWRanger>();
			t.Check( SWCable.Connect( marker, "Entities", ranger, "Ignore" ).IsValid(), "ranger list filter" );
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == a && finder.Count.Value == 2f, "marker ignore list" );
			finder.MaxTargets = 1;
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == c && finder.EntityAt( 2 ) == null, "resize channel set" );
			t.Check( beacon.Calculate( 0.02f ) == Vector3.Zero, "no offset to missing channel" );
			finder.MinRange = 50f;
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == a, "finder minimum range" );
			SWCable.Unlink( beacon, "Target" );
			SWCable.Unlink( probe, "Entity" );
			scene.GameTick( 0.02 );
			t.Check( !scene.GetAllComponents<SWChannelSource>().Any(), "channel providers cleaned up" );
			var player = GameObject.Clone( "prefabs/engine/player.prefab" );
			player.WorldPosition = Vector3.Forward * 100f;
			finder.Locators = false;
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == null, "players opt in" );
			finder.Players = true;
			finder.PlayerNames = "no match";
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == null, "exclude unlisted players" );
			finder.PlayerNames = "";
			finder.HighlightTargets = true;
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == player && finder.Highlights[0] == player, "player target without a prop body" );
			var lamp = GameObject.Clone( "entities/sents/lights/spotlight.prefab" ).GetComponent<SpotLightEntity>();
			var gimbal = new GameObject().AddComponent<SWGimbal>();
			gimbal.Support = lamp.GameObject;
			lamp.GetComponent<Rigidbody>().Gravity = false;
			gimbal.DegreesPerSecond = 720f;
			SWCable.Connect( finder, "Position", gimbal, "Target" );
			SWCable.Connect( finder, "Valid", gimbal, "On" );
			SWCable.Connect( finder, "Valid", lamp, "On" );
			t.Check( lamp.On && gimbal.On == 1f && gimbal.Target == finder, "player spotlight circuit activated" );
			var visitor = GameObject.Clone( "prefabs/engine/player.prefab" );
			visitor.WorldPosition = Vector3.Left * 75f;
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == visitor, "closer player replaces first" );
			finder.Hold = 1f;
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			var direction = (visitor.WorldPosition - lamp.WorldPosition).Normal;
			t.Check( lamp.WorldRotation.Forward.Dot( direction ) > 0.98f, "gimbal follows closer player" );
			t.Check( finder.GetComponent<HighlightOutline>().IsValid(), "finder highlight is active" );
			player.WorldPosition = Vector3.Forward * 55f;
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == visitor, "hold despite new closest player" );
			finder.Next();
			t.Check( finder.Marked == player, "cycle between players" );
			var volume = new GameObject().AddComponent<SWTrigger>();
			volume.Dimensions = Vector3.One * 256f;
			volume.Filter = SWTriggerFilter.Players;
			t.Check( volume.Evaluate( 0.2f ) == 2f && volume.Entities.Contains( visitor ) && volume.Entities.Contains( player ), "trigger identifies both players" );
			visitor.WorldPosition = Vector3.Left * (finder.Radius + 100f);
			t.Check( volume.Evaluate( 0.2f ) == 1f && volume.EntityAt( 2 ) == visitor, "trigger reports exiting player" );
			player.WorldPosition = Vector3.Forward * (finder.Radius + 150f);
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == player, "global hold across range" );
			finder.Hold = 0f;
			finder.Calculate( 0.3f );
			t.Check( finder.Marked == null && finder.Valid.Value == 0f, "lose player on release" );
			t.Check( !lamp.On && gimbal.On == 0f && !finder.Highlights.ContainsKey( 0 ), "empty finder switches off spotlight circuit" );
		}
	}
	finally { scene.Destroy(); }
}
