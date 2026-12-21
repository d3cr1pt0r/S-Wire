// Wire Extras 5cb91c2, lua/entities/gmod_wire_servo/init.lua.
// The signed distance includes the S&Wire correction for inverted torque.
void CheckServoRoutes( SWChecks t )
{
	t.Near( SWServoMove.Wrap( -10 ), 350, "servo negative angle" );
	t.Near( SWServoMove.Wrap( 720 ), 0, "servo full turns" );
	t.Near( SWServoMove.Route( 350, 10, 0, 0 ), 20, "increasing through zero" );
	t.Near( SWServoMove.Route( 10, 350, 0, 0 ), -20, "decreasing through zero" );
	t.Near( SWServoMove.Route( 350, 10, 1, 0 ), -340, "force decreasing" );
	t.Near( SWServoMove.Route( 10, 350, -1, 0 ), 340, "force increasing" );
	t.Near( SWServoMove.Route( 10, 350, -1, -150 ), -20, "invert forced route" );
	t.Near( SWServoMove.Route( 350, 10, 0, -150 ), -340, "invert short route" );
	t.Near( SWServoMove.Route( 20, 200, 0, 0 ), 180, "first tie" );
	t.Near( SWServoMove.Route( 200, 20, 0, 0 ), 180, "second tie" );
	t.Near( SWServoMove.Route( 30, 390, 1, -150 ), 0, "equal angles never spin" );
	var m = new SWServoMove();
	m.Command( 350, 10, 0, -50 );
	t.Check( m.Drive == 0.5f && !m.Advance( 5 ) && m.Remaining == 5 && m.Advance( 12 ), "increase crossing" );
	m.Command( 10, 350, 0, 100 );
	t.Check( m.Drive == -2 && !m.Advance( 355 ) && m.Remaining == -5 && m.Advance( 349 ), "decrease crossing" );
	m.Command( 0, 90, 0, -100 );
	t.Check( m.Drive == 0 && !m.Advance( 0 ), "cut torque" );
	m.Command( 0, 180, 0, 0 );
	m.Advance( 60 );
	m.Command( 60, 10, 0, 0 );
	t.Check( m.Drive == -1 && m.Remaining == -50 && !m.Advance( 70 ) && m.Advance( 9 ), "reverse from actual angle after coasting" );
	m.Command( 10, 350, 0, -150 );
	t.Check( m.Drive == 0.5f && !m.Advance( 160 ) && !m.Advance( 300 ) && m.Advance( 351 ), "negative modifier uses physical crossing" );
}

