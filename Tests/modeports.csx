// Independent fixtures from wiremod/wire d2535e0. See Docs/ModePortEvidence.md.
void CheckLatchModes( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var place = new GameObject().AddComponent<SWPlaceLatch>();
			var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
			var d = root.GetComponent<SWLatch>();
			t.Check( d.Mode == SWLatchMode.Latch && d.OnValue == 1 && d.OffValue == 0 && d.BodyId == 38, "Latch defaults" );
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var preview = panel.AddChild<SWHelp>();
			var live = panel.AddChild<SWHelp>();
			preview.Bind( place.ToolId, place, "Inputs" );
			live.Bind( place.ToolId, d, "Inputs" );
			var high = new GameObject().AddComponent<SWValue>();
			high.Out.Emit( high, 1 );
			var zero = new GameObject().AddComponent<SWValue>();
			var sink = new GameObject().AddComponent<SWIndicator>();
			var first = SWCable.Connect( d, "Out", sink, "A" );
			SWCable.Connect( d, "Out", new GameObject().AddComponent<SWIndicator>(), "A" );
			string[] inputs = { "Data,Clk", "Data,Clk", "S,R", "S,R", "Clk,OnValue,OffValue", "Clk,OnValue,OffValue,While" };
			string[] examples = { "stays 4", "follows to 7", "stays 1", "becomes 0", "second", "While to 1" };
			for ( int i = 0; i < 6; i++ )
			for ( int j = 0; j < 6; j++ )
			{
				d.Mode = (SWLatchMode)i;
				var wires = new Dictionary<string, SWCable>();
				foreach ( string name in inputs[i].Split( ',' ) )
				{
					var c = SWCable.Connect( name == "OffValue" ? zero : high, "Out", d, name );
					wires[name] = c;
					c.Anchors.Add( root );
					c.Offsets.Add( Vector3.Up );
				}
				place.Mode = (SWLatchMode)j;
				preview.Tick();
				t.Check( d.Mode == (SWLatchMode)i, "Latch preview isolation" );
				place.Build( root, Transform.Zero, false, false, place.Settings() );
				CheckModeGuide( t, place, d, preview, live, inputs[j], "Out", j == 5 ? "Toggle While" : place.Mode.ToString(), examples[j] );
				foreach ( var pair in wires )
				{
					bool keep = inputs[j].Split( ',' ).Contains( pair.Key );
					var src = pair.Key == "OffValue" ? zero : high;
					t.Check( d.Wired( pair.Key ) == keep && src.Out.Connections.Contains( pair.Value ) == keep &&
						SWCable.At( d, pair.Key ) == (keep ? pair.Value : null) && (!keep || pair.Value.Anchors.Count == 1), "Latch cable " + pair.Key );
				}
				place.Mode = SWLatchMode.RS;
				place.Copy( d );
				t.Check( d.Mode == (SWLatchMode)j && place.Mode == d.Mode && SWCable.At( sink, "A" ) == first && d.Out.Connections.Count == 2, "Latch copy and fan-out" );
			}
			foreach ( var c in root.GetComponents<SWCable>().ToList() ) SWCable.Unlink( d, c.InputName );
			d.Mode = SWLatchMode.Latch;
			foreach ( var mode in new SWLatchMode[] { SWLatchMode.Latch, SWLatchMode.Transparent } )
			{
				d.Mode = mode;
				SWSendLevel( d, "Data", 4 );
				d.Clk( 1 );
				SWSendLevel( d, "Data", 7 );
				d.Clk( 0 );
				t.Near( d.Evaluate( 0 ), mode == SWLatchMode.Latch ? 4 : 7, "Latch sample " + mode );
			}
			d.Mode = SWLatchMode.SR;
			d.S( 1 ); d.R( 1 );
			t.Near( d.Evaluate( 0 ), 1, "SR both hold" );
			d.Mode = SWLatchMode.RS;
			t.Near( d.Evaluate( 0 ), 0, "RS reset" );
			d.R( 0.5f );
			t.Near( d.Evaluate( 0 ), 1, "RS fractional R" );
			d.Mode = SWLatchMode.ToggleWhile;
			SWCable.Connect( high, "Out", d, "While" );
			SWCable.Connect( high, "Out", d, "Clk" );
			t.Near( d.Evaluate( 0 ), 1, "Toggle While enabled" );
			place.Build( root, Transform.Zero, false, false, "{\"Mode\":\"SR\",\"OffValue\":[]}" );
			t.Check( d.Wired( "While" ), "Latch rejected edit" );
			d.Mode = SWLatchMode.Toggle;
			t.Near( d.Evaluate( 0 ), 1, "While removed under high clock" );
			high.Out.Emit( high, 0 ); high.Out.Emit( high, 1 );
			t.Near( d.Evaluate( 0 ), 0, "Toggle next edge" );
			d.Mode = SWLatchMode.ToggleWhile;
			t.Check( !d.Wired( "While" ) && d.While == 0 && d.Evaluate( 0 ) == 0, "While stays removed" );
			SWCable.Connect( high, "Out", d, "While" );
			t.Near( d.Evaluate( 0 ), 1, "While rearms held clock" );
			var same = new GameObject();
			var source = same.AddComponent<SWValue>();
			var original = same.AddComponent<SWLatch>();
			original.Mode = SWLatchMode.ToggleWhile;
			SWCable.Connect( source, "Out", original, "While" );
			SWCable.Connect( source, "Out", original, "Clk" );
			original.Mode = SWLatchMode.Toggle;
			for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
			var saved = same.Serialize().ToJsonString();
			same.Destroy();
			scene.GameTick( 0.02 );
			var copy = new GameObject();
			copy.Deserialize( Json.ParseToJsonObject( saved ) );
			scene.GameTick( 0.02 );
			var loaded = copy.GetComponent<SWLatch>();
			t.Check( loaded.Mode == SWLatchMode.Toggle && loaded.Wired( "Clk" ) && !loaded.Wired( "While" ), "Latch reload" );
			root.Destroy();
			for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
			t.Check( !sink.Wired( "A" ) && high.Out.Connections.Count == 0, "Latch removal" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckOperationModes( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var high = new GameObject().AddComponent<SWValue>();
			var zero = new GameObject().AddComponent<SWValue>();
			{
				var place = new GameObject().AddComponent<SWPlaceFunction>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWFunction>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				float[] values = { 4,4,2,-9,1,100,-4,-4,-1.2f,1.2f,0,0,3,0,0,0,1,1,1,90,60,45,1,0,1,MathF.PI,180,0 };
				float[] expected = { 4,-4,0.5f,3,0,2,4,-1,-2,2,1,MathF.PI,0,0,1,0,MathF.PI/2,0,MathF.PI/4,1,0.5f,1,90,90,45,180,MathF.PI,-1 };
				var cable = SWCable.Connect( high, "Out", d, "A" );
				for ( int i = 0; i < 28; i++ )
				{
					place.Operation = (SWUnaryOp)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					bool pi = i == 11;
					CheckModeGuide( t, place, d, preview, live, pi ? "" : "A", "Out", pi ? "PI" : place.Operation.ToString(), pi ? "3.14159" : "Out" );
					if ( pi )
					{
						high.Out.Emit( high, 77 );
						t.Check( d.A == 0 && !d.Wired( "A" ) && high.Out.Connections.Count == 0 && live.Page == "Setup", "PI releases A" );
					}
					if ( i == 12 )
					{
						t.Check( d.A == 0 && !d.Wired( "A" ), "Function no resurrection" );
						cable = SWCable.Connect( high, "Out", d, "A" );
					}
					if ( !pi ) t.Check( SWCable.At( d, "A" ) == cable, "Function retained A" );
					high.Out.Emit( high, values[i] );
					t.Near( d.Evaluate( 0 ), expected[i], "Function " + place.Operation );
					place.Copy( d );
					t.Check( (int)place.Operation == i, "Function copy" );
				}
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceMulti>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWMulti>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var second = new GameObject().AddComponent<SWValue>();
				high.Out.Emit( high, 2 );
				second.Out.Emit( second, 3 );
				var h = SWCable.Connect( second, "Out", d, "H" );
				SWCable.Connect( high, "Out", d, "B" );
				float[] values = { 5,6,2.5f,2,3,1,1,0,0,0,1,3 };
				for ( int i = 11; i >= 0; i-- )
				{
					place.Operation = (SWFold)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, (i == 11 ? "Choice," : "") + "A,B,C,D,E,F,G,H", "Out", place.Operation.ToString(), i == 11 ? "Choice" : "Out" );
					if ( i == 11 )
					{
						zero.Out.Emit( zero, 8.5f );
						SWCable.Connect( zero, "Out", d, "Choice" );
					}
					else t.Check( zero.Out.Connections.Count == 0 && !d.Wired( "Choice" ) && d.Choice == 0, "Multi releases Choice" );
					t.Check( SWCable.At( d, "H" ) == h, "Multi keeps H" );
					t.Near( d.Evaluate( 0 ), values[i], "Multi " + i );
				}
				d.Operation = SWFold.Select;
				t.Near( d.Evaluate( 0 ), 0, "restored Select" );
				zero.Out.Emit( zero, 0 );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceMeasure>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWMeasure>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var a = new GameObject().AddComponent<SWVector>();
				var b = new GameObject().AddComponent<SWVector>();
				a.Offset = new Vector3( 3, 4, 0 );
				b.Offset = Vector3.Up * 5;
				var cable = SWCable.Connect( a, "Vector", d, "A" );
				d.Operation = SWMeasureOp.Dot;
				SWCable.Connect( b, "Vector", d, "B" );
				for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
				float[] values = { 5,0,MathF.Sqrt( 50 ),90,MathF.PI/2,0,1,0,0,1,1 };
				for ( int i = 0; i < 11; i++ )
				{
					place.Operation = (SWMeasureOp)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, i == 0 ? "A/Vector" : "A/Vector,B/Vector", "Out", place.Operation.ToString(), "(3, 4, 0)" );
					if ( i < 2 ) t.Check( !d.Wired( "B" ) && d.B == null, "Measure B released" );
					if ( i == 1 ) SWCable.Connect( b, "Vector", d, "B" );
					t.Check( SWCable.At( d, "A" ) == cable && d.A == a, "Measure retains A" );
					t.Near( d.Evaluate( 0 ), values[i], "Measure " + i );
				}
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceCalendar>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWCalendar>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var first = new GameObject().AddComponent<SWIndicator>();
				var second = new GameObject().AddComponent<SWIndicator>();
				var one = SWCable.Connect( d, "Out", first, "A" );
				SWCable.Connect( d, "Out", second, "A" );
				SWCable.Connect( high, "Out", d, "Clk" );
				string[] names = { "Server Time", "OS Time", "OS Date", "Time/Date Decoder" };
				for ( int i = 0; i < 4; i++ )
				{
					place.Operation = (SWCalendarOp)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, i == 0 ? "Clk" : i == 3 ? "Time,Date" : "", i == 3 ? "Hours,Minutes,Seconds,Year,Day" : "Out", names[i], i == 3 ? "3723" : "Out" );
					if ( i < 3 ) t.Check( SWCable.At( first, "A" ) == one && d.Out.Connections.Count == 2, "Calendar retained Out" );
					if ( i > 0 ) t.Check( !d.Wired( "Clk" ) && d.Clock == 0, "Calendar Clk released" );
				}
				t.Check( !first.Wired( "A" ) && !second.Wired( "A" ) && d.Out.Connections.Count == 0 && d.OutputRevision( "Out" ) == 1, "Calendar fan-out" );
				foreach ( var pin in d.Pins().Outputs )
					SWCable.Connect( d, pin.Name, new GameObject().AddComponent<SWIndicator>(), "A" );
				d.SecondsOfDay = -1;
				d.Date = -1;
				d.Evaluate( 0 );
				t.Check( d.Seconds.Value == 59 && d.Minutes.Value == 59 && d.Day.Value == 365, "Calendar modulo" );
				var old = d.Pins();
				d.Operation = SWCalendarOp.ServerTime;
				foreach ( var pin in old.Outputs ) t.Check( pin.Port.Connections.Count == 0 && pin.Port.Value == 0, "Calendar retired " + pin.Name );
				t.Near( d.Evaluate( 0 ), 0, "server starts at zero" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceText>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWText>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				string letters = "A/Text,B/Text,C/Text,D/Text,E/Text,F/Text,G/Text,H/Text";
				string[] ports = { "", "A/Text", letters, "A/Text", "A/Text", "A/Text", "A/Text", "A/Text,Index", "A/Text,Start,End",
					"String/Text,ToBeReplaced/Text,Replacer/Text", "A/Text,Num", "Choice," + letters, "A", "A", "A/Text,B/Text", "A/Text,B/Text", "A/Text", "A/Text,B/Text,StartIndex", "A/Text", "A/Text" };
				string[] results = { "Wire","Wire","Wire42","WIRE","wire","Wire","eriW","i","ir","Wore","WireWire","42","42","A" };
				float[] numbers = { 0,1,4,2,42,87 };
				var source = new GameObject().AddComponent<SWText>();
				var other = new GameObject().AddComponent<SWText>();
				var replacement = new GameObject().AddComponent<SWText>();
				replacement.Text = "o";
				for ( int i = 0; i < 20; i++ )
				{
					place.Operation = (SWTextOp)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, ports[i], i < 14 ? "String/Text" : "Out", place.Operation.ToString(), i < 14 ? "String" : "Out" );
					source.Text = i == 5 ? " Wire " : i == 18 ? "42" : "Wire";
					other.Text = i == 9 || i == 17 ? "i" : "42";
					foreach ( var pin in d.Pins().Inputs )
					{
						if ( pin.Kind == SWLink.Number ) SWSendLevel( d, pin.Name, i == 12 ? 42 : i == 13 ? 65 : pin.Name == "End" ? 3 : 2 );
						else if ( pin.Name == "A" || pin.Name == "String" ) SWCable.Connect( source, "String", d, pin.Name );
						else if ( pin.Name == "B" || pin.Name == "ToBeReplaced" ) SWCable.Connect( other, "String", d, pin.Name );
						else if ( pin.Name == "Replacer" ) SWCable.Connect( replacement, "String", d, pin.Name );
					}
					float result = d.Evaluate( 0 );
					if ( i < 14 ) t.Check( d.Text == results[i], "Text " + i + " got " + d.Text );
					else t.Near( result, numbers[i-14], "Text " + i );
				}
				d.Operation = SWTextOp.FromNumber;
				t.Check( d.A == null && !d.Wired( "A" ), "Text retyped A" );
				d.Operation = SWTextOp.Upper;
				var a = SWCable.Connect( source, "String", d, "A" );
				var left = new GameObject().AddComponent<SWTextScreen>();
				var right = new GameObject().AddComponent<SWTextScreen>();
				SWCable.Connect( d, "String", left, "Source" );
				SWCable.Connect( d, "String", right, "Source" );
				d.Operation = SWTextOp.Length;
				t.Check( left.Source == null && right.Source == null && !right.Wired( "Source" ) && SWCable.At( d, "A" ) == a, "Text releases both sinks" );
				t.Check( new SWPattern().Substitute( "a1b2", "(%d)", "[%1]" ) == "a[1]b[2]", "Replace captures" );
				t.Check( d.LegacyInput( "A" ) == "A", "Text current input" );
				d.Operation = SWTextOp.Substring;
				t.Check( d.LegacyInput( "Index" ) == "Start", "Text legacy Start" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceVectorGate>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWVectorGate>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				string a = "A/Vector", ab = "A/Vector,B/Vector", letters = "A/Vector,B/Vector,C/Vector,D/Vector,E/Vector,F/Vector,G/Vector,H/Vector";
				string[] ports = { a, letters, ab, a, ab, ab, a+",B", a+",B", a, ab, a,a,ab,ab,a,a,a+",Min,Max",ab+",Scalar",a,a+",Clear",
					"In/Vector,Clk,Clear","In/Vector,Clk,Clear",a,a,a,a,a+",B/Angle",a,"","Sel,"+letters,"Sel,In/Vector","Choice,"+letters,a+",Min/Vector,Max/Vector",a,a };
				for ( int i = 0; i < 35; i++ )
				{
					place.Operation = (SWVectorOp)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					string outputs = i == 30 ? letters : i == 34 ? "String/Text" : i == 27 || i == 33 ? "Yaw,Pitch,Angle/Angle" : "X,Y,Z,Magnitude,Vector/Vector";
					CheckModeGuide( t, place, d, preview, live, ports[i], outputs, place.Operation.ToString(), i == 28 ? "Magnitude" : "A" );
				}
				var v = new GameObject().AddComponent<SWVector>();
				v.Offset = new Vector3( 3, 4, 0 );
				d.Operation = SWVectorOp.Clamp;
				var keep = SWCable.Connect( v, "Vector", d, "A" );
				SWCable.Connect( high, "Out", d, "Min" );
				SWCable.Connect( high, "Out", d, "Max" );
				d.Operation = SWVectorOp.ClampVectors;
				t.Check( !d.Wired( "Min" ) && !d.Wired( "Max" ) && d.Min == 0 && d.Max == 0 && SWCable.At( d, "A" ) == keep, "Vector bounds retyped" );
				SWCable.Connect( v, "Vector", d, "Max" );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( d.Sample == v.Offset, "Vector bounds" );
				d.Operation = SWVectorOp.Clamp;
				t.Check( !d.Wired( "Max" ) && d.A == v, "Vector bounds reverse" );
				d.Operation = SWVectorOp.Multiplexer;
				SWCable.Unlink( d, "A" );
				SWCable.Connect( v, "Vector", d, "H" );
				SWSendLevel( d, "Sel", 1 );
				t.Check( d.Calculate( 0 ) == v.Offset, "Vector compact H" );
				d.Operation = SWVectorOp.Demultiplexer;
				SWCable.Connect( v, "Vector", d, "In" );
				var sinks = new List<SWMeasure>();
				for ( int i = 0; i < 8; i++ )
				{
					var sink = new GameObject().AddComponent<SWMeasure>();
					sinks.Add( sink );
					SWCable.Connect( d, "ABCDEFGH".Substring( i, 1 ), sink, "A" );
				}
				for ( int i = 0; i < 8; i++ )
				{
					SWSendLevel( d, "Sel", i+1 );
					for ( int k = 0; k < 4; k++ ) scene.GameTick( 0.02 );
					for ( int j = 0; j < 8; j++ ) t.Near( sinks[j].Evaluate( 0 ), i == j ? 5 : 0, "Vector route " + i + " to " + j );
				}
				d.Operation = SWVectorOp.RandomUnit;
				foreach ( var sink in sinks ) t.Check( sink.A == null && !sink.Wired( "A" ), "Vector channel released" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceAngleGate>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWAngleGate>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				string a = "A/Angle", ab = "A/Angle,B/Angle", letters = "A/Angle,B/Angle,C/Angle,D/Angle,E/Angle,F/Angle,G/Angle,H/Angle";
				string[] ports = { letters,ab,a,ab,a+",B",ab,"Pitch,Yaw,Roll",a,a,a,a,a,a,"Choice,"+letters,ab,ab,a,a,a+",Min,Max",a+",Min/Angle,Max/Angle",a };
				for ( int i = 0; i < 21; i++ )
				{
					place.Operation = (SWAngleOp)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					string outputs = i == 7 ? "Pitch,Yaw,Roll" : i == 8 ? "Forward/Vector,Up/Vector,Right/Vector" : i == 14 || i == 15 ? "Out" : i == 20 ? "String/Text" : "Angle/Angle";
					CheckModeGuide( t, place, d, preview, live, ports[i], outputs, place.Operation.ToString(), i == 6 ? "Yaw" : "A" );
				}
				var source = new GameObject().AddComponent<SWAngleGate>();
				source.Operation = SWAngleOp.Compose;
				source.Yaw = 90;
				d.Operation = SWAngleOp.Compose;
				foreach ( string pin in new string[] { "Pitch", "Yaw", "Roll" } ) SWCable.Connect( high, "Out", d, pin );
				d.Operation = SWAngleOp.Decompose;
				t.Check( !d.Wired( "Yaw" ) && d.Pitch == 0 && d.Yaw == 0 && d.Roll == 0, "Angle releases old axes" );
				var keep = SWCable.Connect( source, "Angle", d, "A" );
				var sink = new GameObject().AddComponent<SWIndicator>();
				SWCable.Connect( d, "Yaw", sink, "A" );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Near( sink.A, 90, "Yaw decomposed" );
				d.Operation = SWAngleOp.Directions;
				t.Check( !sink.Wired( "A" ) && SWCable.At( d, "A" ) == keep, "Yaw retired" );
				var expected = new Vector3[] { Vector3.Left, Vector3.Up, Vector3.Forward };
				for ( int j = 0; j < 3; j++ )
				{
					var receiver = new GameObject().AddComponent<SWVectorGate>();
					SWCable.Connect( d, d.Pins().Outputs[j].Name, receiver, "A" );
					for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
					t.Check( (receiver.Sample - expected[j]).Length < 0.001f, "basis " + j );
				}
				d.Operation = SWAngleOp.Compose;
				t.Check( d.Inputs[0] == null && !d.Wired( "Yaw" ), "Angle reversal" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceEntityGate>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWEntityGate>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				string a = "A/Entity", v = "Vector/Vector", n = "Out";
				string[] outputs = { v,"Angle/Angle",v,v,v,"Forward/Vector,Right/Vector,Up/Vector",n,v,v,v,n,n,"Name/Text",n,n,n,n,"Entity/Entity",n,v };
				for ( int i = 0; i < outputs.Length; i++ )
				{
					place.Operation = (SWEntityOp)i;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					string inputs = i == 17 ? "Choice,A/Entity,B/Entity,C/Entity,D/Entity,E/Entity,F/Entity,G/Entity,H/Entity" : i >= 15 && i <= 16 ? a+",B/Entity" : i >= 8 && i <= 11 ? a+",Point/Vector" : a;
					CheckModeGuide( t, place, d, preview, live, inputs, outputs[i], place.Operation.ToString(), "A" );
				}
				var marker = new GameObject().AddComponent<SWMarker>();
				var obj = new GameObject( true, "Crate" );
				obj.WorldPosition = new Vector3( 3, 4, 0 );
				marker.Support = obj;
				d.Inputs[0] = marker;
				obj.WorldScale = Vector3.One * 2;
				t.Check( d.Calculate( 0 ) == obj.WorldScale, "entity world scale" );
				d.Operation = SWEntityOp.IsFrozen;
				d.Calculate( 0 );
				t.Near( d.Result.Value, 0, "missing body" );
				var rigid = obj.AddComponent<Rigidbody>();
				rigid.MotionEnabled = false;
				d.Calculate( 0 );
				t.Near( d.Result.Value, 1, "frozen body" );
				rigid.MotionEnabled = true;
				d.Calculate( 0 );
				t.Near( d.Result.Value, 0, "released body" );
				rigid.Destroy();
				d.Inputs[0] = null;
				d.Operation = SWEntityOp.Select;
				SWCable.Connect( marker, "Entity", d, "H" );
				SWSendLevel( d, "Choice", 8 );
				d.Calculate( 0 );
				t.Check( d.Marked == obj, "Entity H" );
				d.Operation = SWEntityOp.Position;
				var keep = SWCable.Connect( marker, "Entity", d, "A" );
				var left = new GameObject().AddComponent<SWMeasure>();
				var right = new GameObject().AddComponent<SWMeasure>();
				SWCable.Connect( d, "Vector", left, "A" );
				SWCable.Connect( d, "Vector", right, "A" );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Near( left.Evaluate( 0 ), 5, "Entity position" );
				d.Operation = SWEntityOp.Name;
				var text = new GameObject().AddComponent<SWTextScreen>();
				SWCable.Connect( d, "Name", text, "Source" );
				for ( int i = 0; i < 5; i++ ) scene.GameTick( 0.02 );
				t.Check( left.A == null && right.A == null && text.Source.Text == "Crate" && d.Inputs[7] == null, "Entity name and release" );
				obj.Destroy();
				for ( int i = 0; i < 5; i++ ) scene.GameTick( 0.02 );
				t.Check( text.Source.Text == "" && !d.Marked.IsValid(), "Entity removed" );
				d.Operation = SWEntityOp.Position;
				t.Check( text.Source == null && SWCable.At( d, "A" ) == keep, "Entity helper released" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceButton>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWButton>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var outSink = new GameObject().AddComponent<SWIndicator>();
				var first = new GameObject().AddComponent<SWIndicator>();
				var second = new GameObject().AddComponent<SWIndicator>();
				var entity = new GameObject().AddComponent<SWEntityGate>();
				var keep = SWCable.Connect( d, "Out", outSink, "A" );
				t.Check( !d.Toggle && !d.OutputEntity && d.BodyId == 136, "Button defaults" );
				for ( int i = 0; i < 4; i++ )
				for ( int j = 0; j < 4; j++ )
				{
					d.Toggle = (i & 1) != 0;
					d.OutputEntity = i >= 2;
					high.Out.Emit( high, -2 );
					if ( d.Toggle )
					{
						SWCable.Connect( high, "Out", d, "Set" );
						t.Check( d.Pushed, "Button negative Set" );
					}
					if ( d.OutputEntity )
					{
						SWCable.Connect( d, "EntID", first, "A" );
						SWCable.Connect( d, "EntID", second, "A" );
						SWCable.Connect( d, "Entity", entity, "A" );
					}
					place.Toggle = (j & 1) != 0;
					place.OutputEntity = j >= 2;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, place.Toggle ? "Set,Toggle" : "", place.OutputEntity ? "Out,EntID,Entity/Entity,Pressed" : "Out,Pressed", place.Toggle ? "Toggle" : "Momentary", "Out" );
					t.Check( d.Wired( "Set" ) == ((i & j & 1) != 0) && SWCable.At( outSink, "A" ) == keep, "Button keep" );
					t.Check( first.Wired( "A" ) == (i >= 2 && j >= 2) && second.Wired( "A" ) == first.Wired( "A" ) && entity.Wired( "A" ) == first.Wired( "A" ), "Button identity" );
					place.Copy( d );
					t.Check( place.Toggle == d.Toggle && place.OutputEntity == d.OutputEntity, "Button copy" );
					SWCable.Unlink( d, "Set" );
					d.SetState( 0 );
					d.Contact( Vector3.Zero, true );
					t.Check( d.Pushed, "Button press" );
					d.Contact( Vector3.Zero, false );
					t.Check( d.Pushed == d.Toggle, "Button release" );
				}
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceDynamicButton>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWDynamicButton>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var outSink = new GameObject().AddComponent<SWIndicator>();
				var first = new GameObject().AddComponent<SWIndicator>();
				var second = new GameObject().AddComponent<SWIndicator>();
				var entity = new GameObject().AddComponent<SWEntityGate>();
				var keep = SWCable.Connect( d, "Out", outSink, "A" );
				t.Check( !d.Toggle && !d.OutputEntity && d.BodyId == 250, "DynamicButton defaults" );
				for ( int i = 0; i < 4; i++ )
				for ( int j = 0; j < 4; j++ )
				{
					d.Toggle = (i & 1) != 0;
					d.OutputEntity = i >= 2;
					high.Out.Emit( high, -2 );
					if ( d.Toggle )
					{
						SWCable.Connect( high, "Out", d, "Set" );
						t.Check( d.Pushed, "DynamicButton negative Set" );
					}
					if ( d.OutputEntity )
					{
						SWCable.Connect( d, "EntID", first, "A" );
						SWCable.Connect( d, "EntID", second, "A" );
						SWCable.Connect( d, "Entity", entity, "A" );
					}
					place.Toggle = (j & 1) != 0;
					place.OutputEntity = j >= 2;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, place.Toggle ? "Set,Toggle" : "", place.OutputEntity ? "Out,EntID,Entity/Entity" : "Out", place.Toggle ? "Toggle" : "Momentary", "Out" );
					t.Check( d.Wired( "Set" ) == ((i & j & 1) != 0) && SWCable.At( outSink, "A" ) == keep, "DynamicButton keep" );
					t.Check( first.Wired( "A" ) == (i >= 2 && j >= 2) && second.Wired( "A" ) == first.Wired( "A" ) && entity.Wired( "A" ) == first.Wired( "A" ), "DynamicButton identity" );
					place.Copy( d );
					t.Check( place.Toggle == d.Toggle && place.OutputEntity == d.OutputEntity, "DynamicButton copy" );
					SWCable.Unlink( d, "Set" );
					d.SetState( 0 );
					d.Contact( Vector3.Zero, true );
					t.Check( d.Pushed, "DynamicButton press" );
					d.Contact( Vector3.Zero, false );
					t.Check( d.Pushed == d.Toggle, "DynamicButton release" );
				}
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceColorer>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWColorer>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var first = new GameObject().AddComponent<SWIndicator>();
				var second = new GameObject().AddComponent<SWIndicator>();
				zero.Out.Emit( zero, 0 );
				high.Out.Emit( high, 31 );
				var r = SWCable.Connect( high, "Out", d, "R" );
				var g = SWCable.Connect( zero, "Out", d, "G" );
				d.WorldPosition = Vector3.Left * 500;
				var disk = GameObject.Clone( "swire/memory/cd_disk.prefab" );
				disk.WorldPosition = d.WorldPosition + Vector3.Up * 60 + Vector3.Left * 13;
				disk.GetComponent<Rigidbody>().MotionEnabled = false;
				d.Fire = -1;
				t.Near( d.Evaluate( 0.1f ), 1, "Colorer hit" );
				t.Near( disk.GetComponentInChildren<ModelRenderer>().Tint.r * 255, 31, "Colorer tint" );
				foreach ( bool split in new[] { false, true, true, false } )
				{
					bool changed = split != d.OutputColour;
					string output = d.OutputColour ? "R" : "Out";
					var before = SWCable.Connect( d, output, first, "A" );
					SWCable.Connect( d, output, second, "A" );
					place.OutputColour = split;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, "Fire,R,G,B,A,Length,RGB/Vector", split ? "R,G,B,A" : "Out", split ? "channels" : "Hit", "prop" );
					t.Check( first.Wired( "A" ) != changed && second.Wired( "A" ) != changed && (changed || SWCable.At( first, "A" ) == before), "Colorer receivers" );
					t.Check( SWCable.At( d, "R" ) == r && SWCable.At( d, "G" ) == g && d.Red == 31 && d.Green == 0, "Colorer retained" );
					d.Evaluate( 0.11f );
					if ( split ) t.Near( d.R.Value, 31, "Colorer read" );
				}
				d.OutputColour = true;
				disk.WorldPosition += Vector3.Left * 500;
				t.Near( d.Evaluate( 0.11f ), 0, "Colorer miss" );
				t.Check( d.R.Value == 255 && d.A.Value == 255, "Colorer miss white" );
				disk.Destroy();
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceSpeed>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWSpeedometer>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				d.Body.MotionEnabled = true;
				d.WorldRotation = Rotation.FromYaw( 90 );
				d.Body.Velocity = d.WorldRotation * new Vector3( 30, -40, 0 );
				d.Body.AngularVelocity = d.WorldRotation * new Vector3( 1, 2, 3 );
				var lamp = new GameObject().AddComponent<SWIndicator>();
				var yaw = new GameObject().AddComponent<SWIndicator>();
				for ( int i = 0; i < 4; i++ )
				for ( int j = 0; j < 4; j++ )
				{
					d.LocalAxes = (i & 1) != 0;
					d.Angular = i >= 2;
					var old = SWCable.Connect( d, d.LocalAxes ? "X" : "Out", lamp, "A" );
					var turn = d.Angular ? SWCable.Connect( d, "AngVel_Y", yaw, "A" ) : null;
					place.LocalAxes = (j & 1) != 0;
					place.Angular = j >= 2;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					string outputs = (place.LocalAxes ? "X,Y,Z" : "Out,MPH,KPH") + (place.Angular ? ",AngVel_P,AngVel_Y,AngVel_R" : "") + ",Velocity/Vector,Magnitude";
					CheckModeGuide( t, place, d, preview, live, "", outputs, d.LocalAxes ? "axes" : "Speed", "Screen" );
					t.Check( SWCable.At( lamp, "A" ) == ((i & 1) == (j & 1) ? old : null), "Speed linear" );
					t.Check( SWCable.At( yaw, "A" ) == (j >= 2 ? turn : null), "Speed angular" );
					var v = d.Calculate( 0 );
					if ( d.LocalAxes ) t.Near( v.x, 40, "speed rotated right" );
					else t.Near( d.KPH.Value, 3.429f, "speed scale" );
					if ( d.Angular ) t.Near( d.AngularPitch.Value, 360f / MathF.PI, "speed pitch" );
				}
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceScreen>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWScreen>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				t.Check( !d.TwoRows && !d.RoundDown && d.SecondLabel == "B" && d.Pins().Inputs.Count == 2, "Screen default" );
				high.Value = -1.2f;
				zero.Value = 0;
				var other = new GameObject().AddComponent<SWValue>();
				other.Value = 7.3f;
				var first = SWCable.Connect( high, "Out", d, "A" );
				var hold = SWCable.Connect( zero, "Out", d, "Hold" );
				place.Caption = "Load";
				place.SecondLabel = "Spare";
				place.RoundDown = true;
				foreach ( bool rows in new[] { true, true, false, false, true } )
				{
					place.TwoRows = rows;
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, rows ? "A,B,Hold" : "A,Hold", "", rows ? "Two" : "One", rows ? "Spare" : "Load" );
					t.Check( SWCable.At( d, "A" ) == first && SWCable.At( d, "Hold" ) == hold, "Screen keep" );
					if ( rows && !d.Wired( "B" ) )
					{
						t.Check( d.Second == 0 && d.B == 0, "Screen clear" );
						SWCable.Connect( other, "Out", d, "B" );
					}
					for ( int i = 0; i < 6; i++ ) scene.GameTick( .02 );
					t.Check( d.First == -2 && d.Second == (rows ? 7 : 0) && d.Display.Text.Contains( "Spare" ) == rows, "Screen readings" );
					if ( rows ) zero.Value = 1;
					else t.Check( !d.Wired( "B" ) && other.Out.Connections.Count == 0, "Screen removed" );
					if ( !rows ) zero.Value = 0;
				}
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceRelay>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWRelay>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var select = new GameObject().AddComponent<SWValue>();
				select.Value = -1;
				var control = SWCable.Connect( select, "Out", d, "Switch" );
				for ( int poles = 1; poles <= 8; poles++ )
				for ( int throws = 1; throws <= 10; throws++ )
				{
					place.Poles = d.Poles = poles;
					place.Throws = d.Throws = throws;
					string inputs = "", outputs = "";
					for ( int line = 0; line < poles; line++ )
					{
						string letter = "ABCDEFGH".Substring( line, 1 );
						outputs += (line == 0 ? "" : ",") + letter;
						for ( int n = 1; n <= throws; n++ ) inputs += n + letter + ",";
					}
					CheckModeGuide( t, place, d, preview, live, inputs + "Switch", outputs, poles + "P" + throws + "T", "1A" );
				}
				d.Throws = d.Poles = 2;
				high.Value = 24;
				var lamp = new GameObject().AddComponent<SWIndicator>();
				var other = new GameObject().AddComponent<SWIndicator>();
				var keep = SWCable.Connect( high, "Out", d, "1B" );
				SWCable.Connect( high, "Out", d, "2A" );
				SWCable.Connect( d, "B", lamp, "A" );
				SWCable.Connect( d, "B", other, "A" );
				d.Throws = 1;
				scene.GameTick( .06 );
				t.Check( SWCable.At( d, "1B" ) == keep && SWCable.At( d, "Switch" ) == control && !d.Wired( "2A" ) && lamp.A == 24, "Relay moved row" );
				d.Poles = 1;
				t.Check( !lamp.Wired( "A" ) && !other.Wired( "A" ) && lamp.A == 0 && !d.Wired( "1B" ), "Relay B" );
				d.Throws = d.Poles = 2;
				t.Check( !d.Wired( "2A" ) && !lamp.Wired( "A" ), "Relay reverse" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceRadio>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWRadio>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var peer = new GameObject().AddComponent<SWRadio>();
				var reader = new GameObject().AddComponent<SWReadPort>();
				var lamp = new GameObject().AddComponent<SWIndicator>();
				high.Value = 78;
				zero.Value = 0;
				peer.Channel = 78;
				scene.GameTick( .06 );
				var channel = SWCable.Connect( high, "Out", d, "Channel" );
				var memory = SWCable.Connect( d, "Memory", reader, "Memory" );
				var keep = SWCable.Connect( zero, "Out", d, "1" );
				string lines = "";
				for ( int i = 1; i <= 32; i++ )
				{
					lines += (i == 1 ? "" : ",") + i;
					d.Signals = peer.Signals = place.Signals = i;
					CheckModeGuide( t, place, d, preview, live, lines + ",Channel", lines + ",Memory", i + " signal", "input 1" );
					t.Check( !d.WriteCell( i, 77 ) && peer.WriteCell( i - 1, i ) && d.Read( i - 1 ) == i, "Radio pair" );
				}
				d.Signals = 4;
				SWCable.Connect( high, "Out", d, "4" );
				SWCable.Connect( d, "4", lamp, "A" );
				t.Check( peer.Read( 3 ) == 78, "Radio transmit" );
				d.Signals = 1;
				t.Check( !d.Wired( "4" ) && !lamp.Wired( "A" ) && peer.Read( 3 ) == 0, "Radio release" );
				d.Signals = 4;
				d.Secure = true;
				d.Channel = 82;
				scene.GameTick( .06 );
				t.Check( SWCable.At( d, "1" ) == keep && SWCable.At( d, "Channel" ) == channel && SWCable.At( reader, "Memory" ) == memory && d.Frequency == 78 && !d.Wired( "4" ) && !lamp.Wired( "A" ), "Radio tuning" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceTargetFinder>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWFinder>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var lamp = new GameObject().AddComponent<SWIndicator>();
				var beacon = new GameObject().AddComponent<SWBeacon>();
				var probe = new GameObject().AddComponent<SWEntityProbe>();
				var list = new GameObject().AddComponent<SWMarkerList>();
				var keep = SWCable.Connect( d, "1", lamp, "A" );
				var ignore = SWCable.Connect( list, "Entities", d, "Ignore" );
				var hold = SWCable.Connect( zero, "Out", d, "Hold" );
				string inputs = "", outputs = "";
				for ( int i = 1; i <= 10; i++ )
				{
					d.MaxTargets = place.MaxTargets = i;
					inputs += i + "-NextTarget," + i + "-HoldTarget,";
					outputs += i + "," + i + "_Ent/Entity," + i + "_Pos/Vector,";
					CheckModeGuide( t, place, d, preview, live, inputs + "Hold,Ignore/EntityList,Next,Ignore Entity/Entity,Origin/Vector", outputs + "X,Y,Z,Magnitude,Count,Valid,Distance,Entity/Entity,Position/Vector", i + " slot", i + "-NextTarget" );
				}
				SWCable.Connect( high, "Out", d, "2-NextTarget" );
				SWCable.Connect( high, "Out", d, "2-HoldTarget" );
				SWCable.Connect( d, "2", beacon, "Target" );
				SWCable.Connect( d, "2_Ent", probe, "Entity" );
				var view = beacon.Target;
				d.MaxTargets = 1;
				d.MaxTargets = 2;
				t.Check( !d.Wired( "2-NextTarget" ) && !d.Wired( "2-HoldTarget" ) && !probe.Wired( "Entity" ) && !beacon.Wired( "Target" ), "Finder releases" );
				scene.GameTick( .02 );
				t.Check( !view.IsValid() && !beacon.Target.IsValid(), "Finder provider destroyed" );
				t.Check( SWCable.At( d, "Hold" ) == hold && SWCable.At( d, "Ignore" ) == ignore && SWCable.At( lamp, "A" ) == keep, "Finder retained" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceInteractiveprop>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWInteractiveProp>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var lamp = new GameObject().AddComponent<SWIndicator>();
				var other = new GameObject().AddComponent<SWIndicator>();
				for ( int i = 0; i <= 16; i++ )
				{
					d.SwitchCount = place.SwitchCount = i;
					d.KnobCount = place.KnobCount = i;
					d.ButtonCount = place.ButtonCount = i;
					string outputs = "Out";
					foreach ( string kind in new[] { "Switch", "Knob", "Button" } )
						for ( int n = 1; n <= i; n++ ) outputs += "," + kind + (kind == "Knob" && n == 1 ? "" : n.ToString());
					CheckModeGuide( t, place, d, preview, live, "", outputs, "Panel", i == 0 ? "Out" : "Switch1" );
				}
				var keep = SWCable.Connect( d, "Knob", lamp, "A" );
				d.State[16] = .7f;
				foreach ( int slot in new[] { 1, 17, 33 } )
				{
					string name = slot == 1 ? "Switch2" : slot == 17 ? "Knob2" : "Button2";
					SWCable.Connect( d, name, other, "A" );
					d.State[slot] = 1;
					d.Evaluate( .01f );
					if ( slot == 1 ) d.SwitchCount = 1;
					if ( slot == 17 ) d.KnobCount = 1;
					if ( slot == 33 ) d.ButtonCount = 1;
					t.Check( !d.State.ContainsKey( slot ) && !other.Wired( "A" ) && SWCable.At( lamp, "A" ) == keep && lamp.A == .7f, "Panel retire " + name );
				}
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceRanger>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWRanger>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				t.Check( ModePins( d.Pins().Outputs ) == "Dist,RangerData/Ranger,Hit", "Ranger defaults" );
				string[] groups = { "Dist", "Pos/Vector,Pos X,Pos Y,Pos Z", "Vel/Vector,Vel X,Vel Y,Vel Z", "Ang/Angle,Ang Pitch,Ang Yaw,Ang Roll", "Col RGB/Vector,Col R,Col G,Col B,Col A", "Val,ValSize", "SteamID/Text", "UniqueID", "EntID,Entity/Entity", "HitNormal/Vector,HitNormal X,HitNormal Y,HitNormal Z" };
				for ( int mask = 0; mask < 1024; mask++ )
				{
					place.OutputDistance = d.OutputDistance = (mask & 1) != 0;
					place.OutputPosition = d.OutputPosition = (mask & 2) != 0;
					place.OutputMotion = d.OutputMotion = (mask & 4) != 0;
					place.OutputAngle = d.OutputAngle = (mask & 8) != 0;
					place.OutputColour = d.OutputColour = (mask & 16) != 0;
					place.OutputValue = d.OutputValue = (mask & 32) != 0;
					place.OutputSteamId = d.OutputSteamId = (mask & 64) != 0;
					place.OutputUniqueId = d.OutputUniqueId = (mask & 128) != 0;
					place.OutputIds = d.OutputIds = (mask & 256) != 0;
					place.OutputNormal = d.OutputNormal = (mask & 512) != 0;
					string outputs = "";
					for ( int i = 0; i < 10; i++ ) if ( (mask & (1 << i)) != 0 ) outputs += groups[i] + ",";
					outputs += "RangerData/Ranger,Hit";
					t.Check( ModePins( d.Pins().Outputs ) == outputs, "Ranger mask " + mask );
					if ( mask == 1023 || (mask & (mask - 1)) == 0 )
						CheckModeGuide( t, place, d, preview, live, "X,Y,SelectValue,Length,Target/Vector,Ignore/EntityList,Ignore Entity/Entity,Direction/Vector", outputs, "Ranger", "Hit" );
				}
				var marker = new GameObject().AddComponent<SWMarker>();
				var measure = new GameObject().AddComponent<SWMeasure>();
				var message = new GameObject().AddComponent<SWTextScreen>();
				var lamp = new GameObject().AddComponent<SWIndicator>();
				var keep = SWCable.Connect( d, "RangerData", marker, "Ranger" );
				var skew = SWCable.Connect( zero, "Out", d, "X" );
				SWCable.Connect( d, "Vel X", lamp, "A" );
				SWCable.Connect( d, "Col RGB", measure, "A" );
				SWCable.Connect( d, "SteamID", message, "Source" );
				place.OutputMotion = place.OutputColour = place.OutputSteamId = false;
				place.Build( root, Transform.Zero, false, false, place.Settings() );
				t.Check( !lamp.Wired( "A" ) && !message.Wired( "Source" ) && !measure.Wired( "A" ) && SWCable.At( marker, "Ranger" ) == keep && SWCable.At( d, "X" ) == skew, "Ranger optional groups" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceTextreceiver>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWTextReceiver>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				t.Check( d.Matches == "Hello World" && !d.LuaPatterns && d.IgnoreCase, "Receiver default" );
				for ( int mode = 0; mode <= 1; mode++ )
				{
					d.LuaPatterns = place.LuaPatterns = mode == 1;
					string rules = "", outputs = "Message/Text,Player/Entity,Clk" + (mode == 1 ? ",PatternError/Text" : "");
					for ( int i = 0; i <= 24; i++ )
					{
						if ( i > 0 )
						{
							rules += (i == 1 ? "" : "\n") + "rule" + i;
							outputs += ",Match " + i + (mode == 1 ? ",Matches " + i + "/Text" : "");
						}
						d.Matches = place.Matches = rules;
						CheckModeGuide( t, place, d, preview, live, "Clear", outputs + ",Out", mode == 1 ? "Lua" : "Literal", i == 0 ? "Message" : "rule1" );
					}
				}
				var lamp = new GameObject().AddComponent<SWIndicator>();
				var other = new GameObject().AddComponent<SWIndicator>();
				var display = new GameObject().AddComponent<SWTextScreen>();
				d.Matches = "go\n(%d+)";
				var keep = SWCable.Connect( d, "Match 1", lamp, "A" );
				SWCable.Connect( d, "Match 2", other, "A" );
				SWCable.Connect( d, "Matches 2", display, "Source" );
				d.Receive( "GO 42" );
				t.Check( lamp.A == 1 && other.A == 1 && d.TextAt( 2 ) == "42" && d.TextAt( 1 ) == "GO", "Receiver captures" );
				place.Matches = "win\n(%d+)";
				place.Build( root, Transform.Zero, false, false, place.Settings() );
				t.Check( d.TextAt( 2 ) == "" && lamp.A == 0 && SWCable.At( lamp, "A" ) == keep, "Receiver update reset" );
				CheckModeGuide( t, place, d, preview, live, "Clear", "Message/Text,Player/Entity,Clk,PatternError/Text,Match 1,Matches 1/Text,Match 2,Matches 2/Text,Out", "Lua", "win" );
				d.Matches = "[";
				d.Receive( "win 11" );
				t.Check( !display.Wired( "Source" ) && !other.Wired( "A" ) && d.TextAt( 2 ) == "" && d.TextAt( 25 ).Length > 0 && SWCable.At( lamp, "A" ) == keep, "Receiver retire" );
				SWSendLevel( d, "Clear", 1 );
				t.Check( d.Text == "" && d.TextAt(25) == "", "Receiver clear" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceValues>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWConstants>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var lamp = new GameObject().AddComponent<SWIndicator>();
				var other = new GameObject().AddComponent<SWIndicator>();
				var meter = new GameObject().AddComponent<SWMeasure>();
				var display = new GameObject().AddComponent<SWTextScreen>();
				var fixedLine = SWCable.Connect( d, "A", lamp, "A" );
				var alias = SWCable.Connect( d, "Out", other, "A" );
				string suffix = ",A,B,C,D,E,F,G,H,String/Text,Vector/Vector,Angle/Angle";
				for ( int i = 0; i < 5; i++ )
				{
					var kind = (SWConstantKind)(i % 4);
					string val = i == 4 ? "" : i == 0 ? "7" : i == 3 ? "a:b" : "1,2,3";
					place.Type1 = place.Type2 = place.Type3 = place.Type4 = kind;
					place.Value1 = place.Value2 = place.Value3 = place.Value4 = val;
					place.OutputNames = "speed, torque";
					place.Build( root, Transform.Zero, false, false, place.Settings() );
					string outputs = "Out";
					if ( i < 4 ) for ( int k = 1; k <= 4; k++ ) outputs += ",Value" + k + (i == 0 ? "" : "/" + kind.ToString());
					CheckModeGuide( t, place, d, preview, live, "", outputs + suffix, i == 4 ? "fixed" : kind.ToString(), i == 4 ? "Out" : "Value1" );
					t.Check( !meter.Wired( "A" ) && !display.Wired( "Source" ) && SWCable.At( lamp, "A" ) == fixedLine && SWCable.At( other, "A" ) == alias, "Bank fixed" );
					if ( i == 1 || i == 2 ) SWCable.Connect( d, "Value1", meter, "A" );
					if ( i == 3 ) SWCable.Connect( d, "Value1", display, "Source" );
				}
				d.Value1 = "9";
				var chip = new GameObject().AddComponent<SW2Chip>();
				t.Check( chip.Upload( "[Input] Wirelink Bank; [Output] float Out; [Output] string Label; void OnTick(){ Out=Bank.ReadOutput(\"Value1\"); Label=Bank.OutputType(\"Value1\"); }" ), "Bank E2" );
				d.ExposeWirelink = true;
				SWCable.Connect( d, "Wirelink", chip, "Bank" );
				SWCable.Connect( chip, "Label", display, "Source" );
				SWCable.Connect( d, "Value1", lamp, "A" );
				SWCable.Connect( d, "Value1", other, "A" );
				var keep = SWCable.At( lamp, "A" );
				d.OutputNames = "width";
				d.Value1 = "11";
				for ( int n = 0; n < 8; n++ ) scene.GameTick( .02 );
				t.Check( lamp.A == 11 && SWCable.At( lamp, "A" ) == keep && SWPorts.Find( chip, "Out", true ).Port.Value == 11 && display.Source.Text == "Number", "Bank numeric read" );
				d.Value1 = "vector:1,2,3";
				for ( int n = 0; n < 8; n++ ) scene.GameTick( .02 );
				t.Check( !lamp.Wired( "A" ) && !other.Wired( "A" ) && display.Source.Text == "Vector" && SWPorts.Find( chip, "Out", true ).Port.Value == 0, "Bank retype E2" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceVthruster>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWVectorThruster>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				t.Check( !d.AngleInputs && d.Axes == SWThrustSpace.Local && !d.UseMagnitude, "thruster defaults" );
				d.Body.MotionEnabled = false;
				root.WorldRotation = Rotation.FromYaw( 90 );
				high.Value = 2;
				zero.Value = 0;
				var cable = SWCable.Connect( high, "Out", d, "Mul" );
				for ( int i = 0; i < 12; i++ )
				{
					bool angles = (i & 1) != 0;
					place.AngleInputs = angles;
					place.Axes = (SWThrustSpace)(i / 4);
					place.UseMagnitude = (i & 2) != 0;
					place.Build( root, Transform.Zero, true, false, place.Settings() );
					CheckModeGuide( t, place, d, preview, live, angles ? "Mul,Pitch,Yaw,Entity/Entity" : "Mul,X,Y,Z,Vector/Vector,Direction/Vector,Entity/Entity", "", angles ? "Pitch and Yaw" : "XYZ", angles ? "Yaw to 0" : "X to 2" );
					scene.GameTick( 0.02 );
					t.Check( !d.Running && d.AppliedForce == 0 && SWCable.At( d, "Mul" ) == cable, "no residual force " + i );
					SWCable.Connect( angles ? zero : high, "Out", d, angles ? "Yaw" : "X" );
					for ( int j = 0; j < 4; j++ ) scene.GameTick( 0.02 );
					var expected = i / 4 == 1 ? Vector3.Forward : root.WorldRotation.Forward;
					t.Check( d.Running && (d.ExhaustAxis - expected).Length < 0.001f && MathF.Abs( d.AppliedForce - (angles && place.UseMagnitude ? 75000 : 150000) ) < 1, "force " + i + " " + d.ExhaustAxis + " " + d.AppliedForce );
					place.AngleInputs = !angles;
					place.Copy( d );
					t.Check( place.AngleInputs == angles && place.Axes == d.Axes, "thruster copy" );
				}
				d.Axes = SWThrustSpace.World;
				zero.Value = 90;
				for ( int j = 0; j < 5; j++ ) scene.GameTick( 0.02 );
				t.Check( (d.ExhaustAxis - Vector3.Up).Length < 0.001f, "Wiremod yaw" );
				SWSendLevel( d, "Pitch", 90 );
				for ( int j = 0; j < 5; j++ ) scene.GameTick( 0.02 );
				t.Check( (d.ExhaustAxis - Vector3.Left).Length < 0.001f, "Wiremod pitch" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlacePlug>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWPlug>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				var peer = new GameObject().AddComponent<SWSocketDevice>();
				peer.Channel = place.Channel = d.Channel = 184;
				peer.WorldPosition = root.WorldPosition;
				d.GetComponent<Rigidbody>().MotionEnabled = false;
				string letters = ",A,B,C,D,E,F,G,H";
				CheckModeGuide( t, place, d, preview, live, "Eject"+letters, "Connected"+letters, "A–H", "A to 4" );
				zero.Value = 0;
				high.Value = 4;
				var eject = SWCable.Connect( zero, "Out", d, "Eject" );
				SWCable.Connect( high, "Out", d, "A" );
				SWCable.Connect( high, "Out", peer, "H" );
				var sink = new GameObject().AddComponent<SWIndicator>();
				var status = SWCable.Connect( d, "Connected", sink, "A" );
				var line = new GameObject().AddComponent<SWIndicator>();
				SWCable.Connect( d, "H", line, "A" );
				for ( int j = 0; j < 8; j++ ) scene.GameTick( 0.02 );
				t.Check( line.A == 4 && peer.Lines[0].Value == 4 && sink.A == 1, "plug letters" );
				place.ArrayInput = true;
				place.Build( root, Transform.Zero, true, false, place.Settings() );
				CheckModeGuide( t, place, d, preview, live, "Eject,In/Array", "Connected,Out/Array", "Array", "entry 1" );
				var source = new GameObject().AddComponent<SWArray>();
				var dest = new GameObject().AddComponent<SWDupeDrive>();
				var dest2 = new GameObject().AddComponent<SWDupeDrive>();
				SWCable.Connect( source, "Array", d, "In" );
				SWCable.Connect( d, "Out", dest, "Data" );
				SWCable.Connect( d, "Out", dest2, "Data" );
				for ( int j = 0; j < 8; j++ ) scene.GameTick( 0.02 );
				t.Check( peer.Peer == d && !line.Wired( "A" ) && !d.Wired( "A" ) && peer.Lines[0].Value == 0 && dest.Read( 8 ) == 4 && dest2.Read( 8 ) == 4, "attached mixed, empty and two arrays" );
				source.WriteCell( 8, 29 );
				peer.Evaluate( 0.02f );
				t.Check( peer.Lines[7].Value == 29 && peer.Read(7) == 29 && peer.Lines[3].Value == 0, "sparse eighth" );
				place.ArrayInput = false;
				place.Copy( d );
				t.Check( place.ArrayInput && SWCable.At( sink, "A" ) == status && SWCable.At( d, "Eject" ) == eject, "plug copy and common wires" );
				d.ArrayInput = false;
				for ( int j = 0; j < 5; j++ ) scene.GameTick( 0.02 );
				t.Check( peer.Lines[7].Value == 0 && !dest.Wired( "Data" ) && !dest2.Wired( "Data" ) && !d.Wired( "In" ) && d.InputArray == null && d.Lines[7].Value == 4, "detach array and restore letter receiver" );
				peer.GameObject.Destroy();
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceSocket>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWSocketDevice>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				root.GetComponent<Rigidbody>().MotionEnabled = false;
				var lead = GameObject.Clone( "swire/connectors/plug.prefab" ).GetComponent<SWPlug>();
				lead.Channel = d.Channel = place.Channel = 205;
				lead.WorldPosition = d.Seat;
				lead.Evaluate( 0.2f );
				var weld = lead.GetComponent<FixedJoint>();
				t.Check( !d.ArrayInput && weld.IsValid() && weld.BreakForce == 5000, "socket factory joint" );
				var data = new GameObject().AddComponent<SWArray>();
				data.Capacity = 128;
				var copy = new GameObject().AddComponent<SWDupeDrive>();
				copy.Capacity = 128;
				for ( int i = 0; i < 4; i++ )
				{
					place.ArrayInput = (i & 1) != 0;
					place.Build( root, Transform.Zero, true, false, place.Settings() );
					lead.ArrayInput = i >= 2;
					string list = d.ArrayInput ? "" : ",A,B,C,D,E,F,G,H";
					CheckModeGuide( t, place, d, preview, live, "Eject"+(d.ArrayInput ? ",In/Array" : list), "Connected"+(d.ArrayInput ? ",Out/Array" : list), d.ArrayInput ? "Array" : "A–H", "entry 8" );
					data.Clear();
					for ( int k = 0; k < 8; k++ )
					{
						string key = "ABCDEFGH".Substring( k, 1 );
						data.WriteCell( k+1, 13+k );
						if ( !d.ArrayInput ) SWSendLevel( d, key, 13+k );
						if ( !lead.ArrayInput ) SWSendLevel( lead, key, 13+k );
					}
					if ( d.ArrayInput ) SWCable.Connect( data, "Array", d, "In" );
					if ( lead.ArrayInput ) SWCable.Connect( data, "Array", lead, "In" );
					d.Evaluate( 0.02f );
					lead.Evaluate( 0.02f );
					for ( int k = 0; k < 8; k++ )
					{
						t.Check( (d.ArrayInput ? d.NumericArray[k] : d.Lines[k].Value) == 13+k && (lead.ArrayInput ? lead.NumericArray[k] : lead.Lines[k].Value) == 13+k, "paired channel " + i + " " + k );
					}
					t.Check( weld.IsValid() && d.Peer == lead && lead.Peer == d, "joint unchanged " + i );
				}
				data.WriteCell( 110, 75 );
				d.Evaluate( 0.02f );
				SWCable.Connect( d, "Out", copy, "Data" );
				t.Check( copy.Read(110) == 75, "complete array" );
				data.Clear();
				d.Evaluate( 0.02f );
				t.Check( d.NumericArray.Count == 0, "empty array" );
				var mixed = new GameObject().AddComponent<SW2ArrayPin>();
				var payload = SW2Value.Zero( "r" );
				payload.Items.Store( "0", SW2Value.Text( "sample" ), true );
				payload.Items.Store( "1", SW2Value.Number( 15 ), true );
				mixed.Set( payload );
				SWCable.Connect( mixed, "Array", lead, "In" );
				d.Evaluate( 0.02f );
				var channel = new GameObject().AddComponent<SWArrayChannel>();
				channel.Device = d;
				channel.Refresh();
				t.Check( channel.ArrayValue != null && channel.ArrayValue.EqualContents( payload ) && channel.ArrayValue != payload, "E2 typed snapshot" );
				place.ArrayInput = false;
				place.Copy( d );
				t.Check( place.ArrayInput && place.BreakForce == 5000, "socket copy" );
				SWSendLevel( d, "Eject", 1 );
				t.Check( !d.Peer.IsValid() && !lead.Peer.IsValid() && d.NumericArray.Count == 0 && !lead.Seated, "loss of weld" );
				lead.GameObject.Destroy();
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceLight>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWLight>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				new GameObject().AddComponent<CameraComponent>();
				string common = "On,Red,Green,Blue,", rest = "RGB/Vector,SpriteSize,Brightness,Distance,TurnOn,TurnOff,Toggle,Trigger";
				CheckModeGuide( t, place, d, preview, live, common+rest, "", "Glow off", "SpriteSize" );
				t.Check( !d.Glow && !d.Directional && !d.Radiant && !d.StartOn && d.Colour == Color.Black && d.SpriteSize == 128 && d.Distance == 256 && d.Brightness == 2, "light defaults" );
				var vec = new GameObject().AddComponent<SWVector>();
				vec.Offset = new Vector3( 255, 0, 64 );
				var wire = SWCable.Connect( vec, "Vector", d, "RGB" );
				high.Value = 2048;
				zero.Value = 0;
				SWCable.Connect( high, "Out", d, "On" );
				SWCable.Connect( high, "Out", d, "SpriteSize" );
				place.Glow = true;
				place.Directional = true;
				place.Build( root, Transform.Zero, true, false, place.Settings() );
				CheckModeGuide( t, place, d, preview, live, common+"GlowBrightness,GlowSize,"+rest, "", "Glow on", "GlowSize" );
				SWCable.Connect( high, "Out", d, "GlowBrightness" );
				SWCable.Connect( high, "Out", d, "GlowSize" );
				var before = SWCable.At( d, "GlowSize" );
				t.Check( place.Build( root, Transform.Zero, false, false, "{\"Glow\":false,\"SpriteSize\":[]}" ) == null &&
					d.Glow && SWCable.At( d, "GlowSize" ) == before && d.Wired( "GlowBrightness" ), "reject partial glow edit" );
				for ( int i = 0; i < 6; i++ ) scene.GameTick( 0.02 );
				var sprite = root.GetComponentInChildren<SpriteRenderer>( true );
				var glow = root.GetComponentsInChildren<PointLight>( true ).First( x => x.GameObject.Name == "Wire glow" );
				t.Check( sprite.Active && sprite.Size.x == 256 && sprite.Color.r == 1 && glow.Active && glow.LightColor.r == 10 && glow.Radius == 1024 && root.GetComponentInChildren<SpotLight>().Active, "clamped light" );
				place.Glow = false;
				place.Copy( d );
				t.Check( place.Glow && place.Directional, "light copy" );
				SWCable.Connect( zero, "Out", d, "GlowSize" );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( !glow.Active && sprite.Active, "zero radius" );
				d.Glow = false;
				vec.Offset = new Vector3( 0,255,0 );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( !glow.Active && sprite.Color.g == 1 && !d.Wired( "GlowSize" ) && !d.Wired( "GlowBrightness" ) && SWCable.At( d, "RGB" ) == wire, "retain sprite" );
				d.Glow = true;
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( glow.Active && glow.Radius == 256 && glow.LightColor.g == 2, "restore defaults" );
				SWCable.Connect( zero, "Out", d, "On" );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( !glow.Active && !sprite.Active, "off" );
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceHoloemitter>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWHolo>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				string head = "Pos/Vector,X,Y,Z,", tail = "Color/Vector,FadeTime,LineBeam,GroundBeam,Size,Clear,Active,Grid/Grid,Draw";
				CheckModeGuide( t, place, d, preview, live, head+"Local,"+tail, "Out,Memory", "Local", "50" );
				root.GetComponent<Rigidbody>().MotionEnabled = false;
				root.WorldPosition = Vector3.Up * 5;
				var grid = new GameObject().AddComponent<SWHoloGrid>();
				var direct = new GameObject().AddComponent<SWHoloGrid>();
				grid.WorldPosition = Vector3.Up * 18;
				direct.WorldPosition = Vector3.Up * 25;
				high.Out.Emit( high, 1 );
				var common = SWCable.Connect( high, "Out", d, "Z" );
				SWCable.Connect( high, "Out", d, "Local" );
				d.Evaluate( 0.02f );
				t.Near( d.Point.z, 6, "emitter frame" );
				d.ToggleLink( direct.GameObject );
				t.Check( !d.Wired( "Local" ) && ModePins( d.Pins().Inputs ) == head+tail && SWCable.At( d, "Z" ) == common, "link retires Local" );
				var gridGuide = SWGuide.Build( place.ToolId, d );
				live.Tick();
				SWCheckGuide( t, place.ToolId, d, d.Pins() );
				t.Check( gridGuide.Summary.Contains( "Grid" ) && live.Descendants.OfType<Sandbox.UI.Label>().Any( l => l.Text == gridGuide.Summary ) && !gridGuide.Rows.Any( r => r.Names == "Local" ), "linked guide" );
				SWCable.Connect( grid, "Grid", d, "Grid" );
				d.Evaluate( 0.02f );
				t.Near( d.Point.z, 26, "direct wins" );
				d.ToggleLink( direct.GameObject );
				d.Evaluate( 0.02f );
				t.Near( d.Point.z, 19, "wired fallback" );
				grid.UseGPS = 1;
				d.Evaluate( 0.02f );
				t.Near( d.Point.z, 1, "world" );
				var marker = new GameObject().AddComponent<SWMarker>();
				marker.Support = direct.GameObject;
				grid.UseGPS = 0;
				grid.Reference = marker;
				d.Evaluate( 0.02f );
				t.Near( d.Point.z, 26, "reference" );
				SWCable.Connect( direct, "Grid", d, "Grid" );
				t.Check( d.Grid == direct && !d.Wired( "Local" ), "replace wired" );
				direct.GameObject.Destroy();
				for ( int i = 0; i < 6; i++ ) scene.GameTick( 0.02 );
				t.Check( !d.Wired( "Grid" ) && !d.Wired( "Local" ) && ModePins( d.Pins().Inputs ) == head+"Local,"+tail, "grid deleted" );
				d.WriteCell( 4, 0 );
				d.WriteCell( 1, 21 );
				d.WriteCell( 0, 1 );
				d.Evaluate( 0.02f );
				t.Check( d.Point.x == 21 && d.Read( 4 ) == 0 && !d.WriteCell( 14, 1 ), "wirelink point" );
				var pair = new GameObject();
				var child = new GameObject();
				child.Parent = pair;
				var other = child.AddComponent<SWHoloGrid>();
				var emitter = pair.AddComponent<SWHolo>();
				SWCable.Connect( other, "Grid", emitter, "Grid" );
				var saved = pair.Serialize().ToJsonString();
				pair.Destroy();
				scene.GameTick( 0.02 );
				var restored = new GameObject();
				restored.Deserialize( Json.ParseToJsonObject( saved ) );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				var loaded = restored.GetComponent<SWHolo>();
				t.Check( loaded.Wired( "Grid" ) && loaded.Grid.IsValid() && SWPorts.Find( loaded, "Local", false ) == null, "grid reload" );
				restored.Destroy();
				root.Destroy();
			}
			{
				var place = new GameObject().AddComponent<SWPlaceRtScreen>();
				var root = place.Build( new GameObject(), Transform.Zero, true, false, place.Settings() );
				var d = root.GetComponent<SWRenderScreen>();
				var preview = panel.AddChild<SWHelp>();
				var live = panel.AddChild<SWHelp>();
				preview.Bind( place.ToolId, place, "Inputs" );
				live.Bind( place.ToolId, d, "Inputs" );
				string common = "Active,Camera/Video,Scroll X,Scroll Y,Scale X,Scale Y";
				string colors = ",Param Color1/Vector,Param Color2/Vector,Param ColorPeriod";
				string[] names = { "Normal", "Projector", "Noisy projector", "Flicker 128", "Flicker 256", "Combine display", "Combine interface", "Combine hologram", "Security noise", "TV noise", "Scanlines" };
				t.Check( d.Effect == SWMonitorEffect.Normal && place.Effect == d.Effect, "normal screen" );
				var camera = GameObject.Clone( "swire/media/rt_camera.prefab" ).GetComponent<SWRenderCamera>();
				var feed = SWCable.Connect( camera, "Video", d, "Camera" );
				high.Value = 1;
				zero.Value = 0;
				foreach ( string key in new string[] { "Active", "Scale X", "Scale Y", "Scroll X", "Scroll Y" } )
					SWCable.Connect( key.StartsWith( "Scroll" ) ? zero : high, "Out", d, key );
				for ( int i = 0; i < 11; i++ )
				{
					place.Effect = (SWMonitorEffect)i;
					place.Build( root, Transform.Zero, true, false, place.Settings() );
					string extra = i == 1 ? ",Param NoiseScale" : i == 5 || i == 7 ? colors : "";
					CheckModeGuide( t, place, d, preview, live, common+extra, "", names[i], i == 1 ? "NoiseScale" : i == 5 || i == 7 ? "Color1" : "Video" );
					place.Effect = SWMonitorEffect.Normal;
					place.Copy( d );
					t.Check( place.Effect == (SWMonitorEffect)i && SWCable.At( d, "Camera" ) == feed, "screen copy " + i );
				}
				var vector = new GameObject().AddComponent<SWVector>();
				vector.Offset = new Vector3( 1,0,0 );
				d.Effect = SWMonitorEffect.Display;
				var first = SWCable.Connect( vector, "Vector", d, "Param Color1" );
				var second = SWCable.Connect( vector, "Vector", d, "Param Color2" );
				var period = SWCable.Connect( high, "Out", d, "Param ColorPeriod" );
				d.Effect = SWMonitorEffect.Hologram;
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( d.Tint1.x == 1 && d.Tint2.z == 0 && d.Period == 1 && SWCable.At( d, "Param Color1" ) == first && SWCable.At( d, "Param Color2" ) == second && SWCable.At( d, "Param ColorPeriod" ) == period, "shared parameters" );
				foreach ( var pin in new string[]{"Param Color1","Param Color2","Param ColorPeriod"} ) SWCable.Unlink(d,pin);
				scene.GameTick(0.04);
				t.Check(d.Tint1==Vector3.Zero && d.Tint2==Vector3.Zero && d.Period==0,"unplugging sends black and zero period");
				SWCable.Connect(vector,"Vector",d,"Param Color1");
				SWCable.Connect(vector,"Vector",d,"Param Color2");
				SWCable.Connect(high,"Out",d,"Param ColorPeriod");
				d.Effect = SWMonitorEffect.Projector;
				t.Check( !d.Wired( "Param Color1" ) && !d.Wired( "Param Color2" ) && !d.Wired( "Param ColorPeriod" ), "removed tints" );
				SWCable.Connect( zero, "Out", d, "Param NoiseScale" );
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( d.Noise == 0, "wired zero noise" );
				t.Check( place.Build( root, Transform.Zero, false, false, "{\"Effect\":\"99\"}" ) == null &&
					d.Effect == SWMonitorEffect.Projector && d.Wired( "Param NoiseScale" ), "reject unknown monitor" );
				d.Effect = SWMonitorEffect.Normal;
				d.Effect = SWMonitorEffect.Projector;
				for ( int i = 0; i < 4; i++ ) scene.GameTick( 0.02 );
				t.Check( !d.Wired( "Param NoiseScale" ) && d.Noise == 8 && d.Period == 0.1f && d.Tint1 == Vector3.One * 0.99f && d.Tint2 == Vector3.One && d.SourceCamera == camera.GameObject && root.GetComponents<SWCable>().Count() == 6, "defaults and six common cables" );
				camera.GameObject.Destroy();
				root.Destroy();
			}
		}
	}
	finally { scene.Destroy(); }
}

// Save one routed circuit per placement mode. Reload the live wire, remove
// its pin through a committed edit, then reload again before restoring it.
void CheckModeSaves( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tools = new GameObject();
			GameObject Reload( GameObject old )
			{
				for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
				string json = old.Serialize().ToJsonString();
				old.Destroy();
				scene.GameTick( 0.02 );
				var copy = new GameObject();
				copy.Deserialize( Json.ParseToJsonObject( json ) );
				for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
				return copy;
			}
			var circuit = new GameObject();
			var scalar = GameObject.Clone( "swire/inputs/value.prefab" ).GetComponent<SWValue>();
			var toggle = GameObject.Clone( "swire/inputs/switch.prefab" ).GetComponent<SWSwitch>();
			var display = new GameObject().AddComponent<SWIndicator>();
			scalar.GameObject.Parent = toggle.GameObject.Parent = display.GameObject.Parent = circuit;
			scalar.Value = 5;
			toggle.OnValue = 7;
			SWCable.Connect( scalar, "Out", toggle, "Set" );
			SWCable.Connect( toggle, "Out", display, "A" );
			circuit = Reload( circuit );
			scalar = circuit.GetComponentsInChildren<SWValue>().First();
			toggle = circuit.GetComponentsInChildren<SWSwitch>().First();
			display = circuit.GetComponentsInChildren<SWIndicator>().First();
			t.Check( scalar.Value == 5 && toggle.OnValue == 7 && display.A == 7 && toggle.Wired( "Set" ) && display.Wired( "A" ),
				"legacy Value and Switch reload with both wires" );
			scalar.Value = -1;
			for ( int i = 0; i < 5; i++ ) scene.GameTick( 0.02 );
			t.Near( display.A, 0, "restored switch still responds to signed Set" );
			circuit.Destroy();

			void Save( SWPlacement tool, string pin, bool output, string active, string removed )
			{
				string label = tool.ToolId + " save " + pin;
				var pair = new GameObject();
				var root = tool.Build( new GameObject(), Transform.Zero, true, true, active );
				root.Parent = pair;
				var d = tool.Match( root );
				var side = new GameObject();
				side.Parent = pair;
				SWCable wire;
				if ( output )
				{
					if ( pin == "String" ) wire = SWCable.Connect( d, pin, side.AddComponent<SWTextScreen>(), "Source" );
					else if ( pin == "Vector" ) wire = SWCable.Connect( d, pin, side.AddComponent<SWMeasure>(), "A" );
					else if ( pin == "Out" ) wire = SWCable.Connect( d, pin, side.AddComponent<SWDupeDrive>(), "Data" );
					else wire = SWCable.Connect( d, pin, side.AddComponent<SWIndicator>(), "A" );
				}
				else if ( pin == "In" ) wire = SWCable.Connect( side.AddComponent<SWArray>(), "Array", d, pin );
				else if ( tool is SWPlaceMeasure ) wire = SWCable.Connect( side.AddComponent<SWVector>(), "Vector", d, pin );
				else wire = SWCable.Connect( side.AddComponent<SWValue>(), "Out", d, pin );
				t.Check( wire.IsValid(), label + " initial" );
				if ( !wire.IsValid() ) { pair.Destroy(); return; }
				wire.Anchors.Add( pair );
				wire.Offsets.Add( Vector3.Up );
				var before = ModePins( d.Pins().Inputs ) + "|" + ModePins( d.Pins().Outputs );
				pair = Reload( pair );
				root = pair.Children.First( x => tool.Match( x ).IsValid() );
				d = tool.Match( root );
				var saved = pair.GetComponentsInChildren<SWCable>().FirstOrDefault();
				t.Check( saved.IsValid() && saved.Anchors.Count == 1 && saved.Anchors[0] == pair && saved.Offsets[0] == Vector3.Up &&
					(saved.Target as SWDevice).Wired( saved.InputName ) && (output ? saved.Source : saved.Target) == d &&
					before == ModePins( d.Pins().Inputs ) + "|" + ModePins( d.Pins().Outputs ), label + " bound" );
				if ( d is SWHolo h ) h.ToggleLink( pair.AddComponent<SWHoloGrid>().GameObject );
				else tool.Build( root, Transform.Zero, false, false, removed );
				t.Check( SWPorts.Find( d, pin, output ) == null && !pair.GetComponentsInChildren<SWCable>().Any(), label + " retired" );
				pair = Reload( pair );
				root = pair.Children.First( x => tool.Match( x ).IsValid() );
				d = tool.Match( root );
				t.Check( SWPorts.Find( d, pin, output ) == null, label + " absent after reload" );
				if ( d is SWHolo emitter ) emitter.ToggleLink( pair );
				else tool.Build( root, Transform.Zero, false, false, active );
				t.Check( SWPorts.Find( d, pin, output ) != null && !pair.GetComponentsInChildren<SWCable>().Any(), label + " no resurrection" );
				pair.Destroy();
				scene.GameTick( 0.02 );
			}
			Save( tools.AddComponent<SWPlaceMotor>(), "RPM", false, "{\"DriveMode\":\"ConstantSpeed\",\"RPM\":45}", "{\"DriveMode\":\"Torque\"}" );
			Save( tools.AddComponent<SWPlaceClock>(), "SlopeRaiseTime", false, "{\"Wave\":\"Saw\"}", "{\"Wave\":\"Pulse\"}" );
			Save( tools.AddComponent<SWPlaceLatch>(), "While", false, "{\"Mode\":\"ToggleWhile\"}", "{\"Mode\":\"Toggle\"}" );
			Save( tools.AddComponent<SWPlaceFunction>(), "A", false, "{\"Operation\":\"Sqrt\"}", "{\"Operation\":\"Pi\"}" );
			Save( tools.AddComponent<SWPlaceMulti>(), "Choice", false, "{\"Operation\":\"Select\"}", "{\"Operation\":\"Average\"}" );
			Save( tools.AddComponent<SWPlaceMeasure>(), "B", false, "{\"Operation\":\"Dot\"}", "{\"Operation\":\"Length\"}" );
			Save( tools.AddComponent<SWPlaceCalendar>(), "Clk", false, "{\"Operation\":\"ServerTime\"}", "{\"Operation\":\"OsTime\"}" );
			Save( tools.AddComponent<SWPlaceText>(), "String", true, "{\"Operation\":\"Upper\"}", "{\"Operation\":\"Length\"}" );
			Save( tools.AddComponent<SWPlaceVectorGate>(), "Min", false, "{\"Operation\":\"Clamp\"}", "{\"Operation\":\"Identity\"}" );
			Save( tools.AddComponent<SWPlaceAngleGate>(), "Yaw", false, "{\"Operation\":\"Compose\"}", "{\"Operation\":\"Decompose\"}" );
			Save( tools.AddComponent<SWPlaceEntityGate>(), "Vector", true, "{\"Operation\":\"Position\"}", "{\"Operation\":\"Name\"}" );
			Save( tools.AddComponent<SWPlaceButton>(), "Set", false, "{\"Toggle\":true}", "{\"Toggle\":false}" );
			Save( tools.AddComponent<SWPlaceDynamicButton>(), "Set", false, "{\"Toggle\":true}", "{\"Toggle\":false}" );
			Save( tools.AddComponent<SWPlaceColorer>(), "R", true, "{\"OutputColour\":true}", "{\"OutputColour\":false}" );
			Save( tools.AddComponent<SWPlaceSpeed>(), "X", true, "{\"LocalAxes\":true}", "{\"LocalAxes\":false}" );
			Save( tools.AddComponent<SWPlaceScreen>(), "B", false, "{\"TwoRows\":true}", "{\"TwoRows\":false}" );
			Save( tools.AddComponent<SWPlaceGate>(), "H", false, "{\"Operation\":\"Add\"}", "{\"Operation\":\"Divide\"}" );
			Save( tools.AddComponent<SWPlaceRelay>(), "2A", false, "{\"Throws\":2}", "{\"Throws\":1}" );
			Save( tools.AddComponent<SWPlaceRadio>(), "4", true, "{\"Signals\":4}", "{\"Signals\":1}" );
			Save( tools.AddComponent<SWPlaceTargetFinder>(), "2-HoldTarget", false, "{\"MaxTargets\":2}", "{\"MaxTargets\":1}" );
			Save( tools.AddComponent<SWPlaceInteractiveprop>(), "Button2", true, "{\"ButtonCount\":2}", "{\"ButtonCount\":1}" );
			Save( tools.AddComponent<SWPlaceRanger>(), "Vel X", true, "{\"OutputMotion\":true}", "{\"OutputMotion\":false}" );
			Save( tools.AddComponent<SWPlaceTextreceiver>(), "Match 2", true, "{\"Matches\":\"a\\nb\"}", "{\"Matches\":\"a\"}" );
			var valuesTool = tools.AddComponent<SWPlaceValues>();
			Save( valuesTool, "Value1", true, "{\"Value1\":\"5\"}", "{\"Value1\":\"\"}" );
			Save( valuesTool, "Value20", true, "{\"Value20\":\"5\"}", "{\"Value20\":\"\"}" );
			Save( tools.AddComponent<SWPlaceServerinfo>(), "Players", true, "{\"Operation\":\"Combined\"}", "{\"Operation\":\"NumPlayers\"}" );
			Save( tools.AddComponent<SWPlaceBeacon>(), "Direction_X", true, "{\"OutputDirection\":true}", "{\"OutputDirection\":false}" );
			Save( tools.AddComponent<SWPlaceVthruster>(), "Yaw", false, "{\"AngleInputs\":true}", "{\"AngleInputs\":false}" );
			Save( tools.AddComponent<SWPlacePlug>(), "In", false, "{\"ArrayInput\":true}", "{\"ArrayInput\":false}" );
			Save( tools.AddComponent<SWPlaceSocket>(), "Out", true, "{\"ArrayInput\":true}", "{\"ArrayInput\":false}" );
			Save( tools.AddComponent<SWPlaceLight>(), "GlowSize", false, "{\"Glow\":true}", "{\"Glow\":false}" );
			Save( tools.AddComponent<SWPlaceHoloemitter>(), "Local", false, "{\"KeepLatestDot\":true}", "{\"KeepLatestDot\":false}" );
			Save( tools.AddComponent<SWPlaceRtScreen>(), "Param NoiseScale", false, "{\"Effect\":\"Projector\"}", "{\"Effect\":\"Normal\"}" );
		}
	}
	finally { scene.Destroy(); }
}
