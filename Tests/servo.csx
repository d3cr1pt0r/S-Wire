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
	t.Check( m.Drive == 0.5f && !m.Advance( 5, 1 ) && m.Remaining == 5 &&
		!m.Advance( 12, 1 ) && m.Remaining == -2 && m.Advance( 10, 0 ), "correct increasing overshoot" );
	m.Command( 10, 350, 0, 100 );
	t.Check( m.Drive == -2 && !m.Advance( 355, -1 ) && m.Remaining == -5 &&
		!m.Advance( 350, -1 ) && m.Advance( 350, 0 ), "wait for relative stop on decreasing turn" );
	m.Command( 0, 90, 0, 100 );
	t.Near( m.TargetSpeed( 300, 90, 0, 0.02f ), 6, "speed modifier leaves acceleration unchanged" );
	t.Check( m.Advance( 90.1f, 2, true ), "locked turn catches a moving arm within tolerance" );
	m.Command( 0, 90, 0, -100 );
	t.Check( m.Drive == 0 && !m.Advance( 0, 0 ), "cut torque" );
	m.Command( 0, 180, 0, 0 );
	m.Advance( 60, 1 );
	m.Command( 60, 10, 0, 0 );
	t.Check( m.Drive == -1 && m.Remaining == -50 && !m.Advance( 70, 1 ) && m.Advance( 10, 0 ), "reverse from actual angle after coasting" );
	m.Command( 10, 350, 0, -150 );
	t.Check( m.Drive == 0.5f && !m.Advance( 160, 1 ) && !m.Advance( 300, 1 ) && m.Advance( 350, 0 ), "negative modifier uses physical crossing" );
}

