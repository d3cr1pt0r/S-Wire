// Wiremod d2535e0, wire/gates/time.lua. The last two waves are local.
string ClockInputs( SWWave wave )
{
	switch ( wave )
	{
		case SWWave.Square: return "Run,Reset,PulseTime,GapTime,Min,Max";
		case SWWave.Pulse: return "Run,Reset,TickTime";
		case SWWave.Saw: return "Run,Reset,SlopeRaiseTime,PulseTime,SlopeDescendTime,GapTime,Min,Max";
		default: return "Run,Reset,Period,Min,Max";
	}
}

void ClockSamples( SWChecks t, SWClock clock, float dt, float[] samples )
{
	int step = 0;
	foreach ( float sample in samples )
		t.Near( clock.Evaluate( dt ), sample, "Clock " + clock.Wave + " step " + ++step );
}

void CheckClock( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var place = new GameObject().AddComponent<SWPlaceClock>();
			var tool = new GameObject().AddComponent<SWWiringTool>();
			var floor = new GameObject();
			floor.Tags.Add( "world" );
			var root = place.Build( floor, Transform.Zero, true, false, place.Settings() );
			var clock = root.GetComponent<SWClock>();
			t.Check( clock.Wave == SWWave.Square && clock.FreeRunning && clock.Seconds == 1 && clock.Duty == 0.5f &&
				clock.Min == 0 && clock.Max == 1 && root.GetComponent<Rigidbody>().MotionEnabled && root.GetComponentInChildren<FixedJoint>().Body == floor, "Clock defaults on mounted prefab" );
			var source = new GameObject().AddComponent<SWValue>();
			var zero = new GameObject().AddComponent<SWValue>();
			source.Out.Emit( source, 0.25f );
			zero.Value = 0;
			var run = SWCable.Connect( source, "Out", clock, "Run" );
			var reset = SWCable.Connect( zero, "Out", clock, "Reset" );
			run.Width = 2;
			run.Tint = Color.Red;
			run.Anchors.Add( zero.GameObject );
			run.Offsets.Add( Vector3.Up );
			var first = new GameObject().AddComponent<SWIndicator>();
			var second = new GameObject().AddComponent<SWIndicator>();
			var a = SWCable.Connect( clock, "Out", first, "A" );
			var b = SWCable.Connect( clock, "Out", second, "A" );
			clock.Out.Emit( clock, 7 );
			var waves = new SWWave[] { SWWave.Square, SWWave.Pulse, SWWave.Saw, SWWave.Triangle, SWWave.Sine };
			var inspector = new GameObject().AddComponent<SW2Chip>();
			t.Check( inspector.Upload( new SW2Documents().Template( "Port Inspector" ) ), "Clock E2 port inspector" );
			foreach ( var from in waves )
			{
				clock.Wave = from;
				// The example rescans on Use when the linked object is unchanged.
				clock.ExposeWirelink = true;
				if ( from != SWWave.Square ) inspector.Machine.Fire( "OnUse" );
				CheckInspectorPorts( t, inspector, clock );
				clock.ExposeWirelink = false;
				foreach ( var to in waves )
				{
					clock.Wave = from;
					var before = new Dictionary<string, SWCable>();
					foreach ( string name in ClockInputs( from ).Split( ',' ) )
						before[name] = SWCable.At( clock, name ) ?? SWCable.Connect( source, "Out", clock, name );
					place.Wave = to;
					t.Check( clock.Wave == from && clock.Wired( "Run" ), "Clock preview is local" );
					t.Check( place.Build( root, Transform.Zero, false, false, place.Settings() ) == root && clock.Wave == to, "Clock tool update " + from + " to " + to );
					place.Wave = from;
					place.Copy( clock );
					t.Check( place.Wave == to, "Clock copies wave " + to );
					var names = ClockInputs( to ).Split( ',' );
					var pins = clock.Pins();
					t.Check( string.Join( ",", pins.Inputs.Select( x => x.Name ) ) == ClockInputs( to ) &&
						pins.Inputs.All( x => x.Kind == SWLink.Number && !x.Reference ) &&
						pins.Outputs.Count == 1 && pins.Outputs[0].Name == "Out" && pins.Outputs[0].Kind == SWLink.Number &&
						pins.Outputs[0].Port == clock.Out, "Clock exact ports " + to );
					tool.Focus( root );
					foreach ( string name in names )
					{
						t.Check( tool.SelectedPort == name, "Clock HUD " + to + " " + name );
						tool.Cycle( 1 );
						if ( !before.ContainsKey( name ) ) t.Check( !clock.Wired( name ) && SWCable.At( clock, name ) == null, "Clock new input unbound " + name );
					}
					foreach ( var pair in before )
					{
						if ( names.Contains( pair.Key ) )
							t.Check( clock.Wired( pair.Key ) && SWCable.At( clock, pair.Key ) == pair.Value, "Clock kept " + pair.Key );
						else t.Check( !clock.Wired( pair.Key ) && SWCable.At( clock, pair.Key ) == null &&
							!source.Out.Connections.Contains( pair.Value ) && SWCable.Connect( source, "Out", clock, pair.Key ) == null, "Clock removed " + pair.Key );
					}
					t.Check( clock.Run == 0.25f && SWCable.At( clock, "Run" ) == run && SWCable.At( clock, "Reset" ) == reset &&
						run.Width == 2 && run.Tint == Color.Red && run.Anchors[0] == zero.GameObject && run.Offsets[0] == Vector3.Up, "Clock retains bent high and wired zero" );
					t.Check( first.A == 7 && second.A == 7 && clock.Out.Connections.Count == 2 &&
						SWCable.At( first, "A" ) == a && SWCable.At( second, "A" ) == b, "Clock retains live fan-out" );
				}
			}
			clock.Wave = SWWave.Pulse;
			SWCable.Connect( source, "Out", clock, "TickTime" );
			clock.Wave = (SWWave)99;
			place.Build( root, Transform.Zero, false, false, "{\"Wave\":\"Saw\",\"Seconds\":[]}" );
			t.Check( clock.Wave == SWWave.Pulse && clock.Wired( "TickTime" ), "invalid Clock edits preserve circuit" );
			clock.Wave = SWWave.Saw;
			foreach ( var input in new string[] { "SlopeRaiseTime", "PulseTime", "SlopeDescendTime", "GapTime" } )
				SWCable.Connect( source, "Out", clock, input );
			ClockSamples( t, clock, 0.125f, new float[] { 0.5f, 1, 1, 1, 0.5f, 0, 0, 0 } );
			clock.Evaluate( 0.125f );
			clock.Wave = SWWave.Square;
			ClockSamples( t, clock, 0.125f, new float[] { 1, 1, 0, 0 } );
			zero.Out.Emit( zero, 1 );
			clock.Wave = SWWave.Pulse;
			source.Out.Emit( source, 0.5f );
			SWCable.Connect( source, "Out", clock, "TickTime" );
			ClockSamples( t, clock, 0.125f, new float[] { 0, 0, 0, 0 } );
			zero.Out.Emit( zero, 0 );
			ClockSamples( t, clock, 0.125f, new float[] { 0, 0 } );
			place.Copy( clock );
			place.Build( root, Transform.Zero, false, false, place.Settings() );
			ClockSamples( t, clock, 0.125f, new float[] { 0, 1, 0 } );
			SWCable.Connect( zero, "Out", clock, "TickTime" );
			ClockSamples( t, clock, 0.1f, new float[] { 1, 1 } );
			clock.Wave = SWWave.Saw;
			SWCable.Connect( zero, "Out", clock, "GapTime" );
			t.Near( clock.Evaluate( 0.125f ), 0, "Clock no stale slopes or high interval" );
			SWCable.Unlink( clock, "GapTime" );
			t.Near( clock.Evaluate( 0.125f ), 0.125f, "Clock ramp fallback" );
			clock.Seconds = 2;
			clock.Wave = SWWave.Triangle;
			source.Out.Emit( source, 1 );
			SWCable.Connect( source, "Out", clock, "Period" );
			ClockSamples( t, clock, 0.25f, new float[] { 0.5f, 1, 0.5f, 0 } );
			clock.Wave = SWWave.Sine;
			ClockSamples( t, clock, 0.25f, new float[] { 1, 0.5f, 0, 0.5f } );
			source.Out.Emit( source, 0 );
			t.Near( clock.Evaluate( 0.25f ), 0, "Clock wired Run zero overrides free running" );
			SWCable.Unlink( clock, "Run" );
			clock.FreeRunning = false;
			t.Near( clock.Evaluate( 0.25f ), 0, "Clock requires Run" );
			clock.FreeRunning = true;
			clock.Wave = SWWave.Triangle;
			t.Near( clock.Evaluate( 0.25f ), 0.25f, "Clock Period zero uses Seconds" );
			clock.Wave = SWWave.Square;
			clock.Duty = 0.25f;
			ClockSamples( t, clock, 0.25f, new float[] { 1, 0 } );
			SWCable.Connect( clock, "Out", clock, "PulseTime" );
			clock.Wave = SWWave.Pulse;
			t.Check( clock.Out.Connections.Count == 2 && !clock.Wired( "PulseTime" ), "Clock feedback removed once" );
			CheckClockSelection( t, clock, tool, source );
			CheckClockHelp( t, place, clock, waves );
			CheckClockRestore( t, scene );
			CheckClockCadence( t );
		}
	}
	finally { scene.Destroy(); }
}

