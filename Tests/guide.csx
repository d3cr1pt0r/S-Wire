void CheckGuide( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var obj = new GameObject();
			var left = obj.AddComponent<SWValue>();
			var right = new GameObject().AddComponent<SWValue>();
			var gate = new GameObject().AddComponent<SWGate>();
			var screen = new GameObject().AddComponent<SWScreen>();
			left.Value = 2f;
			right.Value = 3f;
			SWCable.Connect( left, "Out", gate, "A" );
			SWCable.Connect( right, "Out", gate, "B" );
			SWCable.Connect( gate, "Out", screen, "A" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Near( screen.First, 5f, "first circuit addition" );
			gate.Operation = SWBinaryOp.Multiply;
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Near( screen.First, 6f, "first circuit multiplication" );

			var chip = obj.AddComponent<SWExpression>();
			chip.Code = GUIDE_SUM;
			chip.Clocked = true;
			chip.A = 3f;
			chip.B = 1f;
			chip.Clk();
			t.Near( chip.Evaluate( 0.02f ), 7f, "guide first pulse" );
			chip.Clk();
			t.Near( chip.Evaluate( 0.02f ), 13f, "guide second pulse" );
			chip.B = 0f;
			chip.Clk();
			t.Near( chip.Evaluate( 0.02f ), 1f, "guide reset" );

			var graphics = GameObject.Clone( "swire/outputs/graphics.prefab" ).GetComponent<SWGraphics>();
			chip.Code = GUIDE_DRAW;
			chip.Clocked = false;
			chip.EGP = graphics;
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( chip.Problem == "", "guide EGP compilation" );
			t.Check( graphics.Frame[0] == 'C' && graphics.Frame[8] == 'E', "guide outline and circle" );
			t.Check( (int)graphics.Frame[9] == 1149, "guide clamp" );
			chip.A = 270f;
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( (int)graphics.Frame[9] == 1359, "guide move circle" );
		}
	}
	finally { scene.Destroy(); }
}
