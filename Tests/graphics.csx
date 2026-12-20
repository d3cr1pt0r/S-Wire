void CheckGraphics( SWChecks t )
{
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