void CheckClockSelection( SWChecks t, SWClock clock, SWWiringTool tool, SWValue source )
{
	clock.Wave = SWWave.Saw;
	tool.Focus( clock.GameObject );
	tool.PickInput( Vector3.Zero, true, false );
	tool.Cycle( 1 );
	tool.PickInput( Vector3.Zero, false, false );
	tool.Bend( clock.GameObject, Vector3.Up );
	tool.Focus( source.GameObject );
	t.Check( tool.PickSource( Vector3.Zero ) && tool.SelectedCount == 2 && tool.BendCount == 1, "Clock multi-select Run and rise" );
	clock.Wave = SWWave.Square;
	clock.Wave = SWWave.Saw;
	tool.Focus( source.GameObject );
	t.Check( tool.Stage == SWStage.Input && tool.BendCount == 0 && tool.SelectedCount == 0, "Clock stale choice cancels bends and batch" );
	tool.Cancel();
	tool.Focus( clock.GameObject );
	tool.PickInput( Vector3.Zero, false, false );
	tool.Bend( clock.GameObject, Vector3.Up );
	clock.Wave = SWWave.Pulse;
	tool.Focus( source.GameObject );
	t.Check( tool.SelectedCount == 1 && tool.BendCount == 1 && tool.PickSource( Vector3.Zero ), "Clock valid Run selection survives" );
	tool.Cancel();

	var indicator = new GameObject().AddComponent<SWIndicator>();
	tool.Focus( indicator.GameObject );
	tool.PickInput( Vector3.Zero, false, false );
	clock.ExposeWirelink = true;
	tool.Focus( clock.GameObject );
	tool.PickSource( Vector3.Up );
	clock.Wave = SWWave.Sine;
	tool.Focus( source.GameObject );
	t.Check( tool.Stage == SWStage.Output && tool.SelectedPort == "Out", "Clock output stays locked across a wave edit" );
	tool.Cycle( 1 );
	t.Check( tool.SelectedPort == "Wirelink", "Clock optional output in cycle" );
	clock.ExposeWirelink = false;
	tool.Focus( source.GameObject );
	t.Check( tool.Stage == SWStage.Input && tool.SelectedCount == 0, "Clock removed output choice cancels safely" );
}

