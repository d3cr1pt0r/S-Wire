void CheckModels( SWChecks t )
{
	CheckScopeEdges(t);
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
			CheckScreenModels(t,gun,sheet);
		}
	}
	finally { scene.Destroy(); }
}

// Wiremod WireScreenModels and GPULib, 7d8a345. See Docs/ScreenHousings.md.
void CheckScreenModels( SWChecks t, Toolgun gun, UISheet sheet )
{
	var tx=new Transform(Vector3.Zero,Rotation.Identity);
	foreach ( var tool in new SWPlacement[]{gun.GetMode<SWPlaceConsolescreen>(),gun.GetMode<SWPlaceDigital>(),
		gun.GetMode<SWPlaceGraphics>(),gun.GetMode<SWPlaceTextScreen>(),gun.GetMode<SWPlaceScope>(),gun.GetMode<SWPlaceLcd>(),
		gun.GetMode<SWPlaceScreen>(),gun.GetMode<SWPlaceRtScreen>(),gun.GetMode<SWPlaceInteractiveprop>(),
		gun.GetMode<SWPlaceGraphicsTablet>(),new GameObject().AddComponent<SWPlacement>()} )
	{
		string name=tool.ToolId;
		sheet.Target=tool;
		sheet.Rebuild();
		var picker=sheet.Descendants.OfType<SWModelPicker>().First();
		var tabs=picker.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tab")).ToList();
		bool rtTool=tool is SWPlaceRtScreen;
		bool resized=tool.DefaultHousing==SWScreenFit.Auto;
		bool character=tool is SWPlaceLcd;
		bool controls=character || tool is SWPlaceScope;
		if ( tool is SWPlaceScope scopeTool ) scopeTool.CreateFlat=true;
		if ( tool is SWPlaceLcd lcdTool ) lcdTool.CreateFlat=true;
		t.Check(tabs.Count==(resized || rtTool ? 1 : controls?6:4),name+" screen families");
		var obj=tool.Build(new GameObject(),tx,false,true,tool.Settings());
		t.Check(obj.IsValid(),name+" initial build");
		if ( !obj.IsValid() ) continue;
		var device=tool.Match(obj);
		var box=obj.GetComponent<BoxCollider>();
		var body=obj.Children.First(x=>x.Name=="Case").GetComponent<ModelRenderer>();
		var surface=obj.Children.First(x=>x.Name=="Lens" || x.Name=="Glass" || x.Name=="Surface");
		int count=0;
		foreach ( var page in tabs )
		{
			page.Choose();
			foreach ( var tile in picker.Descendants.OfType<SWModelTile>().Where(x=>x.HasClass("tile")).ToList() )
			{
				int id=tile.ModelId;
				if ( rtTool ) t.Check(id==(count<10 ? 535+count : 501+count-10),name+" single ordered model list "+id);
				if ( resized ) t.Check(id==500 || id==505 || id==508 || id==519,name+" unique design "+id);
				count++;
				tile.Choose();
				string check=name+" "+id;
				t.Check(tile.Preview.IsValid() && tool.ModelId==id,check+" pick");
				t.Check(tool.Build(obj,tx,false,false,tool.Settings())==obj && device.BodyId==id,check+" apply");
				var spec=SWScreenFit.Body(id);
				if ( controls )
				{
					SWCheckGuide(t,tool.ToolId,tool,device.Pins());
					SWCheckGuide(t,tool.ToolId,device,device.Pins());
				}
				t.Check(body.Model==Model.Load(spec.Path) && !body.Model.IsError,check+" housing");
				t.Check((box.Scale-spec.Size*device.ScreenFace.Scale).Length<0.001f && (box.Center-Vector3.Up*spec.Size.z*0.5f).Length<0.001f,check+" collider");
				t.Check(MathF.Abs(tool.Depth-box.Scale.x)<0.001f && MathF.Abs(tool.Span-box.Scale.y)<0.001f,check+" preview");
				var area=surface.LocalScale*50;
				float w=device is SWConsole || character?area.x:area.y,h=device is SWConsole || character?area.y:area.x;
				t.Check(w>0 && MathF.Abs(w-spec.Width*device.ScreenFace.Scale.y)<0.001f && h>0 && MathF.Abs(h-spec.Height*device.ScreenFace.Scale.x)<0.001f &&
					(surface.LocalPosition+Vector3.Up*area.z*0.5f-spec.Center).Length<0.001f,check+" glass inset");
				if ( rtTool )
				{
					if ( spec.ModelPath!=null ) t.Check(spec.ModelPath==spec.Path,check+" mounted asset");
					var actual=(body.LocalRotation*(body.Model.Bounds.Size*body.LocalScale)).Abs();
					t.Check((actual-box.Scale).Length<0.01f,check+" mesh bounds");
					t.Check(body.RenderType==ModelRenderer.ShadowRenderType.Off && surface.GetComponent<ModelRenderer>().RenderType==ModelRenderer.ShadowRenderType.Off,check+" shadows");
				}
				if ( device is SWGraphics egp )
					t.Check((obj.WorldTransform.PointToLocal(egp.ToWorld(egp.Min))-spec.Center-new Vector3(h,w,0)*0.5f).Length<0.001f,check+" EGP origin");
				if ( device.Display.IsValid() )
				{
					var label=device.Display;
					t.Check(label.Scale>0 && label.LocalPosition.z>spec.Center.z,check+" text above glass");
					bool lcd=device is SWLcd;
					string row=new string('W',lcd?56:20);
					foreach ( string sample in new string[]{row,string.Join("\n",Enumerable.Repeat(lcd?row:"W",lcd?16:64))} )
					{
						label.Text=sample;
						device.ScreenFace.FitText(label,lcd);
						var bounds=Graphics.MeasureText(new Rect(0,0,16384,16384),label.TextScope,TextFlag.Center);
						t.Check(label.Scale>0 && bounds.Width*label.Scale<w && bounds.Height*label.Scale<h,check+" full text within glass");
					}
				}
				if ( device is SWTablet tablet )
				{
					tablet.Contact(obj.WorldTransform.PointToWorld(spec.Center+new Vector3(h,-w,0)*0.5f),true);
					t.Near(tablet.CursorX,1,check+" right edge");
					t.Near(tablet.CursorY,0,check+" top edge");
					t.Near(box.Scale.y,tablet.Width,check+" tablet width");
				}
				if ( device is SWRenderScreen rt ) t.Check(rt.Lens.MaterialOverride.ShaderName=="shaders/swire_monitor.shader",check+" camera shader");
				if ( device is SWConsole || device is SWDigital )
					t.Near(w,18.5f,check+" model swap preserves writable width");
				if ( device is SWConsole )
				{
					var expanded=SWScreenFit.Console(id,120,60,16);
					t.Near(expanded.Face.y/120,w/30,check+" cell width");
					t.Near(expanded.Face.x/60,h/18,check+" cell height");
					t.Check(expanded.Face.x<=expanded.Opening.x+0.001f && expanded.Face.y<=expanded.Opening.y+0.001f,check+" expanded grid fits");
				}
				tool.Housing=0; tool.Copy(device);
				t.Check(tool.ModelId==id,check+" copied");
			}
		}
		t.Check(count==(resized?4:rtTool?32:controls?34:22),name+" complete model list");
		t.Check(tool.Build(obj,tx,false,false,"{\"Housing\":42}")==null && device.BodyId==(resized?519:522),name+" reject chip");
		obj.Destroy();
	}
}

