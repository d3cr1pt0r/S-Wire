void CheckGuide( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var obj = new GameObject();
			var left = obj.AddComponent<SWConstants>();
			var right = new GameObject().AddComponent<SWConstants>();
			var gate = new GameObject().AddComponent<SWGate>();
			var screen = new GameObject().AddComponent<SWScreen>();
			left.ValueA = 2f;
			right.ValueA = 3f;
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

// Match the names used by real cables, including inherited and optional pins.
void SWCheckGuidePins( SWChecks t, SWGuide guide, string id, List<SWPin> pins, string page )
{
	foreach ( var pin in pins )
	{
		int matches = 0;
		foreach ( var row in guide.Rows )
			if ( row.Page == page && (", " + row.Names + ", ").Contains( ", " + pin.Name + ", " ) &&
				!string.IsNullOrWhiteSpace( row.Text ) ) matches++;
		t.Check( matches == 1, id + " " + page + " guide for " + pin.Name );
	}
}

void SWCheckGuide( SWChecks t, string id, Component subject, SWPorts ports )
{
	var guide = SWGuide.Build( id, subject );
	t.Check( !string.IsNullOrWhiteSpace( guide.Summary ) && guide.Rows.Any( r => r.Page == "Setup" ), id + " guide setup" );
	SWCheckGuidePins( t, guide, id, ports.Inputs, "Inputs" );
	SWCheckGuidePins( t, guide, id, ports.Outputs, "Outputs" );
	if ( subject is SWMemory || subject is SW2Chip || ports.Outputs.Any( p => p.Name == "Memory" && p.Reference ) )
		t.Check( guide.Rows.Any( r => r.Page == "Memory" && !string.IsNullOrWhiteSpace( r.Text ) ), id + " memory page" );
}

void CheckComponentHelp( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var obj = new GameObject();
			var screen = obj.AddComponent<ScreenPanel>();
			var panel = screen.GetPanel();
			var tab = panel.AddChild<SWTab>();
			var tool = new GameObject().AddComponent<SWPlaceDigital>();
			tab.Present( tool );
			var help = tab.Descendants.OfType<SWHelp>().First();
			t.Check( help.Page == "" && !help.Descendants.Any( p => p.HasClass( "guide-row" ) ), "guide starts collapsed" );
			help.Toggle();
			t.Check( help.Page == "Setup" && help.Descendants.OfType<SWHelpAction>().Count() == 5, "digital setup and four tabs" );
			help.ShowPage( "Inputs" );
			t.Check( help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "PixelG" ), "digital pen guide" );
			help.ShowPage( "Memory" );
			var example = help.Descendants.OfType<SWHelpAction>().First( b => b.Code != null ).Code;
			t.Check( help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == example ), "screen guide offers the displayed program" );
			t.Check( help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.Contains("1048575") ) &&
				!help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "PixelG" ), "switch to register reference" );
			help.Toggle();
			t.Check( !help.Descendants.Any( p => p.HasClass( "guide-row" ) ), "collapse releases long guide" );
			var gate = new GameObject().AddComponent<SWGate>();
			tab.Inspect( gate.GameObject );
			help = tab.Descendants.OfType<SWHelp>().First();
			help.Toggle();
			gate.Operation = SWBinaryOp.Divide;
			help.Tick();
			t.Check( help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.Contains("Divide A by B") ), "inspected gate follows operation" );
			var chip = new GameObject().AddComponent<SW2Chip>();
			tab.Inspect( chip.GameObject );
			help = tab.Descendants.OfType<SWHelp>().First();
			help.Toggle();
			help.ShowPage( "Inputs" );
			t.Check( chip.Upload( example ), "digital guide program" );
			help.Tick();
			t.Check( help.Page == "Inputs" && help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "Screen" ), "guide follows uploaded ports" );
			var digital = new GameObject().AddComponent<SWDigital>();
			SWCable.Connect( digital, "Memory", chip, "Screen" );
			digital.Clk( 0f );
			for ( int i=0; i<5; i++ ) scene.GameTick( 0.02 );
			t.Check( chip.Problem == "" && digital.Read(0) == 65280 && digital.Read(1048569) == 2 &&
				SWPorts.Find( chip, "Width", true ).Port.Value == 32, "guide writes a green pixel even with Clk low" );
			chip.WorldPosition = digital.WorldPosition + Vector3.Forward * 8193;
			digital.WriteCell( 1048573, 16 );
			digital.WriteCell( 0, 0 );
			for ( int i=0; i<5; i++ ) scene.GameTick( 0.02 );
			t.Check( digital.Read(0) == 0 && SWPorts.Find( chip, "Width", true ).Port.Value == 16, "remote read succeeds beyond the E2 write limit" );
			chip.WorldPosition = digital.WorldPosition + Vector3.Forward * 8192;
			for ( int i=0; i<5; i++ ) scene.GameTick( 0.02 );
			t.Check( digital.Read(0) == 65280, "screen writes resume at 8192 units" );

			var console = new GameObject().AddComponent<SWConsole>();
			var lcd = new GameObject().AddComponent<SWLcd>();
			foreach ( var display in new SWMemoryEndpoint[] { console, lcd } )
			{
				string toolId = SWCatalog.ToolFor( display.GameObject );
				var program = SWGuide.Build( toolId, display ).Rows.First( r => r.Example != null ).Example;
				var writer = new GameObject().AddComponent<SW2Chip>();
				t.Check( writer.Upload( program ), toolId + " guide program" );
				SWCable.Connect( display, "Memory", writer, "Screen" );
				for ( int i=0; i<5; i++ ) scene.GameTick( 0.02 );
				t.Check( writer.Problem == "", toolId + " guide runs" );
			}
			t.Check( console.Read(2048) == 65 && console.Read(2049) == 90, "guide writes colored A" );
			t.Check( lcd.Read(0) == 72 && lcd.Read(1) == 73, "guide writes HI" );

			var ranger = new GameObject().AddComponent<SWRanger>();
			ranger.OutputColour = ranger.OutputIds = ranger.OutputMotion = true;
			ranger.ExposeWirelink = true;
			var relay = new GameObject().AddComponent<SWRelay>();
			relay.Poles = 8;
			relay.Throws = 10;
			var bank = new GameObject().AddComponent<SWConstants>();
			bank.Value2 = bank.Value3 = bank.Value4 = "1";
			tab.Inspect( bank.GameObject );
			help = tab.Descendants.OfType<SWHelp>().First();
			help.Toggle();
			help.ShowPage( "Outputs" );
			bank.OutputNames = "speed, torque";
			help.Tick();
			t.Check( help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.Contains( "A speed, B torque" ) ), "guide follows Constant Value labels" );
			bank.ExposeWirelink = true;
			help.Tick();
			t.Check( help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "Wirelink" ), "guide describes added Wirelink" );
			var panelDevice = new GameObject().AddComponent<SWInteractiveProp>();
			panelDevice.ButtonCount = panelDevice.SwitchCount = panelDevice.KnobCount = 16;
			var receiver = new GameObject().AddComponent<SWTextReceiver>();
			receiver.Matches = string.Join( "\n", Enumerable.Range(1,24) );
			new GameObject().AddComponent<SWFinder>().MaxTargets = 10;
			new GameObject().AddComponent<SWRadio>().Signals = 32;
			new GameObject().AddComponent<SWWheel>();
			foreach ( var device in scene.GetAllComponents<SWDevice>() )
			{
				string id = SWCatalog.ToolFor( device.GameObject );
				if ( id != "" ) SWCheckGuide( t, id, device, device.Pins() );
			}
			foreach ( string id in new string[] { "SWWiringTool", "SWDebugger", "SWPointer", "SWWirelinkTool" } )
				t.Check( !string.IsNullOrEmpty( SWGuide.Build( id, null ).Summary ), id + " tool guide" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckClockHelp( SWChecks t, SWPlaceClock place, SWClock clock, SWWave[] waves )
{
	var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
	var q = panel.AddChild<SWTab>();
	var inspector = panel.AddChild<SWTab>();
	q.Present( place );
	inspector.Inspect( clock.GameObject );
	var preview = q.Descendants.OfType<SWHelp>().First();
	var live = inspector.Descendants.OfType<SWHelp>().First();
	preview.Toggle();
	live.Toggle();
	preview.ShowPage( "Inputs" );
	live.ShowPage( "Inputs" );
	place.Copy( clock );
	foreach ( var wave in waves )
	{
		var old = clock.Wave;
		place.Wave = wave;
		preview.Tick();
		t.Check( clock.Wave == old, "Clock Q preview leaves inspector alone" );
		clock.Wave = wave;
		live.Tick();
		string example = wave == SWWave.Saw ? "SlopeRaiseTime" : wave == SWWave.Square ? "PulseTime" :
			wave == SWWave.Pulse ? "TickTime" : wave == SWWave.Triangle ? "straight" : "smooth";
		foreach ( var help in new SWHelp[] { preview, live } )
		{
			var labels = help.Descendants.OfType<Sandbox.UI.Label>();
			t.Check( help.Page == "Inputs" && labels.Any( l => l.HasClass( "guide-summary" ) && l.Text.Contains( wave.ToString() ) ) &&
				string.Join( ",", labels.Where( l => l.HasClass( "guide-key" ) ).Select( l => l.Text ) ) == ClockInputs( wave ), "Clock open help " + wave );
		}
		foreach ( var subject in new Component[] { place, clock } )
		{
			var guide = SWGuide.Build( "SWPlaceClock", subject );
			SWCheckGuide( t, "SWPlaceClock", subject, clock.Pins() );
			t.Check( guide.Rows.Any( r => r.Title == "Try it" && r.Text.Contains( example ) ) &&
				guide.Rows.Any( r => r.Title == "Out" && r.Text.Contains( wave.ToString() ) ) &&
				guide.Rows.Count( r => r.Page == "Outputs" ) == 1 && !guide.Rows.Any( r => r.Page == "Memory" ), "Clock example and result " + wave );
		}
	}
	preview.Toggle();
	place.Wave = SWWave.Saw;
	preview.Tick();
	t.Check( preview.Page == "", "Clock preview stays closed" );
	live.ShowPage( "Setup" );
	var summary = live.Descendants.OfType<Sandbox.UI.Label>().First( l => l.HasClass( "guide-summary" ) );
	clock.Duty = 0.75f;
	live.Tick();
	t.Check( summary.IsValid() && live.Descendants.Contains( summary ), "Clock ignores Square duty when showing Sine" );
	clock.Seconds = 7;
	clock.FreeRunning = false;
	live.Tick();
	t.Check( live.Page == "Setup" && live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.Contains( "cycle is 7" ) ) &&
		live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.Contains( "Free Running is off" ) ), "Clock setup follows effective settings" );
	live.ShowPage( "Outputs" );
	clock.ExposeWirelink = true;
	live.Tick();
	t.Check( live.Page == "Outputs" && live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "Wirelink" ), "Clock optional Wirelink" );
}

