public class SWChecks
{
	public int Count { get; set; }
	public int Failures { get; set; }
	public void Check( bool ok, string description )
	{
		Count++;
		if ( ok ) return;
		Failures++;
		Log.Warning( "S&Wire assertion failed " + description );
	}
	public void Near( float actual, float expected, string description )
	{
		Check( MathF.Abs( actual - expected ) < 0.0001f, description + " got " + actual + " expected " + expected );
	}
}

void CheckLogic( SWChecks t )
{
	var gate = new SWGate();
	gate.A = 3f;
	gate.B = 2f;
	t.Near( gate.Evaluate( 0.02f ), 5f, "addition" );
	gate.Operation = SWBinaryOp.Divide;
	gate.B = 0.00001f;
	t.Near( gate.Evaluate( 0.02f ), 0f, "division guard" );
	gate.B = 3.0005f;
	gate.Operation = SWBinaryOp.Equal;
	t.Near( gate.Evaluate( 0.02f ), 1f, "tolerance" );
	gate.Operation = SWBinaryOp.And;
	gate.A = -1f;
	t.Near( gate.Evaluate( 0.02f ), 0f, "negative is low" );
	gate.A = 0.1f;
	t.Near( gate.Evaluate( 0.02f ), 1f, "positive is high" );
	var f = new SWFunction();
	f.A = -4f;
	f.Operation = SWUnaryOp.Sqrt;
	t.Near( f.Evaluate( 0.02f ), 2f, "absolute square root" );
	var multi = new SWMulti();
	multi.Inputs = 3;
	multi.A = 5f; multi.B = -1f; multi.C = 7f;
	multi.Operation = SWFold.Xor;
	t.Near( multi.Evaluate( 0.02f ), 0f, "even parity" );
	multi.Operation = SWFold.Select;
	multi.Choice = 3.7f;
	t.Near( multi.Evaluate( 0.02f ), 7f, "selector" );
	multi.Choice = 0f;
	t.Near( multi.Evaluate( 0.02f ), 0f, "invalid selector" );
	var units = new SWUnits();
	t.Near( units.Factor( "m/s", "km/h" ), 3.6f, "speed conversion" );
	t.Near( units.Factor( "in", "mm" ), 25.4f, "length conversion" );
	t.Near( units.Factor( "lb", "kg" ), 0.45359237f, "mass conversion" );
	t.Near( units.Factor( "m", "kg" ), 0f, "mixed dimensions" );
	var l = new SWLatch();
	l.Data = 19f;
	l.Clk( 1f );
	l.Data = 7f;
	l.Clk( 1f );
	t.Near( l.Evaluate( 0.02f ), 19f, "latch holds" );
	l.Clk( 0f ); l.Clk( 1f ); l.Clk( 0f );
	t.Near( l.Evaluate( 0.02f ), 7f, "latch short pulse" );
	var ram = new SWRam();
	ram.Capacity = 8;
	t.Check( ram.WriteCell( 7.5f, 42f ), "memory write" );
	t.Near( ram.Read( 7f ), 42f, "last cell" );
	t.Check( !ram.WriteCell( 8f, 4f ) && !ram.WriteCell( -0.5f, 5f ), "address bounds" );
	ram.Reset( 1f );
	t.Near( ram.Read( 7f ), 0f, "RAM reset" );
	var rom = new SWRom();
	rom.Values = "8, -9  10\n11";
	t.Near( rom.Read( 1f ), -9f, "signed ROM value" );
	t.Near( rom.Read( 3f ), 11f, "multiline ROM" );
	rom.AllowWrite = 0f;
	t.Check( !rom.WriteCell( 1f, 9f ), "read-only ROM" );
	rom.Values = "2";
	t.Near( rom.Read( 1f ), 0f, "ROM edit discards old values" );
	var ramp = new SWAdvancedInput();
	ramp.StartValue = 7f;
	ramp.Speed = 10f;
	ramp.Direction = 1f;
	ramp.Maximum = 10f;
	t.Near( ramp.Evaluate( 0.1f ), 7f, "ramp start" );
	t.Near( ramp.Evaluate( 0.1f ), 8f, "ramp speed" );
	t.Near( ramp.Evaluate( 1f ), 10f, "ramp limit" );
	ramp.ResetValue();
	t.Near( ramp.Evaluate( 0.1f ), 7f, "ramp reset" );
	var timer = new SWTimer();
	timer.Run = 1f;
	timer.Evaluate( 0.1f );
	timer.Run = -1f;
	t.Near( timer.Evaluate( 0.5f ), 0.1f, "timer pauses on negative Run" );
	timer.Run = 0.5f;
	timer.Reset( 1f );
	timer.Reset( 0f );
	t.Near( timer.Evaluate( 0.2f ), 0.3f, "timer samples Reset at the update" );
	timer.Reset( 1f );
	t.Near( timer.Evaluate( 0.02f ), 0f, "timer reset" );
	t.Near( timer.Evaluate( 0.02f ), 0f, "timer reset dominates Run while held" );
	timer.Reset( 0f );
	t.Near( timer.Evaluate( 0.02f ), 0.02f, "timer resumes after Reset" );
	var d = new SWDelay();
	d.DelaySeconds = 0.1f; d.HoldSeconds = 0.1f;
	d.Clk();
	t.Near( d.Evaluate( 0.1f ), 0f, "delay" );
	t.Near( d.Evaluate( 0.1f ), 1f, "hold" );
	t.Near( d.Evaluate( 0.1f ), 0f, "delay release" );
	var vec = new SWVectorGate();
	vec.Operation = SWVectorOp.Cross;
	t.Near( vec.Apply( new Vector3( 1, 0, 0 ), new Vector3( 0, 1, 0 ), 0.02f ).z, 1f, "cross product" );
	var text = new SWText();
	text.Operation = SWTextOp.Reverse;
	t.Check( text.TransformText( "Wire", "" ) == "eriW", "reverse" );
	text.Operation = SWTextOp.Repeat;
	text.Index = 50000f;
	t.Check( text.TransformText( "abc", "" ).Length <= 256, "string cap" );
}

