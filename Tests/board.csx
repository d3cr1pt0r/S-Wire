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
		}
	}
	finally { scene.Destroy(); }
}
