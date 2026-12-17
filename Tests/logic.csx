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
	t.Check( !rom.WriteCell( 1f, 9f ), "read-only ROM" );
	rom.Values = "2";
	t.Near( rom.Read( 1f ), 0f, "ROM edit discards old values" );
	var ramp = new SWAdvancedInput();
	ramp.StartValue = 7f;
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

void CheckProgram( SWChecks t )
{
	var p = new SWProgram();
	p.Compile( "@inputs A B\n@outputs Out X Y Z\n@persist Acc\nAcc += A\nOut = Acc * 2 + sin( 90 )\nX = B > 0 ? 1 : 0\nY = $A\nZ = first()" );
	t.Check( p.Error == "", "compile expression" );
	p.Run( 3f, 4f, 0f, 0f, 0.02f );
	t.Near( p.Output( 0 ), 7f, "initial expression" );
	t.Near( p.Output( 1 ), 1f, "conditional true" );
	t.Near( p.Output( 3 ), 1f, "first" );
	p.Run( 5f, 0f, 0f, 0f, 0.02f );
	t.Near( p.Output( 0 ), 17f, "persistent state" );
	t.Near( p.Output( 1 ), 0f, "conditional false" );
	t.Near( p.Output( 2 ), 2f, "input delta" );
	t.Near( p.Output( 3 ), 0f, "later" );
	var bad = new SWProgram();
	bad.Compile( "Out = (1 + 2" );
	t.Check( bad.Error != "", "bad parenthesis" );
	var deep = new SWProgram();
	deep.Compile( "Out = ------------------------1" );
	t.Check( deep.Error != "", "depth guard" );
	var unknown = new SWProgram();
	unknown.Compile( "Out = other(1)" );
	t.Check( unknown.Error != "", "unknown function" );
	var chip = new SWExpression();
	chip.A = 9f; chip.B = 1f;
	chip.Clocked = true;
	t.Near( chip.Evaluate( 0.02f ), 0f, "clocked expression idle" );
	chip.Clk();
	t.Near( chip.Evaluate( 0.02f ), 10f, "clocked expression pulse" );
	chip.Code = "Out = 3 +";
	t.Near( chip.Evaluate( 0.02f ), 0f, "invalid replacement clears output" );
	t.Check( chip.Problem != "", "fault diagnostic" );
	var branches = new SWProgram();
	branches.Compile( "if (A > 0) { I = A\nwhile (I > 0) { Out += I\nI-- } }\nelseif (A == 0) { Out++ } else { Out = -1 }\nX = 9" );
	t.Check( branches.Error == "", "compile branches and loop" );
	branches.Run( 5f, 0f, 0f, 0f, 0.02f );
	t.Near( branches.Output( 0 ), 15f, "bounded sum" );
	t.Near( branches.Output( 1 ), 9f, "continue after conditional" );
	branches.Run( 0f, 0f, 0f, 0f, 0.02f );
	t.Near( branches.Output( 0 ), 1f, "elseif" );
	branches.Run( -2f, 0f, 0f, 0f, 0.02f );
	t.Near( branches.Output( 0 ), -1f, "else" );
	chip.Clocked = false;
	chip.Code = "Out = 4\nwhile (1) { X++ }";
	t.Near( chip.Evaluate( 0.02f ), 0f, "infinite loop clears outputs" );
	t.Check( chip.Problem == "Instruction limit", "infinite loop quota" );
	chip.Code = "Out = 7";
	t.Near( chip.Evaluate( 0.02f ), 7f, "recovery after quota" );
	chip.Code = "if (1) { Out = 4";
	chip.Evaluate( 0.02f );
	t.Check( chip.Problem != "", "reject missing brace" );
}