void CheckTimerMode( SWChecks t, SWTimer timer, SWPlaceTimer placement, SWWiringTool tool, SWTimeMode mode, string expected )
{
	placement.Mode = mode;
	var updated = placement.Build( timer.GameObject, Transform.Zero, false, false, placement.Settings() );
	t.Check( updated == timer.GameObject && timer.Mode == mode, "update timer in place " + mode );
	placement.Mode = mode == SWTimeMode.Timer ? SWTimeMode.Accumulator : SWTimeMode.Timer;
	placement.Copy( timer );
	t.Check( placement.Mode == mode, "copy timer mode " + mode );
	var pins = timer.Pins();
	var names = expected.Split( ',' );
	t.Check( pins.Inputs.Count == names.Length && pins.Outputs.Count == 1 && pins.Outputs[0].Port == timer.Out &&
		pins.Outputs[0].Name == "Out", "timer port count and output " + mode );
	tool.Focus( timer.GameObject );
	foreach ( var name in names )
	{
		var input = SWPorts.Find( timer, name, false );
		t.Check( input != null && input.Kind == SWLink.Number && tool.SelectedPort == name, "timer wiring order " + mode + " " + name );
		tool.Cycle( 1 );
	}
	t.Check( tool.SelectedPort == names[0], "timer port cycle " + mode );
	foreach ( var subject in new Component[] { placement, timer } )
	{
		var guide = SWGuide.Build( "SWPlaceTimer", subject );
		SWCheckGuidePins( t, guide, "Timer " + mode, pins.Inputs, "Inputs" );
		t.Check( guide.Rows.Count( r => r.Page == "Inputs" ) == names.Length, "timer guide lists only active inputs " + mode );
	}
}

