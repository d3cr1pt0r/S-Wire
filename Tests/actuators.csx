void CheckActuators( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var gun = new GameObject().AddComponent<Toolgun>();
			gun.CreateToolComponents();
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			panel.PropertyFilter = UISheet.PropertiesAndButtons;
			var support = RamProp( Vector3.Down*4f, false );
			gun.SetToolMode("SWPlaceTurret");
			var tool = gun.GetMode<SWPlaceTurret>();
			panel.Target = tool;
			panel.Rebuild();
			var tiles = panel.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tile")).ToList();
			t.Check( tiles.Count == 7 && tool.ModelId == 400, "seven gun choices and MP5 default" );
			var shots = new string[] { /* GUN_SOUNDS */ };
			panel.Descendants.OfType<UISheet>().First().Rebuild();
			var picker = panel.Descendants.OfType<ResourceSelectControl>().Single();
			t.Check( !picker.IsWideMode && !tool.MuteShots && tool.ShootSound == shots[0] && tool.TracerStyle == SWTracerStyle.Default, "native turret sound picker defaults to gun audio" );
			var target = RamProp(Vector3.Forward*150f, false);
			tool.Damage = 0;
			tool.Force = 0;
			for ( int i=0; i<tiles.Count; i++ )
			{
				tiles[i].Choose();
				picker.Tick();
				t.Check( tool.ShootSound == shots[i], "sound picker follows gun " + i );
				var obj = tool.Build(support,Transform.Zero,true,true,tool.Settings());
				var turret = obj.GetComponent<SWTurret>();
				var expected = obj.WorldPosition;
				t.Check( obj.GetComponent<FixedJoint>().Body == support, "turret attached to base" );
				scene.GameTick(0.02);
				t.Check( (expected-obj.WorldPosition).Length < 0.01f, "weld keeps turret placement" );
				t.Check( turret.BodyId == i+400 && !SWModel.Stock(turret.BodyId).IsError, "selected gun " + i );
				t.Check( turret.TracerStyle == SWTracerStyle.Default && turret.ShootSound == shots[i] && turret.FiringSound == shots[i] && GameResource.Load<SoundEvent>(shots[i]) != null, "gun uses installed attack sound " + i );
				var barrel = obj.GetComponentInChildren<ModelRenderer>();
				t.Check( barrel.Model == SWModel.Stock(i+400), "spawned gun mesh " + i );
				var socket = barrel.Model.GetAttachment( "muzzle" );
				t.Check( socket.HasValue && (barrel.WorldTransform.PointToLocal(turret.Muzzle) - socket.Value.Position).Length < 0.001f, "barrel exit " + i );
				target.WorldPosition = turret.Muzzle+Vector3.Forward*100f;
				SWSendLevel(turret,"Shoot",1f);
				turret.Evaluate(0.01f);
				t.Check( turret.Marked == target && turret.Shots == 1, "shot hits forward target " + i );
				SWSendLevel(turret,"Shoot",0);
				SWSendLevel(turret,"Shoot",1);
				turret.Evaluate(0.1f);
				t.Check(turret.Shots==1,"discard pulse during cooldown");
				target.WorldPosition += Vector3.Up*100;
				SWSendLevel(turret,"Fire",1);
				turret.Evaluate(0.1f);
				t.Check(turret.Shots==2 && turret.Marked==target,"miss retains last hit");
				tool.Housing=0;
				tool.Copy(turret);
				t.Check( tool.ModelId == 400+i, "copy selected gun" );
				obj.Destroy();
			}
			tool.ShootSound = shots[5];
			tiles[0].Choose();
			t.Check( tool.ShootSound == shots[0], "changing gun resets previous override" );
			tool.TracerStyle = SWTracerStyle.None;
			var custom = tool.Build( support, Transform.Zero, true, true, tool.Settings() ).GetComponent<SWTurret>();
			t.Check( custom.TracerStyle == SWTracerStyle.None && custom.Tracer == "", "None disables the standard effect" );
			t.Near( custom.WorldPosition.z, -SWModel.Stock(400).Bounds.Mins.z, "gun placement" );
			var inspector = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			inspector.Target = custom;
			inspector.PropertyFilter = UISheet.PropertiesAndButtons;
			inspector.Rebuild();
			t.Check( !inspector.Descendants.OfType<ResourceSelectControl>().Single().IsWideMode, "placed turret has native sound picker" );
			tool.ShootSound = shots[5];
			tool.Build( custom.GameObject, Transform.Zero, false, false, tool.Settings() );
			t.Check( custom.FiringSound == shots[5], "update turret with explicit sound" );
			tool.ShootSound = "";
			tool.Copy( custom );
			t.Check( tool.ShootSound == shots[5], "copy turret sound override" );
			var soundSource = new GameObject().AddComponent<SWConstants>();
			soundSource.Text = shots[4];
			SWCable.Connect( soundSource, "String", custom, "Sound" );
			t.Check( custom.FiringSound == shots[4], "wire overrides sound picker" );
			tool.MuteShots = true;
			tool.Build( custom.GameObject, Transform.Zero, false, false, tool.Settings() );
			t.Check( custom.FiringSound == "", "mute also applies to wired sounds" );
			tool.MuteShots = false;
			tool.Build( custom.GameObject, Transform.Zero, false, false, tool.Settings() );
			SWCable.Unlink( custom, "Sound" );
			t.Check( custom.FiringSound == shots[5], "unlink restores selected sound" );
			// Sandbox's Clear button passes null.
			tool.ShootSound = null;
			tool.Build( custom.GameObject, Transform.Zero, false, false, tool.Settings() );
			t.Check( custom.FiringSound == shots[0] && tool.ShootSound == shots[0], "clear restores default in sound picker" );
			var tracerNames = new string[] { "Tracer", "AR2Tracer", "HelicopterTracer", "AirboatGunHeavyTracer", "LaserTracer", "ToolTracer", "" };
			tool.TracerEvery = 2;
			tool.Bullets = 3;
			tool.MuteShots = true;
			for ( int i=0; i<tracerNames.Length; i++ )
			{
				tool.TracerStyle = (SWTracerStyle)i;
				tool.Build( custom.GameObject, Transform.Zero, false, false, tool.Settings() );
				t.Check( custom.Tracer == tracerNames[i], "Wiremod tracer " + i );
				int before = scene.GetAllComponents<TracerEffect>().Count();
				SWSendLevel(custom,"Fire",1);
				custom.Evaluate(0.1f);
				int created = scene.GetAllComponents<TracerEffect>().Count() - before;
				t.Check( created == (i==6 ? 0 : 2), "tracer interval and style " + i + " emitted " + created );
			}
			custom.GameObject.Destroy();
			target.Destroy();
			gun.SetToolMode("SWPlaceWheel");
			var wheelTool = gun.GetMode<SWPlaceWheel>();
			panel.Target = wheelTool;
			panel.Rebuild();
			tiles = panel.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tile")).ToList();
			t.Check( tiles.Count == 4, "four wheel choices" );
			var drive = new GameObject().AddComponent<SWValue>();
			drive.Value = 1;
			for ( int i=0; i<tiles.Count; i++ )
			{
				tiles[i].Choose();
				var wheel = wheelTool.Build(support,Transform.Zero,wheelTool.Attach,true,wheelTool.Settings()).GetComponent<SWWheel>();
				var body = wheel.GetComponent<Rigidbody>();
				body.Gravity = false;
				t.Check( wheel.Axle.Body == support && !wheel.GetComponent<FixedJoint>().IsValid() && wheel.BodyId==407+i, "mounted wheel " + i );
				SWCable.Connect( drive,"Out",wheel,"A" );
				var initial = wheel.WorldPosition;
				for ( int n=0; n<100; n++ ) scene.GameTick(0.02);
				float spin = body.AngularVelocity.Dot(wheel.Axis);
				t.Check( spin > 0.1f && (initial-wheel.WorldPosition).Length < 1f, "wheel spins on axle " + i + " speed " + spin );
				wheel.Touch(0,0,true);
				body.AngularVelocity = Vector3.Zero;
				for ( int n=0; n<40; n++ ) scene.GameTick(0.02);
				t.Check( body.AngularVelocity.Dot(wheel.Axis) < -0.1f, "Use reverses wheel " + i );
				SWSendLevel(wheel,"SpeedMod",-100);
				SWSendLevel(wheel,"Break",100);
				wheel.Evaluate(0.02f);
				t.Near(body.AngularVelocity.Length,0,"percentage brake");
				wheel.GameObject.Destroy();
				scene.GameTick(0.02);
			}
			var map = new GameObject();
			map.Tags.Add( "world" );
			map.WorldPosition = Vector3.Left*300;
			map.AddComponent<BoxCollider>().Scale = Vector3.One*4;
			wheelTool.Housing = 407;
			wheelTool.ForwardValue = 15f;
			wheelTool.StopValue = -4f;
			wheelTool.BackValue = 2f;
			wheelTool.SpinAxis = SWSpinAxis.Z;
			var fixedWheel = wheelTool.Build( map, new Transform(map.WorldPosition,Rotation.Identity), true, true, wheelTool.Settings() ).GetComponent<SWWheel>();
			var fixedBody = fixedWheel.GetComponent<Rigidbody>();
			fixedBody.Gravity = false;
			drive.Value = 15f;
			SWCable.Connect( drive, "Out", fixedWheel, "A" );
			SWSendLevel( fixedWheel, "SpeedMod", -100f );
			for ( int i=0; i<10; i++ ) scene.GameTick(0.02);
			t.Near( fixedBody.AngularVelocity.Length, 0, "minus one hundred percent speed modifier stops drive" );
			SWSendLevel( fixedWheel, "SpeedMod", 0f );
			for ( int i=0; i<40; i++ ) scene.GameTick(0.02);
			t.Check( fixedBody.AngularVelocity.z > 0.1f && fixedWheel.Axle.Body == map, "wheel on map with Z axle and custom start" );
			drive.Value = -4;
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Near( fixedWheel.Evaluate(0.02f), 0, "custom stop releases wheel" );
			wheelTool.SpinAxis = SWSpinAxis.X;
			wheelTool.Build( fixedWheel.GameObject, Transform.Zero, true, false, wheelTool.Settings() );
			drive.Value = 2;
			for ( int i=0; i<40; i++ ) scene.GameTick(0.02);
			t.Check( fixedBody.AngularVelocity.x < -0.1f && fixedWheel.Axle.Body == map, "wheel update remounts on X axle and keeps A" );
			fixedWheel.GameObject.Destroy();
			gun.SetToolMode("SWPlaceButton");
			var buttonTool = gun.GetMode<SWPlaceButton>();
			for ( int id=427; id<=428; id++ )
			{
				buttonTool.Housing = id;
				buttonTool.Preview(support,Transform.Zero);
				var button = buttonTool.Build(support,Transform.Zero,true,true,buttonTool.Settings()).GetComponent<SWButton>();
				button.Contact(button.WorldPosition,true);
				scene.GameTick(0.02);
				t.Check( button.BodyId == id && button.Held, "industrial button " + id );
				button.GameObject.Destroy();
			}
			gun.SetToolMode("SWPlaceMotor");
			var motorTool = gun.GetMode<SWPlaceMotor>();
			var motor = motorTool.Build(support,new Transform(Vector3.Left*200f,Rotation.Identity),false,true,motorTool.Settings()).GetComponent<SWMotor>();
			motor.GetComponent<Rigidbody>().MotionEnabled = false;
			var rotor = RamProp(Vector3.Up*15f,true);
			t.Check( motor.Join(rotor,support,Vector3.Zero,Vector3.Up,null), "remote motor joins prop and base" );
			drive.Value = 0.5f;
			SWCable.Connect(drive,"Out",motor,"Mul");
			for ( int i=0; i<30; i++ ) scene.GameTick(0.02);
			var hinge = motor.Link as HingeJoint;
			t.Near(hinge.MaxTorque,50000,"half drive scales torque");
			t.Near(hinge.TargetVelocity,3600,"half drive keeps speed target");
			t.Near(hinge.Friction,10,"default motor friction");
			t.Check(MathF.Abs(rotor.GetComponent<Rigidbody>().AngularVelocity.z)>0.1f,"separate motor spins rotor");
			drive.Value = 0;
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Check(hinge.Motor == HingeJoint.MotorMode.Disabled && motor.Connected,"zero releases drive and retains axle");
			t.Check(motor.Rebuild(null) && motor.Link != hinge,"controller rebuilds hinge");
			var pivot = motor.First;
			motor.GameObject.Destroy();
			scene.GameTick(0.02);
			t.Check(!pivot.IsValid() && rotor.IsValid() && support.IsValid(),"motor cleanup preserves selected props");
		}
	}
	finally { scene.Destroy(); }
}

