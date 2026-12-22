float BeaconValue( SWBeacon sensor, string name ) => SWPorts.Find( sensor, name, true ).Port.Value;

void CheckBeaconPorts( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceBeacon>();
			var floor = new GameObject();
			floor.Tags.Add( "world" );
			var root = tool.Build( floor, Transform.Zero, true, false, tool.Settings() );
			var sensor = root.GetComponent<SWBeacon>();
			t.Check( sensor.LocalAxes && !sensor.AutoFind && sensor.MaxRange == 0 && sensor.OutputDistance &&
				!sensor.NormalizeDirection && !sensor.NormalizeVelocity && sensor.BodyId == 300 &&
				root.GetComponent<Rigidbody>().MotionEnabled && root.GetComponentInChildren<FixedJoint>().Body == floor && string.Join( ",", sensor.Pins().Outputs.Select( x => x.Name ) ) == BeaconOutputs( 1 ), "Beacon placement defaults" );
			// Isolate the exact angle checks from the solver’s small gravity deflection.
			root.GetComponent<Rigidbody>().Gravity = false;
			CheckBeaconHelp( t, tool, sensor );
			sensor.NormalizeVelocity = sensor.NormalizeDirection = false;
			var locator = SWMounted( "swire/sensors/locator.prefab", 100, 0 ).GetComponent<SWLocator>();
			t.Check( sensor.ToggleLink( locator.GameObject ), "Beacon direct link" );
			for ( int i = 0; i < 5; i++ ) scene.GameTick( 0.02 );
			t.Near( BeaconValue( sensor, "Distance" ), 100, "Beacon Try it distance" );
			t.Near( BeaconValue( sensor, "Y" ), 100, "Beacon Try it relative forward" );
			t.Near( BeaconValue( sensor, "Direction_X" ), 100, "Beacon Try it world displacement" );
			t.Near( sensor.Bearing.Value, 0, "Beacon Try it bearing" );
			t.Near( sensor.Elevation.Value, 0, "Beacon Try it elevation" );
			t.Check( SWTipText.Body( sensor ).Contains( "World = 100" ), "Beacon hover measurements" );
			var wire = SWCable.Connect( locator, "Position", sensor, "Target" );
			var first = new GameObject().AddComponent<SWIndicator>();
			var second = new GameObject().AddComponent<SWIndicator>();
			var high = new GameObject().AddComponent<SWCounter>();
			var count = SWCable.Connect( sensor, "Found", high, "Increment" );
			var vector = new GameObject().AddComponent<SWVectorGate>();
			var offset = SWCable.Connect( sensor, "Offset", vector, "A" );
			var retained = new GameObject().AddComponent<SWIndicator>();
			var bent = SWCable.Connect( sensor, "Direction_X", retained, "A" );
			bent.Anchors.Add( root );
			bent.Offsets.Add( Vector3.Up );
			bent.Tint = Color.Red;
			bent.Width = 2;
			var zero = new GameObject().AddComponent<SWIndicator>();
			var horizontal = SWCable.Connect( sensor, "Direction_Y", zero, "A" );
			sensor.ExposeWirelink = true;
			var inspector = new GameObject().AddComponent<SW2Chip>();
			t.Check( inspector.Upload( new SW2Documents().Template( "Port Inspector" ) ), "Beacon E2 inspector" );
			CheckInspectorPorts( t, inspector, sensor );
			var reference = SWCable.Connect( sensor, "Wirelink", inspector, "Device" );
			tool.Copy( sensor );
			t.Check( tool.OutputWorld && tool.OutputRelative && tool.OutputVelocity && tool.OutputDirection && tool.OutputAngles && tool.OutputDistance && !tool.NormalizeDirection, "Beacon copy all groups" );
			var preset = ToolPresetSettings.Capture( tool );
			ToolPresetSettings.Apply( tool, ToolPresetSettings.Defaults( tool ) );
			t.Check( tool.OutputDistance && !tool.OutputWorld && !tool.OutputRelative && !tool.OutputVelocity && tool.LocalAxes && sensor.OutputWorld, "Beacon preset defaults leave device unchanged" );
			ToolPresetSettings.Apply( tool, preset );
			t.Check( tool.OutputWorld && tool.OutputRelative && tool.OutputVelocity && tool.OutputDirection && tool.OutputAngles && tool.OutputDistance, "Beacon preset restores selection" );
			tool.OutputWorld = false;
			var sleeping = new GameObject().AddComponent<SWIndicator>();
			SWCable.Connect( sensor, "World_Y", sleeping, "A" );
			sleeping.GameObject.Enabled = false;
			var world = SWPorts.Find( sensor, "World_X", true ).Port;
			var original = SWCable.Connect( sensor, "World_X", first, "A" );
			SWCable.Connect( sensor, "World_X", second, "A" );
			t.Check( tool.Build( root, Transform.Zero, false, false, "{\"OutputWorld\":false,\"MaxRange\":\"bad\"}" ) == null &&
				SWCable.At( first, "A" ) == original && world.Connections.Count == 2 && first.A == 100, "Beacon invalid edit atomic" );
			tool.Build( root, Transform.Zero, false, false, tool.Settings() );
			t.Check( !first.Wired( "A" ) && !second.Wired( "A" ) && first.A == 0 && second.A == 0 && world.Connections.Count == 0 &&
				!SWTipText.Body( sensor ).Contains( "World =" ) && SWCable.Connect( sensor, "World_X", first, "A" ) == null, "Beacon removed world group" );
			t.Check( SWCable.At( zero, "A" ) == horizontal && zero.A == 0 && zero.Wired( "A" ) && retained.A == 100 &&
				SWCable.At( retained, "A" ) == bent && bent.Tint == Color.Red && bent.Width == 2 && bent.Offsets[0] == Vector3.Up &&
				bent.Anchors[0] == root && SWCable.At( vector, "A" ) == offset && vector.A == sensor && SWCable.At( sensor, "Target" ) == wire &&
				SWCable.At( inspector, "Device" ) == reference && SWCable.At( high, "Increment" ) == count, "Beacon retained cables and references" );
			sensor.OutputWorld = true;
			sleeping.GameObject.Enabled = true;
			t.Check( !sleeping.Wired( "A" ) && SWCable.At( sleeping, "A" ) == null, "Beacon disabled receiver cannot reattach to restored group" );
			t.Check( BeaconValue( sensor, "World_X" ) == 0 && world.Connections.Count == 0, "Beacon restored unwired default" );
			locator.WorldPosition = new Vector3( 3, -4, 5 );
			for ( int i = 0; i < 5; i++ ) scene.GameTick( 0.02 );
			t.Near( retained.A, 3, "Beacon surviving bend follows movement" );
			t.Near( zero.A, -4, "Beacon wired zero follows movement" );
			t.Near( sensor.Bearing.Value, 53.1301f, "Beacon right bearing" );
			t.Near( sensor.Elevation.Value, 45, "Beacon elevation" );
			t.Near( sensor.X.Value, 4, "Beacon local right" );
			t.Near( sensor.Y.Value, 3, "Beacon local forward" );
			t.Near( BeaconValue( sensor, "World_Y" ), -4, "Beacon absolute coordinate" );
			t.Near( high.Evaluate( 0 ), 1, "Beacon no duplicate found edge" );
			locator.Body.MotionEnabled = true;
			locator.Body.Velocity = new Vector3( 12, 16, 0 );
			sensor.Calculate( 0.02f );
			t.Near( BeaconValue( sensor, "Velocity_X" ), 12, "Beacon raw velocity" );
			sensor.NormalizeDirection = sensor.NormalizeVelocity = true;
			sensor.Calculate( 0.02f );
			t.Near( retained.A, 3 / MathF.Sqrt( 50 ), "Beacon normalized direction" );
			t.Near( BeaconValue( sensor, "Velocity_X" ), 0.6f, "Beacon normalized velocity" );
			t.Check( SWCable.At( retained, "A" ) == bent, "Beacon normalization retains direction" );
			locator.Body.Velocity = Vector3.Zero;
			locator.Body.MotionEnabled = false;
			locator.WorldPosition = Vector3.Zero;
			for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
			t.Check( retained.A == 0 && BeaconValue( sensor, "Velocity_Y" ) == 0, "Beacon normalized zero" );

			var names = new string[] { "Distance", "X", "Bearing", "World_X", "Direction_X", "Velocity_X" };
			for ( int i = 0; i < names.Length; i++ )
			{
				string name = names[i];
				var output = SWPorts.Find( sensor, name, true ).Port;
				SWCable.Connect( sensor, name, first, "A" );
				SWCable.Connect( sensor, name, second, "A" );
				output.Emit( sensor, 9 );
				t.Check( first.A == 9 && second.A == 9, "Beacon fan-out " + name );
				BeaconChoices( tool, 63 ^ (1 << i) );
				tool.Build( root, Transform.Zero, false, false, tool.Settings() );
				t.Check( SWCable.At( first, "A" ) == null && SWCable.At( second, "A" ) == null && first.A == 0 && second.A == 0 &&
					output.Connections.Count == 0 && SWPorts.Find( sensor, name, true ) == null, "Beacon disconnect " + name );
				BeaconChoices( tool, 63 );
				tool.Build( root, Transform.Zero, false, false, tool.Settings() );
				t.Check( BeaconValue( sensor, name ) == 0 && !first.Wired( "A" ) && !second.Wired( "A" ), "Beacon no resurrection " + name );
			}
			sensor.ExposeWirelink = false;
			t.Check( !inspector.Wired( "Device" ) && SWCable.At( inspector, "Device" ) == null && vector.A == sensor, "Beacon removed typed Wirelink only" );
			sensor.ExposeWirelink = true;
			t.Check( SWCable.Connect( sensor, "Wirelink", inspector, "Device" ).IsValid(), "Beacon rewire reference" );
			var distance = SWCable.Connect( sensor, "Distance", first, "A" );
			BeaconChoices( tool, 0 );
			tool.Build( root, Transform.Zero, false, false, tool.Settings() );
			t.Check( !sensor.OutputDistance && SWCable.At( first, "A" ) == distance && sensor.Measurements == 1, "Beacon fallback in one commit" );
			sensor.OutputWorld = true;
			SWCable.Connect( sensor, "World_X", sensor, "Restart" );
			sensor.OutputWorld = false;
			t.Check( !sensor.Wired( "Restart" ) && !first.Wired( "A" ) && SWCable.At( sensor, "Target" ) == wire, "Beacon feedback cleared once" );
			locator.GameObject.Destroy();
			for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
			t.Check( !sensor.Wired( "Target" ) && BeaconValue( sensor, "Found" ) == 0 && sensor.Sample == Vector3.Zero, "Beacon loses target" );
			root.Destroy();
			for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
			t.Check( !high.Wired( "Increment" ) && !vector.Wired( "A" ) && !inspector.Wired( "Device" ), "Beacon removal clears references" );
			CheckBeaconRestore( t, scene );
		}
	}
	finally { scene.Destroy(); }
}

