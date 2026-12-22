void CheckThruster( SWChecks t )
{
	CheckPlacementUnweld( t );
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var tool = new GameObject().AddComponent<SWPlaceThruster>();
			var wall = new GameObject();
			wall.WorldTransform = new Transform( new Vector3( 100, 50, 80 ), Rotation.FromYaw( 27 ) );
			wall.AddComponent<BoxCollider>().Scale = new Vector3( 8, 120, 120 );
			wall.AddComponent<Rigidbody>().MotionEnabled = false;
			var local = new Vector3( 4, 17, -8 );
			var point = wall.WorldTransform.PointToWorld( local );
			var normal = wall.WorldRotation.Forward;
			var tx = SWPlacement.ThrustPose( point, normal, 0 );
			tool.Preview( wall, tx );
			var ghost = scene.GetAllComponents<ModelRenderer>().First();
			t.Check( ghost.WorldRotation.Up.Dot( normal ) < -0.999f, "bell faces out in preview" );
			var d = tool.Build( wall, tx, true, true, tool.Settings() ).GetComponent<SWThruster>();
			var joint = d.GetComponentInChildren<FixedJoint>();
			t.Check( joint.Body == wall && joint.LocalFrame1.Position.Length < 0.001f && (joint.LocalFrame2.Position-local).Length < 0.001f, "joint frames at hit" );
			t.Check( (d.WorldPosition-point).Length < 0.001f && d.WorldRotation.Forward.z < -0.999f, "flush wall mount points down" );
			var a = new GameObject().AddComponent<SWValue>();
			SWCable.Connect( a, "Out", d, "A" );
			void Tick() { for ( int i=0; i<5; i++ ) scene.GameTick( 0.02 ); }
			Tick();
			t.Check( !d.Body.PhysicsBody.Shapes.First().EnableSolidCollisions, "welded collision" );
			var fx = d.GetComponentInChildren<ParticleEffect>();
			t.Check( fx.IsValid() && (fx.WorldPosition-point).Dot( normal ) > 32f && (fx.WorldPosition-point).Length < 34f, "small thruster outlet" );
			var box = d.GetComponent<BoxCollider>();
			d.Body.MotionEnabled = false;
			foreach ( var n in new Vector3[] { Vector3.Up, Vector3.Down, normal, new Vector3( 3, 0, 4 ).Normal } )
			{
				foreach ( int angle in new int[] { 0, 45 } )
				{
					var pose = SWPlacement.ThrustPose( point, n, angle );
					var x = n.z == 1 ? Vector3.Forward : n.z == -1 ? -Vector3.Forward : n.Cross( Vector3.Up ).Cross( n ).Normal * -1;
					var y = n.Cross( x );
					if ( angle == 45 ) x = (x+y).Normal;
					tool.Preview( wall, pose );
					var mesh = ghost.GameObject.Parent;
					t.Check( (mesh.WorldPosition-point).Length < 0.001f && mesh.WorldRotation.Forward.Dot(x)>0.999f &&
						mesh.WorldRotation.Left.Dot(n.Cross(x))>0.999f && mesh.WorldRotation.Up.Dot(n)>0.999f, "preview axes "+n+" "+angle );
					var spawn = tool.Build( wall, pose, false, true, tool.Settings() );
					t.Check( (spawn.WorldPosition-point).Length < 0.001f && spawn.WorldRotation.Forward.Dot(x)>0.999f &&
						spawn.WorldRotation.Left.Dot(n.Cross(x))>0.999f && spawn.WorldRotation.Up.Dot(n)>0.999f, "spawn axes "+n+" "+angle );
					spawn.Destroy();
				}
			}
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var ids = new HashSet<int>();
			foreach ( SWPlacement pickerTool in new SWPlacement[] { tool, new GameObject().AddComponent<SWPlaceVthruster>() } )
			{
				pickerTool.Housing = 54;
				var host = panel.AddChild<Sandbox.UI.Panel>();
				pickerTool.BuildSettingsSheet( host );
				var picker = host.Descendants.OfType<SWModelPicker>().First();
				var presets = host.Descendants.OfType<SWThrustPreset>().ToList();
				presets.First( x => x.Text == "Submarine" ).Choose();
				t.Check( pickerTool.Settings().Contains("Bubbles"), "submarine button" );
				presets.First( x => x.Text == "Standard" ).Choose();
				var tabs = picker.Descendants.OfType<SWModelTile>().Where( x => x.HasClass("tab") ).ToList();
				t.Check( string.Join(",",tabs.Select(x=>x.Descendants.OfType<Sandbox.UI.Label>().First().Text))=="Models,Suggested,Devices", "thruster tabs" );
				t.Check( picker.Descendants.OfType<SWModelTile>().Any( x => x.HasClass("selected") && x.ModelId==336 ), "fallback selection" );
				if ( pickerTool is SWPlaceVthruster ) t.Check( picker.Descendants.OfType<SWModelTile>().Any(x=>x.ModelId==303), "speed sensor in main list" );
				ids.Clear();
				foreach ( var tab in tabs )
				{
					tab.Choose();
					foreach ( var tile in picker.Descendants.OfType<SWModelTile>() )
						if ( tile.HasClass("tile") ) ids.Add( tile.ModelId );
				}
				t.Check( ids.Count == 40 && !ids.Contains(54), "40 housings" );
			}
			tool.ThrustPreset( "Submarine" );
			t.Check( !tool.AboveWater && tool.Underwater && tool.UnderwaterEffect == SWUnderwaterEffect.Bubbles, "submarine" );
			tool.ThrustPreset( "Fine control" );
			t.Check( tool.AboveWater && tool.Force == 150 && tool.Exhaust == SWThrustEffect.Plasma, "fine control" );
			tool.ThrustPreset( "Standard" );
			t.Check( tool.Force == 1500 && tool.ModelId == 336 && tool.UnderwaterEffect == SWUnderwaterEffect.Same, "standard" );
			t.Check( tool.Build( d.GameObject, tx, false, false, "{\"Force\":1,\"Housing\":54}" ) == null && d.Force == 1500, "atomic scalar validation" );
			Tick();
			t.Check( scene.Trace.Ray( point+normal*60, point ).Run().GameObject == d.GameObject, "welded tool trace" );
			// Cross the housing sideways above the plate with a third solid prop.
			var prop = new GameObject();
			var start = point + normal*16 - Vector3.Up*24;
			prop.WorldPosition = start;
			prop.AddComponent<BoxCollider>().Scale = Vector3.One*4;
			var slider = prop.AddComponent<Rigidbody>();
			slider.Gravity = false;
			slider.Velocity = Vector3.Up*250;
			Tick();
			Tick();
			t.Check( prop.WorldPosition.z > point.z+14 && slider.Velocity.z>200, "third prop crosses welded housing" );
			prop.Destroy();
			var more = new GameObject().AddComponent<SWValue>();
			more.Value = 2;
			SWCable.Connect( more, "Out", d, "Mul" );
			SWCable.Connect( more, "Out", d, "Power" );
			Tick();
			t.Check( d.AppliedForce == 150000, "A before Mul, scaled by Power" );
			SWCable.Unlink( d, "Power" );
			SWCable.Unlink( d, "A" );
			Tick();
			t.Check( d.AppliedForce == 150000, "Mul fallback and default Power" );
			SWCable.Unlink( d, "Mul" );
			SWCable.Connect( a, "Out", d, "Activate" );
			SWCable.Connect( more, "Out", d, "Reverse" );
			Tick();
			t.Check( d.AppliedForce == -75000, "Activate minus Reverse" );
			SWCable.Connect( a, "Out", d, "A" );
			for ( int i=0; i<50; i++ )
				t.Check( ((SWThrustEffect)i).ToString() == ((SWUnderwaterEffect)i).ToString(), "water effect ID "+i );
			for ( int i=0; i<14; i++ )
			{
				d.ThrustSound = (SWThrustSound)i;
				Tick();
				t.Check( i == 4 ? d.LoopPath == "" : GameResource.Load<SoundEvent>(d.LoopPath) != null, "sound "+i );
			}
			d.CustomModel = "models/sbox/industrial/thrusters/thruster_large.vmdl";
			Tick();
			t.Check( MathF.Abs( box.Scale.z-58.615f )<0.01f && MathF.Abs( d.Outlet.z-55.947f )<0.01f, "custom bell" );
			d.CustomModel = "";
			foreach ( int id in ids )
			{
				tool.Housing = id;
				tool.Build( d.GameObject, Transform.Zero, true, false, tool.Settings() );
				Tick();
				t.Check( id >= 300 && d.BodyId == id && MathF.Abs(box.Center.z-box.Scale.z*0.5f)<0.001f &&
					d.Weld == joint && (joint.LocalFrame2.Position-local).Length < 0.001f, "live swap "+id );
				t.Check( (d.ForcePoint - d.WorldTransform.PointToWorld( Vector3.Up*box.Scale.z )).Length < 0.001f, "upper load "+id );
			}
			d.WorldScale = Vector3.One*1.25f;
			foreach ( int id in new int[] { 336, 413, 414, 415 } )
			{
				tool.Housing = id;
				tool.Build( d.GameObject, Transform.Zero, true, false, tool.Settings() );
				float height = id == 336 ? 32.8884f : id == 413 ? 35.9482f : id == 414 ? 55.9469f : 8.0777f;
				for ( int i=0; i<50; i++ )
				{
					d.Exhaust = (SWThrustEffect)i;
					foreach ( int sign in new int[] { 1, -1 } )
					{
						a.Value = sign;
						Tick();
						var expected = d.WorldTransform.PointToWorld( Vector3.Up * (box.Center.z+box.Scale.z/2) );
						t.Check( (d.ForcePoint-expected).Length < 0.001f && d.AppliedForce == sign*75000, "scaled load "+id+" "+sign );
						fx = d.GetComponentInChildren<ParticleEffect>();
						if ( i == 4 ) { t.Check( !fx.IsValid(), "off" ); continue; }
						var origin = d.WorldTransform.PointToWorld( Vector3.Up*(sign>0 ? height : 0) );
						t.Check( fx.IsValid() && (fx.WorldPosition-origin).Length < 0.002f, "outlet "+id+" "+i+" "+sign );
						bool moving = false;
						foreach ( var particle in fx.Particles )
							if ( particle.Velocity.Dot(normal)*sign>0 && (particle.Position-origin).Dot(normal)*sign>0 ) moving = true;
						t.Check( moving, "particle travel "+id+" "+i+" "+sign );
					}
				}
			}
			d.UnderwaterEffect = SWUnderwaterEffect.Bubbles;
			var water = new GameObject();
			water.WorldPosition = d.WorldPosition - Vector3.Up * 10;
			var volume = water.AddComponent<BoxCollider>();
			volume.Scale = new Vector3( 100, 100, 18 );
			volume.IsTrigger = true;
			water.AddComponent<WaterVolume>();
			Tick();
			t.Check( d.ActiveEffect == SWThrustEffect.Bubbles && d.Running, "partly submerged" );
			d.Underwater = false;
			Tick();
			t.Check( !d.Running && d.AppliedForce == 0 && !d.GetComponentInChildren<ParticleEffect>().IsValid(), "water cutoff" );
			water.Destroy();
			Tick();
			t.Check( d.Running && d.ActiveEffect == d.Exhaust, "dry restart" );
			var loose = tool.Build( wall, tx, false, true, tool.Settings() ).GetComponent<SWThruster>();
			loose.Housing = 54;
			loose.RefreshBody();
			tool.Copy( loose );
			t.Check( loose.BodyId == 54 && tool.ModelId == 336, "legacy chip copy" );
			fx = d.GetComponentInChildren<ParticleEffect>();
			tool.Housing = 54;
			t.Check( tool.ModelId == 336, "retired chip tool preference" );
			wall.Destroy();
			Tick();
			t.Check( !d.IsValid() && !fx.IsValid(), "support cleanup" );
			t.Check( loose.IsValid() && loose.Body.PhysicsBody.Shapes.First().EnableSolidCollisions, "loose survives support" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckVectorMount( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var tool = new GameObject().AddComponent<SWPlaceVthruster>();
			var wall = new GameObject();
			wall.WorldTransform = new Transform( new Vector3( 100, -90, 130 ), Rotation.FromYaw( -35 ) );
			wall.AddComponent<BoxCollider>().Scale = new Vector3( 8, 160, 160 );
			var rb = wall.AddComponent<Rigidbody>();
			rb.MotionEnabled = false;
			var local = new Vector3( 4, 17, -8 );
			var point = wall.WorldTransform.PointToWorld( local );
			var tx = SWPlacement.ThrustPose( point, wall.WorldRotation.Forward, 0 );
			var stage = new SWVectorMount { Target = wall, Frame = wall, Body = rb, Contact = wall.WorldTransform.ToLocal( tx ) };
			var pose = stage.Rotate( 29, true );
			wall.WorldTransform = new Transform( point+Vector3.Up*80, Rotation.From( 20, -45, 70 ) );
			var moved = wall.WorldTransform.ToWorld( pose );
			var axis = wall.WorldRotation * (Vector3.Down + Vector3.Left).Normal;
			t.Check( stage.Valid() && (moved.Position-wall.WorldTransform.PointToWorld(local)).Length < 0.001f &&
				moved.Forward.Dot(axis)>0.999f && moved.Rotation.Up.Dot(wall.WorldRotation.Forward)>0.999f, "snapped local frame moves with support" );
			var d = tool.Build( wall, moved, true, true, tool.Settings() ).GetComponent<SWVectorThruster>();
			void Tick() { for ( int i=0; i<5; i++ ) scene.GameTick( 0.02 ); }
			Tick();
			t.Check( d.Weld.Body == wall && !d.Body.PhysicsBody.Shapes.First().EnableSolidCollisions, "vector weld" );
			d.Body.MotionEnabled = false;
			d.GetComponent<BoxCollider>().Center += new Vector3( 1, -2, 0 );
			d.X = 1;
			d.Mul = 1;
			Tick();
			float height = d.GetComponent<BoxCollider>().Scale.z;
			var expected = d.WorldTransform.PointToWorld( new Vector3( 1, -2, height ) );
			t.Check( d.Running && (d.ForcePoint-expected).Length < 0.001f, "offset mass center "+d.Body.MassCenter+" point "+d.ForcePoint );
			var fx = d.GetComponentInChildren<ParticleEffect>();
			var outlet = fx.WorldPosition;
			d.Mul = -10;
			Tick();
			t.Check( d.AppliedForce == -500000 && d.ExhaustAxis.Dot(axis)>0.999f && (fx.WorldPosition-outlet).Length < 0.001f, "fixed vector exhaust under reverse cap" );
			d.X = 0;
			d.Z = 1;
			Tick();
			t.Check( d.ExhaustAxis.Dot(d.WorldRotation.Up)>0.999f && (fx.WorldPosition-outlet).Length < 0.001f, "steering" );
			t.Check( tool.Build(d.GameObject,tx,true,false,"{\"AngleInputs\":true,\"Force\":0}") == null &&
				tool.Build(d.GameObject,tx,true,false,"{\"AngleInputs\":true,\"UnderwaterEffect\":\"Unknown\"}") == null && !d.AngleInputs, "invalid mode edits rejected atomically" );
			d.X = 1;
			d.Y = 2;
			d.Z = 3;
			foreach ( var mode in new SWThrustSpace[] { SWThrustSpace.Local, SWThrustSpace.World, SWThrustSpace.LocalXYWorldZ } )
			{
				d.Axes = mode;
				foreach ( bool magnitude in new bool[] { false, true } )
				{
					d.UseMagnitude = magnitude;
					foreach ( int multiplier in new int[] { 2, -2, 0 } )
					{
						d.Mul = multiplier;
						Tick();
						var dir = mode == SWThrustSpace.World ? new Vector3(1,2,3) : d.WorldRotation.Forward + d.WorldRotation.Left*2 + d.WorldRotation.Up*3;
						if ( mode == SWThrustSpace.LocalXYWorldZ ) dir.z = 3;
						float load = 75000*(magnitude ? dir.Length : multiplier);
						t.Check( MathF.Abs(d.AppliedForce-load)<1 && (load == 0 ? !d.Running :
							d.ExhaustAxis.Dot(dir.Normal)>0.999f && (d.GetComponentInChildren<ParticleEffect>().WorldPosition-outlet).Length < 0.001f),
							"tilted "+mode+" magnitude "+magnitude+" mul "+multiplier );
					}
				}
			}
			d.X = d.Y = 0;
			d.Z = 1;
			d.UseMagnitude = false;
			d.Axes = SWThrustSpace.Local;
			var target = new GameObject();
			target.WorldPosition = d.WorldPosition+Vector3.Up*100;
			target.AddComponent<BoxCollider>();
			var other = target.AddComponent<Rigidbody>();
			other.Gravity = false;
			var marker = new GameObject().AddComponent<SWMarker>();
			marker.Support = target;
			SWCable.Connect( marker, "Entity", d, "Entity" );
			d.Force = 5;
			d.Mul = 1;
			Tick();
			t.Check( d.Wired("Entity") && other.Velocity.Dot(d.ExhaustAxis)<0 && (d.ForcePoint-expected).Length<0.001f, "single redirected load" );
			marker.Support = null;
			Tick();
			t.Check( !d.Running && d.AppliedForce == 0, "missing Entity target" );
			wall.Destroy();
			Tick();
			t.Check( !stage.Valid() && !d.IsValid() && other.IsValid(), "vector support loss" );
			tool.Force = 5;
			tool.Axes = SWThrustSpace.World;
			tool.Exhaust = SWThrustEffect.Off;
			Vector3 referenceVelocity = Vector3.Zero, referenceSpin = Vector3.Zero;
			for ( int i=0; i<2; i++ )
			{
				var plate = new GameObject();
				plate.WorldPosition = point - Vector3.Up*4;
				plate.AddComponent<BoxCollider>().Scale = new Vector3( 50, 50, 8 );
				var support = plate.AddComponent<Rigidbody>();
				support.Gravity = false;
				support.MassOverride = 15;
				var jet = tool.Build( plate, new Transform(point, Rotation.Identity), true, true, tool.Settings() ).GetComponent<SWVectorThruster>();
				jet.Body.Gravity = false;
				Tick();
				if ( i == 0 ) { jet.X = 1; jet.Mul = 1; }
				for ( int j=0; j<5; j++ )
				{
					if ( i == 1 ) jet.Body.ApplyForceAt( jet.WorldPosition+jet.WorldRotation.Up*jet.GetComponent<BoxCollider>().Scale.z, -Vector3.Forward*250 );
					scene.GameTick( 0.02 );
				}
				if ( i == 0 ) { referenceVelocity = support.Velocity; referenceSpin = support.AngularVelocity; }
				else t.Check( support.Velocity.x < 0 && support.AngularVelocity.Length > 0.001f &&
					(support.Velocity-referenceVelocity).Length < 0.02f && (support.AngularVelocity-referenceSpin).Length < 0.01f, "welded upper reference" );
				jet.Weld.GameObject.Destroy();
				Tick();
				t.Check( !jet.Welded && jet.Body.PhysicsBody.Shapes.First().EnableSolidCollisions, "unweld restores contacts" );
				plate.Destroy();
				jet.GameObject.Destroy();
				Tick();
			}
			foreach ( int id in new int[] { 336, 413, 414, 415 } )
			{
				tool.Housing = id;
				float speed = 0, spin = 0;
				for ( int i=0; i<3; i++ )
				{
					var jet = tool.Build( new GameObject(), new Transform(point,Rotation.Identity), false, true, tool.Settings() ).GetComponent<SWVectorThruster>();
					jet.Body.Gravity = false;
					Tick();
					float h = jet.GetComponent<BoxCollider>().Scale.z;
					if ( i == 0 ) { jet.X = 1; jet.Mul = 1; }
					for ( int j=0; j<4; j++ )
					{
						if ( i != 0 ) jet.Body.ApplyForceAt( jet.WorldPosition+jet.WorldRotation.Up*(i==1 ? h : 0), -Vector3.Forward*250 );
						scene.GameTick( 0.02 );
					}
					if ( i == 0 ) { speed = jet.Body.Velocity.x; spin = jet.Body.AngularVelocity.y; }
					else t.Check( MathF.Abs( jet.Body.Velocity.x-speed ) < 0.01f && speed<0 &&
						(i==1 ? MathF.Abs( jet.Body.AngularVelocity.y-spin )<0.01f : jet.Body.AngularVelocity.y*spin<0), "reference torque "+id+" "+i );
					jet.GameObject.Destroy();
					Tick();
				}
			}
		}
	}
	finally { scene.Destroy(); }
}

