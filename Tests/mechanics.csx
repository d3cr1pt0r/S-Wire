void CheckMotorRotation( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var motor = GameObject.Clone( "swire/mechanics/motor.prefab" ).GetComponent<SWMotor>();
			motor.GetComponent<Rigidbody>().MotionEnabled = false;
			motor.WorldRotation = Rotation.LookAt( Vector3.Up, Vector3.Left );
			var prop = new GameObject();
			prop.WorldPosition = Vector3.Left * 30f;
			prop.AddComponent<BoxCollider>().Scale = new Vector3( 16f, 4f, 16f );
			var body = prop.AddComponent<Rigidbody>();
			body.Gravity = false;
			body.MassOverride = 1f;
			var marker = new GameObject().AddComponent<SWMarker>();
			marker.Support = prop;
			var drive = new GameObject().AddComponent<SWLever>();
			drive.Minimum = -1f;
			drive.Touch( 1f, 0.5f, true );
			SWCable.Connect( marker, "Entity", motor, "Target" );
			SWCable.Connect( drive, "Out", motor, "Mul" );
			for ( int i = 0; i < 30; i++ ) scene.GameTick( 0.02 );
			t.Near( motor.Mul, 1f, "wired motor drive" );
			t.Check( motor.Link.IsValid(), "wired motor hinge" );
			float spin = body.AngularVelocity.Dot( Vector3.Left );
			t.Check( MathF.Abs( spin ) > 0.1f, "motor spins around mounting normal " + body.AngularVelocity );
			drive.Touch( 0f, 0.5f, true );
			for ( int i = 0; i < 70; i++ ) scene.GameTick( 0.02 );
			t.Check( spin * body.AngularVelocity.Dot( Vector3.Left ) < 0f, "reverse motor spin " + body.AngularVelocity );
		}
	}
	finally { scene.Destroy(); }
}