void CheckGateHelp( SWChecks t, SWPlaceGate place, SWGate gate )
{
	var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
	var q = panel.AddChild<SWTab>();
	var inspector = panel.AddChild<SWTab>();
	q.Present( place );
	inspector.Inspect( gate.GameObject );
	var preview = q.Descendants.OfType<SWHelp>().First();
	var live = inspector.Descendants.OfType<SWHelp>().First();
	preview.Toggle();
	live.Toggle();
	live.ShowPage( "Inputs" );
	var left = new GameObject().AddComponent<SWValue>();
	var right = new GameObject().AddComponent<SWValue>();
	var actions = new SWBinaryOp[] {
		SWBinaryOp.Add, SWBinaryOp.Multiply, SWBinaryOp.Min, SWBinaryOp.Max, SWBinaryOp.Average,
		SWBinaryOp.And, SWBinaryOp.Or, SWBinaryOp.Xor, SWBinaryOp.Nand, SWBinaryOp.Nor, SWBinaryOp.Xnor,
		SWBinaryOp.Subtract, SWBinaryOp.Divide, SWBinaryOp.Modulo, SWBinaryOp.Power, SWBinaryOp.Round, SWBinaryOp.Percent, SWBinaryOp.AndAdd,
		SWBinaryOp.Equal, SWBinaryOp.NotEqual, SWBinaryOp.Less, SWBinaryOp.Greater, SWBinaryOp.LessOrEqual, SWBinaryOp.GreaterOrEqual,
		SWBinaryOp.BitAnd, SWBinaryOp.BitOr, SWBinaryOp.BitXor, SWBinaryOp.ShiftLeft, SWBinaryOp.ShiftRight,
		SWBinaryOp.Atan2, SWBinaryOp.AngleDifference, SWBinaryOp.AngleDifferenceDegrees, SWBinaryOp.Random };
	var results = new float[] { 5,6,2,3,2.5f, 1,1,0,0,0,1, -1,2,1,8,2.6f,75,5, 0,1,1,0,1,0, 2,3,1,12,3, 1.5708f,-1,20,0 };
	for ( int i = 0; i < actions.Length; i++ )
	{
		var op = actions[i];
		var old = gate.Operation;
		q.PickGate( "SWPlaceGate", (int)op );
		preview.Tick();
		t.Check( gate.Operation == old && place.Operation == op, "Gate Q preview " + op );
		gate.Operation = op;
		live.Tick();
		string names = GateInputs( op );
		var pins = gate.Pins();
		t.Check( string.Join( ",", pins.Inputs.Select( x => x.Name ) ) == names &&
			pins.Inputs.All( x => x.Kind == SWLink.Number && !x.Reference ) && pins.Outputs.Count == 1 &&
			pins.Outputs[0].Name == "Out" && pins.Outputs[0].Port == gate.Out && pins.Outputs[0].Kind == SWLink.Number, "Gate exact ports " + op );
		string expected = op == SWBinaryOp.Random ? "a number between 2 and 3" :
			op == SWBinaryOp.Atan2 ? "about 1.5708 radians" : SWMath.Format( results[i] );
		var guide = SWGuide.Build( "SWPlaceGate", place );
		string example = guide.Rows.First( r => r.Title == "Try it" ).Text;
		t.Check( preview.Page == "Setup" && example.Contains( "Out" ) && example.Contains( "see " + expected ) &&
			preview.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == example ), "Gate open example " + op );
		t.Check( live.Page == "Inputs" && live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.HasClass( "guide-summary" ) && l.Text == guide.Summary ) &&
			string.Join( ",", live.Descendants.OfType<Sandbox.UI.Label>().Where( l => l.HasClass( "guide-key" ) ).Select( l => l.Text ) ).Replace( " ", "" ) == names,
			"Gate open inspector " + op );
		foreach ( var subject in new Component[] { place, gate } )
		{
			var view = SWGuide.Build( "SWPlaceGate", subject );
			SWCheckGuide( t, "SWPlaceGate", subject, pins );
			t.Check( string.Join( ",", view.Rows.Where( r => r.Page == "Inputs" ).Select( r => r.Names ) ).Replace( " ", "" ) == names &&
				view.Rows.Count( r => r.Page == "Outputs" ) == 1 && !view.Rows.Any( r => r.Page == "Memory" ) &&
				view.Rows.Any( r => r.Title == "Try it" && r.Text == example ) &&
				view.Rows.Any( r => r.Title == "Out" && r.Text.Contains( "sends " + expected ) ) &&
				view.Summary.Replace( " ", "" ).ToLowerInvariant().Contains( op.ToString().ToLowerInvariant() ), "Gate help " + op );
		}
		float a = 2, b = 3;
		switch ( op )
		{
			case SWBinaryOp.Divide: a = 6; break;
			case SWBinaryOp.Modulo: a = 7; break;
			case SWBinaryOp.Round: a = 2.56f; b = 1; break;
			case SWBinaryOp.Percent: a = 3; b = 4; break;
			case SWBinaryOp.ShiftLeft: case SWBinaryOp.ShiftRight: a = 6; b = 1; break;
			case SWBinaryOp.Atan2: a = 1; b = 0; break;
			case SWBinaryOp.AngleDifferenceDegrees: a = 10; b = 350; break;
		}
		left.Out.Emit( left, a );
		right.Out.Emit( right, b );
		SWCable.Connect( left, "Out", gate, names.Split( ',' )[0] );
		SWCable.Connect( right, "Out", gate, names.Split( ',' )[1] );
		float result = gate.Evaluate( 0.02f );
		if ( op == SWBinaryOp.Random ) t.Check( result >= 2 && result <= 3, "Gate random bounds" );
		else t.Near( result, results[i], "Gate example result " + op );
	}
	preview.Toggle();
	place.Operation = SWBinaryOp.Add;
	preview.Tick();
	t.Check( preview.Page == "", "Gate collapsed preview" );
	live.ShowPage( "Outputs" );
	gate.ExposeWirelink = true;
	live.Tick();
	t.Check( live.Page == "Outputs" && live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "Wirelink" ), "Gate optional Wirelink" );
}

