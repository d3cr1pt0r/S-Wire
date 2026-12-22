void CheckIndicator( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceIndicator>();
			var support = new GameObject();
			var wall = SWPlacement.Placement( new Vector3(30,40,50), Vector3.Right, Vector3.Left, 0 );
			t.Check( tool.ModelId == 304 && tool.Finish == SWGaugeFinish.Matte && !tool.RotateSegment &&
				tool.Low == Color.Red && tool.High == Color.Green && tool.OffValue == 0 && tool.OnValue == 1, "Indicator defaults" );
			tool.OffValue = -1;
			var obj = tool.Build( support, wall, false, true, tool.Settings() );
			t.Check( obj.IsValid(), "Indicator tool settings " + tool.Settings() );
			if ( !obj.IsValid() ) return;
			var lamp = obj.GetComponent<SWIndicator>();
			var pins = lamp.Pins();
			t.Check( pins.Inputs.Count == 1 && pins.Inputs[0].Name == "A" && pins.Inputs[0].Kind == SWLink.Number && pins.Outputs.Count == 0, "Indicator ports" );
			t.Check( lamp.BodyId == 304 && lamp.A == -1 && lamp.Fraction() == 0, "Indicator unwired starts at A" );
			var legacy = new GameObject().AddComponent<SWIndicator>();
			legacy.DefaultHousing = 328;
			var copied = new GameObject().AddComponent<SWPlaceIndicator>();
			copied.Copy(legacy);
			t.Check( copied.ModelId == 328 && legacy.BodyId == 328, "Indicator copies original Mini LED default" );
			legacy.Low = new Color(2,-1,0,3);
			legacy.High = new Color(-1,2,0,-1);
			t.Check( legacy.Low == Color.Red && legacy.High == Color.Green.WithAlpha(0), "Indicator clamps RGBA channels" );
			lamp.OffValue = 1;
			lamp.OnValue = 0;
			t.Check( lamp.A == 1 && lamp.Fraction() == 0, "Indicator unwired descending starts at A" );
			lamp.A = 0.75f;
			t.Near( lamp.Fraction(), 0.25f, "Indicator descending" );
			lamp.A = -2;
			t.Near( lamp.Fraction(), 1, "Indicator descending saturation" );
			lamp.OffValue = 0;
			lamp.OnValue = 0.00005f;
			lamp.A = lamp.OnValue;
			t.Near( lamp.Fraction(), 1, "Indicator narrow range endpoint" );
			lamp.A = 0.000025f;
			t.Near( lamp.Fraction(), 0.5f, "Indicator narrow range midpoint" );
			lamp.OnValue = 0;
			t.Check( lamp.Fraction() == 0 && SWTipText.Body(lamp).Contains("equal"), "Indicator equal endpoints" );
			lamp.OffValue = -float.MaxValue;
			lamp.OnValue = float.MaxValue;
			t.Near( lamp.Fraction(), 0.5f, "Indicator full finite range" );

			var value = new GameObject().AddComponent<SWValue>();
			value.Value = 0;
			var cable = SWCable.Connect( value, "Out", lamp, "A" );
			tool.Low = Color.Red.WithAlpha(0);
			tool.Finish = SWGaugeFinish.Shiny;
			tool.Build( obj, wall, false, false, tool.Settings() );
			scene.GameTick(0.06);
			t.Check( lamp.Level == 0.5f && lamp.A == 0 && SWCable.At(lamp,"A") == cable, "Indicator wired zero retained on edit" );
			var renderer = lamp.GetComponentInChildren<ModelRenderer>();
			t.Check( renderer.Tint == new Color(0.5f,0.5f,0,0.5f) && renderer.MaterialOverride == SWIndicator.Surface(true), "Indicator midpoint blends RGBA" );
			var tip = SWTipText.Body(lamp);
			t.Check( tip.Contains("50%") && tip.Contains("RGBA  255  0  0  0") && tip.Contains("RGBA  0  255  0  255"), "Indicator tip " + tip );
			t.Check( !tool.Build(obj,wall,false,false,"{\"OnValue\":4,\"Finish\":\"Bogus\"}").IsValid() && lamp.OnValue == 1 &&
				!tool.Build(obj,wall,false,false,"{\"Housing\":-2}").IsValid(), "Indicator rejects invalid edits before mutation" );
			foreach ( var finish in Enum.GetValues<SWGaugeFinish>() )
			{
				lamp.Finish = finish;
				tool.Copy(lamp);
				t.Check( tool.Finish == finish && tool.Low.a == 0 && tool.High == Color.Green && tool.OffValue == -1, "Indicator copy " + finish );
			}
			foreach ( bool blend in new bool[] { false, true } )
				t.Check( SWIndicator.Surface(blend).ShaderName == "shaders/swire_indicator.shader", "Indicator shader " + blend );
			tool.RotateSegment = true;
			tool.Angle = 15;
			foreach ( int id in SWModel.Choices(tool) )
			{
				tool.Housing = id;
				bool rotate = id == 431 || id == 432 || id == SWModel.StationClock;
				t.Check( tool.MountAngle == (rotate ? 105 : 15), "Indicator quarter turn " + id );
				tool.Build( obj, wall, false, false, tool.Settings() );
				scene.GameTick(0.04);
				var face = lamp.GetComponentInChildren<ModelRenderer>();
				var box = lamp.GetComponent<BoxCollider>();
				var bounds = face.Model.Bounds;
				var center = face.LocalPosition + face.LocalRotation * (bounds.Center * face.LocalScale);
				var size = (face.LocalRotation * (bounds.Size * face.LocalScale)).Abs();
				t.Check( lamp.BodyId == id && !face.Model.IsError && (center-box.Center).Length < 0.001f &&
					(size-box.Scale).Length < 0.001f && MathF.Abs(center.z-size.z*0.5f)<0.001f, "Indicator seating " + id );
				t.Check( SWCable.At(lamp,"A") == cable && lamp.Level == 0.5f, "Indicator retains wire on model change " + id );
				if ( id == SWModel.StationClock ) t.Check( size.z < size.x && size.z < size.y, "Indicator station clock faces out" );
				if ( id == SWModel.IndicatorDrum || id == 415 ) t.Check( face.LocalRotation.Up.z < -0.99f, "Indicator inverted container " + id );
			}
			value.Value = 8;
			scene.GameTick(0.08);
			t.Check( lamp.A == 8 && lamp.Level == 1 && SWTipText.Body(lamp).Contains("100%"), "Indicator saturated but shows raw reading" );
			renderer = lamp.GetComponentInChildren<ModelRenderer>();
			t.Check( renderer.Tint == Color.Green && renderer.MaterialOverride == SWIndicator.Surface(false), "Indicator high endpoint uses opaque material" );
			SWCable.Unlink(lamp,"A");
			scene.GameTick(0.04);
			t.Check( lamp.A == 0 && lamp.Level == 0.5f, "Indicator disconnect sends zero" );
			t.Check( renderer.MaterialOverride == SWIndicator.Surface(true), "Indicator returns to blended material on disconnect" );
			var saved = obj.Serialize().ToJsonString();
			obj.Destroy();
			scene.GameTick(0.04);
			var copy = new GameObject();
			copy.Deserialize( Json.ParseToJsonObject(saved) );
			scene.GameTick(0.04);
			var loaded = copy.GetComponent<SWIndicator>();
			t.Check( loaded.Finish == SWGaugeFinish.Metal && loaded.Low.a == 0 && loaded.A == -1 &&
				loaded.Level == 0 && loaded.BodyId == tool.ModelId, "Indicator settings reload without a stale input" );
			var hud = new SWTipHud();
			hud.Create();
			hud.Show(true);
			hud.Footer(loaded);
			var panel = scene.GetAllComponents<ScreenPanel>().First(x=>x.GameObject.Name=="Wire world tip").GetPanel();
			var scale = panel.Descendants.OfType<SWIndicatorScale>().Single();
			t.Check( !scale.HasClass("hidden") && scale.ChildrenCount == 51, "Indicator color scale and marker" );
			loaded.OnValue = loaded.OffValue;
			hud.Footer(loaded);
			t.Check( scale.HasClass("hidden"), "Indicator equal range hides scale" );
			loaded.OnValue = 1;
			hud.Footer(loaded);
			hud.Show(false);
			hud.Show(true);
			hud.Footer(value);
			t.Check( scale.HasClass("hidden"), "Indicator scale never leaks to the next device" );
			var sheet = panel.AddChild<UISheet>();
			sheet.Target = tool;
			sheet.PropertyFilter = UISheet.PropertiesAndButtons;
			sheet.Rebuild();
			var tiles = sheet.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tile")).ToList();
			t.Check( tiles.Count == 19 && tiles.All(x=>x.Preview.IsValid()), "Indicator named model choices with previews" );
			tiles.First(x=>x.ModelId==SWModel.StationClock).Choose();
			t.Check( tool.ModelId == SWModel.StationClock && tool.MountAngle == 105, "Indicator station clock picker" );
			tool.Preview(support,wall);
			var ghost = scene.GetAllComponents<ModelRenderer>().First(x=>x.Model==SWModel.Stock(SWModel.StationClock));
			t.Check( ghost.MaterialOverride == SWIndicator.Surface(true) && ghost.Tint.a == 0.6f && ghost.LocalRotation.Forward.z > 0.99f, "Indicator transparent face-out preview" );
		}
	}
	finally { scene.Destroy(); }
}
