
void CheckVehicles( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var seat = new GameObject().AddComponent<BaseChair>();
			var point = new GameObject().AddComponent<SWExit>();
			var before = seat.ExitPoints;
			point.Support = seat.GameObject;
			point.WorldPosition = Vector3.Up * 120f;
			t.Near( point.Evaluate( 0.02f ), 1f, "attach seat exit" );
			t.Near( seat.ExitPoints[0].WorldPosition.z, 124f, "seat exit coordinates" );
			var offset = new GameObject().AddComponent<SWVector>();
			offset.Offset = Vector3.Forward * 48f;
			scene.GameTick( 0.04 );
			point.Position = offset;
			point.Local = true;
			seat.WorldPosition = Vector3.Left * 39f;
			point.Evaluate( 0.02f );
			t.Check( seat.ExitPoints[0].WorldPosition == seat.WorldPosition + offset.Offset, "local exit follows vehicle" );
			point.Enable = 0f;
			point.Evaluate( 0.02f );
			t.Check( seat.ExitPoints == before, "restore seat exits" );
			var a = GameObject.Clone( "entities/camera/camera_entity.prefab" ).GetComponent<CameraFeed>();
			var b = GameObject.Clone( "entities/camera/camera_entity.prefab" ).GetComponent<CameraFeed>();
			var monitor = GameObject.Clone( "entities/sents/tv/tv.prefab" ).GetComponent<TVEntity>();
			foreach ( var native in new[] { a.GameObject, monitor.GameObject } )
			{
				t.Check( SWCatalog.ToolFor( native ) == "" && !SWTipText.Target( native ).IsValid(), "native video devices stay outside the Wire catalog" );
			}
			var selector = new GameObject().AddComponent<SWVideoSwitch>();
			selector.Support = monitor.GameObject;
			SWCable.Connect( a, "Video", selector, "A" );
			SWCable.Connect( b, "Video", selector, "B" );
			selector.Evaluate( 0.02f );
			t.Check( monitor.Display == a, "first feed" );
			selector.Select = 1f;
			selector.Evaluate( 0.02f );
			t.Check( monitor.Display == b, "second feed" );
			var cam = new GameObject().AddComponent<SWCameraControl>();
			SWCable.Connect( a, "Video", cam, "Camera" );
			cam.Activated = 1f;
			cam.PosX = 512f;
			cam.FOV = 56f;
			cam.Calculate( 0.02f );
			t.Near( a.ViewTransform.Position.x, 512f, "align camera lens" );
			t.Near( a.GetComponent<CameraEntity>().Fov, 56f, "set camera angle" );
			selector.Enabled = false;
			t.Check( monitor.Display == null, "detach video switch" );
			monitor.Display = b;
			SWCable.Connect( a, "Video", monitor, "Display" );
			t.Check( monitor.Display == a, "wire selects feed" );
			SWCable.Unlink( monitor, "Display" );
			t.Check( monitor.Display == b, "unlink restores previous feed" );
			monitor.Display = null;
			SWCable.Connect( a, "Video", monitor, "Display" );
			monitor.Display = b;
			SWCable.Unlink( monitor, "Display" );
			t.Check( monitor.Display == b, "unlink preserves outside feed" );
			selector.Enabled = true;
			selector.Select = 0f;
			selector.Evaluate( 0.02f );
			monitor.Display = b;
			selector.Evaluate( 0.02f );
			selector.Enabled = false;
			t.Check( monitor.Display == b, "unchanged switch leaves outside feed alone" );
			monitor.Display = null;
			SWCable.Connect( a, "Video", monitor, "Display" );
			SWCable.Connect( b, "Video", monitor, "Display" );
			t.Check( monitor.Display == b, "replacement takes over the feed" );
			SWCable.Unlink( monitor, "Display" );
			t.Check( monitor.Display == null, "replacement restores the pre-wire feed" );
			monitor.Display = b;
			var temporary = GameObject.Clone( "entities/camera/camera_entity.prefab" ).GetComponent<CameraFeed>();
			SWCable.Connect( temporary, "Video", monitor, "Display" );
			temporary.GameObject.Destroy();
			scene.GameTick( 0.04 );
			t.Check( monitor.Display == b && !SWCable.At( monitor, "Display" ).IsValid(), "deleted camera restores previous feed" );
			var driver = GameObject.Clone( "prefabs/engine/player.prefab" ).GetComponent<Player>();
			driver.GameObject.NetworkSpawn( true, Connection.Local );
			var pod = new GameObject().AddComponent<SWPod>();
			pod.Support = seat.GameObject;
			seat.Sit( driver.Controller );
			t.Check( pod.Evaluate( 0.02f ) == 1f && pod.Driver == driver.Controller, "seat occupied" );
			var nearest = new GameObject().AddComponent<SWPod>();
			nearest.WorldPosition = seat.WorldPosition + Vector3.Up*10f;
			t.Check( nearest.Chair == seat && nearest.EntityAt(3) == seat.GameObject, "nearest pod seat and Vehicle output" );
			t.Check( nearest.ToggleLink( seat.GameObject ), "direct link to chair" );
			nearest.WorldPosition += Vector3.Up*2000f;
			SWSendLevel( nearest, "Disable", 1f );
			t.Check( nearest.Evaluate(0.02f) == 1f && nearest.Marked == driver.Controller.GameObject &&
				nearest.ActiveOutput.Value == 1 && nearest.PositionAt(1) == Vector3.Zero, "Disable clears controls and keeps occupied identity" );
			var entry = new GameObject().AddComponent<SWTextEntry>();
			entry.DisableUse = true;
			entry.WorldPosition = nearest.WorldPosition;
			entry.ToggleLink( seat.GameObject );
			SWSendLevel( entry, "Prompt", 1f );
			t.Check( entry.PromptUser == driver, "remote driver prompt with manual use disabled" );
			entry.Evaluate(4f);
			t.Check( !entry.PromptUser.IsValid(), "unused prompt expires" );
			entry.Enabled = nearest.Enabled = false;
			var eyes = new GameObject().AddComponent<SWEyePod>();
			eyes.Support = seat.GameObject;
			eyes.Evaluate( 0.02f );
			driver.Controller.EyeAngles = new Angles( 0f, 25f, 0f );
			eyes.Evaluate( 0.02f );
			t.Near( eyes.X.Value, 25f, "eye pod yaw change" );
			eyes.Absolute = true;
			eyes.XMin = -8;
			eyes.XMax = 18;
			eyes.Evaluate( 0.02f );
			t.Near( eyes.X.Value, 18f, "asymmetric eye pod maximum" );
			eyes.XMin = eyes.XMax = 0;
			eyes.LimitX = 12f;
			eyes.Evaluate( 0.02f );
			t.Near( eyes.X.Value, 12f, "eye pod limit" );
			eyes.Reset();
			eyes.Evaluate( 0.02f );
			t.Near( eyes.X.Value, 0f, "eye pod reset" );
			var set = new GameObject().AddComponent<SWValue>();
			SWCable.Connect( set, "Out", eyes, "SetYaw" );
			set.Out.Emit( set, 42f );
			eyes.FreezePitch = true;
			eyes.Evaluate(0.02f);
			t.Check( eyes.LockAngles.z == 3f && eyes.LockAngles.y == 42f && eyes.ViewDriver == driver.Controller.GameObject, "eye pod angle and axis locks" );
			SWSendLevel( eyes, "UnfreezeYaw", 1f );
			eyes.Evaluate(0.02f);
			t.Near( eyes.LockAngles.z, 1f, "eye pod unlocks yaw independently" );
			var seatMarker = new GameObject().AddComponent<SWMarker>();
			seatMarker.Support = seat.GameObject;
			var view = new GameObject().AddComponent<SWCameraControl>();
			SWCable.Connect( seatMarker, "Entity", view, "Seat" );
			view.Activated = 1f;
			view.PosZ = 321f;
			view.Calculate(0.02f);
			t.Check( SWViewers.Local(view.Viewers) && view.ViewPosition.z == 321f && view.On.Value == 1f, "camera controller addresses seated player" );
			view.Activated = 0f;
			view.Calculate(0.02f);
			t.Check( view.Viewers == "" && view.On.Value == 0f, "deactivating releases camera" );
			var exitKey = new GameObject().AddComponent<SWValue>();
			SWCable.Connect( exitKey, "Out", pod, "Eject" );
			exitKey.Out.Emit( exitKey );
			pod.Lock = 1f;
			t.Near( pod.Evaluate( 0.02f ), 0f, "seat vacated" );
			view.Activated = -1;
			view.Calculate(0.02f);
			t.Check( view.Viewers == "" && view.On.Value == 0f && view.PositionAt(1)==Vector3.Zero, "no camera viewer after ejection" );
			t.Check( !seat.IsOccupied && !seat.Enabled && pod.PositionAt( 1 ) == Vector3.Zero, "lock vacant seat and clear aim" );
			var other = new GameObject().AddComponent<SWPod>();
			other.Support = seat.GameObject;
			other.Lock = 1f;
			other.Evaluate( 0.02f );
			pod.Lock = 0f;
			pod.Evaluate( 0.02f );
			t.Check( !seat.Enabled, "second controller still holds seat" );
			other.Enabled = false;
			t.Check( seat.Enabled, "last controller unlocks seat" );
			seat.Enabled = false;
			pod.Lock = 1f;
			pod.Evaluate( 0.02f );
			pod.Enabled = false;
			t.Check( !seat.Enabled, "leave previously disabled seat alone" );
		}
	}
	finally { scene.Destroy(); }
	scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var controller = new GameObject().AddComponent<SWVehicle>();
			SWCable.Connect( controller, "Vehicle", controller, "Vehicle" );
			t.Check( controller.Marked == null, "cyclic entity resolves to nothing" );
			SWCable.Unlink( controller, "Vehicle" );
			var floor = new GameObject().AddComponent<BoxCollider>();
			floor.Scale = new Vector3( 3000f, 400f, 8f );
			floor.WorldPosition = Vector3.Right * 600f - Vector3.Up * 4f;
			var car = GameObject.Clone( "vehicles/buggy/buggy.prefab" );
			car.WorldPosition = Vector3.Right * 600f + Vector3.Up * 32f;
			controller.Support = car;
			controller.Engine = 1f;
			controller.Throttle = 1f;
			for ( int i = 0; i < 50; i++ ) scene.GameTick( 0.02 );
			t.Check( car.WorldPosition.x > 5f && car.GetComponent<Rigidbody>().Velocity.x > 0f, "empty buggy drives forward" );
		}
	}
	finally { scene.Destroy(); }
}
