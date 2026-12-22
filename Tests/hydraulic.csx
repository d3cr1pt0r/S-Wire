GameObject RamProp( Vector3 position, bool movable )
{
	var prop = new GameObject();
	prop.WorldPosition = position;
	prop.AddComponent<BoxCollider>().Scale = Vector3.One * 8f;
	var body = prop.AddComponent<Rigidbody>();
	body.Gravity = false;
	body.MassOverride = 10f;
	body.MotionEnabled = movable;
	return prop;
}

void CheckHydraulicMotion( SWChecks t, bool winch, bool guide )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var top = new GameObject();
			top.WorldPosition = Vector3.Up * 300f;
			top.Tags.Add( "world" );
			top.AddComponent<BoxCollider>().Scale = Vector3.One * 4f;
			var load = RamProp( Vector3.Up * 200f, true );
			var body = load.GetComponent<Rigidbody>();
			body.Gravity = true;
			var ram = new GameObject().AddComponent<SWHydraulic>();
			ram.Winch = winch;
			ram.FixedAxis = guide;
			t.Check( ram.Join( load, Vector3.Zero, top, Vector3.Zero, null ), "attach load to map" );
			var spring = ram.Spring;
			t.Check( spring.EnableCollision && spring.MinLength == 0f && spring.MaxLength == float.MaxValue,
				"elastic spring can move through target length" );
			t.Check( (spring.ForceMode == SpringJoint.SpringForceMode.Pull) == winch, "spring force mode" );
			t.Check( ram.Spring.GetComponent<SliderJoint>().IsValid() == guide, "optional fixed axis" );
			t.Near( spring.Frequency, 10f / (2f * MathF.PI), "default hydraulic frequency" );
			t.Near( spring.Damping, 1f, "default hydraulic damping ratio" );
			t.Near( ram.Stiffness.Value, 1000f, "constant uses movable mass" );
			t.Near( ram.Damper.Value, 200f, "physical damping output" );
			t.Near( ram.TargetLength.Value, 100f, "unwired length starts at actual separation" );
			for ( int i = 0; i < 150; i++ ) scene.GameTick( 0.02 );
			float distance = (load.WorldPosition - top.WorldPosition).Length;
			t.Check( MathF.Abs( distance - 108.495f ) < 0.15f, "spring stretches under gravity " + distance );
			t.Check( MathF.Abs( ram.Current.Value - distance ) < 0.05f, "length follows actual separation" );
			t.Near( spring.RestLength, 100f, "sag does not move setpoint" );
			var command = new GameObject().AddComponent<SWValue>();
			command.Value = 70f;
			SWCable.Connect( command, "Out", ram, "Length" );
			for ( int i = 0; i < 120; i++ ) scene.GameTick( 0.02 );
			t.Check( MathF.Abs( ram.Current.Value - 78.5f ) < 0.15f, "wired command wakes a settled load " + ram.Current.Value );
			command.Value = 100f;
			for ( int i = 0; i < 120; i++ ) scene.GameTick( 0.02 );
			t.Check( MathF.Abs( ram.Current.Value - 108.5f ) < 0.15f, "wired command extends the spring again" );
			body.Gravity = false;
			body.Velocity = Vector3.Zero;
			load.WorldPosition = top.WorldPosition - Vector3.Up * 50f;
			body.Sleeping = false;
			for ( int i = 0; i < 100; i++ ) scene.GameTick( 0.02 );
			distance = (load.WorldPosition - top.WorldPosition).Length;
			t.Check( MathF.Abs( distance - (winch ? 50f : 100f) ) < 0.1f, "push or leave a slack winch " + distance );
			body.Velocity = Vector3.Left * 80f;
			for ( int i = 0; i < 20; i++ ) scene.GameTick( 0.02 );
			t.Check( (MathF.Abs( load.WorldPosition.y ) < 0.05f) == guide, "fixed axis resists sideways kick " + load.WorldPosition );
			var end = ram.Second.GameObject;
			load.Destroy();
			for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
			t.Check( !ram.IsValid() && !end.IsValid() && top.IsValid(), "losing a prop removes controller and opposite end" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckHydraulicWires( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var a = RamProp( Vector3.Up * 100f, true );
			var b = RamProp( Vector3.Zero, true );
			a.GetComponent<Rigidbody>().MassOverride = 20f;
			var ram = new GameObject().AddComponent<SWHydraulic>();
			var child = new GameObject();
			child.Parent = a;
			t.Check( !ram.Join( a, Vector3.Zero, child, Vector3.Zero, null ), "reject two points on one rigid body" );
			t.Check( ram.Join( a, Vector3.Down * 4f, b, Vector3.Up * 4f, null ), "join off-center points" );
			t.Check( ram.Pins().Inputs.Count == 5 && ram.Pins().Outputs.Count == 4 && SWPorts.Find( ram, "Target", false ) == null,
				"independent controller has five inputs and four outputs" );
			t.Near( ram.Length, 92f, "surface distance" );
			ram.WorldPosition = Vector3.Left * 500f;
			t.Near( ram.Evaluate( 0.02f ), 92f, "controller position is independent" );
			a.WorldRotation = Rotation.FromPitch( 180f );
			t.Near( ram.Evaluate( 0.1f ), 100f, "surface point rotates with body" );
			t.Near( ram.TargetLength.Value, 92f, "unwired setpoint stays fixed" );
			t.Near( ram.Stiffness.Value, 1000f, "lighter mass supplies default" );

			var length = new GameObject().AddComponent<SWValue>();
			var extend = new GameObject().AddComponent<SWValue>();
			var retract = new GameObject().AddComponent<SWValue>();
			var k = new GameObject().AddComponent<SWValue>();
			var c = new GameObject().AddComponent<SWValue>();
			SWCable.Connect( length, "Out", ram, "Length" );
			SWCable.Connect( extend, "Out", ram, "Out" );
			SWCable.Connect( retract, "Out", ram, "In" );
			SWCable.Connect( k, "Out", ram, "Constant" );
			SWCable.Connect( c, "Out", ram, "Damping" );
			length.Out.Emit( length, 40f );
			extend.Out.Emit( extend, 1f );
			k.Out.Emit( k, 4000f );
			c.Out.Emit( c, 800f );
			ram.Evaluate( 0.25f );
			length.Out.Emit( length, 40f );
			ram.Evaluate( 0.25f );
			t.Near( ram.TargetLength.Value, 48f, "unchanged length allows extension at 16 units per second" );
			var spring = ram.Spring;
			t.Near( spring.Frequency, 20f / (2f * MathF.PI), "wired stiffness conversion" );
			t.Near( spring.Damping, 2f, "overdamped spring" );
			t.Near( ram.Stiffness.Value, 4000f, "wired stiffness feedback" );
			t.Near( ram.Damper.Value, 800f, "wired damping feedback" );
			retract.Out.Emit( retract, 2f );
			extend.Out.Emit( extend, 1f );
			ram.Evaluate( 0.5f );
			t.Near( ram.TargetLength.Value, 32f, "last changed direction takes priority" );
			SWCable.Unlink( ram, "In" );
			ram.Evaluate( 0.5f );
			t.Near( ram.TargetLength.Value, 32f, "disconnect stops retraction" );
			length.Out.Emit( length, 9000f );
			ram.Evaluate( 0.02f );
			t.Near( spring.RestLength, 9000f, "target beyond old maximum" );
			length.Out.Emit( length, -2f );
			ram.Evaluate( 0.02f );
			t.Near( spring.RestLength, 1f, "minimum target" );
			k.Out.Emit( k, 0f );
			c.Out.Emit( c, 0f );
			ram.Evaluate( 0.02f );
			t.Near( ram.Stiffness.Value, 1000f, "reset constant" );
			t.Near( ram.Damper.Value, 200f, "reset damping" );
			ram.Enabled = false;
			t.Check( !spring.Active && ram.Current.Value == 0f, "disabled controller stops the constraint" );
			ram.Enabled = true;
			ram.Evaluate( 0.02f );
			t.Check( spring.Active && ram.Current.Value > 0f, "reactivate existing endpoints" );
			var neighbor = new GameObject().AddComponent<SWHydraulic>();
			t.Check( neighbor.Join( a, Vector3.Zero, b, Vector3.Zero, null ), "another hydraulic shares both props" );
			ram.GameObject.Destroy();
			scene.GameTick( 0.02 );
			t.Check( !spring.IsValid() && neighbor.Connected && scene.GetAllComponents<SWHydraulicEnd>().Count() == 2 && a.IsValid() && b.IsValid(),
				"controller removal releases only its own ends" );
			b.Destroy();
			for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
			t.Check( !neighbor.IsValid() && a.IsValid() && !scene.GetAllComponents<SWHydraulicEnd>().Any(), "losing second prop cleans up" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckHydraulicTool( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var obj = new GameObject();
			var gun = obj.AddComponent<Toolgun>();
			gun.CreateToolComponents();
			var avatar = GameObject.Clone( "prefabs/engine/player.prefab" );
			var player = avatar.GetComponent<Player>();
			player.Controller.EyeAngles = new Angles( 0f, 0f, 0f );
			new GameObject().AddComponent<CameraComponent>();
			scene.GameTick( 0.02 );
			obj.Parent = avatar;
			avatar.NetworkSpawn( true, Connection.Local );
			gun.SetToolMode( "SWPlaceHydraulic" );
			var tool = gun.GetMode<SWPlaceHydraulic>();
			var sheet = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			sheet.Target = tool;
			sheet.PropertyFilter = UISheet.PropertiesAndButtons;
			sheet.Rebuild();
			t.Check( sheet.Descendants.OfType<RopeMaterialControl>().Any() && sheet.Descendants.OfType<SWModelPicker>().Any(),
				"hydraulic tool includes rope and model pickers" );
			var aim = player.EyeTransform;
			var listener = new GameObject().AddComponent<SWTestSpawnListener>();
			var a = RamProp( aim.Position + aim.Forward * 100f, false );
			var b = RamProp( aim.Position + aim.Forward * 200f, true );
			SWPress( tool, "attack1" );
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 1, "reject same prop on second click" );
			SWPress( tool, "reload" );
			t.Check( tool.Stage == 0 && listener.Before == 0, "cancel has no spawn side effects" );
			SWPress( tool, "attack1" );
			a.WorldPosition += Vector3.Left * 100f;
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 2 && !scene.GetAllComponents<SWHydraulicEnd>().Any(), "preview does not spawn anchors" );
			var support = RamProp( aim.Position + aim.Forward * 60f, false );
			tool.RopeWidth = 5f;
			tool.RopeMaterial = RopeLook.CableMaterial;
			tool.Speed = 30f;
			tool.OnControl();
			SWPress( tool, "attack1" );
			var ram = scene.GetAllComponents<SWHydraulic>().FirstOrDefault();
			t.Check( tool.Stage == 0 && ram.IsValid() && listener.Before == 1 && listener.After == 1, "third click places hydraulic" );
			if ( !ram.IsValid() ) return;
			t.Check( ram.First.GameObject.Parent == a && ram.Second.GameObject.Parent == b &&
				ram.GetComponentInChildren<FixedJoint>().Body == support && !ram.GetComponent<SpringJoint>().IsValid(), "three independent objects" );
			t.Near( ram.First.LocalPosition.x, -4f, "first local hit position" );
			t.Near( ram.Second.LocalPosition.x, -4f, "second local hit position" );
			var line = ram.First.GetComponent<LineRenderer>();
			t.Check( line.Points[0] == ram.First.GameObject && line.Points[1] == ram.Second.GameObject &&
				line.Texturing.Material == Material.Load( RopeLook.CableMaterial ), "rope renderer joins selected anchors" );
			t.Near( ram.RopeWidth, 5f, "selected rope width" );
			t.Near( ram.Speed, 30f, "controller speed setting" );
			var length = new GameObject().AddComponent<SWValue>();
			var wire = SWCable.Connect( length, "Out", ram, "Length" );
			length.Out.Emit( length, 72f );
			var old = ram.First;
			tool.Winch = true;
			tool.FixedAxis = true;
			SWPress( tool, "attack1" );
			t.Check( ram.First != old && ram.Spring.GetComponent<SliderJoint>().IsValid() && ram.Spring.ForceMode == SpringJoint.SpringForceMode.Pull,
				"click controller to rebuild in place" );
			t.Check( SWCable.At( ram, "Length" ) == wire && ram.Length == 72f && listener.Before == 1, "update retains wiring and setpoint" );
			tool.Speed = 6f;
			SWPress( tool, "attack2" );
			t.Near( tool.Speed, 30f, "copy controller settings" );
			SWPress( tool, "reload" );
			scene.GameTick( 0.02 );
			t.Check( !ram.IsValid() && !scene.GetAllComponents<SWHydraulicEnd>().Any(), "reload removes controller and anchors" );

			var wall = new GameObject();
			wall.Tags.Add( "world" );
			wall.WorldPosition = aim.Position - aim.Forward * 90f;
			wall.AddComponent<BoxCollider>().Scale = Vector3.One * 40f;
			SWPress( tool, "attack2" );
			t.Check( tool.Stage == 2, "right click selects opposite wall" );
			listener.Deny = true;
			SWPress( tool, "attack1" );
			t.Check( listener.Before == 2 && listener.After == 1 && !scene.GetAllComponents<SWHydraulicEnd>().Any(), "blocked spawn leaves no anchors" );
			listener.Deny = false;
			SWPress( tool, "attack2" );
			SWPress( tool, "attack1" );
			ram = scene.GetAllComponents<SWHydraulic>().FirstOrDefault();
			t.Check( ram.IsValid() && ram.Second.GameObject.Parent == wall, "normal trace can attach to world" );
			if ( ram.IsValid() ) ram.WorldPosition += Vector3.Left * 50f;
			SWPress( tool, "reload" );
			scene.GameTick( 0.02 );
			t.Check( !ram.IsValid() && !scene.GetAllComponents<SWHydraulicEnd>().Any() && support.IsValid(), "reload on prop removes its hydraulic" );
			SWPress( tool, "attack2" );
			SWPress( tool, "attack1" );
			t.Check( scene.GetAllComponents<SWHydraulicEnd>().Count() == 2, "one pair ready for undo" );
			Player.RunUndo( Connection.Local );
			scene.GameTick( 0.02 );
			t.Check( !scene.GetAllComponents<SWHydraulic>().Any() && !scene.GetAllComponents<SWHydraulicEnd>().Any(),
				"one undo removes controller and both anchors" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckHydraulics( SWChecks t )
{
	CheckHydraulicWires( t );
	CheckHydraulicMotion( t, false, false );
	CheckHydraulicMotion( t, true, false );
	CheckHydraulicMotion( t, false, true );
	CheckHydraulicMotion( t, true, true );
	CheckHydraulicTool( t );
}