void CheckMotorPlacement( SWChecks t )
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
			gun.SetToolMode( "SWPlaceMotor" );
			var tool = gun.GetMode<SWPlaceMotor>();
			var aim = player.EyeTransform;
			var listener = new GameObject().AddComponent<SWTestSpawnListener>();
			var rotor = RamProp( aim.Position + aim.Forward * 100f, true );
			var support = RamProp( aim.Position + aim.Forward * 200f, false );
			SWPress( tool, "attack1" );
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 1, "motor rejects same prop as base" );
			SWPress( tool, "reload" );
			t.Check( tool.Stage == 0 && listener.Before == 0, "cancel before motor placement" );
			SWPress( tool, "attack1" );
			rotor.WorldPosition += Vector3.Left * 100f;
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 2 && !scene.GetAllComponents<SWMotorEnd>().Any(), "motor waits for controller" );
			var plate = RamProp( aim.Position + aim.Forward * 60f, false );
			tool.PositionOffset = 6f;
			tool.OnControl();
			SWPress( tool, "attack1" );
			var motor = scene.GetAllComponents<SWMotor>().FirstOrDefault();
			t.Check( tool.Stage == 0 && motor.IsValid() && listener.Before == 1 && listener.After == 1, "motor three-click placement" );
			if ( !motor.IsValid() ) return;
			t.Check( motor.Connected && motor.First.GameObject.Parent == rotor && motor.Second.GameObject.Parent == support &&
				motor.GetComponent<FixedJoint>().Body == plate && !motor.GetComponent<HingeJoint>().IsValid(), "independent motor controller" );
			var contact = rotor.WorldTransform.PointToWorld( Vector3.Backward * 4f );
			t.Near( (contact - motor.Second.WorldPosition).Length, 6f, "motor contact point offset" );
			t.Near( motor.First.WorldRotation.Up.Dot( aim.Forward ), -1f, "motor mounted along base normal" );
			var wire = SWCable.Connect( new GameObject().AddComponent<SWValue>(), "Out", motor, "Mul" );
			var old = motor.Link;
			tool.Torque = 750f;
			tool.ForceLimit = 200f;
			SWPress( tool, "attack1" );
			t.Check( motor.Connected && old != motor.Link && SWCable.At( motor, "Mul" ) == wire, "motor update preserves wires" );
			t.Near( motor.Link.BreakForce, 200f, "motor update force limit" );
			tool.Torque = 1f;
			SWPress( tool, "attack2" );
			t.Near( tool.Torque, 750f, "copy motor settings" );
			SWPress( tool, "reload" );
			scene.GameTick( 0.02 );
			t.Check( !motor.IsValid() && rotor.IsValid() && support.IsValid() && !scene.GetAllComponents<SWMotorEnd>().Any(), "motor reload cleans pivots only" );

			gun.SetToolMode( "SWPlaceEmarker" );
			var link = gun.GetMode<SWPlaceEmarker>();
			link.Attach = false;
			SWPress( link, "attack1" );
			var marker = scene.GetAllComponents<SWMarker>().FirstOrDefault();
			t.Check( marker.IsValid(), "entity marker placed" );
			if ( !marker.IsValid() ) return;
			SWPress( link, "attack2" );
			var origin = marker.WorldPosition;
			marker.WorldPosition += Vector3.Left * 64f;
			var target = RamProp( aim.Position + aim.Forward * 40f, true );
			SWPress( link, "attack2" );
			t.Check( marker.Marked == target, "right-click marker then remote prop" );
			target.WorldPosition += Vector3.Right * 100f;
			marker.WorldPosition = origin;
			SWPress( link, "reload" );
			t.Check( marker.DirectLinks == null, "reload clears direct links" );
			t.Check( marker.Marked == plate, "reload restores attached support " + marker.Support + " / " + marker.Marked );
		}
	}
	finally { scene.Destroy(); }
}