void CheckServo( SWChecks t )
{
	CheckServoRoutes( t );
	CheckServoPhysics( t );
	var defaults = new SWPlaceServo();
	t.Check( defaults.Torque == 3000 && defaults.Friction == 1 && defaults.ForceLimit == 0 &&
		defaults.DisableCollision && defaults.StartLocked && !defaults.LockAtTarget, "fresh Wire Extras settings" );
	defaults.StartLocked = false;
	defaults.LockAtTarget = true;
	defaults.ForceLimit = 200;
	defaults.DisableCollision = false;
	defaults.Torque = 55;
	defaults.WireExtrasDefault();
	t.Check( defaults.Torque == 3000 && defaults.Friction == 0 && defaults.ForceLimit == 0 &&
		defaults.DisableCollision && !defaults.StartLocked && defaults.LockAtTarget, "servo preset leaves locks alone" );
	var scene = new Scene();
	var rules = SWLimits.Current().Rules;
	SWPlaceServo tool = null;
	var saved = new SWServo();
	try
	{
		SWLimits.Current().Rules = new SWLimits().Rules;
		using ( scene.Push() )
		{
			var gun = new GameObject().AddComponent<Toolgun>();
			gun.CreateToolComponents();
			var avatar = GameObject.Clone( "prefabs/engine/player.prefab" );
			var player = avatar.GetComponent<Player>();
			player.Controller.EyeAngles = new Angles( 0, 0, 0 );
			new GameObject().AddComponent<CameraComponent>();
			scene.GameTick( 0.02 );
			gun.GameObject.Parent = avatar;
			avatar.NetworkSpawn( true, Connection.Local );
			avatar.GetComponent<Rigidbody>().MotionEnabled = false;
			gun.SetToolMode( "SWPlaceServo" );
			tool = gun.GetMode<SWPlaceServo>();
			tool.Store( saved );
			var sheet = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			sheet.Target = Game.TypeLibrary.GetSerializedObject( tool ).Where( p => UISheet.PropertiesAndButtons( p ) ).ToList();
			sheet.Rebuild();
			t.Check( sheet.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "Wire Extras default" ), "servo preset button" );
			tool.Copy( new SWServo() );
			var eye = player.EyeTransform;
			var rotor = RamProp( eye.Position + eye.Forward * 100, false );
			var body = rotor.GetComponent<Rigidbody>();
			var shape = rotor.GetComponent<BoxCollider>();
			var support = RamProp( eye.Position + eye.Forward * 200, false );
			var listener = new GameObject().AddComponent<SWTestSpawnListener>();
			SWPress( tool, "attack1" );
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 1 && listener.Before == 0, "servo rejects same body" );
			SWPress( tool, "reload" );
			t.Check( tool.Stage == 0, "cancel before mounting" );
			var a = tool.TraceSelect();
			SWPress( tool, "attack1" );
			rotor.WorldPosition += Vector3.Left * 50;
			var original = rotor.WorldTransform;
			var b = tool.TraceSelect();
			tool.Mount( a, b, 0, 1, 0, true, true, false );
			tool.Mount( a, b, 3000, 101, 0, true, true, false );
			var fake = new ToolMode.SelectionPoint { GameObject = support, LocalTransform = new Transform( Vector3.Up * 9000 ) };
			tool.Mount( a, fake, 3000, 1, 0, true, true, false );
			t.Check( listener.Before == 0, "servo rejects invalid settings and reach" );
			listener.Deny = true;
			SWPress( tool, "attack1" );
			t.Check( listener.Before == 1 && !rotor.GetComponentInChildren<SWServo>().IsValid() &&
				rotor.WorldPosition == original.Position && rotor.WorldRotation == original.Rotation, "denied servo preserves prop" );
			listener.Deny = false;
			var config = SWLimits.Current().Rules;
			t.Check( config["max_servo"].Value == 30, "servo limit" );
			config["limit_host"].Value = 1;
			config["max_servo"].Value = 0;
			tool.Mount( a, b, 3000, 1, 0, true, true, false );
			t.Check( !rotor.GetComponentInChildren<SWServo>().IsValid() && rotor.WorldPosition == original.Position, "zero limit" );
			config["max_servo"].Value = 1;
			tool.Mount( a, b, 3000, 1, 0, true, true, false );
			var servo = rotor.GetComponentInChildren<SWServo>();
			t.Check( servo.IsValid() && listener.After == 1 && listener.Created == servo.GameObject, "publish servo only" );
			if ( !servo.IsValid() ) return;
			t.Check( SWSpawn.Begin( scene, Connection.Local, tool.AssetPath, Transform.Zero ) == null, "full servo limit" );
			t.Check( a.WorldTransform().Forward.Dot( b.WorldTransform().Forward ) < -0.999f &&
				MathF.Abs( (a.WorldPosition() - b.WorldPosition()).Length - 1 ) < 0.001f, "face alignment and gap" );
			t.Check( rotor.GetComponent<BoxCollider>() == shape && servo.Support == support &&
				SWTipText.Target( rotor ) == servo && SWCatalog.ToolFor( rotor ) == "SWPlaceServo", "servo lives on original prop" );
			var wiring = gun.GetMode<SWWiringTool>();
			wiring.Focus( rotor );
			foreach ( var pin in new string[] { "A: Angle", "B: Direction", "C: SpeedMod" } )
			{
				t.Check( wiring.SelectedPort == pin, "servo wiring order " + pin );
				wiring.Cycle( 1 );
			}
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			var hinge = servo.GetComponent<HingeJoint>();
			t.Check( hinge.IsValid() && !hinge.EnableCollision && servo.Locked && !servo.Moving, "unwired start lock" );
			var control = new GameObject().AddComponent<SWValue>();
			control.Value = 90;
			var cable = SWCable.Connect( control, "Out", servo, "A: Angle" );
			SWSendLevel( servo, "B: Direction", 1 );
			SWSendLevel( servo, "C: SpeedMod", -50 );
			for ( int i=0; i<5; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.Drive == -0.5f && !servo.Locked && servo.Target == 90, "same step A B C" );
			SWSendLevel( servo, "B: Direction", 0 );
			SWSendLevel( servo, "C: SpeedMod", 0 );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.Drive == -0.5f, "repeated A leaves drive latched" );
			tool.Edit( a, 1500, 4, 0, false, true, true );
			t.Check( servo.Torque == 1500 && hinge.EnableCollision && hinge.Friction == 40 &&
				!servo.Locked && SWCable.At( servo, "A: Angle" ) == cable, "settings preserve hinge, command and cable" );
			tool.Copy( servo );
			t.Check( tool.Torque == 1500 && tool.LockAtTarget && !tool.DisableCollision, "copy servo settings" );
			SWCable.Unlink( servo, "A: Angle" );
			for ( int i=0; i<3; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.Target == 0 && !servo.Moving, "disconnect commands zero" );
			SWCable.Connect( control, "Out", servo, "A: Angle" );
			body.MotionEnabled = true;
			for ( int i=0; i<150; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.Locked && MathF.Abs( servo.Angle.Value - 90 ) <= 2 && body.AngularVelocity.Length < 0.1f, "unloaded quarter turn" );
			servo.Enabled = false;
			scene.GameTick( 0.02 );
			t.Check( !servo.GetComponent<HingeJoint>().IsValid() && !servo.Moving, "disable removes drive and lock" );
			servo.Enabled = true;
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.GetComponents<HingeJoint>().Count() == 1, "resume once" );
			Player.RunUndo( Connection.Local );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( !servo.IsValid() && rotor.IsValid() && support.IsValid() && !rotor.GetComponentInChildren<HingeJoint>().IsValid(), "undo preserves both props" );
			tool.Mount( a, b, 3000, 1, 0, true, true, false );
			servo = rotor.GetComponentInChildren<SWServo>();
			t.Check( servo.IsValid(), "undo returns the servo limit slot" );
			support.Destroy();
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( !servo.IsValid() && rotor.IsValid() && !rotor.GetComponentInChildren<HingeJoint>().IsValid(), "base deletion keeps rotor" );
		}
	}
	finally
	{
		if ( tool.IsValid() ) tool.Copy( saved );
		SWLimits.Current().Rules = rules;
		scene.Destroy();
	}
}