void CheckServo( SWChecks t )
{
	CheckServoRoutes( t );
	CheckServoPhysics( t );
	var defaults = new SWPlaceServo();
	t.Check( defaults.Torque == 3000 && defaults.MaxSpeed == 360 && defaults.Friction == 1 && defaults.ForceLimit == 0 &&
		defaults.DisableCollision && defaults.StartLocked && !defaults.LockAtTarget, "fresh Wire Extras settings" );
	defaults.StartLocked = false;
	defaults.LockAtTarget = true;
	defaults.ForceLimit = 200;
	defaults.DisableCollision = false;
	defaults.Torque = 55;
	defaults.MaxSpeed = 40;
	defaults.WireExtrasDefault();
	t.Check( defaults.Torque == 3000 && defaults.MaxSpeed == 360 && defaults.Friction == 0 && defaults.ForceLimit == 0 &&
		defaults.DisableCollision && !defaults.StartLocked && defaults.LockAtTarget, "servo preset leaves locks alone" );
	var scene = new Scene();
	var rules = SWLimits.Current().Rules;
	SWPlaceServo tool = null;
	SWServo saved = null;
	bool weld = true;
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
			saved = tool.Build( avatar, new Transform( Vector3.Down * 600 ), false, true, tool.Settings() ).GetComponent<SWServo>();
			weld = tool.Attach;
			var sheet = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			sheet.Target = Game.TypeLibrary.GetSerializedObject( tool ).Where( p => UISheet.PropertiesAndButtons( p ) ).ToList();
			sheet.Rebuild();
			var labels = sheet.Descendants.OfType<Sandbox.UI.Label>().Select( l => l.Text ).ToList();
			t.Check( labels.Contains( "Wire Extras default" ), "servo preset button" );
			t.Check( labels.Contains( "Acceleration" ) && labels.Contains( "Max Speed" ) && !labels.Contains( "Torque" ), "player facing motion settings" );
			var fresh = new GameObject().AddComponent<SWServo>();
			tool.Copy( fresh );
			fresh.GameObject.Destroy();
			tool.Attach = true;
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
			var original = rotor.WorldTransform;
			var a = tool.TraceSelect();
			SWPress( tool, "attack1" );
			rotor.WorldPosition += Vector3.Left * 50;
			var b = tool.TraceSelect();
			tool.MountAxle( a, b, 101, 0, true, true );
			var fake = new ToolMode.SelectionPoint { GameObject = support, LocalTransform = new Transform( Vector3.Up * 9000 ) };
			tool.MountAxle( a, fake, 1, 0, true, true );
			t.Check( !rotor.GetComponentInChildren<HingeJoint>().IsValid(), "servo rejects invalid settings and reach" );
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 2 && listener.Before == 0 && rotor.GetComponentInChildren<HingeJoint>().IsValid(), "axle before controller" );
			SWPress( tool, "reload" );
			scene.GameTick( 0.02 );
			t.Check( tool.Stage == 0 && !scene.GetAllComponents<SWMotorEnd>().Any(), "cancel clears temporary servo axle" );
			rotor.WorldTransform = original;
			SWPress( tool, "attack1" );
			rotor.WorldPosition += Vector3.Left * 50;
			SWPress( tool, "attack1" );
			var hinge = rotor.GetComponentInChildren<HingeJoint>();
			t.Check( tool.Stage == 2 && hinge.IsValid() && hinge.LimitEnabled == true, "second click locks axle" );
			tool.Copy( saved );
			tool.Attach = weld;
			gun.SetToolMode( "SWPlaceEmarker" );
			scene.GameTick( 0.02 );
			gun.SetToolMode( "SWPlaceServo" );
			t.Check( tool.Stage == 2 && hinge.IsValid(), "resume servo after holstering" );
			tool.WireExtrasDefault();
			tool.Friction = 1;
			tool.Housing = 0;
			tool.LockAtTarget = false;
			tool.Attach = true;
			var plate = RamProp( eye.Position + eye.Forward * 60, false );
			listener.Deny = true;
			SWPress( tool, "attack1" );
			t.Check( listener.Before == 1 && tool.Stage == 2 && hinge.IsValid(), "denied servo controller can retry" );
			listener.Deny = false;
			var config = SWLimits.Current().Rules;
			t.Check( config["max_servo"].Value == 30, "servo limit" );
			config["limit_host"].Value = 1;
			config["max_servo"].Value = 0;
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == 2 && listener.After == 0, "zero limit" );
			config["max_servo"].Value = 1;
			SWPress( tool, "attack1" );
			var servo = listener.Created.IsValid() ? listener.Created.GetComponent<SWServo>() : null;
			t.Check( servo.IsValid() && listener.After == 1 && tool.Stage == 0, "third click publishes servo controller" );
			if ( !servo.IsValid() ) return;
			t.Check( SWSpawn.Begin( scene, Connection.Local, tool.AssetPath, Transform.Zero ) == null, "full servo limit" );
			t.Check( a.WorldTransform().Forward.Dot( b.WorldTransform().Forward ) < -0.999f &&
				MathF.Abs( (a.WorldPosition() - b.WorldPosition()).Length - 1 ) < 0.001f, "face alignment and gap" );
			t.Check( rotor.GetComponent<BoxCollider>() == shape && servo.HasAxle && servo.Support == plate &&
				servo.First.Parent == rotor && servo.Second.Parent == support &&
				servo.GetComponentInChildren<FixedJoint>().Body == plate && servo.First.GetComponent<HingeJoint>() == hinge &&
				SWTipText.Target( servo.GameObject ) == servo && !SWTipText.Target( rotor ).IsValid() &&
				SWCatalog.ToolFor( servo.GameObject ) == "SWPlaceServo", "independent controller keeps the axle" );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			var builder = new LinkedGameObjectBuilder();
			builder.AddConnected( rotor );
			Log.Info( "SWire Servo links " + builder.Objects.Count + " controller " + builder.Objects.Contains( servo.GameObject ) + " support " + builder.Objects.Contains( support ) + " manual " + rotor.GetComponentsInChildren<ManualLink>().Count() );
			t.Check( builder.Objects.Contains( servo.GameObject ) && builder.Objects.Contains( support ), "duplicator finds controller from arm" );
			var wiring = gun.GetMode<SWWiringTool>();
			wiring.Focus( servo.GameObject );
			foreach ( var pin in new string[] { "A: Angle", "B: Direction", "C: SpeedMod" } )
			{
				t.Check( wiring.SelectedPort == pin, "servo wiring order " + pin );
				wiring.Cycle( 1 );
			}
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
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
			tool.UpdateController( tool.TraceSelect(), "{\"Torque\":1500,\"MaxSpeed\":0}" );
			t.Check( servo.Torque == 3000 && servo.MaxSpeed == 360, "reject partial invalid speed edit" );
			tool.Torque = 1500;
			tool.MaxSpeed = 180;
			tool.Friction = 4;
			tool.DisableCollision = false;
			tool.LockAtTarget = true;
			SWPress( tool, "attack1" );
			t.Check( servo.Torque == 1500 && servo.MaxSpeed == 180 && hinge.EnableCollision && servo.Friction == 4 &&
				!servo.Locked && SWCable.At( servo, "A: Angle" ) == cable, "settings preserve hinge, command and cable" );
			tool.WireExtrasDefault();
			SWPress( tool, "attack2" );
			t.Check( tool.Torque == 1500 && tool.MaxSpeed == 180 && tool.LockAtTarget && !tool.DisableCollision, "copy servo settings" );
			SWCable.Unlink( servo, "A: Angle" );
			for ( int i=0; i<3; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.Target == 0 && !servo.Moving, "disconnect commands zero" );
			t.Check( servo.Locked, "explicit zero at rest engages target lock" );
			servo.DisableCollision = true;
			servo.ForceLimit = 45000;
			scene.GameTick( 0.02 );
			t.Check( !hinge.EnableCollision && hinge.BreakForce == 45000, "direct inspector settings reach the axle" );
			servo.ForceLimit = 0;
			SWCable.Connect( control, "Out", servo, "A: Angle" );
			body.MotionEnabled = true;
			for ( int i=0; i<150; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.Locked && MathF.Abs( servo.Angle.Value - 90 ) <= 2 && body.AngularVelocity.Length < 0.1f, "unloaded quarter turn" );
			servo.Enabled = false;
			scene.GameTick( 0.02 );
			t.Check( hinge.Motor == HingeJoint.MotorMode.Disabled && hinge.LimitEnabled == false && !servo.Moving, "disable removes drive and lock" );
			servo.Enabled = true;
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( servo.First.GetComponents<HingeJoint>().Count() == 1 && servo.First.GetComponent<HingeJoint>() == hinge, "resume once" );
			Player.RunUndo( Connection.Local );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( !servo.IsValid() && rotor.IsValid() && support.IsValid() && !rotor.GetComponentInChildren<HingeJoint>().IsValid(), "undo preserves both props" );
			body.MotionEnabled = false;
			tool.MountAxle( a, b, 1, 0, true, true );
			tool.PlaceController( tool.TraceSelect(), 0, true, true, tool.Settings() );
			servo = listener.Created.GetComponent<SWServo>();
			t.Check( servo.IsValid(), "undo returns the servo limit slot" );
			for ( int i=0; i<3; i++ ) scene.GameTick( 0.02 );
			SWPress( tool, "reload" );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( !servo.IsValid() && !scene.GetAllComponents<SWMotorEnd>().Any() && plate.IsValid(), "reload removes controller and pivots" );
			tool.MountAxle( a, b, 1, 0, true, true );
			tool.PlaceController( tool.TraceSelect(), 0, true, true, tool.Settings() );
			servo = listener.Created.GetComponent<SWServo>();
			t.Check( servo.IsValid(), "fresh servo before deleting base" );
			support.Destroy();
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( !servo.IsValid() && rotor.IsValid() && !rotor.GetComponentInChildren<HingeJoint>().IsValid(), "base deletion keeps rotor" );
		}
	}
	finally
	{
		if ( tool.IsValid() && saved.IsValid() ) { tool.Copy( saved ); tool.Attach = weld; }
		SWLimits.Current().Rules = rules;
		scene.Destroy();
	}
}

