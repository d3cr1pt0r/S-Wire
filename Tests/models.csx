void CheckModels( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var gun = new GameObject().AddComponent<Toolgun>();
			gun.CreateToolComponents();
			gun.SetToolMode("SWPlaceButton");
			var tool = gun.GetMode<SWPlaceButton>();
			// Use the same settings sheet and filter as Sandbox's Tools tab.
			tool.ButtonModel = SWButtonModel.SmallFire;
			var sheet = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<UISheet>();
			sheet.Target = tool;
			sheet.PropertyFilter = UISheet.PropertiesAndButtons;
			sheet.Rebuild();
			var labels = sheet.Descendants.OfType<Sandbox.UI.Label>().ToList();
			t.Check(labels.Any(x=>x.Text.Contains("Fire")) && labels.Any(x=>x.Text=="Toggle"),"preview and button settings share the same sheet");
			t.Check(!labels.Any(x=>x.Text=="Choose Model" || x.Text=="Button model"),"no separate model chooser");
			var picker = sheet.Descendants.OfType<SWModelPicker>().First();
			var keys = picker.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tile")).ToList();
			t.Check(keys.All(x=>x.Preview.IsValid() && x.Preview.Width==96),"rendered preview on every key");
			t.Check(keys[28].HasClass("selected"),"saved button selection highlighted");
			t.Check(keys.Count==48,"small button grid from tool sheet");
			keys[2].Choose();
			t.Check(tool.ButtonModel==SWButtonModel.Small2 && !tool.AbsorbMouseInput,"inline grid updates button model without capturing input");
			t.Check(keys[2].HasClass("selected") && !keys[28].HasClass("selected"),"selection follows thumbnail");
			var dynamicTool = gun.GetMode<SWPlaceDynamicButton>();
			dynamicTool.ButtonModel = SWDynamicButtonModel.DynamicFlatSmall;
			t.Check(dynamicTool.ModelId==255,"dynamic preset selects small flat button");
			tool.OnValue = 7;
			var support = new GameObject();
			tool.Preview(support,support.WorldTransform);
			var legend = scene.GetAllComponents<TextRenderer>().FirstOrDefault(x=>x.GameObject.Name=="Legend");
			t.Check(!legend.IsValid(),"no placeholder renderer over the preview");
			tool.Caption = "Launch";
			tool.Preview(support,support.WorldTransform);
			legend = scene.GetAllComponents<TextRenderer>().First(x=>x.GameObject.Name=="Legend");
			t.Check(legend.Enabled && legend.Text=="Launch" && legend.GameObject.LocalPosition.z>0,"explicit preview label");
			tool.Caption = "";
			tool.Preview(support,support.WorldTransform);
			t.Check(!legend.Enabled,"clearing preview label hides renderer");
			t.Check(scene.GetAllComponents<ModelRenderer>().Any(x=>x.Model==Model.Load("wiremodels/cap_152.vmdl")),"preview uses original key mesh");
			var button = tool.Build(support,support.WorldTransform,false,true,tool.Settings()).GetComponent<SWButton>();
			t.Check(button.Display.IsValid() && !button.Display.Enabled,"no Button text on spawn");
			var dynamicButton = GameObject.Clone("swire/controls/dynamic_button.prefab").GetComponent<SWDynamicButton>();
			t.Check(dynamicButton.Display.IsValid() && !dynamicButton.Display.Enabled,"no Dynamic Button text on spawn");
			dynamicButton.Caption = "Launch";
			scene.GameTick(0.04);
			t.Check(dynamicButton.Display.Enabled && dynamicButton.Display.Text=="Launch","custom caption visible");
			dynamicButton.Caption = "  ";
			scene.GameTick(0.04);
			t.Check(!dynamicButton.Display.Enabled && !button.Display.Enabled,"blank button labels remain hidden");
			t.Check(button.BodyId == 152 && button.OnValue == 7,"button model and values round trip");
			t.Check(button.GetComponent<BoxCollider>().Scale == SWModel.Size(152),"small model collider");
			var gate = GameObject.Clone("swire/gates/gate.prefab").GetComponent<SWGate>();
			var cable = SWCable.Connect(button,"Out",gate,"A");
			button.Contact(button.WorldPosition,true);
			scene.GameTick(0.04);
			t.Check(button.Pressed.Value == 1 && gate.A == 7,"button binary and configurable output");
			t.Check(gate.BodyId == 43 && !gate.Display.IsValid() && gate.GetComponentInChildren<ModelRenderer>().IsValid(),"default gate package without display");
			tool.Housing = 231;
			tool.Build(button.GameObject,button.WorldTransform,false,false,tool.Settings());
			t.Check(button.BodyId == 231 && SWCable.At(gate,"A") == cable && button.Pushed,"model change retains cable and state");
			tool.Housing = 0;
			tool.Copy(button);
			t.Check(tool.Housing == 231 && tool.ButtonModel == SWButtonModel.SwitchRocker,"copy selected model");
			var fresh = SWTestPrefab( "swire/gates/gate.prefab" );
			var freshGate = fresh.GetComponent<SWGate>();
			t.Check(freshGate.DefaultHousing == 43 && !freshGate.Display.IsValid(),"gate prefab uses a board");
			freshGate.Housing = 21;
			freshGate.RefreshBody();
			t.Check(fresh.GetComponent<BoxCollider>().Scale == SWModel.Size(21),"nano dimensions from gate prefab");
			button.Contact(button.WorldPosition,false);
			scene.GameTick(0.04);
			t.Check(button.Pressed.Value == 0 && gate.A == 0,"button release after replacement");
			t.Check(SWDebugger.Ports(button,true,true).Contains("Pressed = 0"),"binary port inspection");
			var e2 = GameObject.Clone("swire/computing/expression2.prefab").GetComponent<SW2Chip>();
			t.Check(e2.Upload("[Output] float Hits; void OnTouch(Entity other){ Hits++; }"),"touch sensor model test");
			e2.Housing = 21;
			e2.RefreshBody();
			var trigger = e2.GetComponents<BoxCollider>().FirstOrDefault(x=>x.IsTrigger);
			t.Check(trigger.IsValid() && trigger.Scale == SWModel.Size(21)+Vector3.One*0.25f,"E2 touch sensor follows model size");
			int count = 0;
			for ( int i=1; i<=256; i++ )
			{
				if ( SWModel.Name(i) == "" ) continue;
				count++;
				t.Check(SWModel.Resolve(i,i>=100,i>=250) == i,"catalog member "+i);
				var model = new SWModel();
				model.Create(null,i);
				var meshes = model.Root.GetComponentsInChildren<ModelRenderer>().ToList();
				t.Check(meshes.Count == (i>=100 && i<250 ? 2 : 1),"original parts "+i);
				foreach ( var mesh in meshes )
				{
					t.Check(mesh.Model.IsValid() && !mesh.Model.IsError,"original model loaded "+i);
					t.Check(mesh.Model.Materials.All(x=>x.Name.StartsWith("wiremodels/")),"Wiremod material remap "+i);
				}
				model.Destroy();
			}
			t.Check(count == 197 && SWModel.Resolve(-1,true,false) == 136 && SWModel.Resolve(250,false,false) == 2,"model catalog bounds");
			for ( int id = 300; id <= 336; id++ )
			{
				t.Check( SWModel.Resolve(id,false,false) == id && SWModel.Name(id) != "", "equipment ID " + id );
				var housing = new SWModel();
				housing.Create( null, id );
				var mesh = housing.Case.Model;
				var size = SWModel.Size(id);
				t.Check( mesh.IsValid() && !mesh.IsError && size.x > 0 && size.y > 0 && size.z > 0, "equipment geometry " + id );
				if ( id < 332 ) t.Check( mesh.Name.StartsWith("models/swire/"), "private equipment path " + id );
				string prefix = id < 332 ? "materials/wiremod/" : "models/sbox/";
				t.Check( mesh.Materials.Any() && mesh.Materials.All( m => m.IsValid() && m.Name.StartsWith(prefix) ), "equipment materials " + id );
				housing.Destroy();
			}
			picker.Tick();
			var tiles = picker.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tile")).ToList();
			t.Check(tiles.Any(x=>x.ModelId==231 && x.HasClass("selected")),"copy follows selection across tabs");
			t.Check(tiles.Count == 3,"switch page");
			tiles[0].Choose();
			t.Check(tool.Housing == 230,"model picker selection");
			sheet.Target = dynamicTool;
			sheet.Rebuild();
			t.Check(sheet.Descendants.OfType<SWModelTile>().Count(x=>x.HasClass("tile"))==6,"dynamic grid replaces normal grid");
			sheet.Target = gun.GetMode<SWPlaceExpression2>();
			sheet.Rebuild();
			t.Check(sheet.Descendants.OfType<SWModelTile>().Count(x=>x.HasClass("tile"))==18,"inline E2 grid");
			sheet.Target = gun.GetMode<SWPlaceMultiSegmentLcd>();
			sheet.Rebuild();
			t.Check(sheet.Descendants.OfType<SWGlassPicker>().Count()==1,"inline LCD picker");
			var lcdPicker=sheet.Descendants.OfType<SWGlassPicker>().First();
			int thumbnails=0;
			foreach ( var page in lcdPicker.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tab")).ToList() )
			{
				page.Choose();
				foreach ( var tile in lcdPicker.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tile")) )
				{
					thumbnails++;
					t.Check(tile.Preview.IsValid() && tile.Descendants.OfType<Sandbox.UI.Image>().Any(x=>x.Texture==tile.Preview),
						"LCD preview "+tile.Tooltip);
				}
			}
			t.Check(thumbnails==34,"LCD picker covers all housings");
			foreach ( var c in SWLcdCases.All() )
			{
				var model=Model.Load(c.Path);
				t.Check(!model.IsError && (model.Bounds.Size-c.Size).Length<0.02f,"LCD mesh size "+c.Key+" "+model.Bounds.Size);
				t.Check(MathF.Abs(c.Center.x)*2+c.Height<=c.Size.x && MathF.Abs(c.Center.y)*2+c.Width<=c.Size.y,"LCD inset "+c.Key);
			}
			sheet.Target = gun.GetMode<SWPlaceScreen>();
			sheet.Rebuild();
			t.Check(!sheet.Descendants.OfType<SWModelPicker>().Any(),"dedicated screens retain their normal settings");
		}
	}
	finally { scene.Destroy(); }
}