void CheckClockRestore( SWChecks t, Scene scene )
{
	var root = new GameObject();
	var source = root.AddComponent<SWValue>();
	var clock = root.AddComponent<SWClock>();
	clock.Wave = SWWave.Saw;
	SWCable.Connect( source, "Out", clock, "SlopeRaiseTime" );
	var copy = root.Clone();
	var loaded = copy.GetComponent<SWClock>();
	var sender = copy.GetComponent<SWValue>();
	var stale = copy.AddComponent<SWCable>( false );
	stale.Source = sender;
	stale.Output = "Out";
	stale.Target = loaded;
	stale.InputName = "Period";
	stale.Enabled = true;
	for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
	t.Check( loaded.Wave == SWWave.Saw && loaded.Wired( "SlopeRaiseTime" ) && sender.Out.Connections.Count == 1 &&
		SWCable.At( loaded, "Period" ) == null, "Clock clone binds saved active inputs and drops obsolete ones" );
	loaded.Wave = SWWave.Sine;
	t.Check( !loaded.Wired( "Period" ) && clock.Wired( "SlopeRaiseTime" ), "Clock clone isolated" );
	SWCable.Connect( sender, "Out", loaded, "Period" );
	var saved = copy.Serialize().ToJsonString();
	copy.Destroy();
	scene.GameTick( 0.02 );
	var restored = new GameObject();
	restored.Deserialize( Json.ParseToJsonObject( saved ) );
	scene.GameTick( 0.02 );
	var sine = restored.GetComponent<SWClock>();
	t.Check( sine.Wave == SWWave.Sine && sine.Wired( "Period" ) && sine.Period == 1 &&
		restored.GetComponent<SWValue>().Out.Connections.Count == 1, "Clock reload resolves the saved wave before binding" );
	sine.Wave = SWWave.Saw;
	t.Check( !sine.Wired( "SlopeRaiseTime" ) && sine.Period == 0, "Clock reload cannot resurrect the old slope" );
	source.Destroy();
	for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
	t.Check( !clock.Wired( "SlopeRaiseTime" ), "Clock source removal releases input" );
}