void CheckThrustRestore( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			void Tick() { for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 ); }
			foreach ( SWPlacement tool in new SWPlacement[] { new GameObject().AddComponent<SWPlaceThruster>(), new GameObject().AddComponent<SWPlaceVthruster>() } )
			{
				var root = new GameObject();
				var wall = new GameObject();
				wall.Parent = root;
				wall.WorldPosition = new Vector3( 30, -85, 100 );
				wall.AddComponent<BoxCollider>().Scale = new Vector3( 8, 100, 100 );
				wall.AddComponent<Rigidbody>().MotionEnabled = false;
				// An old build with the former wall orientation and clearance.
				var pose = SWPlacement.Placement( wall.WorldPosition+Vector3.Forward*4, Vector3.Forward, Vector3.Left, 45 );
				var obj = tool.Build( wall, pose, true, true, tool.Settings() );
				obj.Parent = root;
				var jet = obj.GetComponent<SWThrust>();
				jet.Housing = 54;
				jet.UnderwaterEffect = SWUnderwaterEffect.Bubbles;
				jet.Force = 2;
				var source = root.AddComponent<SWValue>();
				string pin = jet is SWThruster ? "A" : "Mul";
				SWCable.Connect( source, "Out", jet, pin );
				if ( jet is SWVectorThruster vector )
				{
					vector.AngleInputs = true;
					SWCable.Connect( source, "Out", jet, "Pitch" );
				}
				Tick();
				var duplicate = root.Clone();
				duplicate.WorldPosition += Vector3.Up*200;
				Tick();
				var copy = duplicate.GetComponentInChildren<SWThrust>();
				t.Check( copy.IsValid() && copy.Welded && copy.Weld.Body == copy.Support && copy.Support != wall &&
					copy.Wired(pin) && copy.UnderwaterEffect == SWUnderwaterEffect.Bubbles && copy.BodyId == 54, "clone retains independent weld, chip and settings "+pin );
				copy.GameObject.Destroy();
				Tick();
				t.Check( jet.Running && wall.IsValid() && duplicate.GetComponentInChildren<Rigidbody>().IsValid(), "remove only copied jet" );
				duplicate.Destroy();
				obj.BreakFromPrefab();
				// Recreate the old root-owned mount before serializing.
				var legacy = obj.AddComponent<FixedJoint>( false );
				legacy.Attachment = Joint.AttachmentMode.LocalFrames;
				legacy.LocalFrame1 = jet.Weld.LocalFrame1;
				legacy.LocalFrame2 = jet.Weld.LocalFrame2;
				legacy.AngularFrequency = 0f;
				legacy.LinearFrequency = 0f;
				legacy.Body = wall;
				legacy.EnableCollision = false;
				jet.Weld.GameObject.Destroy();
				legacy.Enabled = true;
				var old = Json.ParseToJsonObject( root.Serialize().ToJsonString() );
				foreach ( var child in old["Children"].AsArray() )
				{
					foreach ( var entry in child.AsObject()["Components"].AsArray() )
					{
						var data = entry.AsObject();
						foreach ( var key in new string[] { "Weld", "WeldBody", "Welded", "AboveWater", "Underwater", "UnderwaterEffect", "ModePorts", "AngleInputs" } )
							data.Remove( key );
					}
				}
				root.Destroy();
				Tick();
				var restored = new GameObject();
				restored.Deserialize( old );
				Tick();
				var loaded = restored.GetComponentInChildren<SWThrust>();
				t.Check( !loaded.GetComponent<FixedJoint>().IsValid() && loaded.Weld.IsValid() &&
					loaded.Weld.GameObject.Parent == loaded.GameObject, "legacy weld moved off device " + pin );
				t.Check( loaded.Welded && loaded.Weld.Body == loaded.Support && loaded.BodyId == 54 && loaded.Wired(pin) &&
					loaded.Running && loaded.AboveWater && loaded.Underwater && loaded.UnderwaterEffect == SWUnderwaterEffect.Same, "legacy settings and wires "+pin );
				t.Check( (loaded.WorldPosition-pose.Position).Length < 0.03f && loaded.WorldRotation.Forward.Dot(pose.Forward)>0.999f, "saved pose "+pin );
				if ( loaded is SWVectorThruster v ) t.Check( v.AngleInputs && v.Wired("Pitch"), "restore legacy pitch layout" );
				loaded.Support.Destroy();
				Tick();
				t.Check( !loaded.IsValid(), "restored support cleanup "+pin );
				restored.Destroy();
			}
		}
	}
	finally { scene.Destroy(); }
}

