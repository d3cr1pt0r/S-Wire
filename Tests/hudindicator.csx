void CheckHudIndicator( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceHudindicator>();
			var prefs = new SWGaugeOptions();
			t.Check( prefs.HudX == 22 && prefs.HudY == 200 && !prefs.RespectHide && !tool.Settings().Contains("HudX"), "HUD personal defaults stay local" );
			t.Check( tool.ModelId == 304 && !tool.ShowOwner && tool.Style == SWGaugeStyle.Number && tool.ShowValue == SWGaugeValue.None && tool.AllowGuests, "HUD tool defaults" );
			tool.Low = 10;
			tool.High = 30;
			tool.HudDescription = "Fuel";
			tool.Caption = "Tank";
			tool.AddName = tool.ShowOwner = true;
			var obj = tool.Build( new GameObject(), Transform.Zero, false, true, tool.Settings() );
			t.Check( obj.IsValid(), "HUD accepts generated settings " + tool.Settings() );
			if ( !obj.IsValid() ) return;
			var hud = obj.GetComponent<SWHudIndicator>();
			t.Check( hud.BodyId == 304 && hud.A == 10 && hud.SignalDisplayName == "Fuel" && hud.Readout(15) == "Fuel (25.0%)", "HUD initial low endpoint and Basic fallback" );
			hud.AddName = false;
			t.Check( hud.SignalDisplayName == "Tank", "HUD independent label survives" );
			hud.ShowValue = SWGaugeValue.Value;
			t.Check( hud.Readout(32.456f) == "Fuel (32.46)" && hud.Readout(15) == "Fuel (15)", "HUD raw formatting outside range" );
			hud.Low = 30;
			hud.High = 10;
			t.Check( hud.Fraction(5) == 1 && hud.Fraction(20) == 0.5f && hud.Fraction(40) == 0, "HUD reversed endpoints" );
			hud.High = 30;
			t.Check( hud.Fraction(30) == 0, "HUD equal endpoints stay finite" );
			hud.Low = 10;
			hud.StartAngle = 90;
			hud.Style = SWGaugeStyle.Circle;
			t.Near( hud.NeedleAngle(15), 180, "HUD full circle quarter" );
			hud.Style = SWGaugeStyle.SemiCircle;
			t.Check( hud.NeedleAngle(10) == 180 && hud.NeedleAngle(20) == 270 && hud.NeedleAngle(30) == 360, "HUD semicircle ignores offset" );
			hud.ShowValue = SWGaugeValue.None;
			t.Check( hud.Readout(15) == "Fuel", "HUD optional value" );
			var other = new GameObject().AddComponent<SWHudIndicator>();
			other.HudDescription = "Ammo";
			t.Check( SWGaugeHud.Compare(other,hud) < 0 && SWGaugeHud.Compare(hud,other) > 0, "HUD description order" );
			var panel = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var row = panel.AddChild<SWGaugeRow>();
			foreach ( var style in Enum.GetValues<SWGaugeStyle>() )
			{
				hud.Style = style;
				row.Paint(hud);
				t.Check( row.Descendants.OfType<Sandbox.UI.Label>().Single().Text == (style == SWGaugeStyle.Number ? "Fuel (0.0%)" : "Fuel"), "HUD row " + style );
			}
			hud.Finish = SWGaugeFinish.Metal;
			tool.Copy(hud);
			t.Check( tool.Finish == SWGaugeFinish.Metal && tool.Style == hud.Style && tool.StartAngle == 90 && tool.HudDescription == "Fuel", "HUD copy settings" );
			tool.Housing = 431;
			tool.RotateSegment = true;
			t.Check( tool.MountAngle == tool.Angle + 90, "HUD segment quarter turn" );
			tool.Housing = 304;
			t.Check( tool.MountAngle == tool.Angle, "HUD other models ignore quarter turn" );
			var value = new GameObject().AddComponent<SWValue>();
			value.Value = 15;
			var cable = SWCable.Connect(value,"Out",hud,"A");
			SWSendLevel(hud,"HideHUD",1);
			for ( int i=0; i<8; i++ ) scene.GameTick(0.02);
			t.Check( hud.Hidden && hud.Out.Value == 15 && hud.Reading == 15, "HUD hidden passes through reading" );
			t.Check( !hud.VisibleFor(true,false,false,false) && hud.VisibleFor(false,false,true,false) &&
				!hud.VisibleFor(false,true,true,true) && hud.VisibleFor(false,true,false,false), "HUD owner and guest hide preferences win over seat" );
			hud.AllowGuests = false;
			t.Check( hud.VisibleFor(false,false,true,false) && SWTipText.Body(hud).Contains("Locked"), "HUD lock leaves registrations intact" );
			hud.HideHUD = -1;
			hud.Evaluate(0);
			t.Check( !hud.Hidden && hud.VisibleFor(true,false,false,false) && !hud.VisibleFor(false,false,false,false), "HUD negative restores only intended viewers" );
			tool.Style = SWGaugeStyle.Bar;
			tool.Build(obj,Transform.Zero,false,false,tool.Settings());
			t.Check( hud.Style == SWGaugeStyle.Bar && SWCable.At(hud,"A") == cable && hud.A == 15, "HUD updates preserve wiring" );
			var chair = new GameObject();
			chair.Parent = obj;
			chair.AddComponent<BaseChair>();
			t.Check( hud.ToggleLink(chair) && hud.LinkedObject == chair, "HUD links a direct chair" );
			var marker = new GameObject().AddComponent<SWMarker>();
			var list = new GameObject().AddComponent<SWMarkerList>();
			var seat = SWCable.Connect(marker,"Entity",hud,"Seat");
			var seats = SWCable.Connect(list,"Entities",hud,"Seats");
			tool.Build(obj,Transform.Zero,false,false,tool.Settings());
			t.Check( seat.IsValid() && seats.IsValid() && SWCable.At(hud,"Seat") == seat && SWCable.At(hud,"Seats") == seats && hud.LinkedObject == chair, "HUD retains both seat inputs and direct links" );
			SWCable.Unlink(hud,"Seat");
			SWCable.Unlink(hud,"Seats");
			SWCable.Unlink(hud,"A");
			t.Check( hud.A == 0, "HUD disconnect sends neutral value" );
			t.Check( !tool.Build(obj,Transform.Zero,false,false,"{\"Style\":\"Bogus\"}").IsValid() && hud.Style == SWGaugeStyle.Bar, "HUD rejects invalid style" );
			var saved = obj.Serialize().ToJsonString();
			obj.Destroy();
			scene.GameTick(0.02);
			var copy = new GameObject();
			copy.Deserialize( Json.ParseToJsonObject(saved) );
			scene.GameTick(0.02);
			var loaded = copy.GetComponent<SWHudIndicator>();
			t.Check( loaded.Style == SWGaugeStyle.Bar && loaded.HudDescription == "Fuel" && loaded.LinkedObject.IsValid() &&
				loaded.LinkedObject.Parent == copy && !loaded.Registered, "HUD restores settings and remaps chair without copying registration" );
		}
	}
	finally { scene.Destroy(); }
}