// Servo 2 uses constraint.Motor with a signed scale and brakes at arrival.
// In s&box the hinge must exchange torque with its base and brake within its limit.
void CheckServoMotor( SWChecks t, Scene scene )
{
	void Tick( int n ) { for ( int i=0; i<n; i++ ) scene.GameTick( 0.02 ); }
	var support = RamProp( Vector3.Up * 400, true );
	var rotor = RamProp( Vector3.Up * 409, true );
	var body = rotor.GetComponent<Rigidbody>();
	var axle = support.GetComponent<Rigidbody>();
	body.MassOverride = axle.MassOverride = 100;
	var mount = new GameObject( false, "Wire Servo" );
	mount.Parent = rotor;
	var servo = mount.AddComponent<SWServo>();
	servo.StartLocked = false;
	servo.Torque = 900;
	servo.Friction = 0;
	servo.Attach( support, SWServo.Frame( Vector3.Up * 404, Vector3.Up ) );
	mount.Enabled = true;
	Tick( 4 );
	var hinge = servo.GetComponent<HingeJoint>();
	SWSendLevel( servo, "A: Angle", 90 );
	Tick( 3 );
	Log.Info( "SWire Servo movable rotor/base " + body.AngularVelocity.z + " / " + axle.AngularVelocity.z );
	t.Check( hinge.Motor == HingeJoint.MotorMode.TargetVelocity && hinge.TargetVelocity < 0 && hinge.MaxTorque > 0,
		"servo drives body one using a torque-limited hinge motor" );
	t.Check( body.AngularVelocity.z > 0 && axle.AngularVelocity.z < 0 &&
		MathF.Abs( body.AngularVelocity.z + axle.AngularVelocity.z ) < 0.01f, "servo reaction on equal free base" );
	Tick( 80 );
	t.Check( MathF.Abs( servo.Measured - 90 ) < 2 && !servo.Moving &&
		hinge.Motor == HingeJoint.MotorMode.Disabled, "free base reaches relative target and releases motor" );

	body.AngularVelocity = axle.AngularVelocity = Vector3.Up * 2;
	SWSendLevel( servo, "A: Angle", 0 );
	Tick( 80 );
	t.Check( MathF.Abs( SWMath.Wrap( servo.Measured, 360 ) ) < 2 && !servo.Moving &&
		MathF.Abs( body.AngularVelocity.z - 2 ) < 0.05f && MathF.Abs( axle.AngularVelocity.z - 2 ) < 0.05f,
		"servo brakes relative rotation while preserving shared spin" );

	axle.MotionEnabled = false;
	body.AngularVelocity = Vector3.Up * 4;
	Tick( 20 );
	float coast = body.AngularVelocity.z;
	servo.Friction = 10;
	servo.Configure();
	Tick( 20 );
	Log.Info( "SWire Servo coast " + coast + " with friction " + body.AngularVelocity.z );
	t.Check( coast > 3.9f && body.AngularVelocity.z < coast - 0.5f && body.AngularVelocity.z >= 0,
		"servo idle friction opposes motion without driving backwards" );

	// Force a crossing faster than the motor can arrest in one step.
	servo.Friction = 0;
	servo.Torque = 120;
	servo.Configure();
	body.AngularVelocity = Vector3.Up * 2;
	float target = SWServoMove.Wrap( servo.Measured + 5 );
	SWSendLevel( servo, "A: Angle", target );
	Tick( 6 );
	Log.Info( "SWire Servo crossing speed " + body.AngularVelocity.z );
	t.Check( body.AngularVelocity.z > 1.6f && servo.Moving, "servo never snaps velocity on a fast crossing" );
	Tick( 200 );
	t.Check( !servo.Moving && MathF.Abs( SWMath.Wrap( servo.Measured - target, 360 ) ) < 2 &&
		MathF.Abs( body.AngularVelocity.z ) < 0.05f, "servo recovers from overshoot without a full revolution" );

	servo.Torque = 900;
	SWSendLevel( servo, "A: Angle", target + 90 );
	Tick( 4 );
	SWSendLevel( servo, "C: SpeedMod", -100 );
	SWSendLevel( servo, "A: Angle", target + 120 );
	Tick( 3 );
	float cut = body.AngularVelocity.z;
	Tick( 5 );
	t.Check( cut > 0 && MathF.Abs( body.AngularVelocity.z - cut ) < 0.01f &&
		hinge.Motor == HingeJoint.MotorMode.Disabled && hinge.MaxTorque == 0, "power cut releases previous hinge drive" );
	servo.Friction = 10;
	servo.Configure();
	Tick( 2 );
	t.Check( hinge.TargetVelocity == 0 && hinge.MaxTorque == 2000 &&
		body.AngularVelocity.z < cut, "friction edit while coasting updates the brake" );
	SWSendLevel( servo, "C: SpeedMod", -50 );
	SWSendLevel( servo, "A: Angle", target + 130 );
	Tick( 3 );
	t.Check( hinge.MaxTorque > 0 && hinge.TargetVelocity < 0, "resume a powered turn after coasting" );
	rotor.Destroy();
	support.Destroy();
	Tick( 2 );
}