void CheckMechanics( SWChecks t )
{
	CheckMotorRotation( t );
	CheckHydraulics( t );
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var damage = new GameObject().AddComponent<SWDamage>();
			var watched = new GameObject().AddComponent<SWMarkerList>();
			var first = new GameObject().AddComponent<Prop>();
			var second = new GameObject().AddComponent<Prop>();
			first.Health = second.Health = 100f;
			watched.Items.Add( first.GameObject );
			watched.Items.Add( second.GameObject );
			SWCable.Connect( watched, "Entities", damage, "Entities" );
			damage.Evaluate( 0.02f );
			first.Health = 91f;
			second.Health = 96f;
			t.Near( damage.Evaluate( 0.02f ), 13f, "damage on two marked props" );
			t.Check( damage.Entities.Count == 2 && damage.Marked == second.GameObject, "damage victims" );
			var hit = new Component.IDamageable.DamageEvent();
			hit.Victim = first.GameObject;
			hit.Instigator = second.GameObject;
			hit.AcceptedDamage = 8f;
			hit.DamageInfo = new DamageInfo( 8f, second.GameObject, null );
			first.Health = 83f;
			scene.RunEvent<Component.IDamageable.IEvents>( x => x.OnDamaged( hit ) );
			t.Near( damage.Evaluate( 0.02f ), 8f, "event and prop health loss counted once" );
			t.Check( damage.EntityAt( 1 ) == second.GameObject, "damage event attacker" );
			damage.Reset();
			t.Check( damage.Entities.Count == 0 && damage.Evaluate( 0.02f ) == 0f, "damage reset" );
			first.GameObject.Destroy();
			second.GameObject.Destroy();
			var prop = new GameObject();
			prop.AddComponent<BoxCollider>();
			var body = prop.AddComponent<Rigidbody>();
			body.Gravity = false;
			prop.WorldPosition = Vector3.Up * 40f;
			var marker = new GameObject().AddComponent<SWMarker>();
			marker.Support = prop;
			var list = new GameObject().AddComponent<SWMarkerList>();
			SWCable.Connect( marker, "Entity", list, "Entity" );
			list.Add();
			list.Add();
			t.Check( list.Items.Count == 1 && list.Marked == prop, "marker list de-duplicates" );
			var gate = new GameObject().AddComponent<SWEntityProbe>();
			SWCable.Connect( list, "Entity", gate, "Entity" );
			t.Near( gate.Calculate( 0.02f ).z, 40f, "entity probe by marker" );
			var finder = new GameObject().AddComponent<SWFinder>();
			finder.Props = true;
			finder.ScanInterval = 0.15f;
			finder.Shape = SWFindShape.Cone;
			finder.Calculate( 0.2f );
			t.Check( finder.Marked == prop, "find in cone" );
			finder.Ignore = marker;
			finder.Calculate( 0.2f );
			t.Check( finder.Marked == null, "finder ignore" );
			var weight = GameObject.Clone( "swire/physics/weight.prefab" ).GetComponent<SWWeight>();
			weight.WorldPosition = Vector3.Left * 300f;
			body.MassOverride = 7f;
			SWCable.Connect( marker, "Entity", weight, "Entity" );
			weight.Mass = 33f;
			weight.Evaluate( 0.02f );
			t.Near( body.MassOverride, 33f, "weight from entity" );
			weight.Enabled = false;
			t.Near( body.MassOverride, 7f, "release previous mass" );
			weight.Enabled = true;
			weight.Evaluate( 0.02f );
			body.MassOverride = 11f;
			weight.Evaluate( 0.02f );
			weight.Enabled = false;
			t.Near( body.MassOverride, 11f, "leave outside mass change alone" );
			var freezer = GameObject.Clone( "swire/physics/freezer.prefab" ).GetComponent<SWFreezer>();
			freezer.WorldPosition = Vector3.Left * 350f;
			SWCable.Connect( marker, "Entity", freezer, "Entity" );
			freezer.Freeze( 1f );
			t.Check( !body.MotionEnabled, "freeze marked body" );
			var other = new GameObject().AddComponent<SWFreezer>();
			other.Entity = marker;
			other.Freeze( 1f );
			freezer.Freeze( 0f );
			t.Check( !body.MotionEnabled, "second freezer still holds body" );
			other.Enabled = false;
			t.Check( body.MotionEnabled, "last freezer releases body" );
			body.MotionEnabled = false;
			freezer.Freeze( 1f );
			freezer.Freeze( 0f );
			t.Check( !body.MotionEnabled, "leave previously frozen body alone" );
			body.MotionEnabled = true;
			var force = new GameObject().AddComponent<SWForcer>();
			force.Velocity = 5f;
			t.Check( force.Evaluate( 0.02f ) == 1f && body.Velocity.z == 5f, "apply axial velocity to aimed prop" );
			var clamp = GameObject.Clone( "swire/mechanics/latch_joint.prefab" ).GetComponent<SWLatchJoint>();
			clamp.GetComponent<Rigidbody>().MotionEnabled = false;
			SWCable.Connect( marker, "Entity", clamp, "Target" );
			clamp.Activate = 1f;
			t.Check( clamp.Evaluate( 0.02f ) == 1f && clamp.Link.Body == prop, "physical latch" );
			clamp.Activate = 0f;
			t.Check( clamp.Evaluate( 0.02f ) == 0f && clamp.Link == null, "physical release" );
			var otherEnd = new GameObject().AddComponent<SWMarker>();
			otherEnd.Support = RamProp( Vector3.Right*100, true );
			SWCable.Connect( marker, "Entity", clamp, "Ent1" );
			SWCable.Connect( otherEnd, "Entity", clamp, "Ent2" );
			clamp.Activate = 1f;
			t.Check( clamp.Evaluate(0.02f) == 1f && clamp.Link.GameObject == prop && clamp.Link.Body == otherEnd.Support, "external latch joins both props" );
			clamp.Enabled = false;
			t.Check( !prop.GetComponent<FixedJoint>().IsValid(), "external latch releases on disable" );
			var motor = GameObject.Clone( "swire/mechanics/motor.prefab" ).GetComponent<SWMotor>();
			motor.Target = marker;
			motor.Mul = -1f;
			motor.Evaluate( 0.02f );
			t.Check( (motor.Link as HingeJoint).Motor == HingeJoint.MotorMode.Disabled, "legacy motor uses direct torque" );
			motor.Enabled = false;
			var ram = GameObject.Clone( "swire/mechanics/hydraulic.prefab" ).GetComponent<SWHydraulic>();
			SWCable.Connect( marker, "Entity", ram, "Target" );
			ram.Evaluate( 0.02f );
			t.Check( ram.Link is SpringJoint && ram.Link.Body == prop, "old marker-driven hydraulic remains connected" );
			t.Near( ram.TargetLength.Value, 40f, "standalone hydraulic starts at separation" );
			ram.Enabled = false;
			t.Near( ram.TargetLength.Value, 0f, "hydraulic feedback clears" );
			var grabber = GameObject.Clone( "swire/mechanics/grabber.prefab" ).GetComponent<SWGrabber>();
			body.Gravity = true;
			grabber.SuspendGravity = true;
			grabber.Grab = 1f;
			grabber.Target = marker;
			t.Check( grabber.Evaluate( 0.02f ) == 1f && grabber.Marked == prop, "grab target" );
			t.Check( !body.Gravity, "suspend gravity while grabbing" );
			grabber.Enabled = false;
			t.Check( body.Gravity, "restore gravity on release" );
			body.Gravity = false;
			t.Check( grabber.Marked == null, "release held body" );
			var clutch = GameObject.Clone( "swire/mechanics/clutch.prefab" ).GetComponent<SWClutch>();
			clutch.Target = marker;
			clutch.Friction = 82f;
			clutch.Evaluate( 0.02f );
			t.Near( (clutch.Link as HingeJoint).MaxTorque, 82f, "clutch resistance" );
			clutch.Enabled = false;
			var fastener = GameObject.Clone( "swire/mechanics/nailer.prefab" ).GetComponent<SWFastener>();
			fastener.Target = marker;
			fastener.Weld(); fastener.Evaluate( 0.02f );
			t.Check( fastener.Link is FixedJoint, "fastener weld" );
			fastener.Axis(); fastener.Evaluate( 0.02f );
			t.Check( fastener.Link is HingeJoint, "fastener hinge" );
			fastener.Ballsocket(); fastener.Evaluate( 0.02f );
			t.Check( fastener.Link is BallJoint, "fastener ball" );
			fastener.Release(); fastener.Evaluate( 0.02f );
			t.Check( fastener.Link == null, "fastener release" );
			var gimbal = new GameObject().AddComponent<SWGimbal>();
			gimbal.Entity = marker;
			gimbal.On = 1f;
			gimbal.Y = 80f;
			t.Check( gimbal.Evaluate( 0.02f ) > 0f, "gimbal error" );
			var teleport = new GameObject().AddComponent<SWTeleporter>();
			teleport.Entity = marker;
			teleport.X = 64f;
			teleport.Jump();
			t.Near( teleport.Evaluate( 0.02f ), 1f, "teleport accepted" );
			t.Near( prop.WorldPosition.x, 64f, "teleport position" );
			var pairs = new GameObject().AddComponent<SWMarkerList>();
			pairs.Items.Add( prop );
			for ( int i = 1; i < 4; i++ )
			{
				var part = new GameObject();
				part.WorldPosition = prop.WorldPosition + Vector3.Up * i * 32f;
				part.AddComponent<BoxCollider>().Scale = Vector3.One * 8f;
				part.AddComponent<Rigidbody>().Gravity = false;
				pairs.Items.Add( part );
			}
			clutch.Enabled = true;
			SWCable.Connect( pairs, "Entities", clutch, "Pairs" );
			t.Near( clutch.Evaluate(0.02f), 2f, "clutch drives two prop pairs" );
			t.Check( prop.GetComponent<BallJoint>().Friction == 82f && pairs.Items[2].GetComponent<BallJoint>().Friction == 82f, "clutch friction on each pair" );
			var moved = pairs.Items[1].GetComponent<Rigidbody>();
			moved.Velocity = Vector3.Left * 20f;
			teleport.X = 320f;
			teleport.Jump();
			t.Near( teleport.Evaluate(0.5f), 1f, "assembly jump accepted" );
			t.Check( moved.WorldPosition.x == 320f && moved.WorldPosition.z == 32f && pairs.Items[2].WorldPosition.x == 64f, "connected body offsets preserved and unrelated pair left in place" );
			t.Near( moved.Velocity.y, 20f, "teleport preserves velocity" );
			clutch.Enabled = false;
			t.Check( clutch.PairCount == 0, "clutch removes its joints" );
		}
	}
	finally { scene.Destroy(); }
}