// Independent order from gmod_wire_sensor.Setup plus the permanent S&Wire pins.
string BeaconOutputs( int mask )
{
	string outputs = "";
	if ( mask == 0 || (mask & 1) != 0 ) outputs += "Distance,";
	if ( (mask & 2) != 0 ) outputs += "X,Y,Z,";
	if ( (mask & 4) != 0 ) outputs += "Bearing,Elevation,";
	if ( (mask & 8) != 0 ) outputs += "World_X,World_Y,World_Z,";
	if ( (mask & 16) != 0 ) outputs += "Direction_X,Direction_Y,Direction_Z,";
	if ( (mask & 32) != 0 ) outputs += "Velocity_X,Velocity_Y,Velocity_Z,";
	return outputs + "Magnitude,Offset,Found,Arrived";
}

void BeaconChoices( SWPlaceBeacon tool, int mask )
{
	tool.OutputDistance = (mask & 1) != 0;
	tool.OutputRelative = (mask & 2) != 0;
	tool.OutputAngles = (mask & 4) != 0;
	tool.OutputWorld = (mask & 8) != 0;
	tool.OutputDirection = (mask & 16) != 0;
	tool.OutputVelocity = (mask & 32) != 0;
}

void CheckBeaconHelp( SWChecks t, SWPlaceBeacon tool, SWBeacon sensor )
{
	var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
	var q = panel.AddChild<SWTab>();
	var inspector = panel.AddChild<SWTab>();
	q.Present( tool );
	inspector.Inspect( sensor.GameObject );
	var preview = q.Descendants.OfType<SWHelp>().First();
	var live = inspector.Descendants.OfType<SWHelp>().First();
	preview.Toggle();
	live.Toggle();
	live.ShowPage( "Outputs" );
	for ( int i = 0; i < 64; i++ )
	{
		int before = sensor.PortLayout;
		BeaconChoices( tool, i );
		preview.Tick();
		t.Check( sensor.PortLayout == before, "Beacon preview leaves device alone " + i );
		tool.Build( sensor.GameObject, Transform.Zero, false, false, tool.Settings() );
		live.Tick();
		var pins = sensor.Pins();
		string outputs = BeaconOutputs( i );
		t.Check( pins.Inputs.Count == 2 && pins.Inputs[0].Name == "Target" && pins.Inputs[0].Kind == SWLink.Vector &&
			pins.Inputs[0].BeaconInput && pins.Inputs[1].Name == "Restart" && pins.Inputs[1].Kind == SWLink.Number &&
			string.Join( ",", pins.Outputs.Select( x => x.Name ) ) == outputs &&
			pins.Outputs.All( x => x.Kind == SWLink.Number && x.Reference == (x.Name == "Offset") && (x.Reference || x.Port != null) ), "Beacon ordered pins " + i );
		var guide = SWGuide.Build( "SWPlaceBeacon", tool );
		var example = guide.Rows.First( r => r.Title == "Try it" ).Text;
		t.Check( preview.Page == "Setup" && example.Contains( "Locator 100 units ahead" ) &&
			example.Contains( "Screen A to " + outputs.Split( ',' )[0] + "." ) && example.Contains( "read" ) &&
			preview.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == example ), "Beacon Q example " + i );
		t.Check( live.Page == "Outputs" && live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.HasClass( "guide-summary" ) && l.Text == guide.Summary ) &&
			string.Join( ",", live.Descendants.OfType<Sandbox.UI.Label>().Where( l => l.HasClass( "guide-key" ) ).Select( l => l.Text ) ).Replace( " ", "" ) == outputs, "Beacon inspector " + i );
		foreach ( var subject in new Component[] { tool, sensor } )
		{
			var view = SWGuide.Build( "SWPlaceBeacon", subject );
			SWCheckGuide( t, "SWPlaceBeacon", subject, pins );
			t.Check( string.Join( ",", view.Rows.Where( r => r.Page == "Inputs" ).Select( r => r.Names ) ) == "Target,Restart" &&
				string.Join( ",", view.Rows.Where( r => r.Page == "Outputs" ).Select( r => r.Names ) ).Replace( " ", "" ) == outputs &&
				!view.Rows.Any( r => r.Page == "Memory" ) && view.Rows.Any( r => r.Title == "Try it" && r.Text == example ), "Beacon exact guide " + i );
		}
	}
	var same = sensor.Pins();
	tool.NormalizeDirection = sensor.NormalizeDirection = true;
	tool.NormalizeVelocity = sensor.NormalizeVelocity = true;
	preview.Tick();
	live.Tick();
	t.Check( same == sensor.Pins() && preview.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.Contains( "Direction_X reads 1." ) && l.Text.Contains( "then 1 at 20" ) ) &&
		live.Descendants.OfType<Sandbox.UI.Label>().Count( l => l.Text.Contains( "length 1" ) ) == 2, "Beacon normalizing updates text only" );
	tool.AutoFind = true;
	tool.MaxRange = 432;
	preview.Tick();
	t.Check( preview.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text.Contains( "432 units" ) ), "Beacon preview search range" );
	preview.Toggle();
	tool.Copy( sensor );
	preview.Tick();
	sensor.ExposeWirelink = true;
	live.Tick();
	t.Check( preview.Page == "" && live.Page == "Outputs" && live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == "Wirelink" ), "Beacon collapsed Q and live Wirelink" );
	sensor.ExposeWirelink = false;
}