void CheckServoPhysics( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			void Tick( int n ) { for ( int i=0; i<n; i++ ) scene.GameTick( 0.02 ); }
			foreach ( var axis in new Vector3[] { Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Backward } )
			{
				var frame = SWServo.Frame( Vector3.Zero, axis );
				var basis = Rotation.From( 24, 73, 11 ) * frame.Rotation;
				t.Near( SWServo.Measure( basis, basis * Rotation.FromYaw( 90 ) ), 90, "positive angle in moving base frame " + axis );
			}
			var reference = RamProp( Vector3.Up * 400, false );
			var disc = RamProp( Vector3.Up * 409, false );
			var pivotObject = new GameObject( false, "Wire Servo" );
			pivotObject.Parent = disc;
			var sensor = pivotObject.AddComponent<SWServo>();
			sensor.StartLocked = false;
			sensor.Attach( reference, SWServo.Frame( Vector3.Up * 404, Vector3.Up ) );
			disc.WorldRotation = Rotation.FromYaw( 30 );
			pivotObject.Enabled = true;
			Tick( 2 );
			t.Near( sensor.Angle.Value, 30, "first valid measurement is immediate" );
			disc.WorldRotation = Rotation.FromYaw( 63 );
			Tick( 8 );
			t.Near( sensor.Measured, 63, "controller sees push before next sample" );
			t.Near( sensor.Angle.Value, 30, "hold output between samples" );
			Tick( 7 );
			t.Near( sensor.Angle.Value, 63, "sample after 0.3 seconds" );
			var zero = new GameObject().AddComponent<SWValue>();
			zero.Value = 0;
			SWCable.Connect( zero, "Out", sensor, "A: Angle" );
			Tick( 3 );
			t.Check( sensor.Moving && sensor.Drive == -1, "wired zero starts a turn" );
			disc.Destroy();
			Tick( 3 );
			t.Check( reference.IsValid() && !sensor.IsValid(), "rotor deletion preserves base" );
			reference.Destroy();

			// Compare acceleration under the same inertial load, below the speed cap.
			float normal = 0;
			foreach ( float modifier in new float[] { 0, -50, 100, -100, -150 } )
			{
				var wall = RamProp( Vector3.Up * 400, false );
				var wheel = RamProp( Vector3.Up * 409, true );
				var mass = wheel.GetComponent<Rigidbody>();
				mass.MassOverride = 100;
				var point = new GameObject( false, "Wire Servo" );
				point.Parent = wheel;
				var driver = point.AddComponent<SWServo>();
				driver.Torque = 100;
				driver.Friction = 0;
				driver.Attach( wall, SWServo.Frame( Vector3.Up * 404, Vector3.Up ) );
				point.Enabled = true;
				Tick( 3 );
				SWSendLevel( driver, "C: SpeedMod", modifier );
				SWSendLevel( driver, "A: Angle", 90 );
				Tick( 3 );
				float speed = mass.AngularVelocity.z;
				if ( modifier == 0 ) normal = speed;
				Log.Info( "SWire Servo load " + modifier + " spin " + speed );
				t.Check( normal > 0 && MathF.Abs( speed/normal - (1 + modifier/100) ) < 0.06f, "servo torque scaling " + modifier );
				if ( modifier == -150 )
				{
					float travel = 0, last = 0;
					for ( int j=0; j<170; j++ )
					{
						Tick( 1 );
						travel += SWMath.Wrap( driver.Measured - last, 360 );
						last = driver.Measured;
					}
					t.Check( !driver.Moving && MathF.Abs( travel+270 ) <= 2, "inverted long turn stops once" );
				}
				wheel.Destroy();
				wall.Destroy();
				Tick( 2 );
			}

			for ( int i=0; i<4; i++ )
			{
				var root = new GameObject();
				var support = RamProp( Vector3.Up * 200, false );
				support.Parent = root;
				var pivot = support.WorldPosition + Vector3.Up * 4;
				var arm = RamProp( pivot + Vector3.Up * 5 + Vector3.Left * 12, true );
				arm.Parent = root;
				arm.GetComponent<BoxCollider>().Scale = new Vector3( 7, 32, 6 );
				var body = arm.GetComponent<Rigidbody>();
				var obj = new GameObject( false, "Wire Servo" );
				obj.Parent = arm;
				var servo = obj.AddComponent<SWServo>();
				servo.StartLocked = i >= 2;
				servo.LockAtTarget = i % 2 == 1;
				servo.Attach( support, SWServo.Frame( pivot, Vector3.Up ) );
				obj.Enabled = true;
				Tick( 5 );
				t.Check( servo.Locked == servo.StartLocked, "initial hold " + i );
				var signal = root.AddComponent<SWValue>();
				signal.Value = 90;
				SWCable.Connect( signal, "Out", servo, "A: Angle" );
				float travel = 0, peak = 0, last = 0;
				for ( int j=0; j<80; j++ )
				{
					Tick( 1 );
					travel += SWMath.Wrap( servo.Measured - last, 360 );
					peak = MathF.Max( peak, travel );
					last = servo.Measured;
				}
				Log.Info( "SWire Servo " + i + " target " + servo.Target + " measured " + servo.Measured + " travel " + travel +
					" overshoot " + MathF.Max( 0, peak-90 ) + " spin " + body.AngularVelocity.z );
				t.Check( MathF.Abs( travel - 90 ) <= 2 && peak <= 92 && MathF.Abs( body.AngularVelocity.z ) < 0.1f &&
					!servo.Moving && servo.Locked == servo.LockAtTarget, "lever quarter turn and stop " + i );

				if ( i == 3 )
				{
					var clone = root.Clone();
					clone.WorldPosition += Vector3.Up * 100;
					clone.WorldRotation = Rotation.FromYaw( 47 );
					Tick( 10 );
					var copy = clone.GetComponentInChildren<SWServo>();
					t.Check( copy.IsValid() && copy.Locked && copy.Support != support && copy.GetComponents<HingeJoint>().Count() == 1 &&
						copy.GetComponent<HingeJoint>().Body == copy.Support && MathF.Abs( copy.Angle.Value - 90 ) < 2 &&
						SWCable.At( copy, "A: Angle" ).Source == clone.GetComponent<SWValue>(), "rotated copy has own base, zero, lock and wires" );
					clone.GetComponent<SWValue>().Value = 0;
					Tick( 70 );
					t.Check( MathF.Abs( SWMath.Wrap( copy.Measured, 360 ) ) < 2 && MathF.Abs( servo.Measured - 90 ) < 2, "independent copied drive" );
					copy.GameObject.Destroy();
					Tick( 2 );
					t.Check( !clone.GetComponentInChildren<HingeJoint>().IsValid() && servo.IsValid(), "copied attachment cleanup" );
					clone.Destroy();
					var data = Json.ParseToJsonObject( root.Serialize().ToJsonString() );
					root.Destroy();
					Tick( 2 );
					root = new GameObject();
					root.Deserialize( data );
					Tick( 10 );
					servo = root.GetComponentInChildren<SWServo>();
					body = servo.GetComponentInParent<Rigidbody>();
					t.Check( servo.Locked && servo.Wired( "A: Angle" ) && MathF.Abs( servo.Angle.Value - 90 ) < 2 &&
						servo.GetComponents<HingeJoint>().Count() == 1, "saved pose, wire and lock" );
				}
				body.AngularVelocity = Vector3.Up * 3;
				Tick( 20 );
				t.Check( (MathF.Abs( servo.Measured-90 ) < 2) == servo.LockAtTarget, "push after stop " + i );
				servo.ForceLimit = 1;
				servo.Configure();
				body.Velocity = Vector3.Up * 500;
				Tick( 8 );
				t.Check( !servo.IsValid() && body.IsValid() && !body.GetComponentInChildren<HingeJoint>().IsValid(), "force limit also breaks lock " + i );
				root.Destroy();
				Tick( 2 );
			}
		}
	}
	finally { scene.Destroy(); }
}