void CheckWallPlacement( SWChecks t )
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
			gun.SetToolMode( "SWPlaceValue" );
			var tool = gun.GetMode<SWPlaceValue>();
			var aim = player.EyeTransform;
			var wall = new GameObject();
			wall.Tags.Add( "world" );
			wall.WorldPosition = aim.Position + aim.Forward * 100f;
			wall.AddComponent<BoxCollider>().Scale = new Vector3( 8f, 256f, 256f );
			SWPress( tool, "attack1" );
			var mounted = scene.GetAllComponents<SWValue>().Single();
			t.Check( !mounted.GetComponent<Rigidbody>().MotionEnabled, "default chip stays attached to wall" );
			mounted.WorldPosition += Vector3.Left * 50f;
			var start = mounted.WorldPosition;
			tool.MountToWorld = false;
			gun.SetToolMode( "SWPlaceSwitch" );
			gun.SetToolMode( "SWPlaceValue" );
			t.Check( !tool.MountToWorld, "opt-out survives switching tools" );
			SWPress( tool, "attack1" );
			tool.MountToWorld = true;
			var loose = scene.GetAllComponents<SWValue>().Single(x=>x!=mounted);
			float height = loose.WorldPosition.z;
			for ( int i=0; i<20; i++ ) scene.GameTick( 0.02 );
			t.Check( (mounted.WorldPosition - start).Length < 0.01f, "mounted chip holds height under gravity" );
			t.Check( loose.WorldPosition.z < height - 1f, "opting out releases the chip under gravity" );
			// A resolved gun default must not be persisted as another gun's override.
			gun.SetToolMode("SWPlaceTurret");
			var turret = gun.GetMode<SWPlaceTurret>();
			turret.Housing = 401;
			turret.ShootSound = "";
			gun.SetToolMode("SWPlaceValue");
			turret.Housing = 400;
			gun.SetToolMode("SWPlaceTurret");
			t.Check( turret.ShootSound == SWModel.GunSound(400,""), "gun selection stays in sync on reactivation" );
			turret.ShootSound = "";
		}
	}
	finally { scene.Destroy(); }
}
