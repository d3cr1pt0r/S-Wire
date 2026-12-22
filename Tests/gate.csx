// Wiremod d2535e0, wire/gates/{arithmetic,logic,selection,comparison,bitwise,trig}.lua
string GateInputs( SWBinaryOp op )
{
	switch ( op )
	{
		case SWBinaryOp.Percent: return "Value,Max";
		case SWBinaryOp.Add: case SWBinaryOp.Multiply: case SWBinaryOp.Min: case SWBinaryOp.Max: case SWBinaryOp.Average:
		case SWBinaryOp.And: case SWBinaryOp.Or: case SWBinaryOp.Xor: case SWBinaryOp.Nand: case SWBinaryOp.Nor: case SWBinaryOp.Xnor:
			return "A,B,C,D,E,F,G,H";
		default: return "A,B";
	}
}

void CheckGatePorts( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var place = new GameObject().AddComponent<SWPlaceGate>();
			var floor = new GameObject();
			floor.Tags.Add( "world" );
			var root = place.Build( floor, Transform.Zero, true, false, place.Settings() );
			var gate = root.GetComponent<SWGate>();
			t.Check( gate.Operation == SWBinaryOp.Add && gate.BodyId == 43 && gate.Caption == "" &&
				root.GetComponent<Rigidbody>().MotionEnabled && root.GetComponentInChildren<FixedJoint>().Body == floor, "Gate mounted defaults" );
			var high = new GameObject().AddComponent<SWValue>();
			var zero = new GameObject().AddComponent<SWValue>();
			high.Out.Emit( high, 10 );
			zero.Value = 0;
			var first = new GameObject().AddComponent<SWIndicator>();
			var second = new GameObject().AddComponent<SWIndicator>();
			var one = SWCable.Connect( gate, "Out", first, "A" );
			var two = SWCable.Connect( gate, "Out", second, "A" );
			gate.Out.Emit( gate, 7 );
			var inspector = new GameObject().AddComponent<SW2Chip>();
			t.Check( inspector.Upload( new SW2Documents().Template( "Port Inspector" ) ), "Gate E2 inspector" );
			var layouts = new SWBinaryOp[] { SWBinaryOp.Add, SWBinaryOp.Divide, SWBinaryOp.Percent };
			foreach ( var from in layouts )
			{
				gate.Operation = from;
				gate.ExposeWirelink = true;
				if ( from != SWBinaryOp.Add ) inspector.Machine.Fire( "OnUse" );
				CheckInspectorPorts( t, inspector, gate );
				gate.ExposeWirelink = false;
				foreach ( var to in layouts )
				{
					gate.Operation = from;
					var cables = new Dictionary<string, SWCable>();
					foreach ( string name in GateInputs( from ).Split( ',' ) )
						cables[name] = SWCable.Connect( name == "B" ? zero : high, "Out", gate, name );
					var bent = cables.Values.First();
					bent.Anchors.Add( zero.GameObject );
					bent.Offsets.Add( Vector3.Up );
					bent.Tint = Color.Red;
					bent.Width = 2;
					place.Operation = to;
					t.Check( gate.Operation == from && SWCable.At( gate, bent.InputName ) == bent, "Gate preview isolation" );
					t.Check( place.Build( root, Transform.Zero, false, false, place.Settings() ) == root && gate.Operation == to, "Gate update " + from + " to " + to );
					place.Operation = from;
					place.Copy( gate );
					t.Check( place.Operation == to, "Gate copy " + to );
					var names = GateInputs( to ).Split( ',' );
					foreach ( var pair in cables )
					{
						var source = pair.Key == "B" ? zero : high;
						if ( names.Contains( pair.Key ) )
							t.Check( gate.Wired( pair.Key ) && SWCable.At( gate, pair.Key ) == pair.Value &&
								source.Out.Connections.Contains( pair.Value ) && bent.Anchors.Count == 1 && bent.Anchors[0] == zero.GameObject &&
								bent.Offsets[0] == Vector3.Up && bent.Width == 2 && bent.Tint == Color.Red, "Gate kept " + pair.Key );
						else t.Check( !gate.Wired( pair.Key ) && SWCable.At( gate, pair.Key ) == null &&
							!source.Out.Connections.Contains( pair.Value ) && SWCable.Connect( source, "Out", gate, pair.Key ) == null, "Gate removed " + pair.Key );
					}
					foreach ( var name in names )
						if ( !cables.ContainsKey( name ) ) t.Check( !gate.Wired( name ) && SWCable.At( gate, name ) == null, "Gate fresh " + name );
					if ( from != SWBinaryOp.Percent && to != SWBinaryOp.Percent )
						t.Check( gate.A == 10 && gate.B == 0 && gate.Wired( "B" ), "Gate retained high and wired zero" );
					t.Check( first.A == 7 && second.A == 7 && gate.Out.Connections.Count == 2 &&
						SWCable.At( first, "A" ) == one && SWCable.At( second, "A" ) == two, "Gate live fan-out" );
				}
			}
			gate.Operation = SWBinaryOp.Add;
			var extra = SWCable.Connect( high, "Out", gate, "H" );
			int revision = gate.InputRevision( "H" );
			gate.Operation = (SWBinaryOp)99;
			place.Build( root, Transform.Zero, false, false, "{\"Operation\":\"Divide\",\"Housing\":[]}" );
			var rule = SWLimits.Current().Rules["gate_comparison"];
			rule.Value = 0;
			place.Operation = SWBinaryOp.Equal;
			try { place.Build( root, Transform.Zero, false, false, place.Settings() ); }
			finally { rule.Value = 1; }
			t.Check( gate.Operation == SWBinaryOp.Add && SWCable.At( gate, "H" ) == extra && gate.H == 10 &&
				gate.InputRevision( "H" ) == revision, "Gate invalid and banned edits preserve H" );
			SWCable.Connect( gate, "Out", gate, "G" );
			SWCable.Connect( high, "Out", gate, "B" );
			place.Operation = SWBinaryOp.Divide;
			place.Build( root, Transform.Zero, false, false, place.Settings() );
			t.Check( !gate.Wired( "H" ) && !gate.Wired( "G" ) && gate.H == 0 && gate.Out.Connections.Count == 2, "Gate tool releases feedback and H" );
			place.Operation = SWBinaryOp.Average;
			place.Build( root, Transform.Zero, false, false, place.Settings() );
			t.Near( gate.Evaluate( 0 ), 5, "Gate tool Average after Divide" );
			var other = new GameObject().AddComponent<SWValue>();
			other.Out.Emit( other, 12 );
			SWCable.Connect( other, "Out", gate, "H" );
			t.Near( gate.Evaluate( 0 ), 11, "Gate tool Average after rewiring" );
			gate.Operation = SWBinaryOp.Percent;
			t.Check( gate.A == 0 && gate.B == 0 && gate.H == 0, "Percent starts with empty operands" );
			SWSendLevel( gate, "Value", 3 );
			SWSendLevel( gate, "Max", 4 );
			t.Near( gate.Evaluate( 0 ), 75, "Gate direct Percent writes" );
			SWSendLevel( gate, "Max", 0.00001f );
			t.Near( gate.Evaluate( 0 ), 0, "Gate Percent near-zero guard" );
			gate.Operation = SWBinaryOp.Add;
			t.Check( gate.A == 0 && gate.B == 0, "Percent direct writes never leak to letters" );
			SWSendLevel( gate, "A", 9 );
			SWSendLevel( gate, "H", 8 );
			gate.Operation = SWBinaryOp.Divide;
			gate.Operation = SWBinaryOp.Add;
			t.Check( gate.A == 9 && gate.H == 0, "Gate direct writes follow surviving names" );
			CheckGateHelp( t, place, gate );
			var counter = new GameObject().AddComponent<SWCounter>();
			var count = SWCable.Connect( gate, "Out", counter, "Increment" );
			var link = SWCable.Connect( gate, "Wirelink", inspector, "Device" );
			gate.Operation = SWBinaryOp.Add;
			gate.Operation = SWBinaryOp.Divide;
			gate.Operation = SWBinaryOp.Percent;
			gate.Out.Emit( gate, 8 );
			t.Check( link != null && SWCable.At( inspector, "Device" ) == link &&
				SWCable.At( counter, "Increment" ) == count && counter.Evaluate( 0 ) == 1, "Gate keeps Wirelink and high Out without a second edge" );
			root.Destroy();
			for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
			t.Check( SWCable.At( first, "A" ) == null && SWCable.At( second, "A" ) == null &&
				!inspector.Wired( "Device" ) && !counter.Wired( "Increment" ) &&
				!first.Wired( "A" ) && !second.Wired( "A" ) && first.A == 0 && second.A == 0, "Gate removal releases both receivers" );
			CheckGateRestore( t, scene );
		}
	}
	finally { scene.Destroy(); }
}

