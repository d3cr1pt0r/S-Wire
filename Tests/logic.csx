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
	timer.Hold = 1f;
	t.Near( timer.Evaluate( 0.5f ), 0.1f, "timer hold" );
	timer.Reset( 1f );
	t.Near( timer.Evaluate( 0.02f ), 0f, "timer reset" );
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

void CheckBasicGates( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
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
			SWCable.Connect( b, "Out", gate, "H" );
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
			b.Out.Emit( b, 12f );
			gate.Operation = SWBinaryOp.Average;
			t.Near( gate.Evaluate( 0f ), 11f, "restore live extra inputs after edit" );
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
