// Use the game's input actions and actual toolgun trace in an isolated scene.
void SWPress( ToolMode tool, string action )
{
	Input.SetAction( action, true );
	try { tool.OnControl(); }
	finally { Input.SetAction( action, false ); }
}

// A panel can contain all expected labels even when its stylesheet failed to load.
bool SWHasStyle( ScreenPanel screen, string key )
{
	if ( !screen.IsValid() ) return false;
	foreach ( var sheet in screen.GetPanel().AllStyleSheets )
		if ( sheet.FileName == key && sheet.Nodes.Count > 0 ) return true;
	return false;
}

bool SWPortVisible( ScreenPanel screen, string text, string rowState )
{
	if ( !screen.IsValid() ) return false;
	foreach ( var panel in screen.GetPanel().Descendants )
	{
		var label = panel as Sandbox.UI.Label;
		if ( label == null || label.Text != text ) continue;
		if ( rowState != "" && !label.Parent.HasClass( rowState ) ) continue;
		bool visible = true;
		for ( var p = panel; p != null; p = p.Parent )
			if ( p.HasClass( "hidden" ) ) visible = false;
		if ( visible ) return true;
	}
	return false;
}

public sealed class SWTestSpawnListener : Component, Global.ISpawnEvents
{
	public bool Deny;
	public int Before;
	public int After;
	public GameObject Created;
	public GameObject Prefab;
	public Connection Owner;
	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		Before++;
		Prefab = e.Spawner.Prefab;
		Owner = e.Player;
		if ( Deny ) e.Cancelled = true;
	}
	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		After++;
		Created = e.Objects.First();
	}
}

void CheckCableBlink( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var value = new GameObject().AddComponent<SWValue>();
			var screen = new GameObject().AddComponent<SWScreen>();
			screen.WorldPosition = Vector3.Up * 40f;
			var cable = SWCable.Connect( value, "Out", screen, "A" );
			scene.GameTick( 0.02 );
			var line = scene.GetAllComponents<LineRenderer>().First( x => x.GameObject.Name == "Wire cable" );
			cable.Blinking = true;
			bool hidden = false;
			bool shown = false;
			for ( int i = 0; i < 30; i++ )
			{
				scene.GameTick( 0.02 );
				if ( line.Enabled ) shown = true;
				else
				{
					hidden = true;
					value.Out.Emit( value, 42f );
					t.Near( screen.A, 42f, "hidden cable still delivers" );
				}
			}
			t.Check( shown && hidden, "blink toggles the local line renderer" );
			cable.Blinking = false;
			scene.GameTick( 0.02 );
			t.Check( line.Enabled, "ending blink restores the same line" );
		}
	}
	finally { scene.Destroy(); }
}

