// Wiremod 7d8a345, gmod_wire_egp and wire/stools/egp.lua. See Docs/GraphicsScreen.md.
void CheckPhysicalGraphics( SWChecks t )
{
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			void Advance() { for ( int i=0; i<8; i++ ) scene.GameTick(0.02); }
			var tool=new GameObject().AddComponent<SWPlaceGraphics>();
			t.Check(tool.ModelId==505 && tool.CreateFlat && tool.Freeze && !tool.Transparent && !tool.Attach && !tool.MountToWorld,
				"Graphics fresh monitor and placement defaults");
			var root=new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var tab=root.AddChild<SWTab>();
			tab.Present(tool);
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			var guide=tab.Descendants.OfType<SWHelp>().First();
			guide.Toggle();
			Advance();
			var labels=tab.Descendants.OfType<Sandbox.UI.Label>().Select(x=>x.Text).ToList();
			t.Check(labels.Contains("Weld to props") && labels.Contains("Weld to world") && labels.Contains("Freeze on placement")
				&& labels.Contains("Transparent background") && labels.Contains("Create flat to surface") && !labels.Contains("Weld")
				&& !labels.Contains("Allow Weld to World") && tab.Descendants.OfType<SWReloadScreens>().Any(),"Graphics Q placement controls");
			tool.Transparent=true;
			tool.CreateFlat=false;
			guide.Tick();
			t.Check(guide.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.StartsWith("Empty areas show")) &&
				guide.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.StartsWith("New screens stand")),"Graphics live Q setup");
			tab.Delete(true);
			tool.Transparent=false;
			tool.CreateFlat=true;
			var support=new GameObject();
			var wall=SWPlacement.Placement(Vector3.Zero,Vector3.Forward,Vector3.Backward,0);
			var obj=tool.Build(support,wall,false,true,tool.Settings());
			var s=obj.GetComponent<SWGraphics>();
			Advance();
			t.Check(SWLimits.Get("max_egp")==5 && SWLimits.On("egp_screen") && SWLimits.Current().Family(s)=="max_egp","Graphics shared limit");
			t.Check(s.BodyId==505 && !obj.GetComponent<Rigidbody>().MotionEnabled && !obj.GetComponentInChildren<FixedJoint>().IsValid() &&
				(obj.WorldRotation.Up-Vector3.Forward).Length<0.001f && obj.GetComponent<SWHudUse>().IsValid(),"Graphics wall, freeze and Use");
			t.Check(s.Frame=="home" && s.Order.Count==0 && s.Filter==3 && s.Picture.GetPixel(256,135).r>0.4f && s.Picture.GetPixel(2,2).a>0.99f,
				"Graphics red startup cog on black, no E2 objects");
			t.Check(s.Pins().Outputs.Count==3 && SWPorts.Find(s,"User",true).Kind==SWLink.Entity && SWPorts.Find(s,"Wirelink",true).Kind==SWLink.Wire &&
				SWPorts.Find(s,"EGP",true)!=null && SWPorts.Find(s,"Clear",false)!=null,"Graphics ports");
			s.ExposeWirelink=true;
			t.Check(s.Pins().Outputs.Count(x=>x.Name=="Wirelink")==1,"Graphics old save has one Wirelink");
			s.ExposeWirelink=false;
			SWSendLevel(s,"Clear",1);
			Advance();
			t.Check(s.Frame!="home" && s.Picture.GetPixel(256,135).r<0.01f,"Graphics Clear before first drawing");
			var chip=new GameObject().AddComponent<SW2Chip>();
			t.Check(chip.Upload(@"[Input] Wirelink Display;
void OnInput(){ if(Display.IsValid()) Display.egpBox(1,vec2(256,256),vec2(80,80)); }"),"Graphics Wirelink script");
			var link=SWCable.Connect(s,"Wirelink",chip,"Display");
			Advance();
			t.Check(link.IsValid() && s.HasObject(1) && chip.Problem=="" && s.Picture.GetPixel(256,256).g>0.95f,"Graphics Wirelink drawing");
			var inspector=root.AddChild<SWHelp>();
			inspector.Bind(tool.ToolId,s,"Setup");
			tool.Transparent=true;
			tool.Housing=502;
			tool.Build(obj,wall,false,false,tool.Settings());
			Advance();
			inspector.Tick();
			t.Check(inspector.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.StartsWith("Empty areas show")),"Graphics live inspector setup");
			t.Check(s.Transparent && s.Picture.GetPixel(1,1).a<0.01f && s.Picture.GetPixel(256,256).g>0.95f &&
				s.Lens.MaterialOverride.ShaderName=="shaders/swire_graphics.shader" && s.BodyId==502,"Graphics transparent background with retained box");
			tool.Transparent=false;
			tool.Copy(s);
			t.Check(tool.Transparent && tool.ModelId==502 && !tool.Build(obj,wall,false,false,"{\"Transparent\":1}").IsValid(),"Graphics copy and validation");
			int revision=s.Revision;
			s.ReloadDrawing();
			t.Check(s.Picture==null,"Graphics release for reload");
			Advance();
			t.Check(s.Picture.GetPixel(256,256).g>0.95f && s.Revision==revision && SWCable.At(chip,"Display")==link,"Graphics reload preserves drawing and Wirelink");
			s.Transparent=false;
			Advance();
			t.Check(s.Picture.GetPixel(1,1).a>0.99f,"Graphics opaque again without a new E2 drawing");

			chip.GameObject.Destroy();
			s.Clear();
			s.Min=new Vector2(30,40);
			s.Max=new Vector2(230,440);
			var center=s.ToWorld(new Vector2(130,240));
			var eye=center+wall.Up*50;
			var near=center+wall.Up*20;
			var far=center-wall.Up*50;
			Vector2 Hit(Vector3 from,Vector3 to,int direction,bool cursor) { return s.Intersect(from,to-from,direction,cursor,s.Min,s.Max); }
			var pos=new Vector2(61,287);
			var miss=s.Min-Vector2.One;
			t.Check((Hit(eye,s.ToWorld(pos),0,true)-pos).Length<0.01f && Hit(far,center,0,true)==miss &&
				Hit(eye,eye+wall.Forward,0,true)==miss && Hit(eye,s.ToWorld(s.Max+Vector2.One),0,true)==miss &&
				s.Cursor(null)==miss,"Graphics scaled front cursor, off-face, parallel, back and invalid player");
			t.Check(Hit(eye,near,1,false).x>0 && Hit(eye,near,-1,false).x<0 && Hit(eye,far,1,false).x<0 &&
				Hit(eye,far,-1,false).x>0 && Hit(eye,eye+wall.Up,0,false).x<0,"Graphics tracker directionality");
			var camera=new GameObject().AddComponent<CameraComponent>();
			camera.WorldPosition=eye;
			camera.WorldRotation=Rotation.LookAt(center-eye);
			var marker=new GameObject();
			marker.WorldPosition=far;
			s.Make(1,15).Target=marker;
			var box=s.Make(2,1);
			box.Parent=1;
			box.Size=new Vector2(14,24);
			s.Make(3,3).Parent=-1;
			Advance();
			string frame=s.Frame;
			t.Check(s.Targets.Count==2 && s.Targets.ContainsKey(-1) && s.Picture.GetPixel(256,256).r>0.95f,"Graphics centered local tracker and cursor anchor");
			camera.WorldPosition+=wall.Right*(s.ScreenFace.Face.y*0.5f);
			Advance();
			t.Check(s.Frame==frame && s.Picture.GetPixel(256,256).r<0.05f && s.Picture.GetPixel(256,384).r>0.95f,"Graphics camera moves marker without republishing");
			marker.WorldPosition-=wall.Right*(s.ScreenFace.Face.y*0.5f);
			Advance();
			t.Check(s.Frame==frame && s.Picture.GetPixel(256,256).r>0.95f,"Graphics moving target independent of drawing");
			s.Clear();
			Advance();
			t.Check(s.Targets.Count==0 && s.Picture.GetPixel(256,256).r<0.05f,"Graphics clears tracking state");
			s.Enabled=false;
			Advance();
			t.Check(s.Picture==null && !obj.GetComponent<SWHudUse>().IsValid(),"Graphics disabled releases texture and adapter");

			tool.Freeze=false;
			tool.CreateFlat=false;
			var floor=SWPlacement.Placement(Vector3.Zero,Vector3.Up,Vector3.Forward,0);
			var loose=tool.Build(support,floor,false,true,tool.Settings());
			t.Check(loose.GetComponent<Rigidbody>().MotionEnabled && !loose.GetComponentInChildren<FixedJoint>().IsValid() &&
				(loose.WorldRotation.Forward-Vector3.Up).Length<0.001f && (loose.WorldPosition-floor.Position-Vector3.Up*tool.Depth*0.5f).Length<0.001f,
				"Graphics loose upright monitor seated by housing height");
			tool.WeldWorld=true;
			var world=tool.Build(support,floor,false,true,tool.Settings());
			t.Check(world.GetComponentInChildren<FixedJoint>().IsValid(),"Graphics independent world weld");
			tool.WeldWorld=false;
			var prop=new GameObject();
			prop.AddComponent<Rigidbody>();
			var mount=tool.Build(prop,wall,true,true,tool.Settings());
			t.Check(mount.GetComponentInChildren<FixedJoint>().Body==prop,"Graphics independent prop weld");

			var save=new GameObject();
			var monitor=tool.Build(support,floor,false,true,tool.Settings()).GetComponent<SWGraphics>();
			monitor.GameObject.Parent=save;
			var receiver=new GameObject().AddComponent<SW2Chip>();
			receiver.GameObject.Parent=save;
			t.Check(receiver.Upload("[Input] Wirelink Display; [Input] Entity Visitor; void OnTick(){}") &&
				SWCable.Connect(monitor,"Wirelink",receiver,"Display").IsValid() && SWCable.Connect(monitor,"User",receiver,"Visitor").IsValid(),
				"Graphics wire before saving");
			Advance();
			string saved=save.Serialize().ToJsonString();
			t.Check(monitor.Lens.MaterialOverride==Material.Load("swire/outputs/graphics.vmat") && !saved.Contains("graphics_copy"),"Graphics saves the shared material");
			save.Destroy();
			Advance();
			var copy=new GameObject();
			copy.Deserialize(Json.ParseToJsonObject(saved));
			Advance();
			var loaded=copy.GetComponentInChildren<SWGraphics>();
			var reader=copy.GetComponentInChildren<SW2Chip>();
			t.Check(loaded.Lens.MaterialOverride==Material.Load("swire/outputs/graphics.vmat") && loaded.Picture!=null && loaded.Picture.GetPixel(256,135).r>0.4f && loaded.Transparent && !loaded.CreateFlat && !loaded.Freeze && loaded.BodyId==502 &&
				SWCable.At(reader,"Display")?.Source==loaded && SWCable.At(reader,"Visitor")?.Source==loaded,
				"Graphics save restores settings and remaps both output cables");
		}
	}
	finally { scene.Destroy(); }
}