void CheckTimer( SWChecks t )
{
	var timer = GameObject.Clone( "swire/time/timer.prefab" ).GetComponent<SWTimer>();
	var placement = new GameObject().AddComponent<SWPlaceTimer>();
	var tool = new GameObject().AddComponent<SWWiringTool>();
	var source = new GameObject().AddComponent<SWValue>();
	var sink = new GameObject().AddComponent<SWGate>();
	var output = SWCable.Connect( timer, "Out", sink, "A" );
	t.Check( timer.Mode == SWTimeMode.Timer && placement.Mode == timer.Mode, "default timer mode" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Timer, "Run,Reset" );
	t.Check( SWCable.Connect( source, "Out", timer, "Hold" ) == null, "Timer rejects Hold" );
	SWCable.Connect( source, "Out", timer, "Run" );
	source.Out.Emit( source, 2f );
	t.Near( timer.Evaluate( 0.25f ), 0.25f, "Timer Run is a level" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Accumulator, "A,Hold,Reset" );
	t.Check( !timer.Wired( "Run" ) && timer.Run == 0f && source.Out.Connections.Count == 0, "removed Run releases both ends" );
	SWCable.Connect( source, "Out", timer, "A" );
	t.Near( timer.Evaluate( 0.25f ), 0.5f, "mode change clears old reading" );
	SWCable.Connect( source, "Out", timer, "Hold" );
	t.Near( timer.Evaluate( 0.25f ), 0.5f, "Accumulator Hold" );
	var reset = SWCable.Connect( source, "Out", timer, "Reset" );
	t.Near( timer.Evaluate( 0.25f ), 0f, "Accumulator Reset wins over Hold" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Timer, "Run,Reset" );
	t.Check( SWCable.At( timer, "A" ) == null && SWCable.At( timer, "Hold" ) == null &&
		!timer.Wired( "A" ) && !timer.Wired( "Hold" ) && source.Out.Connections.Count == 1, "update removes A and Hold at both ends" );
	t.Check( reset != null && SWCable.At( timer, "Reset" ) == reset && source.Out.Connections.Contains( reset ), "update preserves shared Reset" );
	t.Check( output != null && SWCable.At( sink, "A" ) == output && timer.Out.Connections.Contains( output ), "update preserves Out" );
	timer.Mode = SWTimeMode.Accumulator;
	source.Out.Emit( source, 3f );
	t.Check( timer.A == 0f && timer.Hold == 0f && SWCable.At( timer, "A" ) == null && SWCable.At( timer, "Hold" ) == null,
		"switching back neither restores removed cables nor retains their levels" );
	source.Out.Emit( source, 2f );
	var signal = SWCable.Connect( source, "Out", timer, "A" );
	timer.Mode = SWTimeMode.Smoother;
	t.Check( SWCable.At( timer, "Reset" ) == null && signal != null && SWCable.At( timer, "A" ) == signal &&
		source.Out.Connections.Count == 1, "direct mode edit removes Reset and keeps rewired A" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Smoother, "A,Rate" );
	var rate = new GameObject().AddComponent<SWValue>();
	SWCable.Connect( rate, "Out", timer, "Rate" );
	t.Near( timer.Evaluate( 0.25f ), 0f, "Smoother wired zero" );
	rate.Out.Emit( rate, 4f );
	t.Near( timer.Evaluate( 0.25f ), 1f, "Smoother uses Rate" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Derivative, "A" );
	t.Check( !timer.Wired( "Rate" ) && rate.Out.Connections.Count == 0 && timer.Rate == 0f, "removed Rate releases its value" );
	t.Near( timer.Evaluate( 0.25f ), 8f, "Derivative starts from zero" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Delta, "A" );
	t.Near( timer.Evaluate( 0.25f ), 2f, "Delta starts from zero" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Delta360, "A" );
	source.Out.Emit( source, 350f );
	t.Near( timer.Evaluate( 0.25f ), -10f, "Delta360 wraps" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Monostable, "Run,Time,Reset" );
	t.Near( timer.Evaluate( 0.25f ), 0f, "Monostable starts without the old Run" );
	var run = SWCable.Connect( source, "Out", timer, "Run" );
	rate.Out.Emit( rate, 0.25f );
	SWCable.Connect( rate, "Out", timer, "Time" );
	t.Near( timer.Evaluate( 0.25f ), 1f, "Monostable through endpoint" );
	t.Near( timer.Evaluate( 0.25f ), 0f, "Monostable gap" );
	CheckTimerMode( t, timer, placement, tool, SWTimeMode.Timer, "Run,Reset" );
	t.Check( run != null && SWCable.At( timer, "Run" ) == run && !timer.Wired( "Time" ) && rate.Out.Connections.Count == 0, "keep Run and remove Time" );
	t.Near( timer.Evaluate( 0.25f ), 0.25f, "shared Run stays high" );
	SWCable.Unlink( timer, "Run" );
	t.Near( timer.Evaluate( 0.25f ), 0.25f, "disconnect pauses Timer" );
}