void CheckTools( SWChecks t )
{
	CheckCableBlink( t );
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var obj = new GameObject();
			var gun = obj.AddComponent<Toolgun>();
			gun.CreateToolComponents();
			var avatar = GameObject.Clone( "prefabs/engine/player.prefab" );
			var player = avatar.GetComponent<Player>();
			player.Controller.EyeAngles = new Angles( 0f, 0f, 0f );
			new GameObject().AddComponent<CameraComponent>();
			scene.GameTick( 0.02 );
			obj.Parent = avatar;
			avatar.NetworkSpawn( true, Connection.Local );
			var aim = player.EyeTransform;
			t.Check( aim.Forward.Length > 0.99f, "tool trace has a direction" );

			gun.SetToolMode( "SWWiringTool" );
			var tool = gun.GetMode<SWWiringTool>();
			t.Check( gun.GetCurrentMode() == tool && tool.Name == "Wiring Tool", "select wiring tool" );
			var matrixRelay = GameObject.Clone( "swire/data/relay.prefab" ).GetComponent<SWRelay>();
			matrixRelay.Poles = 8;
			matrixRelay.Throws = 10;
			matrixRelay.WorldPosition = aim.Position + aim.Forward * 100f - Vector3.Up * 1.5f;
			tool.OnControl();
			tool.Cycle( -1 );
			tool.Cycle( -1 );
			tool.OnControl();
			var panel = scene.GetAllComponents<ScreenPanel>().FirstOrDefault( x => x.GameObject.Name == "Wire port list" );
			t.Check( SWPortVisible( panel, "10H", "current" ), "last of 81 relay inputs visible" );
			matrixRelay.Throws = 3;
			tool.OnControl();
			t.Check( tool.SelectedPort == "1A" && !SWPortVisible( panel, "10H", "current" ), "relay layout refresh without aiming away" );
			matrixRelay.WorldPosition = Vector3.Left * 5000f;
			var clock = GameObject.Clone( "swire/time/clock.prefab" ).GetComponent<SWClock>();
			clock.WorldPosition = aim.Position + aim.Forward * 100f - clock.GetComponent<BoxCollider>().Center;
			clock.Wave = SWWave.Saw;
			tool.OnControl();
			t.Check( SWPortVisible( panel, "SlopeRaiseTime", "" ) && SWPortVisible( panel, "GapTime", "" ), "Clock Saw HUD" );
			int revision = clock.InputRevision( "SlopeRaiseTime" );
			clock.Wave = SWWave.Square;
			tool.OnControl();
			t.Check( !SWPortVisible( panel, "SlopeRaiseTime", "" ) && SWPortVisible( panel, "PulseTime", "" ), "Clock Square HUD without moving aim" );
			clock.Wave = SWWave.Pulse;
			tool.OnControl();
			t.Check( !SWPortVisible( panel, "PulseTime", "" ) && SWPortVisible( panel, "TickTime", "" ), "Clock Pulse HUD without moving aim" );
			clock.Wave = SWWave.Saw;
			tool.ConnectRequest( clock, "Out", Vector3.Zero, clock, "SlopeRaiseTime", Vector3.Zero, new GameObject[0], new Vector3[0], 1f, Color.White, revision );
			t.Check( !clock.Wired( "SlopeRaiseTime" ), "Clock delayed request cannot restore a retired input" );
			tool.ConnectRequest( clock, "Out", Vector3.Zero, clock, "SlopeRaiseTime", Vector3.Zero, new GameObject[0], new Vector3[0], 1f, Color.White, clock.InputRevision( "SlopeRaiseTime" ) );
			t.Check( clock.Wired( "SlopeRaiseTime" ), "Clock fresh request accepted" );
			clock.GameObject.Destroy();
			var aimed = GameObject.Clone( "swire/gates/gate.prefab" ).GetComponent<SWGate>();
			aimed.WorldPosition = aim.Position + aim.Forward * 100f - aimed.GetComponent<BoxCollider>().Center;
			tool.OnControl();
			int oldH = aimed.InputRevision( "H" );
			tool.PickInput( aimed.WorldPosition, true, false );
			tool.Cycle( -2 );
			tool.PickInput( aimed.WorldPosition, false, false );
			tool.Bend( aimed.GameObject, Vector3.Up );
			t.Check( tool.SelectedCount == 2 && tool.BendCount == 1, "Gate selected A and H" );
			aimed.Operation = SWBinaryOp.Divide;
			aimed.Operation = SWBinaryOp.Add;
			tool.OnControl();
			t.Check( tool.SelectedCount == 0 && tool.BendCount == 0, "Gate rapid edit clears stale batch" );
			tool.OnControl();
			t.Check( SWPortVisible( panel, "H", "current" ), "Gate HUD resumes after cancellation" );
			tool.Cycle( 1 );
			t.Check( tool.SelectedPort == "A", "Gate cycle from H to A" );
			tool.ConnectRequest( aimed, "Out", Vector3.Zero, aimed, "H", Vector3.Zero, new GameObject[0], new Vector3[0], 1f, Color.White, oldH );
			t.Check( !aimed.Wired( "H" ), "Gate delayed request rejected" );
			tool.ConnectRequest( aimed, "Out", Vector3.Zero, aimed, "H", Vector3.Zero, new GameObject[0], new Vector3[0], 1f, Color.White, aimed.InputRevision( "H" ) );
			t.Check( aimed.Wired( "H" ), "Gate fresh request accepted" );
			tool.PickInput( aimed.WorldPosition, false, false );
			tool.Bend( aimed.GameObject, Vector3.Up );
			aimed.Operation = SWBinaryOp.Divide;
			tool.Focus( aimed.GameObject );
			t.Check( tool.SelectedCount == 1 && tool.BendCount == 1 && tool.PickSource( aimed.WorldPosition ), "Gate A selection and bend survive" );
			tool.Cancel();
			tool.OnControl();
			t.Check( !SWPortVisible( panel, "H", "" ) && SWPortVisible( panel, "B", "" ), "Gate Divide HUD" );
			aimed.Operation = SWBinaryOp.Percent;
			tool.OnControl();
			t.Check( !SWPortVisible( panel, "A", "" ) && SWPortVisible( panel, "Value", "" ) && SWPortVisible( panel, "Max", "" ), "Gate Percent HUD" );
			aimed.WorldPosition = Vector3.Left * 5000f;
			var beacon = GameObject.Clone( "swire/sensors/beacon.prefab" ).GetComponent<SWBeacon>();
			beacon.WorldPosition = aim.Position + aim.Forward * 100f - beacon.GetComponent<BoxCollider>().Center;
			beacon.OutputWorld = true;
			tool.OnControl();
			t.Check( SWPortVisible( panel, "Target", "current" ) && !SWPortVisible( panel, "Restart", "" ), "Beacon input HUD" );
			tool.Cycle( 1 );
			beacon.OutputVelocity = true;
			tool.OnControl();
			t.Check( tool.SelectedPort == "Target", "Beacon adding outputs preserves focused input" );
			tool.Focus( aimed.GameObject );
			tool.PickInput( aimed.WorldPosition, true, false );
			tool.PickInput( aimed.WorldPosition, false, false );
			tool.Bend( aimed.GameObject, Vector3.Up );
			tool.Focus( beacon.GameObject );
			tool.PickSource( beacon.WorldPosition );
			tool.Cycle( 1 );
			tool.OnControl();
			t.Check( SWPortVisible( panel, "World_X", "current" ) && tool.SelectedCount == 2, "Beacon locked output HUD" );
			beacon.OutputAngles = true;
			tool.OnControl();
			t.Check( tool.SelectedPort == "World_X" && SWPortVisible( panel, "Bearing", "" ) && tool.BendCount == 1, "Beacon moved output retains selection" );
			int oldWorld = beacon.OutputRevision( "World_X" );
			beacon.OutputWorld = false;
			beacon.OutputWorld = true;
			tool.OnControl();
			t.Check( tool.Stage == SWStage.Input && tool.BendCount == 0 && tool.SelectedCount == 0, "Beacon restored output cancels stale selection" );
			aimed.WorldPosition = beacon.WorldPosition + Vector3.Up * 50f;
			tool.ConnectRequest( beacon, "World_X", Vector3.Zero, aimed, "Value", Vector3.Zero, new GameObject[0], new Vector3[0], 1f, Color.White, aimed.InputRevision( "Value" ), oldWorld );
			t.Check( !aimed.Wired( "Value" ), "Beacon delayed request rejected" );
			tool.ConnectRequest( beacon, "World_X", Vector3.Zero, aimed, "Value", Vector3.Zero, new GameObject[0], new Vector3[0], 1f, Color.White, aimed.InputRevision( "Value" ), beacon.OutputRevision( "World_X" ) );
			t.Check( aimed.Wired( "Value" ), "Beacon fresh request accepted" );
			aimed.WorldPosition = Vector3.Left * 5000f;
			beacon.OutputWorld = false;
			beacon.GameObject.Destroy();
			var screen = GameObject.Clone( "swire/outputs/screen.prefab" ).GetComponent<SWScreen>();
			screen.TwoRows = true;
			screen.WorldPosition = aim.Position + aim.Forward * 100f - screen.GetComponent<BoxCollider>().Center;
			tool.OnControl();
			var hud = scene.GetAllComponents<ScreenPanel>().FirstOrDefault( x => x.GameObject.Name == "Wire port list" );
			t.Check( SWHasStyle( hud, "swire/porthud" ), "wiring HUD stylesheet loaded" );
			t.Check( SWPortVisible( hud, "Inputs", "" ) && SWPortVisible( hud, "A", "current" )
				&& SWPortVisible( hud, "B", "" ) && SWPortVisible( hud, "Hold", "" ), "aim shows input list before clicking" );
			SWPress( tool, "attack2" );
			t.Check( SWPortVisible( hud, "B", "current" ) && !SWPortVisible( hud, "A", "current" ), "highlight follows right click" );
			t.Check( tool.SelectedPort == "B", "right click next input" );
			tool.Cycle( -1 );
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == SWStage.Source && tool.SelectedPort == "A", "click destination first" );
			SWPress( tool, "attack2" );
			t.Check( tool.BendCount == 1, "right click adds bend" );
			SWPress( tool, "ToolMenu" );
			t.Check( tool.BendCount == 0, "undo bend" );
			tool.Bend( screen.GameObject, screen.WorldPosition + Vector3.Up * 10f );
			var value = GameObject.Clone( "swire/inputs/value.prefab" ).GetComponent<SWValue>();
			value.WorldPosition = aim.Position + aim.Forward * 60f - value.GetComponent<BoxCollider>().Center;
			tool.OnControl();
			t.Check( SWPortVisible( hud, "A", "picked" ) && SWPortVisible( hud, "Out", "current" ), "preview both ends" );
			SWPress( tool, "attack1" );
			t.Check( SWPortVisible( hud, "Select an input first", "" ), "source-only hint" );
			var cable = SWCable.At( screen, "A" );
			t.Check( tool.Stage == SWStage.Input && cable != null && cable.Source == value, "single output auto-connects" );
			t.Check( cable != null && cable.Anchors.Count == 1 && cable.Offsets[0].z == 10f, "save bend in local space" );
			value.Out.Emit( value, 49f );
			t.Near( screen.A, 49f, "live tool connection" );
			value.WorldPosition = screen.WorldPosition + Vector3.Up * 50f;
			tool.OnControl();
			t.Check( SWPortVisible( hud, "A", "wired" ), "occupied input visible" );
			SWPress( tool, "attack1" );
			SWPress( tool, "reload" );
			t.Check( tool.Stage == SWStage.Input && SWCable.At( screen, "A" ) != null, "cancel keeps existing wire" );
			SWPress( tool, "reload" );
			t.Check( SWCable.At( screen, "A" ) == null && value.Out.Connections.Count == 0, "reload unlinks both ends" );
			t.Near( screen.A, 0f, "unlink clears number" );

			SWPress( tool, "attack1" );
			var gps = GameObject.Clone( "swire/sensors/gps.prefab" ).GetComponent<SWGps>();
			gps.WorldPosition = aim.Position + aim.Forward * 60f - gps.GetComponent<BoxCollider>().Center;
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == SWStage.Output && tool.SelectedPort == "X", "multiple output selector" );
			SWPress( tool, "attack2" );
			t.Check( tool.SelectedPort == "Y", "cycle output" );
			t.Check( SWPortVisible( hud, "Y", "current" ) && SWPortVisible( hud, "Vector", "blocked" ), "output compatibility and highlight" );
			SWPress( tool, "attack1" );
			gps.Y.Emit( gps, 16f );
			t.Near( screen.A, 16f, "selected output reaches input" );
			tool.ConnectRequest( gps, "Vector", Vector3.Zero, screen, "A", Vector3.Zero, new GameObject[0], new Vector3[0], 1f, Color.White, 0 );
			t.Near( screen.A, 16f, "incompatible replacement preserves wire" );
			var gpsPosition = gps.WorldPosition;
			gps.WorldPosition = value.WorldPosition;
			tool.OnControl();
			var original = SWCable.At( screen, "A" );
			t.Check( original.Blinking && SWPortVisible( hud, "A", "wired" ), "hover blinks the connected input" );
			SWPress( tool, "attack2" );
			t.Check( !original.Blinking, "cycling away stops blinking" );
			tool.Cycle( -1 );
			SWPress( tool, "attack1" );
			t.Check( !original.Blinking, "source selection ends input blink" );
			var otherGps = GameObject.Clone( "swire/sensors/gps.prefab" ).GetComponent<SWGps>();
			otherGps.WorldPosition = gpsPosition;
			tool.OnControl();
			t.Check( SWPortVisible( hud, "X", "current" ) && !SWPortVisible( hud, "Y", "wired" ), "different GPS keeps normal fallback" );
			otherGps.WorldPosition = Vector3.Left * 5000f;
			gps.WorldPosition = gpsPosition;
			tool.OnControl();
			t.Check( SWPortVisible( hud, "Y", "current" ) && SWPortVisible( hud, "Y", "wired" ), "hover finds existing GPS Y instead of X" );
			SWPress( tool, "attack1" );
			t.Check( tool.Stage == SWStage.Output && tool.SelectedPort == "Y", "lock existing output" );
			SWPress( tool, "attack2" );
			t.Check( tool.SelectedPort != "Y" && SWPortVisible( hud, "Y", "wired" ), "manual choice keeps old output marked" );
			SWPress( tool, "reload" );
			t.Check( SWCable.At( screen, "A" ) == original && original.Output == "Y", "inspection leaves original cable intact" );
			otherGps.GameObject.Destroy();
			var gate = aimed;
			gate.Operation = SWBinaryOp.Add;
			gate.WorldPosition = screen.WorldPosition + Vector3.Up * 100f;
			tool.Focus( gate.GameObject );
			tool.PickInput( gate.WorldPosition, true, false );
			tool.PickInput( gate.WorldPosition, true, false );
			tool.FinishInputs();
			tool.Focus( value.GameObject );
			tool.PickSource( value.WorldPosition );
			tool.Complete( false );
			t.Near( gate.Evaluate( 0.02f ), 98f, "multiple inputs fan out" );
			SWCable.Connect( value, "Out", screen, "A" );
			t.Check( gps.Y.Connections.Count == 0 && screen.A == 49f, "replace only previous driver" );
			var vec = new GameObject().AddComponent<SWVectorGate>();
			SWCable.Connect( gps, "Vector", vec, "A" );
			t.Check( vec.A == gps, "typed link" );
			SWCable.Unlink( vec, "A" );
			t.Check( vec.A == null, "typed unlink" );

			gun.SetToolMode( "SWPlaceGate" );
			t.Check( !SWPortVisible( hud, "Outputs", "" ), "hide port list on switch" );
			var listener = new GameObject().AddComponent<SWTestSpawnListener>();
			listener.Deny = true;
			gun.SetToolMode( "SWPlaceLight" );
			SWPress( gun.GetMode<SWPlaceLight>(), "attack1" );
			t.Check( listener.Before == 1 && listener.After == 0 && listener.Owner == Connection.Local &&
				listener.Prefab.GetComponent<SWLight>( true ).IsValid() &&
				!scene.GetAllComponents<SWLight>().Any(), "spawn listener can block a Wire light before placement" );
			listener.Deny = false;
			gun.SetToolMode( "SWPlaceGate" );
			var placer = gun.GetMode<SWPlaceGate>();
			placer.Operation = SWBinaryOp.Multiply;
			SWPress( placer, "reload" );
			SWPress( placer, "attack1" );
			var placed = scene.GetAllComponents<SWGate>().FirstOrDefault( x => x != gate );
			t.Check( placed != null && placed.Operation == SWBinaryOp.Multiply, "tool places configured gate" );
			t.Check( placed != null && placed.GetComponentInChildren<FixedJoint>().Body == gps.GameObject, "attached to prop" );
			t.Check( placed != null && placed.WorldRotation.Up.Dot( aim.Forward ) < -0.99f, "flush with aimed face" );
			placer.Operation = SWBinaryOp.Subtract;
			SWPress( placer, "attack2" );
			t.Check( placer.Operation == SWBinaryOp.Multiply, "copy gate" );
			placer.Operation = SWBinaryOp.Divide;
			SWPress( placer, "attack1" );
			t.Check( placed.Operation == SWBinaryOp.Divide && scene.GetAllComponents<SWGate>().Count() == 2, "update in place" );

			t.Check( listener.Before == 2 && listener.After == 1 && listener.Created == placed.GameObject, "one spawn event pair for new gate and none for update" );
			var keep = SWCable.Connect(value,"Out",placed,"A");
			placer.Housing = 25;
			Input.SetAction("run",true);
			try { SWPress(placer,"reload"); }
			finally { Input.SetAction("run",false); }
			t.Check(!placer.AbsorbMouseInput && placed.BodyId==25 && placed.Operation==SWBinaryOp.Divide && SWCable.At(placed,"A")==keep,"shift reload applies only selected model");
			t.Check(!scene.GetAllComponents<ScreenPanel>().Any(x=>x.GameObject.Name=="Wire models"),"no model overlay");
			gun.SetToolMode("SWWiringTool");
			Input.SetAction("run",true);
			tool.QuickSwitch = false;
			try
			{
				SWPress(tool,"Flashlight");
				t.Check( gun.GetCurrentMode() == tool, "opt out of Shift + F" );
				tool.QuickSwitch = true;
				SWPress(tool,"Flashlight");
			}
			finally { Input.SetAction("run",false); }
			var debug = gun.GetMode<SWDebugger>();
			t.Check(gun.GetCurrentMode()==debug,"wiring shortcut switches to debugger");
			var defaults = new SWDebugger();
			t.Check( defaults.ShowAimedPorts && defaults.OnePortPerLine && defaults.ShowZones, "debugger defaults" );
			// Sandbox saves the owner's properties when a tool is disabled, including in this scene.
			bool previousPorts = debug.ShowAimedPorts;
			bool previousVertical = debug.OnePortPerLine;
			SWDebugHud watcher;
			try
			{
				debug.ShowAimedPorts = true;
				debug.OnePortPerLine = true;
				debug.OnControl();
				var overlay = scene.GetAllComponents<ScreenPanel>().First( x => x.GameObject.Name == "Wire debugger" );
				t.Check( SWHasStyle( overlay, "swire/debugger" ), "debugger stylesheet" );
				watcher = overlay.GetComponent<SWDebugHud>();
				var labels = overlay.GetPanel().Descendants.OfType<Sandbox.UI.Label>();
				var inputs = labels.First( x => x.HasClass( "inputs" ) );
				var outputs = labels.First( x => x.HasClass( "outputs" ) );
				t.Check( !watcher.Watching && watcher.Focus == placed && !inputs.HasClass( "hidden" ) &&
					inputs.Text.Contains( "IN\nA = 49\nB = —" ) && !outputs.HasClass( "hidden" ) &&
					outputs.Text.Contains( "OUT\nOut = " ), "aim alone shows both port states before pinning" );
				watcher.Aim( null, 0 );
				t.Check( inputs.HasClass( "hidden" ) && outputs.HasClass( "hidden" ), "looking away hides both sides" );
				SWPress( debug, "attack1" );
				SWPress( debug, "attack1" );
				var list = overlay.GetPanel().Descendants.First( x => x.HasClass( "watches" ) );
				var card = list.Children.First();
				t.Check( watcher.Watching && watcher.Focus == placed && list.Children.Count() == 1 &&
					SWPortVisible( overlay, "A = 49\nB = —", "inputs" ) && SWPortVisible( overlay, "OUT", "outputs" ),
					"duplicate pin keeps a single device with vertical inputs and separate outputs" );
				debug.OnePortPerLine = false;
				watcher.Aim( value, 1 );
				t.Check( list.Children.Count() == 2 && SWPortVisible( overlay, "A = 49   B = —", "inputs" ) &&
					card.Children.Count() == 3 && list.Children.Last().Children.Any( x => x.HasClass( "inputs" ) && x.HasClass( "hidden" ) ) &&
					SWPortVisible( overlay, "Out = 49", "outputs" ), "compact groups stay separate and output-only pins omit inputs" );
				watcher.Aim( value, 2 );
				t.Check( watcher.Watching && list.Children.Last().HasClass( "hidden" ), "remove only one watch" );
				matrixRelay.WorldPosition = value.WorldPosition + Vector3.Up * 100f;
				matrixRelay.Throws = 10;
				watcher.Aim( matrixRelay, 1 );
				var relayText = list.Children.Last().Descendants.OfType<Sandbox.UI.Label>()
					.First( x => x.HasClass( "ports" ) && x.Parent.HasClass( "inputs" ) ).Text;
				t.Check( relayText.Contains( "\n" ) && relayText.EndsWith( "…" ) && !relayText.Contains( "=\n" ),
					"compact relay wraps between readings and flags a shortened list" );
				matrixRelay.WorldPosition = Vector3.Left * 5000f;
				watcher.Aim( placed, 1 );
				t.Check( watcher.Watching && list.Children.Last().HasClass( "hidden" ), "prune an out-of-range device and keep the gate" );
				SWPress( debug, "attack2" );
				t.Check( !watcher.Watching && card.HasClass( "hidden" ), "unpin traced gate" );
				SWPress( debug, "attack1" );
			}
			finally
			{
				debug.ShowAimedPorts = previousPorts;
				debug.OnePortPerLine = previousVertical;
			}
			Input.SetAction("run",true);
			try { SWPress(debug,"Flashlight"); }
			finally { Input.SetAction("run",false); }
			t.Check(gun.GetCurrentMode()==tool && watcher.Watching,"pinned HUD survives return to wiring");
			scene.GameTick(0.02);
			t.Check(watcher.IsValid() && watcher.Watching && watcher.Focus == null,"inactive tool keeps watch list only");
			gun.SetToolMode("SWDebugger");
			SWPress(debug,"reload");
			t.Check(!watcher.Watching,"reload clears watches");
			gun.SetToolMode( "SWPlaceTrigger" );
			var zoneTool = gun.GetMode<SWPlaceTrigger>();
			t.Check( new GameObject().AddComponent<SWPlaceTrigger>().ZonePreview == SWZoneMode.Contextual, "zone preview defaults" );
			var previousMode = zoneTool.ZonePreview;
			var previousDimensions = zoneTool.Dimensions;
			SWTrigger zone;
			try
			{
				zoneTool.ZonePreview = SWZoneMode.Contextual;
				zoneTool.Dimensions = new Vector3( 100, 60, 120 );
				SWPress( zoneTool, "attack1" );
				zone = scene.GetAllComponents<SWTrigger>().First();
				zoneTool.ZonePreview = SWZoneMode.Off;
				zoneTool.Dimensions = Vector3.One;
				SWPress( zoneTool, "attack2" );
				t.Check( zoneTool.ZonePreview == SWZoneMode.Off && zoneTool.Dimensions == zone.Dimensions, "copy keeps local preview preference" );
				zoneTool.ZonePreview = SWZoneMode.MyTriggers;
				zoneTool.OnControl();
			}
			finally
			{
				zoneTool.ZonePreview = previousMode;
				zoneTool.Dimensions = previousDimensions;
			}
			gun.SetToolMode( "SWDebugger" );
			try
			{
				debug.ShowAimedPorts = false;
				SWPress( debug, "attack1" );
				t.Check( watcher.Focus == null && watcher.ZonePins.Length == 1 && watcher.ZonePins[0] == zone,
					"pin own zone with aimed port labels off" );
			}
			finally { debug.ShowAimedPorts = previousPorts; }
			gun.SetToolMode( "SWWiringTool" );
			scene.GameTick( 0.02 );
			t.Check( watcher.ZonePins.Length == 1 && watcher.Focus == null, "zone pin survives switch" );
			gun.SetToolMode( "SWDebugger" );
			t.Check( debug.ShowAimedPorts == previousPorts && debug.OnePortPerLine == previousVertical, "zone checks preserve debugger preferences" );
			SWPress( debug, "attack2" );
			t.Check( watcher.ZonePins.Length == 0, "unpin zone" );
			SWPress( debug, "attack1" );
			Ownable.Set( zone.GameObject, null );
			SWPress( debug, "attack1" );
			t.Check( watcher.ZonePins.Length == 0, "losing ownership hides the watched zone" );
			SWPress( debug, "reload" );
			t.Check( watcher.ZonePins.Length == 0 && !watcher.Watching, "clear zone watches" );
			zone.GameObject.Destroy();
			gun.SetToolMode("SWPlaceGate");

			var button = GameObject.Clone( "swire/controls/dynamic_button.prefab" ).GetComponent<SWDynamicButton>();
			button.WorldPosition = aim.Position + aim.Forward * 35f - button.GetComponent<BoxCollider>().Center;
			var press = new Component.IPressable.Event( player, null );
			var interactive = button.GetComponent<SWInteractiveAdapter>() as Component.IPressable;
			t.Check( interactive.Press( press ) && button.Held, "use button through player eye ray" );
			interactive.Release( press );
			t.Check( !button.Held, "release through pressable interface" );
			gun.SetToolMode( "SWWirelinkTool" );
			var linkTool = gun.GetMode<SWWirelinkTool>();
			Ownable.Set( button.GameObject, Connection.Local );
			SWPress( linkTool, "attack1" );
			t.Check( button.ExposeWirelink, "aim to add Wirelink" );
			SWPress( linkTool, "attack1" );
			t.Check( !button.ExposeWirelink, "aim to remove Wirelink" );
			gun.SetToolMode( "SWPointer" );
			var pointer = gun.GetMode<SWPointer>();
			var receiver = new GameObject().AddComponent<SWLaserReceiver>();
			Ownable.Set( receiver.GameObject, Connection.Local );
			SWPress( pointer, "attack1" );
			var sample = receiver.Calculate( 0.02f );
			t.Check( receiver.ActiveSignal.Value == 1f && (sample - button.WorldPosition).Length < 12f, "pointer tool traces to owned receiver" );
			var entry = new GameObject().AddComponent<SWTextEntry>();
			entry.WorldPosition = button.WorldPosition;
			entry.DisableUse = false;
			var inbox = new GameObject().AddComponent<SWTextReceiver>();
			t.Check( entry.GetComponent<SWTypingAdapter>().Press( press ), "use opens text entry" );
			var window = scene.GetAllComponents<ScreenPanel>().FirstOrDefault( x => x.GameObject.Name == "Wire text field" );
			if ( window.IsValid() )
			{
				var field = window.GetPanel().Descendants.OfType<Sandbox.UI.TextEntry>().FirstOrDefault();
				t.Check( field.IsValid(), "text entry control available" );
				if ( field.IsValid() )
				{
					field.Text = "Wire test";
					// GameTick in a detached scene has no application UI event pump.
					// Exercise the field and the same callback that handles Enter.
					scene.GameTick( 0.02 );
					t.Check( window.IsValid(), "field survives initial pending focus" );
					t.Check( entry.Marked == player.GameObject && entry.InUse.Value == 1f, "text field in use by player" );
					entry.Submit();
					t.Check( inbox.Text == "Wire test", "text entry submit reaches receiver" );
				}
			}
			else t.Check( false, "text field window" );
			inbox.ListenToChat = true;
			var message = new ChatMessageEvent { Sender = Connection.Local, Message = "Local event" };
			scene.RunEvent<IChatEvent>( x => x.OnChatMessage(message) );
			t.Check( inbox.Text == message.Message && inbox.Marked == player.GameObject, "chat scene event reports speaker" );
			message.Suppress = true;
			inbox.Clear();
			scene.RunEvent<IChatEvent>( x => x.OnChatMessage(message) );
			t.Check( inbox.Text == "", "suppressed chat is not relayed" );
			Ownable.Set( entry.GameObject, Connection.Local );
			SWSendLevel( entry, "Prompt", 1f );
			scene.GameTick(0.04);
			t.Check( entry.Marked == player.GameObject, "wired owner prompt" );
			SWSendLevel( entry, "Block Input", 1f );
			scene.GameTick(0.04);
			t.Check( !entry.Marked.IsValid() && !entry.Press(press), "block clears and refuses input" );
			var controls = new GameObject().AddComponent<SWInteractiveProp>();
			controls.WorldPosition = button.WorldPosition;
			t.Check( controls.Press(press), "open control panel" );
			controls.Adjust(0,1f);
			controls.Adjust(16,0.8f);
			controls.Adjust(32,1f);
			controls.Evaluate(0.02f);
			t.Check( controls.Switch1.Value == 1f && controls.Knob.Value == 0.8f && SWPorts.Find(controls,"Button1",true).Port.Value == 1f, "interactive switch knob and press" );
			controls.ClosePanel();
			controls.Evaluate(0.02f);
			t.Check( SWPorts.Find(controls,"Button1",true).Port.Value == 0f, "closing panel releases button" );
		}
	}
	finally { scene.Destroy(); }
}
