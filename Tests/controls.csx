
void CheckControls( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var dual = new GameObject().AddComponent<SWDualInput>();
			dual.PositiveValue = 15f; dual.NegativeValue = 3f; dual.OffValue = 4f;
			t.Check( dual.Level( 1f ) == 15f && dual.Level( -1f ) == 3f && dual.Evaluate( 0.02f ) == 4f, "dual values" );
			var values = new GameObject().AddComponent<SWConstants>();
			values.ValueH = 19f;
			values.OutputNames = "Height, Width";
			var output = SWPorts.Find( values, "A", true );
			t.Check( output.Label( values ) == "A Height", "bank output label" );
			values.OutputNames = "Length";
			t.Check( output.Label( values ) == "A Length" && output.Name == "A", "renaming keeps wires stable" );
			values.Evaluate( 0.02f );
			t.Check( values.H.Value == 19f && values.Text == "Wire", "value bank" );
			var button = new GameObject().AddComponent<SWDynamicButton>();
			t.Check( button is Component.IPressable, "dynamic button registered" );
			button.Contact( Vector3.Zero, true );
			t.Near( button.Evaluate( 0.02f ), 1f, "hold button" );
			button.Contact( Vector3.Zero, false );
			t.Near( button.Evaluate( 0.02f ), 0f, "release button" );
			button.Toggle = true;
			button.Contact( Vector3.Zero, true );
			button.Contact( Vector3.Zero, true );
			button.Contact( Vector3.Zero, false );
			t.Near( button.Evaluate( 0.02f ), 1f, "toggle once per use" );
			var lever = new GameObject().AddComponent<SWLever>();
			lever.Maximum = 10f;
			lever.Contact( Vector3.Zero, true );
			t.Near( lever.Evaluate( 0.02f ), 5f, "lever midpoint" );
			var tablet = new GameObject().AddComponent<SWTablet>();
			tablet.Contact( new Vector3( 0.6f, -9.25f, 3f ), true );
			tablet.Evaluate( 0.02f );
			t.Check( tablet.X.Value == 1f && tablet.Y.Value == 0.5f && tablet.Use.Value == 1f, "tablet coordinates" );
			var pad = new GameObject().AddComponent<SWKeypad>();
			pad.Combination = "1";
			pad.SecureMode = true;
			pad.Touch( 0.1f, 0.1f, true );
			t.Check( pad.Readout == "*", "masked digit" );
			pad.Touch( 0.9f, 0.9f, true );
			t.Near( pad.Evaluate( 0.02f ), 1f, "keypad accepts" );
			pad.Touch( 0.9f, 0.9f, true );
			t.Check( pad.Evaluate( 1.8f ) == 1f && pad.Valid.Value == 1f, "result locks input" );
			t.Check( pad.Evaluate( 0.2f ) == 0f && pad.Valid.Value == 0f, "keypad expires" );
			pad.Touch( 0.9f, 0.9f, true );
			t.Near( pad.Evaluate( 0.02f ), -1f, "keypad rejects" );
			var numbers = new GameObject().AddComponent<SWNumpad>();
			var signal = new GameObject().AddComponent<SWKeyOutput>();
			signal.Key = 8;
			signal.A = 1f;
			var screen = new GameObject().AddComponent<SWScreen>();
			SWCable.Connect( numbers, "Key8", screen, "A" );
			signal.Evaluate( 0.02f );
			numbers.Evaluate( 0.02f );
			t.Near( screen.A, 1f, "numpad signal" );
			signal.A = 0f;
			numbers.Evaluate( 0.02f );
			t.Near( screen.A, 0f, "numpad release" );
			signal.Evaluate( 0.02f );
			signal.Key = 12;
			signal.A = 1f;
			signal.Evaluate( 0.02f );
			SWCable.Connect( numbers, "Plus", screen, "B" );
			numbers.OnValue = 9f;
			numbers.OffValue = -1f;
			numbers.Touch( 0.1f, 0.1f, true );
			numbers.Evaluate( 0.02f );
			t.Check( numbers.Readout == "1+" && screen.B == 9f && screen.A == -1f, "simultaneous physical and virtual keys" );
			signal.Enabled = false;
			numbers.Evaluate( 0.02f );
			t.Near( screen.B, -1f, "disabled virtual key releases" );
			var keyboard = new GameObject().AddComponent<SWKeyboard>();
			var receiver = new GameObject().AddComponent<SWTextReceiver>();
			var display = new GameObject().AddComponent<SWTextScreen>();
			SWCable.Connect( receiver, "Message", display, "Source" );
			receiver.Prefix = "chip";
			keyboard.Publish( "chip 1", true );
			keyboard.Publish( "other", true );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( display.Content == "chip 1", "submitted text, prefix and string link" );
			var remote = GameObject.Clone( "swire/controls/dynamic_button.prefab" ).GetComponent<SWDynamicButton>();
			remote.WorldPosition = Vector3.Up * 45f;
			remote.GetComponent<Rigidbody>().MotionEnabled = false;
			var user = new GameObject().AddComponent<SWUser>();
			SWCable.Connect( remote, "Out", screen, "B" );
			user.Fire();
			t.Near( user.Evaluate( 0.02f ), 1f, "use trace" );
			scene.GameTick( 0.02 );
			t.Near( screen.B, 1f, "user activation reaches another chip" );
			for ( int i = 0; i < 24; i++ ) scene.GameTick( 0.02 );
			t.Near( screen.B, 0f, "user activation released" );
		}
	}
	finally { scene.Destroy(); }
}
