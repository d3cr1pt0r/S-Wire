void SWSendLevel( SWDevice target, string name, float level )
{
	new SWPorts().Deliver( target, SWPorts.Find( target, name, false ), level, level > 0f, null );
}

void CheckWorkshop( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var pattern = new SWPattern();
			t.Check( pattern.Find( "GO 123 and", "^go%s+(%d+)%s+(%a+)$", true ) && pattern.Captures == "123,and", "public chat pattern captures" );
			t.Check( pattern.Find( "AA (())", "^([A-Z])%1%s%b()$", false ), "balanced text and backreference" );
			t.Check( pattern.Find( "start! end", "%f[%a]e.-d()", false ) && pattern.Captures == "11", "frontier and position capture" );
			t.Check( !pattern.Find( "ab", "[", false ) && pattern.Error.Length > 0, "malformed pattern rejected" );
			t.Check( !pattern.Find( "aaaaaaaaaaaaaaaaaaaaaa", "a*a*a*a*a*b", false ) && pattern.Error.Length > 0, "pattern backtracking bounded" );
			var receiver = new GameObject().AddComponent<SWTextReceiver>();
			receiver.Matches = "^go (%d+)$\n[";
			receiver.LuaPatterns = true;
			var display = new GameObject().AddComponent<SWTextScreen>();
			var sender = new GameObject();
			receiver.ReceiveFrom( "GO 52", sender );
			SWCable.Connect( receiver, "Matches 1", display, "Source" );
			t.Check( SWPorts.Find( receiver, "Match 1", true ).Port.Value == 1 && receiver.Marked == sender && receiver.TextAt(25).Length > 0, "mixed valid and invalid matches" );
			var bridge = new GameObject().AddComponent<SWSignalBridge>();
			bridge.A = 3.5f;
			bridge.FromSandbox( 12f );
			t.Near( bridge.Evaluate(0.02f), 12f, "signal bridge independent directions" );
			var returnPath = new GameObject().AddComponent<SWSignalBridge>();
			bridge.ToSandbox.Connections.Add( new SignalConnection { Target = returnPath, Input = "FromSandbox" } );
			bridge.A = 0.75f;
			for ( int i = 0; i < 4; i++ ) scene.GameTick(0.02);
			t.Near( returnPath.Evaluate(0.02f), 0.75f, "native analog signal round trip" );
			bridge.ExposeWirelink = true;
			t.Check( SWPorts.Find(bridge,"Wirelink",true).Kind == SWLink.Wire, "attach Wirelink" );
			bridge.ExposeWirelink = false;
			t.Check( SWPorts.Find(bridge,"Wirelink",true) == null, "detach Wirelink" );

			var bank = new GameObject().AddComponent<SWConstants>();
			bank.AngleValue = new Vector3( 5f, 90f, -7f );
			bank.VectorValue = new Vector3( 9f, -1f, 2f );
			var angle = new GameObject().AddComponent<SWAngleGate>();
			var vectors = new GameObject().AddComponent<SWVectorGate>();
			angle.Operation = SWAngleOp.Select;
			angle.Choice = 8f;
			vectors.Operation = SWVectorOp.SelectEight;
			vectors.Scalar = 8f;
			SWCable.Connect( bank, "Angle", angle, "H" );
			SWCable.Connect( bank, "Vector", vectors, "H" );
			var text = new GameObject().AddComponent<SWText>();
			text.Operation = SWTextOp.Select;
			text.Index = 8f;
			var formatter = new GameObject().AddComponent<SWAngleGate>();
			formatter.Operation = SWAngleOp.ToStringValue;
			SWCable.Connect( angle, "Angle", formatter, "A" );
			SWCable.Connect( formatter, "String", text, "H" );
			var marker = new GameObject().AddComponent<SWMarker>();
			marker.Support = sender;
			sender.WorldPosition = Vector3.Up * 10f;
			var entity = new GameObject().AddComponent<SWEntityGate>();
			SWCable.Connect( marker, "Entity", entity, "A" );
			entity.Operation = SWEntityOp.LocalToWorld;
			SWCable.Connect( bank, "Vector", entity, "Point" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Check( display.Content == "52", "capture transmitted through indexed text cable" );
			t.Check( angle.Sample == bank.AngleValue && vectors.Sample == bank.VectorValue, "typed constant and eight-way gates" );
			t.Check( text.Text == SWAngleGate.Triple(bank.AngleValue), "string from angle through H" );
			t.Check( entity.Sample == bank.VectorValue + sender.WorldPosition, "local to world entity transform" );
			vectors.Operation = SWVectorOp.RandomUnit;
			t.Near( vectors.Calculate(0.02f).Length, 1f, "random unit vector" );
			vectors.Operation = SWVectorOp.AnglesRadians;
			t.Near( vectors.Apply( Vector3.Left, Vector3.Zero, 0.02f ).y, MathF.PI / 2f, "vector yaw radians" );
			receiver.Clear();
			t.Check( receiver.TextAt(1) == "" && !receiver.Marked.IsValid(), "clearing drops speaker and captures" );

			var q = new GameObject().AddComponent<SWQuadratic>();
			q.A = 1f; q.B = -3f; q.C = 2f;
			t.Check( q.Evaluate(0f) == 1f && q.Pos.Value == 2f && q.Neg.Value == 1f, "two quadratic roots" );
			q.B = 0f;
			t.Check( q.Evaluate(0f) == 0f && q.Pos.Value == 0f && q.Neg.Value == 0f, "no real roots" );
			var calendar = new GameObject().AddComponent<SWCalendar>();
			calendar.Operation = SWCalendarOp.TimeDateDecoder;
			calendar.SecondsOfDay = 3723f;
			calendar.Date = 2026f * 366f + 222f;
			calendar.Evaluate(0f);
			t.Check( calendar.Hours.Value == 1 && calendar.Minutes.Value == 2 && calendar.Seconds.Value == 3 && calendar.Year.Value == 2026 && calendar.Day.Value == 222, "time date decoding" );
			calendar.Operation = SWCalendarOp.OsTime;
			t.Check( calendar.Evaluate(0f) >= 0f && calendar.Evaluate(0f) < 86400f, "host time" );
			var grid = new GameObject().AddComponent<SWGridRam>();
			grid.WriteX = 63f; grid.WriteY = 63f; grid.Data = 23f;
			SWSendLevel( grid, "Clk", 1f ); SWSendLevel( grid, "Clk", 0f );
			t.Near( grid.Evaluate(0f), 0f, "XY write leaves origin alone" );
			grid.ReadX = 63f; grid.ReadY = 63f;
			t.Near( grid.Evaluate(0f), 23f, "XY grid far corner" );
			SWSendLevel( grid, "Reset", 1f );
			t.Near( grid.Evaluate(0f), 0f, "grid reset" );

			var lcd = GameObject.Clone( "swire/outputs/lcd.prefab" ).GetComponent<SWLcd>();
			lcd.Columns = 56;
			lcd.Rows = 16;
			lcd.WriteCell(1021,-1f);
			lcd.WriteCell(1011,65f);
			lcd.Evaluate(0f);
			t.Check( lcd.Lines.Length == 911 && lcd.Lines[910] == 'A' && lcd.Read(1021) == 0f, "LCD cursor wrap at 56 by 16" );
			lcd.WriteCell(1015,1f);
			lcd.WriteCell(1011,66f);
			t.Check( lcd.Read(0) == 66 && lcd.Read(894) == 65 && lcd.Read(895) == 0, "LCD shift does not cross rows" );
			lcd.WriteCell(1017,15f);
			t.Check( lcd.Read(894) == 0 && !lcd.WriteCell(1009,57f) && !lcd.WriteCell(1024,23f), "LCD row clear and address bounds" );
			lcd.WriteCell(1009,12f); lcd.WriteCell(1010,3f); lcd.WriteCell(1022,1f);
			lcd.Evaluate(0f);
			t.Check( lcd.Lines.Length == 38 && lcd.Cursor.y > 0f, "LCD wired dimensions override initial settings" );

			var panel = new GameObject().AddComponent<SWInteractiveProp>();
			panel.ButtonCount = 30; panel.SwitchCount = 4; panel.KnobCount = 3;
			panel.Contact( panel.WorldPosition, true );
			panel.Contact( panel.WorldPosition, false );
			t.Check( SWPorts.Find(panel,"Button16",true) != null && SWPorts.Find(panel,"Button17",true) == null && SWPorts.Find(panel,"Knob3",true) != null, "panel configurable controls and limits" );
			var holo = new GameObject().AddComponent<SWHolo>();
			holo.KeepPoints = true; holo.LineBeam = 1f;
			for ( int i = 0; i < 155; i++ ) { holo.X = i; holo.Evaluate(0.02f); }
			t.Check( holo.Dots.Count == 150 && !holo.Dots.ContainsKey(5) && holo.Dots.ContainsKey(155), "retained point cap" );
			holo.Clear();
			t.Check( holo.Dots.Count == 0 && holo.Styles.Count == 0 && holo.Colors.Count == 0, "point cleanup" );
			holo.FadeTime = 0.05f;
			holo.Evaluate(0.02f);
			holo.EnabledInput = 0f;
			var camera = GameObject.Clone( "swire/media/rt_camera.prefab" ).GetComponent<SWRenderCamera>();
			var screen = GameObject.Clone( "swire/media/rt_screen.prefab" ).GetComponent<SWRenderScreen>();
			camera.FieldOfView = 102f;
			SWCable.Connect( camera, "Video", screen, "Camera" );
			var scale = new GameObject().AddComponent<SWValue>();
			scale.Value = 0.5f;
			SWCable.Connect( scale, "Out", screen, "Scale X" );
			var emitter = GameObject.Clone( "swire/media/egp_emitter.prefab" ).GetComponent<SWGraphicsEmitter>();
			var hud = GameObject.Clone( "swire/media/egp_hud.prefab" ).GetComponent<SWGraphicsHud>();
			hud.Toggle();
			emitter.Make(1,1);
			hud.Make(2,1);
			for ( int i = 0; i < 10; i++ ) scene.GameTick(0.02);
			t.Check( camera.Feed.IsValid() && camera.Feed.Camera.IsValid() && screen.SourceCamera == camera.GameObject && screen.Crop.x == 0.5f, "RT camera prefab and screen crop" );
			t.Near( camera.Feed.Camera.FieldOfView, 102f, "RT lens FOV" );
			t.Check( holo.Dots.Count == 0, "retained points expire independently" );
			t.Check( hud.Visible() && hud.HasObject(2) && emitter.HasObject(1) && scene.GetAllComponents<WorldPanel>().Any(), "HUD opt in and world graphics projection" );
			hud.Toggle();
			t.Check( !hud.Visible(), "HUD opt out" );
			var projection = scene.GetAllComponents<WorldPanel>().First( x => (x.WorldPosition - emitter.Center).Length < 0.01f );
			emitter.Enabled = false;
			scene.GameTick(0.04);
			t.Check( !projection.IsValid() || !projection.Active, "projection removed when disabled" );
		}
	}
	finally { scene.Destroy(); }
}