// Look at the actual glass, including the first and last samples on both axes.
void CheckScopeEdges( SWChecks t )
{
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var scope=GameObject.Clone("swire/outputs/scope.prefab").GetComponent<SWScope>();
			scope.GetComponent<Rigidbody>().MotionEnabled=false;
			scope.RefreshBody();
			t.Check(scope.BodyId==523 && scope.Body.Knobs==3 && scope.Interactive && !scope.Sweep && !scope.CreateFlat,"scope monitor defaults");
			t.Near(scope.Read(5),50,"scope length");
			t.Near(scope.Read(6),0.08f,"scope interval");
			t.Check(!scope.WriteCell(-1,1) && !scope.WriteCell(7,1),"scope invalid addresses");
			for ( int i=0;i<7;i++ )
			{
				float value=i==6?0.12f:i+2;
				t.Check(scope.WriteCell(i+0.5f,value),"scope write "+i);
				t.Near(scope.Read(i),value,"scope read "+i);
			}
			scope.WriteCell(2,300);
			t.Near(scope.Read(2),255,"scope red clamp");
			for ( int i=2;i<=6;i++ ) scope.WriteCell(i,0);
			t.Near(scope.Read(5),50,"scope reset length");
			t.Near(scope.Read(6),0.08f,"scope reset interval");
			var screen=new GameObject().AddComponent<SWScreen>();
			var reader=new GameObject().AddComponent<SWReadPort>();
			var knob=SWCable.Connect(scope,"Knob1",screen,"A");
			var link=SWCable.Connect(scope,"Memory",reader,"Memory");
			scope.Housing=524;
			scope.RefreshBody();
			t.Check(knob.IsValid() && scope.Body.Buttons==4,"scope shared knob remains connected");
			scope.Housing=504;
			scope.WriteCell(5,4);
			scope.RefreshBody();
			t.Check(SWCable.At(screen,"A")==null && link.IsValid(),"scope removes obsolete knob and preserves memory");
			scope.Sweep=false;
			scope.Y=1;
			scope.X=-1;
			var camera=new GameObject().AddComponent<CameraComponent>();
			camera.WorldPosition=Vector3.Up*10;
			camera.WorldRotation=Rotation.LookAt(Vector3.Down,Vector3.Forward);
			camera.Orthographic=true;
			camera.OrthographicHeight=scope.ScreenFace.Face.x;
			camera.DisableAntiAliasing=true;
			camera.EnablePostProcessing=false;
			camera.ZNear=0.1f;
			for ( int i=0;i<12;i++ ) scene.GameTick(0.02);
			using ( var image=new Bitmap(256,256) )
			{
				camera.RenderToBitmap(image,false);
				t.Check(image.GetPixel(0,0).g>0.5f && image.GetPixel(255,0).g<0.1f &&
					image.GetPixel(0,255).g<0.1f,"scope first sample does not repeat on opposite edges");
				t.Check(image.GetPixel(128,128).r>0.3f && image.GetPixel(64,40).g>0.15f,"scope axes and quarter grid");
				scope.X=1;
				scope.Y=-1;
				for ( int i=0;i<12;i++ ) scene.GameTick(0.02);
				camera.RenderToBitmap(image,false);
				t.Check(image.GetPixel(255,255).g>0.8f && image.GetPixel(90,90).g<0.15f,"scope reaches last sample without a diagonal");
				scope.Pause=-1;
				var frozen=scope.Frame;
				for ( int i=0;i<10;i++ ) scene.GameTick(0.02);
				t.Check(scope.Frame==frozen,"negative pause");
				scope.Clear();
				scope.Pause=0;
				scope.Hold=-1;
				for ( int i=0;i<10;i++ ) scene.GameTick(0.02);
				t.Check(scope.Frame=="","clear while held");
				scope.Hold=0;
				scope.WriteCell(5,1);
				for ( int i=0;i<10;i++ ) scene.GameTick(0.02);
				t.Check(scope.Frame.Length==2,"scope single sample");
				scope.Sweep=true;
				scope.Y=0.25f;
				scope.WriteCell(5,4);
				for ( int i=0;i<24;i++ ) scene.GameTick(0.02);
				camera.RenderToBitmap(image,false);
				t.Check(image.GetPixel(230,96).g>0.8f && image.GetPixel(230,96).g>image.GetPixel(25,96).g,"scope sweep fades toward older samples");
				var source=new GameObject().AddComponent<SWValue>();
				source.Value=0.16f;
				SWCable.Connect(source,"Out",scope,"Update Frequency");
				for ( int i=0;i<5;i++ ) scene.GameTick(0.02);
				t.Near(scope.Read(6),0.16f,"scope wired interval");
				SWCable.Unlink(scope,"Update Frequency");
				for ( int i=0;i<5;i++ ) scene.GameTick(0.02);
				t.Near(scope.Read(6),0.08f,"scope interval restored");
			}
		}
	}
	finally { scene.Destroy(); }
}
