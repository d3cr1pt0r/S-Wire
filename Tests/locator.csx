void CheckLocator( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var finder = new GameObject().AddComponent<SWFinder>();
			finder.NPCs = false;
			finder.Locators = true;
			finder.PaintTarget = false;
			var sensor = new GameObject().AddComponent<SWBeacon>();
			sensor.AutoFind = true;
			var point = SWMounted( "swire/sensors/waypoint.prefab", 40, 0 );
			var locator = SWMounted( "swire/sensors/locator.prefab", 100, 0 );
			void Scan() { finder.TickFinder( 1f ); for ( int i = 0; i < 20; i++ ) scene.GameTick( 0.02 ); }
			Scan();
			t.Check( finder.Marked == locator && sensor.ActiveBeacon == locator, "Locators-only Finder and Sensor skip closer Waypoint" );
			locator.Destroy();
			Scan();
			t.Check( !finder.Marked.IsValid() && !sensor.ActiveBeacon.IsValid(), "Waypoint alone cannot satisfy Locator search" );
			finder.EntityClasses = "unused " + SWFinder.EntityClass( point );
			Scan();
			t.Check( finder.Marked == point && SWBeacon.Provider( point ) == point.GetComponent<SWWaypoint>(), "Waypoint remains a Wire device and route provider" );
			finder.EntityClasses = "";
			locator = SWMounted( "swire/sensors/locator.prefab", 80, 0 );
			Scan();
			t.Check( finder.Marked == locator && sensor.ActiveBeacon == locator, "reacquire a replacement Locator" );
		}
	}
	finally { scene.Destroy(); }

	scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceLocator>();
			var floor = new GameObject();
			floor.Tags.Add( "world" );
			t.Check( tool.Attach && !tool.MountToWorld && tool.CreateFlat && tool.ModelId == SWModel.Locator, "Locator defaults to a flat puck and freezes on world" );
			var sheet = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			sheet.Target = tool;
			sheet.PropertyFilter = UISheet.PropertiesAndButtons;
			sheet.Rebuild();
			var tiles = sheet.Descendants.OfType<SWModelTile>().Where( x => x.HasClass("tile") ).ToList();
			t.Check( string.Join( ",", tiles.Select( x => SWModel.Name(x.ModelId) ) ) == "Locator puck,Range sensor,Siren" &&
				tiles.All( x => x.Preview.IsValid() ) && sheet.Descendants.OfType<Sandbox.UI.Label>().Any( x => x.Text == "Create Flat to Surface" ), "Locator has three named models and mounting choice" );
			t.Check( (SWModel.Size(SWModel.Locator) - new Vector3(6.4f,6.4f,2.6f)).Length < .001f, "compact Locator dimensions" );
			foreach ( var tile in tiles )
			{
				tile.Choose();
				t.Check( tool.ModelId == tile.ModelId, "Locator model selection" );
				foreach ( var normal in new Vector3[] { Vector3.Up, Vector3.Backward } )
				foreach ( bool flat in new bool[] { true, false } )
				{
					tool.CreateFlat = flat;
					var tx = SWPlacement.Placement( Vector3.Forward * 40, normal, Vector3.Forward, 45 );
					tool.Preview( floor, tx );
					var ghost = scene.GetAllComponents<ModelRenderer>().First( x => !x.GetComponentInParent<SWDevice>().IsValid() );
					var root = tool.Build( floor, tx, true, true, tool.Settings() );
					var device = root.GetComponent<SWLocator>();
					var mesh = root.GetComponentInChildren<ModelRenderer>();
					var box = root.GetComponent<BoxCollider>();
					t.Check( device.BodyId == tile.ModelId && !mesh.Model.IsError && mesh.Model == ghost.Model &&
						(mesh.WorldPosition - ghost.WorldPosition).Length < .001f && mesh.WorldRotation.Up.Dot(ghost.WorldRotation.Up) > .999f &&
						mesh.WorldRotation.Forward.Dot(ghost.WorldRotation.Forward) > .999f, "Locator ghost matches placed model and rotation" );
					t.Check( !device.Body.MotionEnabled && (flat ? root.WorldRotation.Up : root.WorldRotation.Forward).Dot(normal) > .999f &&
						MathF.Abs( (root.WorldPosition - tx.Position).Dot(normal) - (flat ? 0 : box.Scale.x * .5f) ) < .001f, "Locator collider sits on the chosen mounting face" );
					root.Destroy();
					scene.GameTick( 0.02 );
				}
			}
			tool.MountToWorld = true;
			var welded = tool.Build( floor, Transform.Zero, true, true, tool.Settings() );
			t.Check( welded.GetComponent<Rigidbody>().MotionEnabled && welded.GetComponentInChildren<FixedJoint>().Body == floor, "Locator can opt into world welding" );
			tool.MountToWorld = false;
			tool.Housing = 300;
			tool.Caption = "Cargo";
			var prop = new GameObject();
			prop.AddComponent<Rigidbody>().MotionEnabled = false;
			var placed = tool.Build( prop, Transform.Zero, true, true, tool.Settings() );
			var marker = placed.GetComponent<SWLocator>();
			t.Check( placed.GetComponentInChildren<FixedJoint>().Body == prop && marker.Body.MotionEnabled, "Locator welds to prop" );
			t.Check( !marker.Pins().Inputs.Any() && string.Join( ",", marker.Pins().Outputs.Select(x => x.Name) ) == "X,Y,Z,Magnitude,Position,VX,VY,VZ", "Locator wire extensions" );
			tool.CreateFlat = true;
			tool.Housing = 0;
			tool.Caption = "";
			tool.Copy( marker );
			t.Check( tool.ModelId == 300 && tool.Caption == "Cargo" && tool.CreateFlat, "copy Locator settings without changing placement preference" );
			var before = placed.WorldTransform;
			tool.Caption = "Trailer";
			t.Check( tool.Build( placed, Transform.Zero, true, false, tool.Settings() ) == placed && marker.Caption == "Trailer" &&
				placed.WorldTransform == before, "updating a Locator leaves its mounting intact" );
			t.Check( tool.Build( placed, Transform.Zero, false, false, "{\"Housing\":450}" ) == null && marker.BodyId == 300, "reject unlisted Locator model" );
		}
	}
	finally { scene.Destroy(); }
}
