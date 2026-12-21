GameObject SWMounted( string path, float x, float z )
{
	var go = GameObject.Clone( path );
	go.WorldPosition = new Vector3( x, 0, z );
	go.GetComponent<Rigidbody>().MotionEnabled = false;
	return go;
}

void CheckTransfer( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var sender = SWMounted( "swire/data/transfer.prefab", 0f, 0f ).GetComponent<SWTransfer>();
			var store = SWMounted( "swire/data/store.prefab", 0f, 50f ).GetComponent<SWDataStore>();
			var rx = SWMounted( "swire/data/transfer.prefab", 100f, 0f ).GetComponent<SWTransfer>();
			var dish = SWMounted( "swire/data/dish.prefab", 200f, 50f ).GetComponent<SWDish>();
			var meter = SWMounted( "swire/data/meter.prefab", 300f, 0f ).GetComponent<SWDataRate>();
			dish.Receiver = rx;
			meter.Source = store;
			meter.Interval = 0.5f;
			meter.Smooth = 0f;
			rx.DefaultZero = true;
			var display = new GameObject().AddComponent<SWScreen>();
			display.TwoRows = true;
			var rate = new GameObject().AddComponent<SWScreen>();
			rate.TwoRows = true;
			SWCable.Connect( sender, "H", display, "A" );
			SWCable.Connect( rx, "H", display, "B" );
			SWCable.Connect( meter, "HiSpeed_DataRate", rate, "A" );
			SWCable.Connect( meter, "Wire_DataRate", rate, "B" );
			var courier = new GameObject().AddComponent<SW2Chip>();
			t.Check(courier.Upload(new SW2Documents().Template("Beam courier")),"beam courier upload");
			SWCable.Connect(sender,"Memory",courier,"Link");
			sender.In0 = 42f;
			sender.In7 = 23f;
			sender.StoreEnabled = 1f;
			for ( int i = 0; i < 20; i++ ) scene.GameTick( 0.02 );
			t.Near( meter.Read( 7f ), 23f, "transfer to physical store" );
			t.Near( display.A, 23f, "read store back" );
			sender.StoreEnabled = 0f;
			store.WriteCell(0,27);
			meter.WriteCell( 7f, 91f );
			meter.Input( 3f ); meter.Input( 3f );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Near( meter.Reading, 3f, "meter pass through" );
			t.Near( display.A, 91f, "read only transfer" );
			t.Check( rate.A > 3f && rate.A < 5f && rate.B > 1f && rate.B < 3f, "meter counts changes and accesses" );

			t.Check(ExampleField(courier,"Outgoing").N==42 && ExampleField(courier,"Received").N==27 &&
				ExampleField(courier,"Linked").N==1,"beam courier distinguishes outgoing and incoming data");
			store.GameObject.Destroy();
			dish.WorldPosition = new Vector3( 0, 0, 50 );
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( display.B, 23f, "dish redirect" );
			dish.GameObject.Destroy();
			rx.WorldPosition = new Vector3( 0, 0, 50 );
			sender.In7 = 76f;
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( display.B, 76f, "direct transfer" );
			rx.IgnoreZero = true;
			sender.In7 = 0f;
			for ( int i = 0; i < 15; i++ ) scene.GameTick( 0.02 );
			t.Near( display.B, 76f, "ignore zero" );
			rx.WorldPosition = new Vector3( 100, 0, 50 );
			for ( int i = 0; i < 35; i++ ) scene.GameTick( 0.02 );
			t.Near( display.B, 0f, "transfer timeout" );
			t.Near(ExampleField(courier,"Linked").N,0,"beam courier lost target");
		}
	}
	finally { scene.Destroy(); }
}