// Sandbox Weld reload destroys the joint's GameObject, not just its component.
void CheckPlacementUnweld( SWChecks t )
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
			var aim = player.EyeTransform;
			var plate = new GameObject();
			plate.WorldPosition = aim.Position + aim.Forward * 100f;
			plate.AddComponent<BoxCollider>().Scale = new Vector3( 8, 160, 160 );
			plate.AddComponent<Rigidbody>().MotionEnabled = false;
			var tool = gun.GetMode<SWPlaceThruster>();
			var settings = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			tool.BuildSettingsSheet( settings );
			var labels = settings.Descendants.OfType<Sandbox.UI.Label>().ToList();
			var world = labels.FirstOrDefault( x => x.Text == "Allow Weld to World" );
			t.Check( labels.Any( x => x.Text == "Weld" ) && world != null, "Wiremod weld labels" );
			if ( world != null )
			{
				var row = world.Parent as UISheetRow;
				tool.Attach = false;
				row.Tick();
				t.Check( row.HasClass( "disabled" ), "world weld disabled when loose" );
				tool.Attach = true;
				row.Tick();
				t.Check( !row.HasClass( "disabled" ) && tool.MountToWorld, "world weld preference retained" );
			}
			var pose = SWPlacement.ThrustPose( plate.WorldPosition - aim.Forward * 4f + Vector3.Left * 40f, -aim.Forward, 0 );
			var jet = tool.Build( plate, pose, true, true, tool.Settings() ).GetComponent<SWThruster>();
			var gateTool = gun.GetMode<SWPlaceGate>();
			var gatePose = pose;
			gatePose.Position -= Vector3.Left * 80f;
			var gate = gateTool.Build( plate, gatePose, true, true, gateTool.Settings() ).GetComponent<SWGate>();
			var gateWeld = gate.GetComponentInChildren<FixedJoint>();
			t.Check( gateWeld.IsValid() && gateWeld.Body == plate, "gate shares the same prop" );
			var value = new GameObject().AddComponent<SWValue>();
			var gateCable = SWCable.Connect( value, "Out", gate, "A" );
			var cable = SWCable.Connect( value, "Out", jet, "A" );
			scene.GameTick( 0.02 );
			t.Check( jet.Welded && jet.Weld.IsValid() && jet.Weld.GameObject.Parent == jet.GameObject, "thruster starts welded on a separate host" );
			var gateBody = gate.GetComponent<Rigidbody>();
			t.Check( !gateBody.PhysicsBody.Shapes.First().EnableSolidCollisions, "prop-mounted gate ignores other bodies" );
			gun.SetToolMode( "weld" );
			SWPress( gun.GetMode<WeldTool>(), "reload" );
			for ( int i=0; i<4; i++ ) scene.GameTick( 0.02 );
			t.Check( gate.IsValid() && !gateWeld.IsValid() && gateCable.IsValid() && SWCable.At( gate, "A" ) == gateCable, "Weld reload detaches gate with wire" );
			t.Check( gateBody.IsValid() && gateBody.PhysicsBody.Shapes.First().EnableSolidCollisions, "reload restores gate contacts" );
			t.Check( plate.IsValid() && jet.IsValid() && !jet.Welded && !jet.Weld.IsValid(), "Weld reload on prop detaches thruster" );
			t.Check( jet.IsValid() && jet.Body.PhysicsBody.Shapes.First().EnableSolidCollisions, "reload restores contacts" );
			value.Out.Emit( value, 1f );
			scene.GameTick( 0.02 );
			t.Check( jet.IsValid() && cable.IsValid() && SWCable.At( jet, "A" ) == cable && jet.EffectiveInput == 1f, "reload preserves live thruster wire" );
			plate.Destroy();
			scene.GameTick( 0.02 );
			t.Check( jet.IsValid() && gate.IsValid() && gateCable.IsValid(), "detached devices and wires outlive support" );
		}
	}
	finally { scene.Destroy(); }
}