// Same shape and horizontal axle. Gravity opposes the last part of the lift.
void CheckServoLift( SWChecks t, Scene scene )
{
	void Tick( int n ) { for ( int i=0; i<n; i++ ) scene.GameTick( 0.02 ); }
	float light = 0;
	foreach ( float mass in new float[] { 10, 1000 } )
	{
		var pivot = Vector3.Up * 400;
		var support = RamProp( pivot - Vector3.Forward * 4, false );
		var arm = RamProp( pivot + Vector3.Forward * 5 + Vector3.Down * 16, true );
		arm.GetComponent<BoxCollider>().Scale = new Vector3( 6, 6, 36 );
		var body = arm.GetComponent<Rigidbody>();
		body.MassOverride = mass;
		body.Gravity = true;
		var mount = new GameObject( false, "Wire Servo" );
		mount.Parent = arm;
		var servo = mount.AddComponent<SWServo>();
		servo.LockAtTarget = true;
		servo.Attach( support, SWServo.Frame( pivot, Vector3.Forward ) );
		mount.Enabled = true;
		Tick( 4 );
		SWSendLevel( servo, "A: Angle", 90 );
		Tick( 10 );
		float mid = servo.Measured;
		if ( mass == 10 ) light = mid;
		Tick( 60 );
		Log.Info( "SWire Servo lift " + mass + " kg mid " + mid + " final " + servo.Measured + " lock " + servo.Locked );
		t.Check( mid > 5 && mid < 90 && MathF.Abs( mid - light ) < 2, "same lift profile " + mass );
		t.Check( servo.Locked && MathF.Abs( servo.Measured - 90 ) <= 0.25f, "lift horizontal " + mass );
		body.MassOverride = mass * 2;
		Tick( 25 );
		t.Check( servo.Locked && MathF.Abs( servo.Measured - 90 ) <= 0.25f, "hold changed load " + mass );
		SWSendLevel( servo, "A: Angle", 0 );
		Tick( 70 );
		t.Check( servo.Locked && MathF.Abs( SWMath.Wrap( servo.Measured, 360 ) ) <= 0.25f, "lower changed load " + mass );
		arm.Destroy();
		support.Destroy();
		Tick( 2 );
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
			CheckServoMotor( t, scene );
			CheckServoLift( t, scene );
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
			t.Check( SWTipText.Target( disc ) == sensor && SWCatalog.ToolFor( disc ) == "SWPlaceServo", "legacy rotor resolves its servo" );
			disc.Destroy();
			Tick( 3 );
			t.Check( reference.IsValid() && !sensor.IsValid(), "rotor deletion preserves base" );
			reference.Destroy();

			// Measure steady signed speeds with enough travel to reach the cap.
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
				driver.MaxSpeed = 90;
				driver.Friction = 0;
				driver.Attach( wall, SWServo.Frame( Vector3.Up * 404, Vector3.Up ) );
				point.Enabled = true;
				Tick( 3 );
				SWSendLevel( driver, "C: SpeedMod", modifier );
				SWSendLevel( driver, "A: Angle", 90 );
				Tick( 12 );
				float speed = mass.AngularVelocity.z;
				if ( modifier == 0 ) normal = speed;
				Log.Info( "SWire Servo load " + modifier + " spin " + speed );
				t.Check( MathF.Abs( normal - MathF.PI/2 ) < 0.02f && MathF.Abs( speed/normal - (1 + modifier/100) ) < 0.06f, "servo speed scaling " + modifier );
				if ( modifier == -150 )
				{
					float travel = 0, last = 0;
					for ( int j=0; j<340; j++ )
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
				GameObject block = null;
				if ( i == 2 ) block = RamProp( pivot + Vector3.Up * 5 + Vector3.Left * 13 + Vector3.Backward * 13, false );
				var signal = root.AddComponent<SWValue>();
				signal.Value = 90;
				SWCable.Connect( signal, "Out", servo, "A: Angle" );
				float travel = 0, peak = 0, last = 0;
				for ( int j=0; j<80; j++ )
				{
					if ( j == 25 && block.IsValid() )
					{
						Log.Info( "SWire Servo blocked at " + servo.Measured );
						t.Check( servo.Moving && servo.Measured > 1 && servo.Measured < 45 && !servo.Locked,
							"contact stalls the servo until the obstruction is removed" );
						block.Destroy();
					}
					Tick( 1 );
					travel += SWMath.Wrap( servo.Measured - last, 360 );
					peak = MathF.Max( peak, travel );
					last = servo.Measured;
				}
				Log.Info( "SWire Servo " + i + " target " + servo.Target + " measured " + servo.Measured + " travel " + travel +
					" overshoot " + MathF.Max( 0, peak-90 ) + " spin " + body.AngularVelocity.z );
				t.Check( MathF.Abs( travel - 90 ) <= 2 && peak <= 92 && MathF.Abs( body.AngularVelocity.z ) < 0.1f &&
					!servo.Moving && servo.Locked == servo.LockAtTarget, "lever quarter turn and stop " + i );
				var motor = servo.GetComponent<HingeJoint>();
				t.Check( servo.Locked ? motor.Motor == HingeJoint.MotorMode.Disabled :
					motor.TargetVelocity == 0 && motor.MaxTorque == 200, "arrival leaves only lock or friction " + i );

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
