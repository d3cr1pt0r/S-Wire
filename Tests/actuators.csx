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
				t.Check( obj.GetComponentInChildren<FixedJoint>().Body == support, "turret attached to base" );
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
			var drive = new GameObject().AddComponent<SWValue>();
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
			motor.DriveMode = SWMotorMode.Torque;
			motor.Friction = 1f;
			motor.Torque = 500f;
			var rotor = RamProp(Vector3.Up*15f,true);
			t.Check( motor.Join(rotor,support,Vector3.Zero,Vector3.Up,null), "remote motor joins prop and base" );
			drive.Value = 0.5f;
			SWCable.Connect(drive,"Out",motor,"Mul");
			for ( int i=0; i<30; i++ ) scene.GameTick(0.02);
			var hinge = motor.Link as HingeJoint;
			t.Check( hinge.Motor == HingeJoint.MotorMode.TargetVelocity && hinge.TargetVelocity == 0 && motor.Connected, "braked axle with separate drive" );
			t.Near(hinge.MaxTorque,200,"default motor friction");
			t.Check(MathF.Abs(rotor.GetComponent<Rigidbody>().AngularVelocity.z)>0.1f,"separate motor spins rotor");
			var spin = rotor.GetComponent<Rigidbody>().AngularVelocity.z;
			drive.Value = -1;
			for ( int i=0; i<30; i++ ) scene.GameTick(0.02);
			t.Check( motor.Link == hinge && spin * rotor.GetComponent<Rigidbody>().AngularVelocity.z < 0, "negative drive reverses on same axle" );
			drive.Value = 0;
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Check( motor.Link == hinge && hinge.TargetVelocity == 0 && hinge.MaxTorque == 200 && motor.Connected, "zero releases drive and retains friction" );
			t.Check(motor.Rebuild(null) && motor.Link != hinge,"controller rebuilds hinge");
			var pivot = motor.First;
			scene.GameTick( 0.02 );
			motor.Link.Enabled = false;
			t.Check( !motor.Connected && motor.Evaluate( 0.02f ) == 0f, "inactive axle cannot report a working motor" );
			motor.GameObject.Destroy();
			scene.GameTick(0.02);
			t.Check(!pivot.IsValid() && rotor.IsValid() && support.IsValid(),"motor cleanup preserves selected props");

			var wall = new GameObject();
			wall.WorldPosition = Vector3.Left * 300f;
			wall.AddComponent<BoxCollider>().Scale = new Vector3( 32, 8, 32 );
			wall.NetworkSpawn( true, null );
			var fixedMotor = GameObject.Clone( "swire/mechanics/motor.prefab" ).GetComponent<SWMotor>();
			var contact = wall.WorldPosition + Vector3.Left * 4f;
			var hub = RamProp( contact + Vector3.Left * 6f, true );
			hub.GetComponent<Rigidbody>().Gravity = true;
			t.Check( fixedMotor.Join( hub, wall, contact, Vector3.Left, null ), "mount on a static collider" );
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Check( fixedMotor.Connected && (fixedMotor.First.WorldPosition - contact).Length < 0.1f,
				"static base holds the pivot under gravity " + fixedMotor.First.WorldPosition );
			var other = fixedMotor.Second;
			hub.Destroy();
			scene.GameTick( 0.02 );
			t.Check( !fixedMotor.IsValid() && !other.IsValid() && wall.IsValid(), "removing rotor cleans controller and opposite pivot" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckMotorPlacement( SWChecks t )
{
	var scene = new Scene();
	SWPlaceMotor tool = null;
	float savedOffset = 0f, savedLimit = 0f, savedTorque = 0f, savedRPM = 0f, savedFriction = 0f;
	SWMotorMode savedMode = SWMotorMode.Torque;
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
			avatar.GetComponent<Rigidbody>().MotionEnabled = false;
			tool = gun.GetMode<SWPlaceMotor>();
			// Sandbox saves the local owner's tool settings on every mode switch.
			savedOffset = tool.PositionOffset;
			savedLimit = tool.ForceLimit;
			savedTorque = tool.Torque;
			savedRPM = tool.RPM;
			savedFriction = tool.Friction;
			savedMode = tool.DriveMode;
			var aim = player.EyeTransform;
			var listener = new GameObject().AddComponent<SWTestSpawnListener>();
			tool.PositionOffset = 6f;
			tool.DriveMode = SWMotorMode.Torque;
			tool.Friction = 10000f;
			tool.ForceLimit = 0f;
			var rotor = new GameObject();
			rotor.WorldPosition = aim.Position + aim.Forward * 100f;
			rotor.WorldRotation = Rotation.FromYaw( 90f );
			rotor.AddComponent<ModelCollider>().Model = Model.Load( "models/citizen_props/wheel01.vmdl" );
			var wheel = rotor.AddComponent<Rigidbody>();
			wheel.Gravity = true;
			wheel.MotionEnabled = false;
			wheel.MassOverride = 23f;
			Ownable.Set( rotor, Connection.Local );
			rotor.NetworkSpawn( true, null );
			var support = RamProp( aim.Position + aim.Forward * 200f, false );
			SWPress( tool, "attack1" );
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 1, "motor rejects same prop as base" );
			SWPress( tool, "reload" );
			t.Check( tool.Stage == 0 && listener.Before == 0, "cancel before motor placement" );
			var picked = tool.TraceSelect();
			var original = rotor.WorldTransform;
			SWPress( tool, "attack1" );
			rotor.WorldPosition += Vector3.Left * 100f;
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 2 && scene.GetAllComponents<SWMotorEnd>().Count() == 2 &&
				!scene.GetAllComponents<SWMotor>().Any(), "motor attaches axle before controller" );
			SWPress( tool, "reload" );
			scene.GameTick( 0.02 );
			t.Check( tool.Stage == 0 && !scene.GetAllComponents<SWMotorEnd>().Any(), "cancel clears temporary axle" );
			rotor.WorldTransform = original;
			SWPress( tool, "attack1" );
			rotor.WorldPosition += Vector3.Left * 100f;
			var baseHit = tool.TraceSelect();
			SWPress( tool, "attack1" );
			var axle = rotor.GetComponentInChildren<HingeJoint>();
			t.Check( axle.IsValid() && picked.WorldTransform().Forward.Dot( baseHit.WorldTransform().Forward ) < -0.999f,
				"selected wheel face opposes base normal" );
			t.Near( (picked.WorldPosition() - baseHit.WorldPosition()).Dot( baseHit.WorldTransform().Forward ), 6f, "motor axial gap" );
			t.Near( axle.MaxTorque, 2000000f, "pending axle accepts maximum friction" );
			tool.PositionOffset = savedOffset;
			tool.ForceLimit = savedLimit;
			tool.DriveMode = savedMode;
			tool.Friction = savedFriction;
			gun.SetToolMode( "SWPlaceEmarker" );
			var mounted = rotor.WorldPosition;
			t.Check( mounted.x < picked.WorldPosition().x, "hub stays outside the base" );
			for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
			wheel.MotionEnabled = true;
			wheel.Network.Refresh( wheel );
			for ( int i = 0; i < 20; i++ ) scene.GameTick( 0.02 );
			t.Check( (rotor.WorldPosition - mounted).Length < 0.1f, "unpowered axle holds before controller" );
			gun.SetToolMode( "SWPlaceMotor" );
			tool.ForceLimit = 0f;
			tool.DriveMode = SWMotorMode.Torque;
			tool.Friction = 10000f;
			t.Check( tool.Stage == 2 && axle.IsValid(), "returning to Motor resumes controller placement" );
			wheel.MotionEnabled = false;
			wheel.Network.Refresh( wheel );
			var plate = RamProp( aim.Position + aim.Forward * 60f, false );
			tool.OnControl();
			listener.Deny = true;
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 2 && axle.IsValid() && !scene.GetAllComponents<SWMotor>().Any(),
				"denied controller leaves the axle available for retry" );
			listener.Deny = false;
			SWPress( tool, "attack1" );
			var motor = scene.GetAllComponents<SWMotor>().FirstOrDefault();
			t.Check( tool.Stage == 0 && motor.IsValid() && listener.Before == 2 && listener.After == 1, "motor three-click placement" );
			if ( !motor.IsValid() ) return;
			t.Check( motor.Connected && motor.First.GameObject.Parent == rotor && motor.Second.GameObject.Parent == support &&
				motor.GetComponentInChildren<FixedJoint>().Body == plate && !motor.GetComponent<HingeJoint>().IsValid(), "independent motor controller" );
			t.Check( motor.Link == axle, "placing controller preserves original hinge" );
			t.Near( motor.EffectiveFriction, 10000f, "controller accepts maximum friction" );
			wheel.MotionEnabled = true;
			wheel.Network.Refresh( wheel );
			wheel.Velocity = Vector3.Down * 80f;
			for ( int i = 0; i < 30; i++ ) scene.GameTick( 0.02 );
			t.Check( motor.Connected && motor.Link == axle && (motor.First.WorldPosition - motor.Second.WorldPosition).Length < 0.1f &&
				(rotor.WorldPosition - mounted).Length < 0.1f, "wheel stays on axle after refreeze and release under gravity" );
			t.Near( motor.First.WorldRotation.Up.Dot( aim.Forward ), -1f, "motor mounted along base normal" );
			var wire = SWCable.Connect( new GameObject().AddComponent<SWValue>(), "Out", motor, "Mul" );
			var old = motor.Link;
			tool.DriveMode = SWMotorMode.ConstantSpeed;
			tool.RPM = 42f;
			tool.Torque = 750f;
			tool.ForceLimit = 200f;
			SWPress( tool, "attack1" );
			scene.GameTick( 0.02 );
			t.Check( motor.Connected && old != motor.Link && SWCable.At( motor, "Mul" ) == wire, "motor update preserves wires" );
			t.Near( motor.Link.BreakForce, 200f, "motor update force limit" );
			tool.DriveMode = SWMotorMode.Torque;
			tool.RPM = 1f;
			tool.Torque = 1f;
			tool.Friction = 1f;
			SWPress( tool, "attack2" );
			t.Near( tool.Friction, 10000f, "copy preserves hidden friction" );
			t.Check( tool.DriveMode == SWMotorMode.ConstantSpeed && tool.RPM == 42f, "copy motor drive mode and RPM" );
			t.Near( tool.Torque, 750f, "copy motor settings" );
			SWPress( tool, "reload" );
			scene.GameTick( 0.02 );
			t.Check( !motor.IsValid() && rotor.IsValid() && support.IsValid() && !scene.GetAllComponents<SWMotorEnd>().Any(), "motor reload cleans pivots only" );

			// Copying the controller also restores its test offset onto the tool.
			tool.PositionOffset = savedOffset;
			tool.Torque = savedTorque;
			tool.DriveMode = savedMode;
			tool.RPM = savedRPM;
			tool.Friction = savedFriction;
			tool.ForceLimit = savedLimit;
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
	finally
	{
		if ( tool.IsValid() && tool.Active )
		{
			tool.PositionOffset = savedOffset;
			tool.ForceLimit = savedLimit;
			tool.Torque = savedTorque;
			tool.DriveMode = savedMode;
			tool.RPM = savedRPM;
			tool.Friction = savedFriction;
		}
		scene.Destroy();
	}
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
			avatar.GetComponent<Rigidbody>().MotionEnabled = false;
			gun.SetToolMode( "SWPlaceValue" );
			var tool = gun.GetMode<SWPlaceValue>();
			var aim = player.EyeTransform;
			var wall = new GameObject();
			wall.Tags.Add( "world" );
			wall.WorldPosition = aim.Position + aim.Forward * 100f;
			wall.AddComponent<BoxCollider>().Scale = new Vector3( 8f, 256f, 256f );
			tool.Attach = true;
			tool.MountToWorld = true;
			SWPress( tool, "attack1" );
			var mounted = scene.GetAllComponents<SWValue>().Single();
			var start = mounted.WorldPosition;
			var body = mounted.GetComponent<Rigidbody>();
			var joint = mounted.GetComponentInChildren<FixedJoint>();
			for ( int i=0; i<20; i++ ) scene.GameTick( 0.02 );
			t.Check( body.MotionEnabled && joint.IsValid() && joint.Body == wall && body.Joints.Contains(joint) &&
				!body.PhysicsBody.Shapes.First().EnableSolidCollisions, "world weld holds a movable, non-solid chip" );
			t.Check( (mounted.WorldPosition - start).Length < 0.05f, "world weld holds height under gravity" );
			gun.SetToolMode( "weld" );
			SWPress( gun.GetMode<WeldTool>(), "reload" );
			for ( int i=0; i<20; i++ ) scene.GameTick( 0.02 );
			t.Check( mounted.IsValid() && !joint.IsValid() && body.PhysicsBody.Shapes.First().EnableSolidCollisions &&
				mounted.WorldPosition.z < start.z - 1f, "Weld reload releases chip and restores contacts" );
			gun.SetToolMode( "SWPlaceValue" );
			tool.MountToWorld = false;
			gun.SetToolMode( "SWPlaceSwitch" );
			gun.SetToolMode( "SWPlaceValue" );
			t.Check( !tool.MountToWorld, "opt-out survives switching tools" );
			SWPress( tool, "attack1" );
			var frozen = scene.GetAllComponents<SWValue>().Single(x=>x!=mounted);
			t.Check( !frozen.GetComponent<Rigidbody>().MotionEnabled && !frozen.GetComponentInChildren<FixedJoint>().IsValid(),
				"Weld without Allow Weld to World freezes" );
			frozen.WorldPosition += Vector3.Left * 50f;
			tool.Attach = false;
			SWPress( tool, "attack1" );
			tool.Attach = true;
			tool.MountToWorld = true;
			var loose = scene.GetAllComponents<SWValue>().Single(x=>x!=mounted && x!=frozen);
			float height = loose.WorldPosition.z;
			for ( int i=0; i<20; i++ ) scene.GameTick( 0.02 );
			t.Check( loose.WorldPosition.z < height - 1f && !loose.GetComponentInChildren<FixedJoint>().IsValid(), "Weld off releases chip under gravity" );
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