// Compare both directions, including obsolete rows that active-pin checks miss.
string ModePins( List<SWPin> pins )
{
	return string.Join( ",", pins.Select( p => p.Name + (p.Kind == SWLink.Number ? "" : "/" + p.Kind) ) );
}

void CheckModeGuide( SWChecks t, SWPlacement place, SWDevice device, SWHelp preview, SWHelp live,
	string inputs, string outputs, string title, string example )
{
	var pins = device.Pins();
	string id = place.ToolId;
	t.Check( ModePins( pins.Inputs ) == inputs && ModePins( pins.Outputs ) == outputs, id + " layout " + title + " " + ModePins( pins.Inputs ) + " -> " + ModePins( pins.Outputs ) );
	var q = SWGuide.Build( id, place );
	foreach ( var subject in new Component[] { place, device } )
	{
		var view = SWGuide.Build( id, subject );
		SWCheckGuide( t, id, subject, pins );
		var help = subject == place ? preview : live;
		help.Tick();
		t.Check( view.Summary == q.Summary && view.Summary.Contains( title ) &&
			help.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == view.Summary ), id + " live summary " + title );
		t.Check( view.Rows.Any( r => r.Title == "Try it" && r.Text.Contains( example ) ), id + " example " + title );
		foreach ( var row in view.Rows )
		{
			if ( row.Page != "Inputs" && row.Page != "Outputs" ) continue;
			foreach ( string name in row.Names.Split( ',' ) )
				t.Check( SWPorts.Find( device, name.Trim(), row.Page == "Outputs" ) != null, id + " obsolete " + row.Page + " " + name );
		}
	}
}