void CheckBeaconRestore( SWChecks t, Scene scene )
{
	var root = new GameObject();
	var sensor = root.AddComponent<SWBeacon>();
	var receiver = root.AddComponent<SWIndicator>();
	sensor.OutputWorld = true;
	sensor.NormalizeVelocity = true;
	sensor.OutputVelocity = true;
	SWCable.Connect( sensor, "World_Z", receiver, "A" );
	var saved = root.Serialize().ToJsonString();
	root.Destroy();
	scene.GameTick( 0.02 );
	var copy = new GameObject();
	copy.Deserialize( Json.ParseToJsonObject( saved ) );
	scene.GameTick( 0.02 );
	var loaded = copy.GetComponent<SWBeacon>();
	t.Check( loaded.OutputWorld && loaded.OutputVelocity && loaded.NormalizeVelocity && !loaded.OutputDirection &&
		SWPorts.Find( loaded, "World_Z", true ).Port.Connections.Count == 1, "Beacon reload selected measurements" );
	copy.Destroy();
	scene.GameTick( 0.02 );
	var old = Json.ParseToJsonObject( saved );
	foreach ( var entry in old["Components"].AsArray() )
	{
		var obj = entry.AsObject();
		obj.Remove( "SelectedMeasurements" );
		foreach ( string key in new string[] { "OutputDistance", "OutputRelative", "OutputAngles", "OutputWorld", "OutputDirection", "OutputVelocity" } ) obj.Remove( key );
	}
	var legacy = new GameObject();
	legacy.Deserialize( old );
	scene.GameTick( 0.02 );
	var migrated = legacy.GetComponent<SWBeacon>();
	t.Check( migrated.OutputWorld && migrated.OutputDistance && !migrated.LocalAxes && legacy.GetComponent<SWIndicator>().Wired( "A" ), "Beacon old save restores required group" );
	migrated.OutputWorld = false;
	migrated.OutputWorld = true;
	t.Check( !legacy.GetComponent<SWIndicator>().Wired( "A" ), "Beacon migration runs once" );
}