void CheckGraphics( SWChecks t )
{
	CheckPhysicalGraphics(t);
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var chip=new GameObject().AddComponent<SW2Chip>();
			var screen=GameObject.Clone("swire/outputs/graphics.prefab").GetComponent<SWGraphics>();
			var docs=new SW2Documents();
			foreach ( var name in new string[]{ "EGP compass","EGP chart","EGP pages","EGP cursor" } )
			{
				screen.Clear();
				t.Check(chip.Upload(docs.Template(name)),"EGP example "+name);
				if ( SWCable.At(chip,"Display")==null ) SWCable.Connect(screen,"EGP",chip,"Display");
				for ( int i=0; i<16; i++ ) scene.GameTick(0.02);
				t.Check(chip.Problem=="" && screen.HasObject(1) && screen.Picture!=null,name+" wired and drawn");
				if ( name=="EGP compass" ) t.Check(screen.Item(2).Parent==1 && screen.Picture.GetPixel(256,256).r>0.8f,"parented triangle rendered");
				if ( name=="EGP chart" ) t.Check(screen.Item(1).Vertices.Count==16,"line strip from vector array");
				if ( name=="EGP pages" ) t.Check(screen.Item(2).Text=="Standby","saved text layout restored");
			}
			t.Check(chip.Upload(@"[Input] Graphics Display;
[Output] float Result;
[Output] float Jobs;
void OnEgpQueue() { Jobs += egpQueueClk(Display); }
void OnInput(string name)
{
    Display.egpRunOnQueue(1);
    Display.egpClear();
    Display.egpResolution(vec2(0,0),vec2(512,512));
    EgpObject a=Display.egpBox(1,vec2(200,190),vec2(30,40));
    EgpObject b=Display.egpTriangle(4,vec2(0,0),vec2(0,50),vec2(60,0));
    Display.egpParent(b,a);
    Display.egpParent(a,b);
    Display.egpCopy(5,4);
    Display.egpColor(5,vec(235,0,0));
    Display.egpWedge(6,vec2(140,90),vec2(40,40));
    Display.egpFidelity(6,12);
    Display.egpPolyOutline(7,array(vec2(0,0),vec2(110,90),vec2(140,120)));
    Display.egpLineStrip(8,vec2(12,40),vec2(88,40));
    Display.egpAddVertices(8,array(vec2(88,0)));
    Display.egpTextLayout(9,""Welcome to EGP"",vec2(256,380),vec2(160,70));
    Display.egpFont(9,""Roboto"",26);
    Display.egpAlign(9,1,1);
    Display.egpMaterial(1,""wiremodels/expression_2_exprssn.png"");
    Display.egpSaveFrame(123);
    Display.egpRemove(1);
    Display.egpLoadFrame(123);
    Result=Display.egpObjectContainsPoint(4,vec2(212,202))+Display.egpGlobalPos(4).x+Display.egpVertices(8).Length;
}"),"EGP geometry program");
			for ( int i=0; i<20; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem=="" && screen.Order.Count==7 && screen.Item(1).Parent==0 && screen.Item(4).Parent==1,"object handles and cycle rejection");
			t.Near(chip.Machine.Fields[1].N,224,"parent transform, hit test and appended vertices");
			t.Near(chip.Machine.Fields[2].N,1,"one queue completion");
			t.Check(screen.Item(5).Color.x==235 && screen.Item(4).Color.x==255 && screen.Item(6).Fidelity==12,"copy isolation and wedge fidelity");
			t.Check(screen.Picture.GetPixel(412,150).r>0.9f,"wedge pixels");
			screen.Remove(1);
			t.Check(screen.Item(4).Parent==0 && screen.Item(4).Pos.x==220,"detach preserves global position");
			t.Check(chip.Upload(@"[Input] Graphics Display;
[Output] float Out;
void OnInput(){
EgpObject h=Display.egpBox(1,vec2(0,0),vec2(80,80));
h.setPos(100,120);
h.setColor(255,0,0,234);
Table t=table();
t[""x""]=123;
t[""b""]=54;
h.modify(t);
EgpObject j=Display.egpCopy(2,h);
j.hide();
j.parentTo(h);
Out=h.getPos().x+h.getColor().z+j.parent().getAlpha()+j.isVisible();
}"),"object methods upload");
			for ( int i=0; i<10; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[1].N,411,"modify, copy, parent and visibility");
			var feed=GameObject.Clone("swire/outputs/digital.prefab").GetComponent<SWDigital>();
			feed.PixelWidth=16; feed.PixelHeight=16; feed.RGB=true;
			t.Check(chip.Upload(docs.Template("EGP monitor")),"screen material upload");
			SWCable.Connect(feed,"Memory",chip,"Feed");
			feed.WriteCell(1048569,2);
			var pixels=new int[256];
			Array.Fill(pixels,16711680);
			t.Check(feed.WritePixels(pixels),"source red frame");
			for ( int i=0; i<18; i++ ) scene.GameTick(0.02);
			t.Check(screen.Sources.ContainsKey(1) && screen.Picture.GetPixel(232,256).r>0.9f && screen.Picture.GetPixel(232,256).g<0.1f,"monitor samples source");
			Array.Fill(pixels,65280);
			t.Check(feed.WritePixels(pixels),"source green frame");
			for ( int i=0; i<18; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem=="" && chip.Machine.Fields[2].N==1 && screen.Picture.GetPixel(232,256).g>0.9f && screen.Picture.GetPixel(232,256).r<0.1f,"live source updates without another batch");
			var marker=new GameObject().AddComponent<SWMarker>();
			marker.Support=new GameObject();
			marker.Support.WorldPosition=new Vector3(12,13,14);
			t.Check(chip.Upload(docs.Template("EGP tracker")),"tracker upload");
			SWCable.Connect(marker,"Entity",chip,"Target");
			for ( int i=0; i<8; i++ ) scene.GameTick(0.02);
			t.Check(screen.Item(1).Kind==15 && screen.Item(1).Point==marker.Support.WorldPosition && screen.Item(2).Parent==1,"project marker using hidden tracker");
			chip.Control("Pause");
			Ownable.Set(screen.GameObject,Connection.Local);
			int panels=scene.GetAllComponents<ScreenPanel>().Count();
			screen.Overlay=true;
			for ( int i=0; i<8; i++ ) scene.GameTick(0.02);
			t.Check(scene.GetAllComponents<ScreenPanel>().Count()==panels+(Hud.IsVisible(HudElement.ToolInfo)?1:0),"owner HUD follows visibility");
			screen.Overlay=false;
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Check(scene.GetAllComponents<ScreenPanel>().Count()==panels,"HUD panel released");
			var other=new GameObject().AddComponent<SW2Chip>();
			screen.BeginWrite(chip);
			screen.Make(60,1);
			screen.BeginWrite(other);
			screen.Make(61,1);
			screen.Cancel(chip);
			t.Check(screen.HasObject(60) && screen.HasObject(61),"queue cancellation preserves other writers");

		}
	}
	finally { scene.Destroy(); }
}