void CheckBasicGates( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			CheckTimer( t );
			var a = new GameObject().AddComponent<SWValue>();
			var b = new GameObject().AddComponent<SWValue>();
			var zero = new GameObject().AddComponent<SWValue>();
			a.Out.Emit( a, 10f );
			b.Out.Emit( b, 20f );
			var multi = new GameObject().AddComponent<SWMulti>();
			multi.Operation = SWFold.Average;
			multi.Inputs = 4;
			SWCable.Connect( a, "Out", multi, "C" );
			t.Near( multi.Evaluate( 0f ), 5f, "two inputs minimum" );
			var cable = SWCable.Connect( b, "Out", multi, "H" );
			t.Near( multi.Evaluate( 0f ), 15f, "average skips empty sockets" );
			SWCable.Connect( zero, "Out", multi, "A" );
			t.Near( multi.Evaluate( 0f ), 10f, "connected zero counts" );
			multi.Operation = SWFold.Multiply;
			t.Near( multi.Evaluate( 0f ), 0f, "connected zero multiplies" );
			SWCable.Unlink( multi, "A" );
			t.Near( multi.Evaluate( 0f ), 200f, "disconnect zero" );
			multi.Operation = SWFold.Select;
			multi.Choice = 8f;
			t.Near( multi.Evaluate( 0f ), 20f, "selector keeps fixed positions" );
			cable.Enabled = false;
			multi.Operation = SWFold.Min;
			t.Near( multi.Evaluate( 0f ), 0f, "disabled cable unbinds" );
			cable.Enabled = true;
			t.Near( multi.Evaluate( 0f ), 10f, "minimum starts with first connected pin" );
			var gate = new GameObject().AddComponent<SWGate>();
			SWCable.Connect( a, "Out", gate, "B" );
			var extra = SWCable.Connect( b, "Out", gate, "H" );
			t.Near( gate.Evaluate( 0f ), 30f, "ordinary add uses spare sockets" );
			gate.Operation = SWBinaryOp.And;
			t.Near( gate.Evaluate( 0f ), 1f, "automatic AND" );
			gate.Operation = SWBinaryOp.Xnor;
			t.Near( gate.Evaluate( 0f ), 1f, "XNOR even parity" );
			SWCable.Connect( a, "Out", gate, "D" );
			t.Near( gate.Evaluate( 0f ), 0f, "XNOR odd parity" );
			gate.Operation = SWBinaryOp.Xor;
			t.Near( gate.Evaluate( 0f ), 1f, "XOR three positives" );
			SWCable.Unlink( gate, "D" );
			gate.Operation = SWBinaryOp.Divide;
			t.Check( gate.Pins().Inputs.Count == 2, "binary operation layout" );
			t.Check( !gate.Wired( "H" ) && gate.H == 0 && SWCable.At( gate, "H" ) == null &&
				!b.Out.Connections.Contains( extra ), "Divide releases H at both ends" );
			b.Out.Emit( b, 12f );
			gate.Operation = SWBinaryOp.Average;
			t.Near( gate.Evaluate( 0f ), 5f, "Average pads B with zero after edit" );
			t.Check( SWCable.At( multi, "H" ) == cable && multi.H == 12, "Multi keeps its own live H" );
			SWCable.Connect( b, "Out", gate, "H" );
			t.Near( gate.Evaluate( 0f ), 11f, "Average uses H only after rewiring" );
			var counter = new GameObject().AddComponent<SWCounter>();
			SWCable.Connect( zero, "Out", counter, "Clk" );
			counter.Increment( 1f );
			t.Near( counter.Evaluate( 0f ), 0f, "wait for clock" );
			zero.Out.Emit( zero ); zero.Out.Emit( zero );
			t.Near( counter.Evaluate( 0f ), 2f, "count short clock pulses" );
			var timer = new GameObject().AddComponent<SWTimer>();
			timer.Mode = SWTimeMode.Monostable;
			timer.Duration = 0.1f;
			SWCable.Connect( zero, "Out", timer, "Run" );
			zero.Out.Emit( zero );
			t.Near( timer.Evaluate( 0.05f ), 1f, "monostable captures pulse" );
			t.Near( timer.Evaluate( 0.1f ), 0f, "monostable expires" );
			var toggle = new GameObject().AddComponent<SWLatch>();
			toggle.Mode = SWLatchMode.Toggle;
			SWCable.Connect( a, "Out", toggle, "OnValue" );
			toggle.Clk( 1f );
			t.Near( toggle.Evaluate( 0f ), 10f, "wired toggle level" );
			var clock = new GameObject().AddComponent<SWClock>();
			var period = new GameObject().AddComponent<SWValue>();
			period.Out.Emit( period, 0.125f );
			SWCable.Connect( period, "Out", clock, "PulseTime" );
			SWCable.Connect( period, "Out", clock, "GapTime" );
			t.Near( clock.Evaluate( 0.125f ), 1f, "square high through pulse endpoint" );
			t.Near( clock.Evaluate( 0.125f ), 0f, "square gap endpoint" );
			SWCable.Connect( zero, "Out", clock, "Run" );
			t.Near( clock.Evaluate( 0.02f ), 0f, "clock stops on wired zero" );
			var delayed = new GameObject().AddComponent<SWDelay>();
			var trigger = new GameObject().AddComponent<SWValue>();
			SWCable.Connect( zero, "Out", delayed, "Delay" );
			SWCable.Connect( zero, "Out", delayed, "Hold" );
			SWCable.Connect( trigger, "Out", delayed, "Clk" );
			trigger.Out.Emit( trigger, 0.1f );
			trigger.Out.Emit( trigger, 0f );
			t.Near( delayed.Evaluate( 0.02f ), 1f, "zero delay sees short positive pulse" );
			t.Near( delayed.Evaluate( 0.02f ), 0f, "zero hold releases" );
			trigger.Out.Emit( trigger );
			delayed.Reset( 1f );
			t.Near( delayed.Evaluate( 0.02f ), 0f, "delay reset cancels pending pulse" );
			var button = new GameObject().AddComponent<SWButton>();
			var clicks = new GameObject().AddComponent<SWCounter>();
			var relay = new GameObject().AddComponent<SWRelay>();
			var bulb = GameObject.Clone( "entities/sents/lights/bulblight.prefab" ).GetComponent<PointLightEntity>();
			var level = new GameObject().AddComponent<SWValue>();
			// A saved device may lose its collider before its last cable update.
			level.DefaultHousing = 42;
			bulb.Brightness = 5f;
			level.Out.Emit( level, 12f );
			var wire = SWCable.Connect( level, "Out", bulb, "Brightness" );
			t.Near( bulb.Brightness, 12f, "light reads setting" );
			wire.Rebind();
			t.Near( bulb.Brightness, 12f, "rebind reapplies unchanged setting" );
			SWCable.Unlink( bulb, "Brightness" );
			t.Near( bulb.Brightness, 5f, "release restores setting" );
			SWCable.Connect( level, "Out", bulb, "Brightness" );
			bulb.Brightness = 9f;
			level.Out.Emit( level, 12f );
			t.Near( bulb.Brightness, 9f, "stable signal leaves external setting intact" );
			level.Out.Emit( level, 17f );
			SWCable.Unlink( bulb, "Brightness" );
			t.Near( bulb.Brightness, 9f, "release restores most recent outside change" );
			SWCable.Connect( level, "Out", bulb, "Brightness" );
			bulb.Brightness = 7f;
			SWCable.Unlink( bulb, "Brightness" );
			t.Near( bulb.Brightness, 7f, "release leaves outside setting intact" );
			SWCable.Connect( level, "Out", bulb, "Distance" );
			scene.GameTick( 0.02 );
			SWCable.Unlink( bulb, "Distance" );
			relay.NormalPosition = 1;
			SWCable.Connect( button, "Pressed", clicks, "Increment" );
			SWCable.Connect( clicks, "Out", relay, "1A" );
			SWCable.Connect( relay, "A", bulb, "On" );
			button.Contact( Vector3.Zero, true );
			for ( int i = 0; i < 6; i++ ) scene.GameTick( 0.02 );
			t.Check( bulb.On && clicks.Out.Value == 1f, "held button counts once through relay to light" );
			button.Contact( Vector3.Zero, false );
			clicks.Reset( 1f );
			for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
			t.Check( !bulb.On && clicks.Out.Value == 0f, "reset turns light off" );
		}
	}
	finally { scene.Destroy(); }
}
