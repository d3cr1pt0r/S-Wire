// Prefer source over cached editor prefabs. Workshop only ships compiled ones.
GameObject SWTestPrefab( string path )
{
	var text = FileSystem.Mounted.ReadAllText( path );
	if ( text == null ) return GameObject.Clone( path );
	var source = Json.ParseToJsonObject( text );
	var obj = new GameObject();
	obj.Deserialize( source["RootObject"].AsObject() );
	return obj;
}

void SWCheckPorts( SWChecks t, List<SWPin> pins, string path, bool output )
{
	var names = new HashSet<string>();
	foreach ( var pin in pins )
	{
		t.Check( !string.IsNullOrWhiteSpace( pin.Name ) && names.Add( pin.Name ), path + " unique port " + pin.Name );
		if ( output && !pin.Reference ) t.Check( pin.Port != null, path + " live output " + pin.Name );
	}
}

void SWTestCatalog( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			int count = 0;
			new GameObject().AddComponent<CameraComponent>();
			var gun = new GameObject().AddComponent<Toolgun>();
			gun.CreateToolComponents();
			var paths = new Dictionary<string, string>();
			var inspector = new GameObject().AddComponent<SW2Chip>();
			t.Check(inspector.Upload(new SW2Documents().Template("Port Inspector")),"catalog inspector");
			// PREFABS
			foreach ( var path in paths.Keys )
			{
				gun.SetToolMode( paths[path] );
				if ( gun.GetCurrentMode() is SWPlaceServo servoTool )
				{
					var prefab = GameObject.Clone( path );
					var servo = prefab.GetComponent<SWServo>();
					t.Check( servoTool.AssetPath == path && servo.IsValid() && SWCatalog.ToolFor( prefab ) == paths[path], "Servo catalog and inspection" );
					t.Check( SWLimits.Current().Family( servo ) == "max_servo" && servo.Pins().Inputs.Count == 3 && servo.Pins().Outputs.Count == 1, "Servo ports and family" );
					SWCheckGuide( t, paths[path], servoTool, servo.Pins() );
					SWCheckPorts( t, servo.Pins().Inputs, path, false );
					SWCheckPorts( t, servo.Pins().Outputs, path, true );
					CheckInspectorPorts( t, inspector, servo );
					prefab.Destroy();
					count++;
					continue;
				}
				if ( gun.GetCurrentMode() is SWPlaceWheel wheel )
				{
					t.Check( wheel.AssetPath == path && !string.IsNullOrWhiteSpace( wheel.Description ), path + " native placement mode" );
					var prefab = GameObject.Clone( path );
					var native = prefab.GetComponent<WheelEntity>();
					t.Check( native.IsValid() && prefab.GetComponentInChildren<WheelJoint>().IsValid(), path + " native wheel with joint" );
					t.Check( SWCatalog.ToolFor( prefab ) == paths[path], path + " wheel help" );
					SWCheckPorts( t, SWPorts.For( native ).Inputs, path, false );
					SWCheckGuide( t, paths[path], wheel, SWPorts.For( native ) );
					prefab.Destroy();
					count++;
					continue;
				}
				var mode = gun.GetCurrentMode() as SWPlacement;
				t.Check( mode != null && mode.AssetPath == path, path + " placement mode" );
				t.Check( mode != null && !string.IsNullOrWhiteSpace( mode.Description ), path + " tool instructions" );
				t.Check( mode.MountToWorld && (mode.Attach || mode is SWPlacePlug || mode is SWPlaceDataplug || mode is SWPlaceCdDisk), path + " placement defaults" );
				t.Check( !mode.Settings().Contains("CustomModel"), path + " no custom model field" );
				var spawn = SWSpawn.Begin( scene, Connection.Local, path, Transform.Zero );
				t.Check( spawn != null && spawn.IsReady && spawn.Data == path && spawn.Prefab.GetComponent<Rigidbody>( true ).IsValid(),
					path + " is inspectable by Sandbox spawn listeners" );
				var go = mode == null ? null : mode.CloneDevice();
				t.Check( go != null, path + " clone" );
				if ( go == null ) continue;
				go.WorldPosition = new Vector3( count * 100f, 0f, 0f );
				t.Check( go.GetComponent<Rigidbody>() != null, path + " body" );
				t.Check( SWCatalog.ToolFor( go ) == paths[path], path + " inspection help" );
				var tip = SWTipText.Target( go );
				SWCheckGuide( t, paths[path], mode, SWPorts.For( tip ) );
				t.Check( tip.IsValid() && SWTipText.Title( tip ).Contains( " [" ) && SWTipText.Body( tip ) != null, path + " world tip" );
				if ( path.StartsWith( "swire/" ) )
				{
					t.Check( go.GetComponent<SWDevice>() != null, path + " script" );
					var source = FileSystem.Mounted.ReadAllText( path );
					if ( source != null )
					{
						string name = Json.ParseToJsonObject( source )["RootObject"]["Name"].ToString();
						t.Check( SWTipText.Title( tip ).StartsWith( name + " [" ), path + " world tip matches the catalog title" );
					}
					var limits = SWLimits.Current();
					string family = limits.Family( go.GetComponent<SWDevice>() );
					t.Check( family != "" && limits.Rules.ContainsKey(family), path + " server limit" );
					if ( mode != null && !path.StartsWith( "swire/examples/" ) )
					{
						var device = mode.Match( go );
						t.Check( device != null && mode.Settings().Contains( "Caption" ), path + " settings" );
						if ( device != null )
						{
							mode.Copy( device );
							t.Check( mode.ModelId == device.BodyId, path + " model preview matches device" );
							var choices = SWModel.Choices( mode );
							if ( choices != null )
							{
								foreach ( var id in choices )
								{
									mode.Housing = id;
									t.Check( mode.ModelId == id, path + " accepts " + SWModel.Name( id ) );
									if ( id >= 400 ) t.Check( SWModel.Stock( id ) != Model.Load( "models/dev/box.vmdl" ), path + " has mesh " + id );
								}
								mode.Copy( device );
							}
							var ports = device.Pins();
							t.Check( ports.Inputs.Count + ports.Outputs.Count > 0, path + " visible ports" );
							SWCheckPorts( t, ports.Inputs, path, false );
							SWCheckPorts( t, ports.Outputs, path, true );
							CheckInspectorPorts(t,inspector,device);
						}
					}
				}
				else
				{
					bool wired = false;
					foreach ( var component in go.GetComponents<Component>() )
						if ( SWPorts.For( component ) != null ) wired = true;
					t.Check( wired, path + " built-in ports" );
				}
				if ( go.GetComponent<SWAdvancedInput>() != null )
					t.Check( gun.GetMode<SWPlaceInput>().Match( go ) == null, "basic tool leaves advanced chip intact" );
				count++;
			}
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			Log.Info( "SWire catalog ticked " + count );
		}
	}
	finally { scene.Destroy(); }
}