void CheckGateRestore( SWChecks t, Scene scene )
{
	var root = new GameObject();
	var source = root.AddComponent<SWValue>();
	var gate = root.AddComponent<SWGate>();
	SWCable.Connect( source, "Out", gate, "H" );
	gate.Operation = SWBinaryOp.Percent;
	SWCable.Connect( source, "Out", gate, "Max" );
	var stale = root.AddComponent<SWCable>( false );
	stale.Source = source;
	stale.Output = "Out";
	stale.Target = gate;
	stale.InputName = "A";
	stale.Enabled = true;
	for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
	t.Check( SWCable.At( gate, "A" ) == null && source.Out.Connections.Count == 1, "Gate rejects old Percent A after load" );
	var saved = root.Serialize().ToJsonString();
	root.Destroy();
	scene.GameTick( 0.02 );
	var copy = new GameObject();
	copy.Deserialize( Json.ParseToJsonObject( saved ) );
	scene.GameTick( 0.02 );
	var loaded = copy.GetComponent<SWGate>();
	var sender = copy.GetComponent<SWValue>();
	t.Check( loaded.Operation == SWBinaryOp.Percent && loaded.Wired( "Max" ) && sender.Out.Connections.Count == 1, "Gate reload Max" );
	loaded.Operation = SWBinaryOp.Add;
	t.Check( !loaded.Wired( "H" ) && sender.Out.Connections.Count == 0 && loaded.Evaluate( 0 ) == 0, "Gate reload no resurrection" );
	SWCable.Connect( sender, "Out", loaded, "A" );
	sender.Destroy();
	for ( int i = 0; i < 3; i++ ) scene.GameTick( 0.02 );
	t.Check( !loaded.Wired( "A" ) && loaded.A == 0, "Gate released deleted source" );
}
