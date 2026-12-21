void CheckWorldTips( SWChecks t )
{
	var options = new SWTipOptions();
	t.Check( options.Text && options.Outline, "world tip and outline default on" );
	var viewport = new Vector2( 1522, 902 );
	var pos = SWTipHud.Position( viewport, new Vector2(177,93), new Rect(580,405,120,91), default, 1f );
	t.Check( pos.x + 177 < 761 && pos.y + 93 < 405, "tip stays above the inputs" );
	var relayPos = SWTipHud.Position( viewport, new Vector2(361,160), new Rect(350,100,350,703), new Rect(822,364,72,174), 1f );
	t.Check( relayPos.x > 700 && relayPos.y + 160 < 364 && relayPos.x + 361 < viewport.x, "tip clears tall input and output lists" );
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var obj = new GameObject();
			var child = new GameObject();
			child.Parent = obj;
			t.Check( SWTipText.Target( child ) == null, "ordinary props have no world tip" );
			var button = obj.AddComponent<SWButton>();
			t.Check( SWTipText.Target( child ) == button, "child collider resolves the button" );
			t.Check( SWTipText.Title( button ) == "Wire Button [" + SWDevice.EntityNumber(obj) + "]", "button name and wire handle" );
			t.Check( SWTipText.Owner( button ) == "(World)", "map owner" );
			t.Check( SWTipText.Body( button ) == "(0 - 1) = 0", "button default overlay" );
			button.Touch( 0, 0, true );
			t.Check( SWTipText.Body( button ) == "(0 - 1) = 1", "pressed button overlay" );
			button.Caption = "Lift\nControl";
			button.OnValue = 15;
			button.OffValue = -5;
			t.Check( SWTipText.Title( button ).StartsWith("Lift Control [") && SWTipText.Body( button ) == "(-5 - 15) = 15", "custom name and levels" );
			button.Enabled = false;
			t.Check( SWTipText.Target( child ) == null, "disabled device has no world tip" );
			var dynamicButton = new GameObject().AddComponent<SWDynamicButton>();
			dynamicButton.OnValue = 13;
			dynamicButton.Touch( 0, 0, true );
			t.Check( SWTipText.Body( dynamicButton ) == "(0 - 13) = 13", "dynamic button shares the readout" );

			var weight = new GameObject().AddComponent<SWWeight>();
			weight.Out.Emit( weight, 27 );
			t.Check( SWTipText.Body( weight ) == "Weight: 27", "weight uses published mass" );
			var frozen = new SWPlaceWeight().CloneDevice().GetComponent<SWWeight>();
			frozen.Body.MotionEnabled = false;
			frozen.DefaultMass = 80;
			frozen.Out.Emit( frozen, frozen.Evaluate( 0.1f ) );
			t.Check( SWTipText.Body( frozen ) == "Weight: 80" && !frozen.Body.MotionEnabled, "frozen weight uses its mass override" );
			var gate = new GameObject().AddComponent<SWGate>();
			gate.A = 3;
			gate.B = 5;
			gate.Out.Emit( gate, 8 );
			t.Check( SWTipText.Title( gate ).StartsWith("Wire Gate ["), "gate title is independent of the operation" );
			t.Check( SWTipText.Body( gate ) == "Add(3, 5) = 8", "gate operation values" );
			gate.WireChanged( "A", true );
			gate.WireChanged( "H", true );
			gate.H = 7;
			gate.Out.Emit( gate, gate.Evaluate( 0.1f ) );
			t.Check( SWTipText.Body( gate ) == "Add(3, 7) = 10", "compact gate skips disconnected inputs" );
			gate.WireChanged( "A", false );
			gate.Out.Emit( gate, gate.Evaluate( 0.1f ) );
			t.Check( SWTipText.Body( gate ) == "Add(7, 0) = 7", "compact gate defaults missing operand to zero" );
			var gps = new GameObject().AddComponent<SWGps>();
			gps.WorldPosition = new Vector3( 1, 2, 3 );
			t.Check( SWTipText.Body( gps ) == "Position = 1.000, 2.000, 3.000", "GPS coordinates" );
			var chip = new GameObject().AddComponent<SW2Chip>();
			t.Check( SWTipText.Body( chip ) == chip.Status, "E2 status only" );
			var keypad = new GameObject().AddComponent<SWKeypad>();
			keypad.Combination = "7143";
			t.Check( !SWTipText.Body( keypad ).Contains("7143"), "no keypad secret in the tip" );
			var clock = new GameObject().AddComponent<SWClock>();
			clock.Out.Emit( clock, 7 );
			t.Check( SWTipText.Body( clock ).Contains("7") && clock.Out.Value == 7, "inspect without evaluating the circuit" );
		}
	}
	finally { scene.Destroy(); }
}