public sealed class SWTestExplosions : Component, Global.IExplosionEvents
{
	public int Count;
	public GameObject Source;
	public float Force;
	public float Damage;
	public void OnExplode( ExplosionEvent e )
	{
		Count++;
		Source = e.Source;
		Damage = e.Damage;
		Force = e.ForceScale;
		// Isolate the explosion requests. No networked world effects in a test.
		e.Cancelled = true;
	}
}

void CheckOrdnance( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var events = new GameObject().AddComponent<SWTestExplosions>();
			var delayed = new GameObject().AddComponent<SWExplosive>();
			delayed.Delay = 1f;
			delayed.TriggerValue = 2f;
			delayed.Detonate(1f);
			t.Check( delayed.Armed, "charge ignores wrong trigger level" );
			delayed.Detonate(2f);
			t.Near( delayed.Evaluate(0.25f), 0.75f, "delayed charge countdown" );
			t.Check( !delayed.Armed && events.Count == 0, "delayed charge pending" );
			delayed.Evaluate(0.8f);
			t.Check( events.Count == 1 && events.Source == delayed.GameObject && events.Damage == delayed.Damage && events.Force > 0f, "native blast has source damage and impulse" );
			delayed.Evaluate(1.1f);
			t.Check( delayed.Armed, "charge reload" );
			var simple = new GameObject().AddComponent<SWSimpleExplosive>();
			SWSendLevel(simple,"Detonate",1f);
			simple.Evaluate(0.02f);
			simple.Evaluate(1f);
			t.Check( events.Count == 2 && !simple.Armed, "simple explosive waits for trigger release" );
			SWSendLevel(simple,"Detonate",0f);
			t.Check( simple.Armed, "simple explosive rearmed on zero" );
			var detonator = new GameObject().AddComponent<SWDetonator>();
			detonator.Support = simple.GameObject;
			SWSendLevel(detonator,"Trigger",1f);
			detonator.Evaluate(0.02f);
			scene.GameTick(0.04);
			t.Check( !simple.IsValid() && !detonator.IsValid() && events.Count >= 3, "detonator consumes itself and linked charge" );

			var target = new GameObject();
			target.WorldPosition = Vector3.Up * 80f;
			target.AddComponent<BoxCollider>().Scale = Vector3.One * 12f;
			target.AddComponent<Rigidbody>().Gravity = false;
			var igniter = new GameObject().AddComponent<SWIgniter>();
			igniter.Duration = 0.1f;
			SWSendLevel( igniter, "A", 1f );
			t.Near( igniter.Evaluate(0.02f), 1f, "ignition accepted" );
			t.Check( target.GetComponentInChildren<FireDamage>().IsValid(), "igniter uses native fire" );
			SWSendLevel( igniter, "Extinguish", 1f );
			igniter.Evaluate(0.02f);
			scene.GameTick(0.04);
			t.Check( !target.GetComponentInChildren<FireDamage>().IsValid(), "extinguish removes fire only" );
			SWSendLevel( igniter, "A", 1f );
			for ( int i = 0; i < 10; i++ ) scene.GameTick(0.02);
			t.Check( !target.GetComponentInChildren<FireDamage>().IsValid(), "fire duration" );
			var turret = new GameObject().AddComponent<SWTurret>();
			turret.WorldRotation = Rotation.LookAt( Vector3.Up );
			turret.Force = 0f;
			SWSendLevel(turret,"Shoot",1f);
			turret.Evaluate(0.02f);
			t.Check( turret.Shots == 1 && turret.Marked == target, "turret reports traced bullet hit" );
			SWSendLevel(turret,"Fire",1f);
			turret.Evaluate(0.02f);
			t.Check( turret.Shots == 1, "turret respects delay" );
			turret.Evaluate(0.15f);
			t.Check( turret.Shots == 2, "held Fire repeats" );
		}
	}
	finally { scene.Destroy(); }
}
