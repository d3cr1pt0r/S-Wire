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

			var chip = new GameObject().AddComponent<SW2Chip>();
			var face = GameObject.Clone( "swire/outputs/graphics.prefab" ).GetComponent<SWGraphics>();
			t.Check( chip.Upload( new SW2Documents().Template( "Dial" ) ), "upload E2 Dial example" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			var angle = new GameObject().AddComponent<SWScreen>();
			SWCable.Connect( chip, "Out", angle, "A" );
			SWCable.Connect( face, "EGP", chip, "Display" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			float firstAngle = angle.First;
			string captured = face.Frame;
			t.Check( chip.Problem == "" && captured.Length>4 && face.Item(1).Type=="Circle" && face.Item(15).Type=="Line", "dial draws after wiring" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( angle.First > firstAngle && face.Frame != captured && face.Item(1).Type=="Circle", "moving hand, retained face" );
			face.Clear();
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( face.HasObject( 1 ) && face.HasObject( 14 ) && face.HasObject( 17 ), "dial redraws after clear" );

			t.Check( chip.Upload( "[Input] Graphics Display; void OnTick(){ Display.egpClear(); Display.egpBox(1,vec2(4,5),vec2(1,2)); Display.egpPos(1,vec2(12,13)); Display.egpColor(1,vec(5,20,30)); }" ), "replace dial" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( face.Item(1).Type=="Box" && face.Item(1).Color.x==5 && !face.HasObject(15), "replace display program" );
			t.Check( face.Item(1).Pos.x==12, "EGP position" );
			t.Check( chip.Upload( "[Input] Graphics Display; void OnTick(){ Display.egpRemove(1); }" ), "upload removal" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( !face.HasObject(1), "remove graphic" );
		}
	}
	finally { scene.Destroy(); }
}
