// Wiremod 7d8a345, button.lua, value.lua and their entities. See Docs/GateConsolidation.md.
void CheckConsolidation( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceButton>();
			tool.Toggle = true;
			tool.StartOn = true;
			tool.PositiveSetOnly = true;
			tool.OnValue = 9;
			tool.OffValue = -3;
			var root = tool.Build( new GameObject(), Transform.Zero, false, true, tool.Settings() );
			var b = root.GetComponent<SWButton>();
			scene.GameTick( 0.06 );
			t.Near( b.Out.Value, 9, "toggle starts on" );
			var old = GameObject.Clone( "swire/inputs/switch.prefab" ).GetComponent<SWSwitch>();
			old.OnValue = 9;
			old.OffValue = -3;
			foreach ( float n in new float[] { -2, 1, 0 } )
			{
				SWSendLevel( old, "Set", n );
				SWSendLevel( b, "Set", n );
				t.Near( b.Evaluate(0), old.Evaluate(0), "positive-only Set matches saved switch" );
			}
			SWSendLevel( b, "Toggle", 1 );
			t.Near( b.Evaluate(0), 9, "remote flip" );
			b.Contact( Vector3.Zero, true );
			b.Contact( Vector3.Zero, false );
			t.Near( b.Evaluate(0), -3, "use flips and holds" );
			tool.StartOn = tool.PositiveSetOnly = false;
			tool.Copy( b );
			t.Check( tool.Toggle && tool.StartOn && tool.PositiveSetOnly, "copy switch options" );
			b.PositiveSetOnly = false;
			SWSendLevel( b, "Set", -1 );
			t.Near( b.Evaluate(0), 9, "Wiremod negative Set" );
			var signal = new SWPorts();
			var set = SWPorts.Find( b, "Set", false );
			b.PositiveSetOnly = true;
			signal.Deliver( b, set, 1, true, null );
			b.Flip();
			signal.Deliver( b, set, 1, false, null );
			t.Check( b.Pushed, "switch reapplies repeated Set" );
			b.PositiveSetOnly = false;
			b.Flip();
			signal.Deliver( b, set, 1, false, null );
			t.Check( !b.Pushed, "ordinary button responds to changes" );
			b.Toggle = false;
			t.Check( !b.Pushed && b.Pins().Inputs.Count == 0, "back to momentary" );

			var scalar = GameObject.Clone( "swire/inputs/value.prefab" ).GetComponent<SWValue>();
			var constants = new GameObject().AddComponent<SWPlaceValues>();
			t.Near( constants.ValueA, scalar.Value, "single number default" );
			constants.ValueA = 42;
			for ( int i = 0; i < SWConstantSlots.Count; i++ )
				constants.Slots.Set( i, SWConstantKind.Number, (i + 1).ToString() );
			constants.Type19 = SWConstantKind.Vector;
			constants.Value19 = "3,4,0";
			constants.Type20 = SWConstantKind.Text;
			constants.Value20 = "last:slot";
			var chip = constants.Build( new GameObject(), Transform.Zero, false, true, constants.Settings() );
			var bank = chip.GetComponent<SWConstants>();
			t.Check( bank.Pins().Outputs.Count( p => p.Name.StartsWith( "Value" ) ) == 20, "all typed slots" );
			var lamp = new GameObject().AddComponent<SWIndicator>();
			var label = new GameObject().AddComponent<SWTextScreen>();
			var wire = SWCable.Connect( bank, "Value1", lamp, "A" );
			SWCable.Connect( bank, "Value20", label, "Source" );
			for ( int i = 0; i < 10; i++ ) scene.GameTick( 0.02 );
			t.Near( bank.Out.Value, 42, "scalar Out" );
			t.Near( bank.A.Value, 42, "fixed number A" );
			t.Near( SWPorts.Find( bank, "Value18", true ).Port.Value, 18, "last number" );
			t.Near( bank.PositionAt( SWPorts.Find( bank, "Value19", true ).Slot ).Length, 5, "high vector slot" );
			t.Check( label.Content == "last:slot", "last text slot" );
			constants.Value20 = "";
			constants.Copy( bank );
			t.Check( constants.Type20 == SWConstantKind.Text && constants.Value20 == "last:slot", "copy last slot" );
			t.Check( constants.Build( chip, Transform.Zero, false, false, "{\"Type20\":\"Bad\"}" ) == null, "reject invalid last type" );
			bank.Value20 = "";
			t.Check( SWCable.At( label, "Source" ) == null && SWCable.At( lamp, "A" ) == wire, "clear last keeps first" );
			bank.Type1 = SWConstantKind.Angle;
			t.Check( SWCable.At( lamp, "A" ) == null && SWPorts.Find( bank, "Value1", true ).Kind == SWLink.Angle, "first type invalidates layout" );
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var tab = panel.AddChild<SWTab>();
			tab.Present( constants );
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			var preview = tab.Descendants.OfType<SWConstantSettings>().First();
			var inspector = panel.AddChild<SWConstantSettings>().Bind();
			var sheet = inspector.AddChild<UISheet>();
			sheet.PropertyFilter = UISheet.PropertiesAndButtons;
			sheet.Target = bank;
			sheet.Rebuild();
			foreach ( var menu in new SWConstantSettings[] { preview, inspector } )
			{
				menu.Tick();
				int n = 0;
				foreach ( var page in menu.Descendants.OfType<SWConstantPage>().ToList() )
				{
					if ( n > 0 ) menu.ShowSlots( page.First );
					var names = menu.Descendants.OfType<UISheetRow>().Where( x => !x.HasClass( "hidden" ) )
						.Select( x => x.Children.OfType<Sandbox.UI.Label>().FirstOrDefault()?.Text ).ToList();
					t.Check( page.HasClass( "active" ) && names.Contains( "Value (A and Out)" ) &&
						names.Contains( "Type " + (n + 1) ) && names.Contains( "Value " + (n + 4) ) &&
						names.Count( x => x != null && x.StartsWith( "Type " ) ) == 4, "constant slots " + page.Text + " " + string.Join( ",", names ) );
					n += 4;
				}
				t.Check( n == 20, "five pages" );
			}
		}
	}
	finally { scene.Destroy(); }
}
