void CheckTraceLinks( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var ranger = new GameObject().AddComponent<SWRanger>();
			var marker = new GameObject().AddComponent<SWMarker>();
			var rx = new GameObject().AddComponent<SWLaserReceiver>();
			var target = new GameObject();
			t.Check( ranger.Distance == 1500f && ranger.ZeroOnMiss, "ranger defaults" );
			t.Check( ranger.Pins().Inputs.Any( p => p.Name == "SelectValue" ) && ranger.Pins().Inputs.Any( p => p.Name == "Length" ), "ranger controls" );
			t.Check( ranger.Pins().Outputs.Any( p => p.Name == "RangerData" && p.Kind == SWLink.Ranger ), "ranger trace" );
			t.Check( new GameObject().AddComponent<SWTurret>().Pins().Outputs.Any( p => p.Name == "Bullet" && p.Kind == SWLink.Ranger ), "turret trace" );
			ranger.OutputPosition = ranger.OutputNormal = ranger.OutputMotion = ranger.OutputAngle = ranger.OutputValue = true;
			t.Check( SWPorts.Find( ranger, "Pos X", true )?.Port == ranger.X && SWPorts.Find( ranger, "HitNormal", true )?.Slot == 1, "ranger position and normal" );
			t.Check( SWPorts.Find( ranger, "Vel", true )?.Slot == 2 && SWPorts.Find( ranger, "Ang", true )?.Slot == 3, "ranger velocity and angle" );
			var detail = new GameObject();
			var paint = detail.AddComponent<ModelRenderer>();
			paint.Tint = new Color( 0.25f, 0.5f, 1f, 0.75f );
			detail.WorldPosition = Vector3.Up * 100f;
			detail.AddComponent<BoxCollider>().Scale = Vector3.One * 8f;
			var constant = detail.AddComponent<SWValue>();
			constant.Value = 42f;
			t.Check( SWPorts.Find( ranger, "Col RGB", true ) == null, "ranger optional channels off" );
			scene.GameTick( 0.04 );
			ranger.OutputMotion = true;
			ranger.OutputColour = true;
			ranger.OutputSteamId = ranger.OutputUniqueId = ranger.OutputIds = true;
			t.Check( SWPorts.Find( ranger, "SteamID", true )?.Kind == SWLink.Text, "ranger player ID type" );
			scene.GameTick( 0.04 );
			t.Near( SWPorts.Find( ranger, "Col G", true ).Port.Value, 127.5f, "ranger tint green" );
			t.Near( SWPorts.Find( ranger, "Col A", true ).Port.Value, 191.25f, "ranger tint alpha" );
			t.Near( ranger.PositionAt( 4 ).z, 255f, "ranger RGB blue" );
			t.Near( SWPorts.Find( ranger, "EntID", true ).Port.Value, SWDevice.EntityNumber( detail ), "ranger identity" );
			t.Check( SWTextChannel.Read( ranger, 5 ) == "" && SWPorts.Find( ranger, "Vel Z", true ) != null && SWPorts.Find( ranger, "Ang Pitch", true ) != null, "ranger optional channels" );
			t.Near( ranger.ValueOut.Value, 42f, "ranger selected numeric value" );
			ranger.SelectValue = 2;
			scene.GameTick( 0.04 );
			t.Near( ranger.ValueCount.Value, 0f, "ranger invalid selection clears size" );
			detail.Destroy();
			scene.GameTick( 0.04 );
			t.Near( SWPorts.Find( ranger, "Col R", true ).Port.Value, 255f, "ranger miss colour" );
			t.Near( SWPorts.Find( ranger, "EntID", true ).Port.Value, 0f, "ranger miss ID" );
			SWCable.Connect( rx, "RangerData", marker, "Ranger" );
			rx.Point( Vector3.Up, Vector3.Down, target, 1f );
			t.Check( marker.Marked == target, "receiver trace entity" );
			rx.Calculate( 0.3f );
			t.Check( marker.Marked == null, "receiver expiry" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckNavigation( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var trigger = new GameObject().AddComponent<SWTrigger>();
			t.Check( trigger.LocalOffset == Vector3.Zero, "trigger centred on chip" );
			var marker = new GameObject().AddComponent<SWMarkerList>();
			t.Check( SWPorts.Find( marker, "Add Entity", false ) != null && SWPorts.Find( marker, "Remove Entity", false ) != null, "advanced marker controls" );
			var gps = new GameObject().AddComponent<SWGps>();
			gps.Store();
			gps.WorldPosition = Vector3.Up;
			gps.Store();
			gps.Next();
			gps.WorldPosition = Vector3.Down;
			gps.Store();
			t.Check( gps.PositionAt( 1 ) == Vector3.Up, "GPS append advances current cursor" );
			t.Check( SWPorts.Find( gps, "Recall X", true ) != null && SWPorts.Find( gps, "Current Memory", true ) != null, "GPS memory outputs" );
			var gyro = new GameObject().AddComponent<SWGyroscope>();
			gyro.WorldRotation = Rotation.FromYaw( -30f );
			t.Near( gyro.Calculate(0f).y, 330f, "gyroscope unsigned default" );
			gyro.Signed = true;
			t.Near( gyro.Calculate(0f).y, -30f, "gyroscope signed" );
			var speed = GameObject.Clone( "swire/sensors/speed.prefab" ).GetComponent<SWSpeedometer>();
			speed.Body.Velocity = new Vector3( 30, -40, 0 );
			speed.Angular = speed.LocalAxes = true;
			speed.Body.AngularVelocity = new Vector3( 0, 0, MathF.PI );
			var v = speed.Calculate(0f);
			t.Near( v.x, 40f, "speedometer lateral" );
			t.Near( v.y, 30f, "speedometer forward" );
			t.Near( speed.KPH.Value, 3.429f, "Wiremod speed scale" );
			var yaw = SWPorts.Find( speed, "AngVel_Y", true );
			t.Check( yaw != null && MathF.Abs( yaw.Port.Value - 180f ) < 0.1f, "degrees per second alongside linear velocity" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckFriendInputs( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var friends = new GameObject().AddComponent<SWFriends>();
			friends.Names = "Ada, Bob, ada, ,";
			friends.Evaluate( 0.1f );
			var total = SWPorts.Find( friends, "AmountTotal", true );
			t.Check( total != null && total.Port.Value == 2, "friends list unique configured names" );
			t.Check( friends.Entities != null && friends.Entities.Count == 0, "offline names separate from connected friends" );
			var list = new GameObject().AddComponent<SWMarkerList>();
			t.Check( SWCable.Connect( list, "Entities", friends, "Any" ).IsValid(), "any player list" );
			t.Check( SWCable.Connect( list, "Entities", friends, "All" ).IsValid(), "all player list" );
			var checkedPin = SWPorts.Find( friends, "Checked", true );
			t.Check( checkedPin != null && checkedPin.Port.Value == 0f, "empty list is no check" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckOriginalControls( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var relay = new GameObject().AddComponent<SWRelay>();
			t.Check( relay.Poles == 1 && relay.Throws == 2 && relay.Toggle && SWPorts.Find( relay, "2A", false ) != null, "one pole two throws" );
			var relaySignal = new GameObject().AddComponent<SWValue>();
			var cable = SWCable.Connect( relaySignal, "Out", relay, "1A" );
			t.Check( cable.IsValid() && SWCable.At( relay, "1A" ) == cable, "relay lookup" );
			t.Check( SWCable.Unlink( relay, "1A" ) && !relay.Wired( "1A" ), "relay disconnect" );
			var input = new GameObject().AddComponent<SWAdvancedInput>();
			t.Near( input.Evaluate(.1f), 5f, "advanced input initial" );
			input.Direction = 1f;
			t.Near( input.Evaluate(1f), 6f, "advanced input rate" );
			t.Near( input.Evaluate(10f), 10f, "advanced input upper bound" );
			var button = new GameObject().AddComponent<SWDynamicButton>();
			button.OutputEntity = true;
			t.Check( button.OnColor == Color.Green && button.OffColor == Color.Red && SWPorts.Find(button,"Entity",true) != null && SWPorts.Find(button,"EntID",true) != null, "dynamic button colours and user" );
			var entry = new GameObject().AddComponent<SWTextEntry>();
			t.Check( entry.DisableUse && SWPorts.Find( entry, "Block Input", false ) != null && SWPorts.Find( entry, "Entered", true ) != null, "entry prompt defaults" );
			entry.Publish("Hello",true);
			entry.Evaluate(0.9f);
			t.Check( entry.Text == "Hello", "entry holds text" );
			entry.Evaluate(0.2f);
			t.Check( entry.Text == "", "entry clears text after one second" );
			var keyboard = new GameObject().AddComponent<SWKeyboard>();
			keyboard.Publish( "hi", false );
			keyboard.Evaluate(.02f);
			var memory = SWPorts.Find( keyboard, "Memory", true );
			t.Check( memory != null && memory.Port.Value == 105f && SWPorts.Find(keyboard,"OutputChar",true) != null, "keyboard ASCII and character outputs" );
			var signal = new GameObject().AddComponent<SWValue>();
			signal.Value = 1f;
			SWCable.Connect(signal, "Out", keyboard, "Kick");
			SWCable.Connect(signal, "Out", keyboard, "Reset Output String");
			scene.GameTick(.05);
			t.Check( keyboard.Blocked && keyboard.Text == "", "kick locks and reset clears" );
			t.Check( new GameObject().AddComponent<SWUser>().Range == 200f, "user range" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckOriginalStorage( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var radio = new GameObject().AddComponent<SWRadio>();
			t.Check( radio.Channel == 1 && !radio.Secure && radio.Signals == 4, "radio defaults" );
			var other = new GameObject().AddComponent<SWRadio>();
			t.Check( SWPorts.Find( radio, "1", false ) != null && SWPorts.Find( radio, "4", true ) != null && SWPorts.Find( radio, "5", true ) == null, "radio numbered lines" );
			SWSendLevel( radio, "2", 7 );
			scene.GameTick( 0.04 );
			t.Near( SWPorts.Find( other, "2", true ).Port.Value, 7f, "radio delivery to new listener" );
			t.Near( SWPorts.Find( radio, "2", true ).Port.Value, 0f, "radio no self echo" );
			t.Near( radio.Read( 1f ), 7f, "radio wirelink reads the shared line" );
			t.Check( other.WriteCell( 3f, 19f ) && !other.WriteCell( 4f, 2f ) && !other.WriteCell( -1f, 5f ), "radio write boundaries" );
			var tuned = new GameObject().AddComponent<SWRadio>();
			tuned.Channel = 12;
			scene.GameTick( 0.04 );
			radio.Channel = 12;
			scene.GameTick( 0.04 );
			t.Near( tuned.Read( 3f ), 19f, "retuning copies lines to the new channel" );
			tuned.WriteCell( 3f, 41f );
			t.Near( other.Read( 3f ), 19f, "retuning leaves old channel independent" );
			other.Enabled = false;
			other.Enabled = true;
			t.Near( other.Read( 3f ), 0f, "empty radio channel drops state" );
			var ray = new GameObject().AddComponent<SWTransfer>();
			t.Check( ray.Distance == 25000f && !ray.DefaultZero && SWPorts.Find(ray,"H",true) != null && SWPorts.Find(ray,"H",false) != null, "data transferer defaults and line names" );
			var data = new GameObject().AddComponent<SWDataPort>();
			t.Check( SWPorts.Find(data,"Port7",false) != null, "addressed port input names" );
			var meter = new GameObject().AddComponent<SWDataRate>();
			t.Check( SWPorts.Find(meter,"Interval",false) != null && SWPorts.Find(meter,"Smooth",false) != null && SWPorts.Find(meter,"Output",true) != null, "meter controls" );
			var dupe = new GameObject().AddComponent<SWDupeDrive>();
			t.Check( dupe.WriteCell(0f,17f) && dupe.Read(0f) == 17f, "dupe drive zero address" );
			var rom = new GameObject().AddComponent<SWRom>();
			t.Check( rom.WriteCell(0f,21f) && rom.Read(0f) == 21f, "ROM permits programming" );
			var control = new GameObject().AddComponent<SWValue>();
			control.Value = 0f;
			SWCable.Connect(control,"Out",rom,"AllowWrite");
			scene.GameTick(.05);
			t.Check( !rom.WriteCell(0f,30f) && rom.Read(0f) == 21f, "ROM write protection" );
			control.Value = 1f;
			SWCable.Connect(control,"Out",rom,"Clear");
			scene.GameTick(.05);
			t.Check( rom.Read(0f) == 0f && rom.Size.Value == 0f, "ROM clear" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckOriginalPhysics( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var grab = new GameObject().AddComponent<SWGrabber>();
			var nail = new GameObject().AddComponent<SWFastener>();
			t.Check( grab.SuspendGravity && grab.Reach == 100f && nail.Reach == 100f && SWPorts.Find(grab,"Grabbed Entity",true) != null, "grabber and nailer defaults" );
			var force = new GameObject().AddComponent<SWForcer>();
			t.Near( force.Length, 100f, "forcer reach" );
			var weight = GameObject.Clone("swire/physics/weight.prefab").GetComponent<SWWeight>();
			SWSendLevel( weight, "Weight", 23f );
			weight.Evaluate(.02f);
			SWSendLevel( weight, "Weight", 0f );
			t.Near( weight.Evaluate(.02f), 23f, "weight ignores nonpositive values" );
			t.Check( SWPorts.Find( weight, "Weight", true ) != null && SWPorts.Find( weight, "Weight", false ) != null, "weight ports" );
			var wheel = new GameObject().AddComponent<SWWheel>();
			t.Check( SWPorts.Find(wheel,"A: Go",false) != null && SWPorts.Find(wheel,"B: Break",false) != null && SWPorts.Find(wheel,"C: SpeedMod",false) != null, "wheel controls" );
			var spawner = new GameObject().AddComponent<SWSpawner>();
			t.Check( !spawner.SpawnEffect && SWPorts.Find(spawner,"Props",true) != null, "spawn outputs" );
			var tp = new GameObject().AddComponent<SWTeleporter>();
			t.Check( SWPorts.Find(tp,"TargetAngle",false) != null && SWPorts.Find(tp,"TargetPos",false) != null, "teleport targets" );
			var balloon = new GameObject().AddComponent<SWBalloon>();
			t.Check( balloon.Length == 64f && balloon.Force == 500f, "balloon defaults" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckCameraPorts( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var seat = new GameObject().AddComponent<BaseChair>();
			seat.WorldPosition = Vector3.Up * 24f;
			var vehicles = new GameObject().AddComponent<SWMarkerList>();
			vehicles.Items.Add( seat.GameObject );
			var exit = new GameObject().AddComponent<SWExit>();
			var offset = new GameObject().AddComponent<SWVector>();
			offset.Offset = Vector3.Up * 30f;
			var exitWire = SWCable.Connect(vehicles, "Entities", exit, "Entities");
			SWCable.Connect(offset,"Vector",exit,"Local Position");
			var eyes = new GameObject().AddComponent<SWEyePod>();
			SWCable.Connect(vehicles,"Entities",eyes,"Vehicles");
			var camera = new GameObject().AddComponent<SWCameraControl>();
			Ownable.Set( camera.GameObject, Connection.Local );
			camera.Activated = 1f;
			camera.PosX = 250f;
			var dir = new GameObject().AddComponent<SWVector>();
			dir.Offset = Vector3.Left;
			SWCable.Connect( dir,"Vector",camera,"Direction" );
			var distance = new GameObject().AddComponent<SWValue>();
			distance.Value = 100f;
			SWCable.Connect( distance,"Out",camera,"Distance" );
			for ( int i=0; i<10; i++ ) scene.GameTick(.02);
			t.Check( exitWire.IsValid() && exit.Reading == 1f && seat.ExitPoints[0].WorldPosition.z == 54f, "exit point seat list and local offset" );
			t.Check( eyes.Chair == seat, "eye pod vehicle list" );
			t.Check( SWPorts.Find(camera,"CamDir",true) != null && camera.PositionAt(2).Dot(Vector3.Left)>0.99f, "camera direction" );
			t.Near( camera.PositionAt(1).y, 0f, "unparented fixed camera ignores distance" );
			t.Check( SWPorts.Find(camera,"Trace",true) != null && SWPorts.Find(camera,"CamAng",true) != null, "camera trace outputs" );
			camera.Activated = 0f;
			camera.Calculate(.02f);
			t.Check( camera.PositionAt(1) == Vector3.Zero, "inactive camera clears position" );
			t.Near(new GameObject().AddComponent<SWRenderCamera>().FieldOfView,80f,"RT camera FOV");
		}
	}
	finally { scene.Destroy(); }
}

void CheckOriginalEffects( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var pixel = new GameObject().AddComponent<SWPixel>();
			if ( SWPorts.Find(pixel,"RGB",false) != null ) SWSendLevel(pixel,"RGB",123010f);
			t.Check( pixel.Red == 34 && pixel.Green == 58 && pixel.Blue == 82, "pixel decimal RGB plus gray" );
			var bulb = new GameObject().AddComponent<SWPlaceLight>();
			var lamp = new GameObject().AddComponent<SWPlaceLamp>();
			t.Check( !bulb.StartOn && bulb.Brightness == 2f && bulb.Distance == 256f && lamp.StartOn && lamp.Brightness == 4f, "light and lamp settings" );
			var hud = new GameObject().AddComponent<SWHudIndicator>();
			t.Check( !hud.ShowOwner && hud.High == 1f && hud.Style == SWGaugeStyle.Number && hud.AllowGuests, "HUD indicator defaults" );
			var indicator = new GameObject().AddComponent<SWIndicator>();
			t.Check( indicator.Low == Color.Red && indicator.High == Color.Green, "indicator endpoints" );
			t.Check( new GameObject().AddComponent<SWColorer>().Length == 2000f && new GameObject().AddComponent<SWMaterial>().Length == 2048f && new GameObject().AddComponent<SWPainter>().Length == 2048f, "surface tool ranges" );
			t.Near( new GameObject().AddComponent<SWEffects>().Delay, .07f, "FX emitter period" );
			t.Near( new GameObject().AddComponent<SWIgniter>().Range,2048f,"igniter range" );
			t.Near( new GameObject().AddComponent<SWDetonator>().Damage,1f,"detonator damage" );
			var explosive = new GameObject().AddComponent<SWExplosive>();
			t.Check( explosive.Delay == 0f && explosive.ReloadTimeSeconds == 0f, "explosive defaults" );
			var health = SWPorts.Find(explosive,"Health",true);
			var target = explosive.GetComponent<Component.IDamageable>();
			t.Check( health != null && target != null, "explosive accepts damage" );
			if ( health != null && target != null )
			{
				explosive.Evaluate(.02f);
				t.Near(health.Port.Value,100f,"initial explosive health");
				target.OnDamage(new DamageInfo(12f,pixel.GameObject,pixel.GameObject));
				explosive.Evaluate(.02f);
				t.Near(health.Port.Value,88f,"physical damage decreases charge health");
				SWSendLevel(explosive,"ResetHealth",1f);
				t.Near(health.Port.Value,100f,"wired health reset");
			}
		}
	}
	finally { scene.Destroy(); }
}

void CheckOriginalSound( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceSound>();
			t.Check( tool.SelectedSound == "swire/tones/square.sound" && tool.RelativeInputs, "square preset and normalized levels" );
			var sound = new GameObject().AddComponent<SWSound>();
			var memory = SWPorts.Find(sound,"Memory",true);
			var level = SWPorts.Find(sound,"Level",false);
			t.Check( memory != null && level != null, "sound controls" );
			if ( memory != null && level != null )
			{
				var reader = new GameObject().AddComponent<SWReadPort>();
				t.Check( SWCable.Connect(sound,"Memory",reader,"Memory").IsValid(), "sound wirelink" );
				var names = "square saw triangle sine".Split(' ');
				var signal = new GameObject().AddComponent<SWValue>();
				SWCable.Connect(signal,"Out",sound,"Sample");
				for ( int i=0; i<4; i++ )
				{
					signal.Value = i+1;
					scene.GameTick(0.06);
					t.Check( sound.EventPath == "swire/tones/"+names[i]+".sound" && GameResource.Load<SoundEvent>(sound.EventPath) != null, "built-in sample "+i );
				}
				var props = new GameObject().AddComponent<SWDupeDrive>();
				t.Check( SWCable.Connect(sound,"Properties",props,"Data").IsValid(),"sample properties array" );
				scene.GameTick(0.05);
				t.Check( SWPorts.Find(sound,"Duration",true).Port.Value > 0f, "tone duration" );
			}
		}
	}
	finally { scene.Destroy(); }
}

void CheckOptical( SWChecks t )
{
	CheckDiskHead( t );
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var head = new GameObject().AddComponent<SWDiskHead>();
			t.Check( head.Range == 64f && SWPorts.Find(head,"LocalSector",true) != null && SWPorts.Find(head,"Stack",true) != null, "optical head range and coordinates" );
			var plug = new GameObject().AddComponent<SWPlug>();
			var socket = new GameObject().AddComponent<SWSocketDevice>();
			t.Check( plug.JoinDistance == 5f && socket.BreakForce == 5000f, "plug and socket defaults" );
			var src = new GameObject().AddComponent<SWDupeDrive>();
			src.WriteCell(1f, 35f);
			var dst = new GameObject().AddComponent<SWDupeDrive>();
			socket.ArrayInput = plug.ArrayInput = true;
			SWCable.Connect(src,"Array",plug,"In");
			SWCable.Connect(socket,"Out",dst,"Data");
			for ( int i=0; i<10; i++ ) scene.GameTick(.02);
			t.Near( dst.Read(1f), 35f, "socket receives array" );
			plug.WorldPosition = Vector3.Up * 80f;
			for ( int i=0; i<10; i++ ) scene.GameTick(.02);
			t.Near( dst.Read(1f), 0f, "unplug clears array" );
		}
	}
	finally { scene.Destroy(); }
}

// Wiremod 7d8a345, cd_ray.RightClick and gmod_wire_cd_lock. See Docs/OpticalDiskLock.md.
void CheckDiskLock( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceCdLock>();
			var floor = new GameObject();
			floor.Tags.Add("world");
			tool.Housing = 38;
			tool.Caption = "Reader";
			t.Check( tool.Attach && tool.ModelId == 444 && SWModel.Name(tool.ModelId) == "Disk spindle", "dedicated lock model" );
			var tx = new Transform( Vector3.Left*200, Rotation.From(90,35,0) );
			var mount = tool.Build( floor, tx, true, false, tool.Settings() );
			var model = mount.GetComponentInChildren<ModelRenderer>();
			t.Check( model.IsValid() && !model.Model.IsError && (model.WorldPosition-tx.Position-tx.Up*0.466389f).Length < .001f, "lock surface offset" );
			t.Check( mount.GetComponent<Rigidbody>().MotionEnabled && mount.GetComponentInChildren<FixedJoint>().Body == floor && mount.GetComponent<SWDiskLock>().Caption == "Reader", "lock world mount and label" );
			tool.Preview( floor, tx );
			var preview = scene.GetAllComponents<ModelRenderer>().FirstOrDefault(x => x != model && x.Model == model.Model);
			t.Check( preview.IsValid() && (preview.WorldPosition-model.WorldPosition).Length < .001f && preview.WorldRotation.Up.Dot(tx.Up) > .999f, "lock ghost alignment" );
			foreach ( float r in new float[] { 0, 8, 13 } )
			{
				var start = mount.WorldPosition + tx.Forward*r - tx.Up*3;
				t.Check( (scene.Trace.FromTo(start,start+tx.Up*12).Run().GameObject == mount) == (r == 0), "spindle trace "+r );
			}
			var dock = GameObject.Clone(tool.AssetPath).GetComponent<SWDiskLock>();
			dock.GetComponent<Rigidbody>().MotionEnabled = false;
			var disk = GameObject.Clone("swire/memory/cd_disk.prefab").GetComponent<SWDisk>();
			var body = disk.GetComponent<Rigidbody>();
			body.Gravity = false;
			disk.WorldPosition = Vector3.Up*10;
			dock.Evaluate(.24f);
			t.Check( !disk.Dock.IsValid(), "initial wait" );
			disk.WorldPosition = Vector3.Up*16.1f;
			dock.Evaluate(.01f);
			t.Check( !disk.Dock.IsValid(), "outside upper boundary" );
			disk.WorldPosition = Vector3.Up*16;
			body.Velocity = Vector3.Down*25;
			dock.Evaluate(.02f);
			t.Check( disk.Dock == dock && !dock.Marked.IsValid(), "moving disk reserved on boundary after empty scan" );
			var gate = new GameObject().AddComponent<SWGate>();
			var probe = new GameObject().AddComponent<SWEntityProbe>();
			t.Check( SWCable.Connect(dock,"Locked",gate,"A").IsValid() && SWCable.Connect(dock,"Out",gate,"B").IsValid() &&
				SWCable.Connect(dock,"DiskEntity",probe,"Entity").IsValid(), "lock downstream cables" );
			for ( int i=0; i<4; i++ ) scene.GameTick(.02);
			probe.Calculate(.02f);
			t.Check( gate.A == 1 && gate.B == 1 && probe.Valid.Value == 1 && SWDevice.Resolve(probe.Marker) == disk.GameObject, "lock downstream signals" );
			t.Check( (disk.WorldPosition-dock.WorldPosition).Length < .05f && disk.Dock == dock, "lock follows pivot" );
			t.Check( !disk.GameObject.Serialize().ToJsonString().Contains("FixedJoint") &&
				!dock.GameObject.Serialize().ToJsonString().Contains("SWDiskJointCleanup"), "capture excluded from duplication" );
			t.Check( SWTipText.Body(dock).Contains("Locked"), "seated world tip" );
			SWSendLevel( dock, "Disable", .99f );
			t.Near( dock.Evaluate(.02f), 1, "fractional disable" );
			SWSendLevel( dock, "Disable", 1 );
			for ( int i=0; i<3; i++ ) scene.GameTick(.02);
			probe.Calculate(.02f);
			t.Check( gate.A == 0 && gate.B == 0 && probe.Valid.Value == 0 && !dock.Marked.IsValid() && !disk.Dock.IsValid() &&
				!body.Joints.Any(), "release clears both receivers and pair collision override" );
			dock.Evaluate(3);
			t.Check( !disk.Dock.IsValid() && SWTipText.Body(dock).Contains("Disabled"), "held disable" );
			SWSendLevel( dock, "Disable", 0 );
			disk.WorldRotation = Rotation.FromYaw(90);
			disk.WorldPosition = Vector3.Left*(disk.Shape.Bounds.Maxs.x+15.99f);
			dock.Evaluate(.02f);
			for ( int i=0; i<3; i++ ) scene.GameTick(.02);
			t.Near( dock.Out.Value, 1, "rotated OBB enters with spindle outside sphere" );
			var joint = disk.GetComponentInChildren<FixedJoint>();
			t.Check( joint.IsValid() && joint.Body == dock.GameObject && joint.BreakForce == 5000 && !joint.EnableCollision, "lock joint settings" );
			if ( joint.IsValid() ) joint.Break();
			t.Near( dock.Evaluate(.02f), 0, "broken joint" );
			t.Check( !disk.Dock.IsValid() && !dock.Marked.IsValid(), "break clears references" );
			dock.Evaluate(1.99f);
			t.Check( !disk.Dock.IsValid(), "full break delay" );
			dock.Evaluate(.011f);
			for ( int i=0; i<3; i++ ) scene.GameTick(.02);
			t.Near( dock.Out.Value, 1, "reacquire after break" );
			Ownable.Set( disk.GameObject, Connection.Local );
			t.Near( dock.Evaluate(.02f), 0, "permission lost" );
			t.Near( dock.Evaluate(3), 0, "foreign disk blocked" );
			t.Check( !disk.Dock.IsValid() && !body.Joints.Any(), "permission cleanup" );
		}
	}
	finally { scene.Destroy(); }
	CheckDiskLockCandidates(t);
}

void CheckDiskLockCandidates( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var dock = GameObject.Clone("swire/memory/cd_lock.prefab").GetComponent<SWDiskLock>();
			var other = GameObject.Clone("swire/memory/cd_lock.prefab").GetComponent<SWDiskLock>();
			dock.GetComponent<Rigidbody>().MotionEnabled = false;
			other.WorldPosition = Vector3.Down*10;
			other.GetComponent<Rigidbody>().MotionEnabled = false;
			var far = GameObject.Clone("swire/memory/cd_disk.prefab").GetComponent<SWDisk>();
			var near = GameObject.Clone("swire/memory/cd_disk.prefab").GetComponent<SWDisk>();
			far.WorldPosition = Vector3.Up*15;
			near.WorldPosition = Vector3.Up*9;
			var body = near.GetComponent<Rigidbody>();
			body.MotionEnabled = false;
			far.GetComponent<Rigidbody>().Gravity = false;
			body.Gravity = false;
			void TickLock() { for ( int i=0; i<3; i++ ) scene.GameTick(.02); }
			var weld = SWPlacement.CreatePlacementWeld(other.GameObject,far.GameObject,Transform.Zero,Joint.GetBodyLocalFrame(far.GameObject,other.WorldTransform));
			TickLock();
			dock.Evaluate(.25f);
			t.Check( !far.Dock.IsValid() && !near.Dock.IsValid(), "frozen and reverse welded candidates" );
			weld.GameObject.DestroyImmediate();
			body.MotionEnabled = true;
			var block = new GameObject();
			block.WorldPosition = new Vector3(12,0,2);
			block.AddComponent<BoxCollider>().Scale = Vector3.One*3;
			body.Velocity = Vector3.Forward*10;
			dock.Evaluate(.02f);
			t.Check( !near.Dock.IsValid() && !far.Dock.IsValid(), "obstructed seat" );
			t.Check( near.WorldPosition == Vector3.Up*9 && body.Velocity == Vector3.Forward*10 && !body.Joints.Any(), "failed seat preserves state" );
			block.DestroyImmediate();
			var anchor = dock.GetComponent<Rigidbody>();
			anchor.Enabled = false;
			dock.Evaluate(.02f);
			t.Check( !near.Dock.IsValid() && !far.Dock.IsValid(), "missing lock body cannot attach" );
			anchor.Enabled = true;
			body.Velocity = Vector3.Zero;
			near.WorldRotation = Rotation.FromYaw(45);
			var before = near.WorldTransform;
			dock.Evaluate(.02f);
			// A joint with both ends on one body cannot create a native constraint.
			var pending = near.GetComponentInChildren<FixedJoint>();
			t.Check( pending.IsValid() && !dock.Marked.IsValid(), "reserve before native joint startup" );
			if ( pending.IsValid() ) pending.Body = near.GameObject;
			TickLock();
			t.Check( !near.Dock.IsValid() && !body.Joints.Any() && dock.Out.Value == 0 &&
				(near.WorldPosition-before.Position).Length < .01f && near.WorldRotation.Forward.Dot(before.Forward) > .999f, "native joint failure rolls back pose" );
			dock.Evaluate(2.01f);
			TickLock();
			t.Near( dock.Out.Value, 1, "capture after failed attempts" );
			t.Check( dock.Marked == near.GameObject && !far.Dock.IsValid(), "nearest eligible disk wins" );
			other.Evaluate(.25f);
			t.Check( near.Dock == dock && !other.Marked.IsValid(), "second lock cannot take held disk" );
			t.Check( body.Joints.Count() == 1, "single capture joint" );
			SWSendLevel(dock,"Disable",1);
			t.Near( dock.Evaluate(.02f), 0, "release" );
			SWSendLevel(dock,"Disable",0);
			dock.Evaluate(1.99f);
			t.Check( !near.Dock.IsValid() && !far.Dock.IsValid(), "full release delay" );
			dock.Evaluate(.011f);
			TickLock();
			t.Near( dock.Out.Value, 1, "reacquire after release" );
			near.GameObject.DestroyImmediate();
			t.Near( dock.Evaluate(.02f), 0, "disk deleted first" );
			t.Check( !dock.Marked.IsValid() && !anchor.Joints.Any(), "disk deletion removes joint" );
			dock.Evaluate(2.01f);
			TickLock();
			t.Near( dock.Out.Value, 1, "capture remaining disk" );
			dock.Enabled = false;
			t.Check( !far.Dock.IsValid() && !far.GetComponent<Rigidbody>().Joints.Any(), "shutdown cleanup" );
			dock.Enabled = true;
			dock.Evaluate(2.01f);
			TickLock();
			t.Near( dock.Out.Value, 1, "capture on restart" );
			dock.GameObject.DestroyImmediate();
			t.Check( !far.Dock.IsValid() && !far.GetComponent<Rigidbody>().Joints.Any(), "lock deleted first" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckLiveOptions( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var lamp = new GameObject().AddComponent<SWLamp>();
			var texture = new GameObject().AddComponent<SWText>();
			texture.Literal = "textures/lightcookies/lightcookies_01.vtex";
			t.Check( SWCable.Connect(texture,"String",lamp,"Texture").IsValid(), "lamp texture wire" );
			var camera = new GameObject().AddComponent<SWCameraControl>();
			t.Check( SWPorts.Find(camera,"FLIR",false) != null, "infrared switch" );
			var keyboard = new GameObject().AddComponent<SWKeyboard>();
			var buffer = new GameObject().AddComponent<SWDupeDrive>();
			t.Check( SWCable.Connect(keyboard,"ActiveKeys",buffer,"Data").IsValid(), "keyboard active keys" );
			for ( int i=0; i<5; i++ ) scene.GameTick(.02);
			var spot = lamp.GetComponentInChildren<SpotLight>(true);
			t.Check( spot.IsValid() && spot.Cookie != null && spot.Cookie.Width == 512, "lamp projects stock cookie" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckMenuCategories( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var tab = panel.AddChild<SWTab>();
			var menu = tab.Descendants.OfType<SWComponentTree>().First();
			var roots = menu.Tree.Roots.ToList();
			t.Check( string.Join( "|", roots.Select( x => x.Title ) ) == "Chips, Gates|Visuals|Detection|Input, Output|Vehicle Control|Physics|Other|Memory|Advanced|Tools", "Wiremod root order" );
			var locations = new List<string>();
			var entries = new List<SWToolNode>();
			foreach ( var root in roots )
			{
				bool seenLeaf = false;
				foreach ( var child in root.Children )
				{
					if ( child.Tool != null ) { seenLeaf = true; entries.Add( child ); continue; }
					t.Check( !seenLeaf && child.Parent == root, "folders before tools in " + root.Title );
					entries.AddRange( child.Children );
				}
			}
			t.Check( entries.Count == 118 && menu.Primary.Count == 115 && roots.Sum( x => x.Count ) == entries.Count, "all tools plus three aliases" );
			t.Check( entries.Count( x => x.Title == "Gate" ) == 1 && !entries.Any( x => x.Title == "Quadratic" || x.Title == "NOT" || x.Title == "AND" || x.Title == "If" ), "single Gate entry" );
			t.Check( menu.Primary["SWPlaceValues"].Title == "Constant Value" && !menu.Primary.ContainsKey( "SWPlaceValue" )
				&& !menu.Primary.ContainsKey( "SWPlaceSwitch" ), "consolidated input menu" );
			foreach ( var item in entries )
			{
				t.Check( menu.Primary[item.Tool].Title == item.Title, "same tool for every location of " + item.Title );
				if ( item.Title == "Turret" || item.Title == "Camera Controller" || item.Title == "Keyboard" || item.Title == "Weight" )
				{
					var parent = item.Parent;
					string path = parent.Parent == null ? parent.Title : parent.Parent.Title + "/" + parent.Title;
					locations.Add( path + "/" + item.Tool );
				}
			}
			t.Check( locations.Contains( "Other/SWPlaceTurret" ) && !locations.Contains( "Physics/SWPlaceTurret" ), "turret in Other" );
			t.Check( locations.Contains( "Visuals/SWPlaceCam" ) && locations.Contains( "Vehicle Control/SWPlaceCam" ), "camera controller in both groups" );
			t.Check( locations.Contains( "Vehicle Control/SWPlaceKeyboard" ) && locations.Contains( "Input, Output/Keyboard Interaction/SWPlaceKeyboard" ), "keyboard in both groups" );
			t.Check( locations.Contains( "Detection/SWPlaceWeight" ) && locations.Contains( "Physics/SWPlaceWeight" ), "weight in both groups" );
			t.Check( locations.Count == 7, "one entry per menu location" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckWater( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var water = new GameObject();
			var box = water.AddComponent<BoxCollider>();
			box.IsTrigger = true;
			box.Scale = Vector3.One * 100f;
			var volume = water.AddComponent<WaterVolume>();
			var sensor = new GameObject().AddComponent<SWWater>();
			t.Near( sensor.Evaluate( 0.01f ), 1f, "inside Sandbox water volume" );
			t.Near( SWPorts.Find( sensor, "Depth", true ).Port.Value, 50f, "sensor water depth" );
			sensor.WorldPosition = Vector3.Up * 100f;
			t.Near( sensor.Evaluate( 0.05f ), 1f, "sensor retains sample between polls" );
			t.Near( sensor.Evaluate( 0.08f ), 0f, "sensor detects leaving water at next poll" );
			sensor.WorldPosition = Vector3.Zero;
			volume.Enabled = false;
			t.Near( sensor.Evaluate( 0.13f ), 0f, "disabled water is dry" );
			volume.Enabled = true;
			var control = new GameObject().AddComponent<SWBuoyancy>();
			var body = RamProp( Vector3.Zero, true );
			var dry = RamProp( Vector3.Up * 90f, true );
			control.ToggleLink( body );
			control.ToggleLink( dry );
			t.Near( control.Percent, 1f, "buoyancy is a ratio" );
			t.Near( control.Evaluate( 0.02f ), 1f, "use only the submerged linked body" );
			SWSendLevel( control, "Percent", 20f );
			t.Near( control.Percent, 10f, "positive buoyancy clamp" );
			SWSendLevel( control, "Percent", -20f );
			t.Near( control.Percent, -10f, "negative buoyancy clamp" );
			control.ToggleLink( body );
			t.Near( control.Evaluate( 0.02f ), 0f, "unlinked body released" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckLocalUtilities( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var toggle = new GameObject().AddComponent<SWSwitch>();
			var clock = new GameObject().AddComponent<SWClock>();
			var latch = new GameObject().AddComponent<SWLatch>();
			var timer = new GameObject().AddComponent<SWTimer>();
			var delay = new GameObject().AddComponent<SWDelay>();
			var spark = new GameObject().AddComponent<SWSpark>();
			var server = new GameObject().AddComponent<SWServer>();
			clock.Wave = SWWave.Pulse;
			clock.Seconds = 0.1f;
			t.Near( clock.Evaluate( 0.05f ), 0f, "clock low between pulses" );
			t.Near( clock.Evaluate( 0.05f ), 1f, "clock pulse on wrap" );
			SWSendLevel( toggle, "Toggle", 1f );
			t.Near( toggle.Evaluate( 0.02f ), 1f, "toggle on" );
			SWCable.Connect( toggle, "Out", spark, "Lit" );
			scene.GameTick( 0.06 );
			t.Near( spark.Out.Value, 1f, "held switch keeps spark lit" );
			SWCable.Unlink( spark, "Lit" );
			t.Near( spark.Evaluate( 0.02f ), 0f, "spark releases on disconnect" );
			t.Near( server.Players.Value, Connection.All.Count, "server info count" );
			t.Near( server.MaxPlayers.Value, Networking.MaxPlayers, "server info limit" );
			var screen = new GameObject().AddComponent<SWScreen>();
			var line = SWCable.Connect( server, "Out", screen, "A" );
			server.Operation = SWServerOp.NumPlayers;
			t.Near( server.Evaluate(0), Connection.All.Count, "player gate" );
			server.Operation = SWServerOp.MaxPlayers;
			t.Near( server.Evaluate(0), Networking.MaxPlayers, "player limit gate" );
			server.Operation = SWServerOp.Uptime;
			t.Near( server.Evaluate(0), Time.Now, "uptime gate" );
			t.Check( line.IsValid() && SWCable.At( screen, "A" ) == line, "numeric report retains cable" );
			server.Operation = SWServerOp.Hostname;
			var sign = new GameObject().AddComponent<SWTextScreen>();
			t.Check( SWCable.At( screen, "A" ) == null && SWCable.Connect( server, "Out", sign, "Source" ).IsValid(), "hostname replaces numeric output" );
			scene.GameTick(0.04);
			t.Check( sign.Source == server && sign.Source.Text == SWText.Clip( Networking.ServerName, 256 ), "live hostname" );
			server.Operation = SWServerOp.Combined;
			t.Check( sign.Source == null && SWCable.At( screen, "A" ) == null, "removed cables stay removed" );
			latch.Data = 12f;
			latch.Clk( 1f );
			latch.Data = 8f;
			t.Near( latch.Evaluate( 0.02f ), 12f, "stored sample" );
			timer.Run = 1f;
			timer.Evaluate( 0.2f );
			timer.Run = 0f;
			t.Near( timer.Evaluate( 0.1f ), 0.2f, "pause time" );
			delay.DelaySeconds = 0.1f;
			delay.HoldSeconds = 0.1f;
			delay.Clk();
			t.Near( delay.Evaluate( 0.1f ), 0f, "delay waits" );
			t.Near( delay.Evaluate( 0.1f ), 1f, "delay activates" );
			t.Near( delay.Evaluate( 0.1f ), 0f, "delay expires" );
		}
	}
	finally { scene.Destroy(); }
}
