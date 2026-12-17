void CheckCountingBoard( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var board = GameObject.Clone( "swire/examples/demo.prefab" );
			var clock = board.GetComponent<SWClock>();
			var counter = board.GetComponentInChildren<SWCounter>();
			var screen = board.GetComponentInChildren<SWScreen>();
			var lamp = board.GetComponentInChildren<SWIndicator>();
			t.Check( clock.Display.WorldRotation.Forward.z < -0.99f, "board label orientation" );
			t.Check( clock.Out.Connections.Count == 2, "fan out survives a prefab clone" );
			clock.Out.Emit( clock, 1f );
			clock.Out.Emit( clock, 1f );
			t.Near( counter.Evaluate( 0.02f ), 1f, "held increment" );
			t.Near( lamp.A, 1f, "drive indicator" );
			clock.Out.Emit( clock, 0f );
			t.Near( lamp.A, 0f, "release indicator" );
			clock.Out.Emit( clock, 1f );
			counter.Out.Emit( counter, counter.Evaluate( 0.02f ) );
			t.Near( screen.A, 2f, "read two edges" );
			for ( int i = 0; i < 80; i++ ) scene.GameTick( 0.02 );
			t.Near( counter.Reading, 3f, "automatic pulse" );
			t.Near( screen.First, counter.Reading, "screen follows counter" );
			t.Check( screen.Display.Text.Contains( "3" ), "screen text" );
			clock.Enabled = false;
			t.Near( lamp.A, 0f, "disabled output" );
			var second = GameObject.Clone( "swire/examples/demo.prefab" );
			var other = second.GetComponentInChildren<SWCounter>();
			second.GetComponent<SWClock>().Out.Emit( second.GetComponent<SWClock>(), 1f );
			t.Near( other.Evaluate( 0.02f ), 1f, "isolated board clone" );
			t.Near( counter.Evaluate( 0.02f ), 3f, "original board unchanged" );

			var dial = GameObject.Clone( "swire/examples/dial.prefab" );
			dial.WorldPosition = new Vector3( 100, 0, 0 );
			var chip = dial.GetComponent<SWExpression>();
			var face = dial.GetComponent<SWGraphics>();
			t.Check( chip.EGP == face, "graphics link survives a clone" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( chip.Problem == "" && chip.Reading > 0f, "dial program" );
			string captured = face.Frame;
			t.Check( captured.Length == 256 && captured[0] == 'E' && captured[112] == 'D', "circle and line" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( face.Frame != captured && face.Frame[0] == 'E', "moving hand, retained face" );
			chip.Code = "EGP:egpClear()\nEGP:egpBox(1,vec2(4,5),vec2(1,2))\nEGP:egpPos(1,vec2(12,13))\nEGP:egpColor(1,vec(5,20,30))";
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( face.Frame[0] == 'B' && face.Frame[5] == 'F' && face.Frame[112] == 'A', "replace display program" );
			t.Check( (int)face.Frame[1] == 1101, "EGP position" );
			chip.Code = "EGP:egpRemove(1)";
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( face.Frame[0] == 'A', "remove graphic" );
		}
	}
	finally { scene.Destroy(); }
}