void CheckClockCadence( SWChecks t )
{
	var clock = new GameObject().AddComponent<SWClock>();
	var high = new GameObject().AddComponent<SWValue>();
	var low = new GameObject().AddComponent<SWValue>();
	high.Out.Emit( high, 0.25f );
	low.Out.Emit( low, 0.75f );
	SWCable.Connect( high, "Out", clock, "PulseTime" );
	SWCable.Connect( low, "Out", clock, "GapTime" );
	int rises = 0;
	int samples = 0;
	bool last = false;
	for ( int i = 0; i < 250; i++ )
	{
		bool on = clock.Evaluate( 0.02f ) > 0;
		if ( on ) samples++;
		if ( on && !last ) { t.Check( i == rises * 50, "Clock Square 50 Hz cycle start" ); rises++; }
		last = on;
	}
	t.Check( rises == 5 && samples == 60, "Clock 250 ms high sampled at 20 ms" );
	clock.Wave = SWWave.Pulse;
	high.Out.Emit( high, 0.5f );
	SWCable.Connect( high, "Out", clock, "TickTime" );
	var counter = new GameObject().AddComponent<SWCounter>();
	SWCable.Connect( clock, "Out", counter, "Increment" );
	for ( int i = 0; i < 100; i++ ) clock.Out.Emit( clock, clock.Evaluate( 0.02f ) );
	t.Near( counter.Evaluate( 0 ), 4, "Clock guide two ticks per second" );
	clock.Wave = SWWave.Saw;
	clock.Wave = SWWave.Pulse;
	clock.Out.Emit( clock, 1 );
	t.Near( counter.Evaluate( 0 ), 4, "Clock edits do not add a rising edge" );

	// Wirelink writes bypass SWCable. Explicit zero must override a fallback
	// until the corresponding input disappears.
	var direct = new SWPorts();
	direct.Deliver( clock, SWPorts.Find( clock, "TickTime", false ), 0, false, null );
	t.Near( clock.Evaluate( 0.02f ), 1, "Clock direct zero TickTime" );
	clock.Wave = SWWave.Saw;
	clock.Min = -2;
	clock.Max = 2;
	direct.Deliver( clock, SWPorts.Find( clock, "Max", false ), 0, false, null );
	clock.Wave = SWWave.Square;
	t.Near( clock.Evaluate( 0.02f ), 0, "Clock direct zero Max survives a row move" );
	clock.Wave = SWWave.Pulse;
	t.Near( clock.Evaluate( 0.02f ), -2, "Clock restores configured levels and clears retired direct TickTime" );
	clock.Wave = SWWave.Square;
	t.Near( clock.Evaluate( 0.02f ), 2, "Clock retired direct Max stays retired" );
}
