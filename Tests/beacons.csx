void CheckBeacons( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var one = SWMounted( "swire/sensors/waypoint.prefab", 0f, 0f ).GetComponent<SWWaypoint>();
			var two = SWMounted( "swire/sensors/waypoint.prefab", 200f, 0f ).GetComponent<SWWaypoint>();
			one.Next = two;
			two.Next = one;
			var a = SWMounted( "swire/sensors/beacon.prefab", 25f, 0f ).GetComponent<SWBeacon>();
			var b = SWMounted( "swire/sensors/beacon.prefab", 60f, 0f ).GetComponent<SWBeacon>();
			a.Target = one;
			b.Target = one;
			var arrivals = new GameObject().AddComponent<SWCounter>();
			SWCable.Connect( a, "Arrived", arrivals, "Increment" );
			var trigger = SWMounted( "swire/sensors/trigger.prefab", 400f, 0f ).GetComponent<SWTrigger>();
			var marker = SWMounted( "swire/sensors/locator.prefab", 400f, 32f ).GetComponent<SWLocator>();
			var edges = new GameObject().AddComponent<SWCounter>();
			SWCable.Connect( trigger, "Entered", edges, "Increment" );
			SWCable.Connect( trigger, "Exited", edges, "Decrement" );
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( a.Sample.x, 175f, "first beacon advanced" );
			t.Near( b.Sample.x, -60f, "second beacon unchanged" );
			t.Near( arrivals.Reading, 1f, "one arrival" );
			t.Near( marker.Sample.x, 400f, "locator world position" );
			t.Near( trigger.Reading, 1f, "trigger count" );
			t.Check( trigger.Marked == marker.GameObject, "indexed trigger entity" );
			t.Near( edges.Reading, 1f, "trigger entry" );
			marker.WorldPosition = new Vector3( 600, 0, 0 );
			a.WorldPosition = new Vector3( 175, 0, 0 );
			b.Target = marker;
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( a.Sample.x, -175f, "circular route" );
			t.Near( b.Sample.x, 540f, "retarget to locator" );
			t.Near( arrivals.Reading, 2f, "second arrival" );
			t.Near( trigger.Reading, 0f, "empty trigger" );
			t.Check( trigger.Marked == null, "trigger clears entity" );
			t.Near( edges.Reading, 0f, "trigger exit" );
		}
	}
	finally { scene.Destroy(); }
}
