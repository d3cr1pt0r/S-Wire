// Wiremod PR 3621, 3c19825. See Docs/MultiSegmentLCDPlan.md for Play checks.
void CheckMultiSegmentLcd( SWChecks t )
{
	var doc = new SWGlass();
	var root = doc.Root;
	var a = root.Add("Polygon");
	var matrix = root.Add("Matrix");
	matrix.Columns = matrix.Rows = 2;
	root.Add("Align");
	root.Add("Offset").Bits = 3;
	root.Add("Polygon");
	var plan = doc.Compile();
	t.Check(plan.Error=="" && plan.Shapes.Count==6 && plan.Shapes[5].Bit==11 && plan.Shapes[5].Mask==8,"LCD alignment and offset");
	t.Check(plan.Shapes[2].Points[0].x==8 && plan.Shapes[3].Points[0].y==8,"LCD matrix raster order");
	root.Children.Clear();
	root.Add("Offset").Bits=5;
	var u=root.Add("Union");
	u.Rotation=90;
	var g=u.Add("Group");
	g.X=9;
	g.Ink="#ff0000ff";
	g.Add("Polygon");
	matrix=u.Add("Matrix");
	matrix.Columns=3;
	matrix.Rows=1;
	root.Add("Polygon");
	plan=doc.Compile();
	t.Check(plan.Driven[5].Count==2 && plan.Shapes[4].Bit==8 && plan.Shapes[0].Ink!=plan.Shapes[1].Ink,"LCD union range and colors");
	t.Near(plan.Shapes[0].Points[0].y,-7,"LCD union rotation and nested translation");
	root.Children.Clear();
	root.Children.Add(a);
	doc.MinX=-92; doc.MaxY=530;
	foreach ( int mask in new int[]{0,7,8,255} )
	{
		doc.Xor=mask;
		var copy=SWGlass.Read(doc.Save());
		plan=copy.Compile();
		t.Check(copy.MinX==-92 && copy.MaxY==530 && plan.Shapes[0].Bit==mask && plan.Cells==1+mask/8,"LCD remap and signed bounds "+mask);
	}
	root.Add("Align").Bits=0;
	t.Check(doc.Compile().Error!="","LCD zero alignment");
	root.Children.Clear();
	matrix=root.Add("Matrix");
	matrix.Columns=matrix.Rows=1024;
	t.Check(doc.Compile().Error!="","LCD oversized matrix");
	root.Children.Clear();
	root.ShearX=1; root.ShearY=-1;
	t.Check(doc.Compile().Error!="","LCD singular transform");
	root.ShearY=0;
	a=root.Add("Polygon");
	a.Points.Add(new Vector2(2,-2));
	t.Check(doc.Compile().Error!="","LCD crossing polygon");
	t.Check(SWGlass.Read("bad")==null,"LCD invalid version");
	foreach ( string name in SWGlass.Examples() )
		t.Check(SWGlass.Read(SWGlass.Preset(name).Save()).Compile().Error=="","LCD example "+name);
	plan=SWGlass.Preset("Elevator").Compile();
	t.Check(plan.Driven[8].Count==2 && plan.Driven[9].Count==2 && !plan.Driven.ContainsKey(7),"Elevator arrow bits");
	foreach ( int hz in new int[]{30,60,144} )
	{
		float f=0.125f;
		for(int i=0;i<hz;i++) f=SWGlass.Fade(f,true,1f/hz);
		t.Near(f,1f-0.875f*MathF.Pow(0.92f,60),"LCD elapsed fade "+hz);
	}
	var library=new SWGlassLibrary { Transient=true };
	library.Example("Blank");
	var tab=library.Active;
	var edit=new SWGlassEdit { Tab=tab };
	edit.Select(tab.Doc.Root);
	edit.Add("Group",new Vector2(32,-9));
	edit.Selected.Rotation=90;
	edit.Selected.ShearX=0.25f;
	edit.Commit();
	var parent=edit.Selected;
	edit.Select(tab.Doc.Root);
	edit.Add("Polygon",new Vector2(4,17));
	var point=edit.Plan.Shapes[0].Points[1];
	edit.MoveInto(parent);
	t.Near((edit.Plan.Shapes[0].Points[1]-point).Length,0,"LCD reparent preserves shape");
	edit.Copy(point);
	edit.Paste(point);
	t.Check(edit.Plan.Shapes.Count==2 && edit.Plan.Shapes[1].Bit==1,"LCD paste fresh identity");
	edit.History(false);
	t.Check(edit.Plan.Shapes.Count==1,"LCD undo gesture");
	edit.History(true);
	t.Check(edit.Plan.Shapes.Count==2,"LCD redo gesture");
	var moved=edit.Doc.Root.Children[0].Children[1];
	edit.Select(moved);
	var group=edit.Parent(moved);
	int previous=tab.Undo.Count;
	edit.MoveInto(group,0);
	t.Check(group.Children[0]==moved && edit.Bit==0 && tab.Undo.Count==previous+1,"LCD reorder to first bit");
	edit.MoveInto(group,2);
	t.Check(group.Children[1]==moved && edit.Bit==1,"LCD downward drop accounts for removal");
	edit.MoveInto(edit.Doc.Root,0);
	t.Near((edit.Plan.Shapes[0].Points[1]-point).Length,0,"LCD drop out of transformed group");
	edit.Select(group);
	edit.MoveInto(group);
	t.Check(tab.Undo.Count==previous+3 && edit.Doc.Root.Children.Count==2,"LCD rejects cyclic drop");
	edit.History(false);
	t.Check(edit.Doc.Root.Children.Count==1 && edit.Selected.Children.Count==2,"LCD undo reparent in one step");
	edit.Doc.MinY=-310;
	edit.Commit();
	t.Check(library.Save("Tests/Panel",false) && !tab.Dirty && library.Open(library.Files["Tests/Panel"],"Tests/Panel") &&
		library.Active.Doc.MinY==-310 && library.Active.Plan.Shapes.Count==2 && !library.Active.Target.IsValid(),"LCD save and reopen independent copy");
	var savedData=library.Active.Data;
	t.Check(!library.DeleteLayout("Elevator") && library.Files.Count==1,"LCD example is not a saved layout");
	t.Check(library.DeleteLayout("Tests/Panel") && library.Files.Count==0 && tab.Dirty && library.Active.Dirty &&
		library.Active.Data==savedData && tab.Data==savedData,"LCD delete keeps both open copies as drafts");
	t.Check(library.Save("Elevator",false) && library.DeleteLayout("Elevator") && library.Example("Elevator") &&
		library.Active.Doc.Root.Name=="Elevator" && library.Active.Plan.Shapes.Count==11,"LCD same-name save leaves built-in example intact");
	var transfer=new SWGlassTransfer { Count=2 };
	t.Check(!transfer.Append(1,"bad") && transfer.Append(0,"first") && !transfer.Append(0,"repeat") &&
		transfer.Append(1,"second") && transfer.Data=="firstsecond" && !transfer.Append(2,"extra"),"LCD ordered upload");
	var huge=tab.Data;
	while (huge.Length<=65536) huge+=huge;
	t.Check(SWGlass.Read(huge)==null && !new SWGlassTransfer{ Count=1 }.Append(0,huge),"LCD file and chunk limits");
	var scene=new Scene();
	try
	{
		using(scene.Push())
		{
			var panel=new GameObject().AddComponent<SWMultiSegmentLcd>();
			t.Check(panel.Pins().Inputs.Count==0 && panel.Pins().Outputs.Count==4 && panel.Pins().Outputs[0].Name=="Memory","LCD monitor ports");
			t.Check(panel.Install(SWGlass.Preset("Elevator").Save(),panel.Revision,"square",1,false,true),"LCD initial install");
			t.Check(panel.Pins().Outputs.Count==1,"LCD plain glass");
			t.Check(!panel.WriteCell(-1,1) && !panel.WriteCell(4096,1) && !panel.WriteCell(float.NaN,0) && !panel.WriteCell(0,float.PositiveInfinity),"LCD memory rejection");
			var writer=new GameObject().AddComponent<SWWritePort>();
			var reader=new GameObject().AddComponent<SWReadPort>();
			var bus=new GameObject().AddComponent<SWAddressBus>();
			SWCable.Connect(panel,"Memory",writer,"Memory");
			SWCable.Connect(panel,"Memory",reader,"Memory");
			bus.Memory1=panel;
			writer.Address=0; writer.Data=102;
			writer.Clk(1); writer.Clk(0);
			t.Check(reader.Evaluate(0)==102 && bus.WriteCell(1,1) && panel.Read(1)==1,"LCD Write Port, Read Port and bus");
			int revision=panel.Revision;
			t.Check(!panel.Install("invalid",revision,"",1,false,true) && panel.Revision==revision,"LCD failed update is atomic");
			t.Check(panel.WriteCell(1.9f,-1) && bus.Read(1)==-1 && panel.VisibleByte(1)==255,"LCD negative data");
			t.Check(panel.WriteCell(1,256) && panel.Read(1)==256 && panel.VisibleByte(1)==0 && panel.Read(0)==102,"LCD low byte only");
			t.Check(!panel.Install(panel.Design,revision-1,"square",1,false,true) && panel.Revision==revision,"LCD rejects stale valid design");
			t.Check(SWDebugger.Ports(panel,true,true).Contains("Elevator"),"LCD debugger names layout");
			scene.GameTick(0.02);
			int flush=panel.Flushes;
			panel.WriteCell(1,1); panel.WriteCell(1,256);
			panel.WriteCell(4095,12);
			scene.GameTick(0.02);
			t.Check(panel.Live(0)==102 && panel.Live(1)==0 && panel.Flushes==flush,"LCD coalesced writes and hidden addresses");
			panel.WriteCell(1,2);
			scene.GameTick(0.02);
			t.Check(panel.Live(1)==2 && panel.Flushes==flush+1,"LCD flush once per step");
			panel.WriteCell(1,0);
			scene.GameTick(0.02);
			t.Check(panel.Live(1)==0 && panel.Flushes==flush+2,"LCD zero transition");
			t.Check(panel.Install(SWGlass.Preset("Blank").Save(),revision,"square",1,false,true) &&
				panel.Read(4095)==12 && panel.Read(0)==102 && reader.Evaluate(0)==102,"LCD blank upload preserves raw storage and wires");
			foreach ( var body in SWLcdCases.All() )
			{
				t.Check(panel.Install(tab.Data,panel.Revision,body.Key,2,true,false),"LCD swap "+body.Key);
				var pins=panel.Pins().Outputs;
				bool ok=pins.Count==1+body.Buttons+body.Knobs && pins[0].Name=="Memory";
				for ( int i=1;i<pins.Count;i++ ) ok=ok && pins[i].Name==body.Port(i-1);
				t.Check(ok && reader.Evaluate(0)==102,"LCD stable disabled controls "+body.Key);
			}
			var cam=new GameObject().AddComponent<CameraComponent>();
			cam.WorldPosition=Vector3.Up*50;
			scene.GameTick(0.02);
			var duplicate=panel.GameObject.Clone().GetComponent<SWMultiSegmentLcd>();
			scene.GameTick(0.02);
			t.Check(duplicate.Design==tab.Data && duplicate.Plan!=null && duplicate.Plan.Document.MinY==-310 &&
				duplicate.Read(0)==0 && duplicate.Read(4095)==0 && duplicate.Live(0)==0,"LCD cloned design starts clear");
			t.Check(duplicate.GetComponentsInChildren<ModelRenderer>(true).Count()==2,"LCD clone has one housing and lens");
			duplicate.Enabled=false;
			scene.GameTick(0.02);
			t.Check(duplicate.GetComponentsInChildren<ModelRenderer>(true).Count()==0,"LCD disabled releases views");
			duplicate.Enabled=true;
			scene.GameTick(0.02);
			t.Check(duplicate.GetComponentsInChildren<ModelRenderer>(true).Count()==2,"LCD re-enabled rebuilds one view");
		}
	}
	finally { scene.Destroy(); }
	CheckLcdGlass(t);
	plan=SWGlass.Preset("Elevator").Compile();
	foreach ( var body in SWLcdCases.All() ) CheckLcdFace(t,body,plan);
}

void CheckLcdGlass( SWChecks t )
{
	var scene=new Scene();
	try
	{
		using(scene.Push())
		{
			var cam=new GameObject().AddComponent<CameraComponent>();
			cam.WorldPosition=Vector3.Up*50; cam.WorldRotation=Rotation.LookAt(Vector3.Down,Vector3.Forward);
			cam.Orthographic=true; cam.OrthographicHeight=16; cam.ZNear=.1f; cam.ZFar=100; cam.EnablePostProcessing=false;
			cam.BackgroundColor=Color.Black;
			var sun=new GameObject().AddComponent<DirectionalLight>(); sun.WorldRotation=Rotation.LookAt(new Vector3(1,-1,-2));
			var a=new SWGlassView(); var b=new SWGlassView();
			a.Create(SWGlass.Preset("Elevator").Compile(),SWLcdCase.Find("lcd1"),2,null);
			a.Root.WorldPosition=Vector3.Left*17;
			a.SetByte(0,102,0,true);a.SetByte(1,1,0,true);a.Draw(0);
			b.Create(SWGlass.Preset("Battery").Compile(),SWLcdCase.Find("lcd4"),1,null);
			b.Root.WorldPosition=Vector3.Right*10;
			b.SetByte(0,19,0,true);b.Draw(0);
			using(var image=new Bitmap(560,160))
			{
				cam.RenderToBitmap(image,false);
				t.Check(image.GetPixel(39,72).g<0.5f && image.GetPixel(39,90).g>0.6f,"LCD 8x2 upper left of 4");
				t.Check(image.GetPixel(122,72).g<0.5f && image.GetPixel(122,90).g>0.6f,"LCD 8x2 arrow faces up");
				t.Check(image.GetPixel(260,72).g<0.5f && image.GetPixel(380,72).g>0.6f,"LCD 40x4 independent fill");
				float off=image.GetPixel(39,90).g;
				t.Check(off<image.GetPixel(98,72).g && off>0.6f,"LCD translucent off impression");
				a.Draw(1); b.Draw(1);
				t.Check(a.Uploads==1 && b.Uploads==1,"LCD idle lenses skip uploads");
				a.SetByte(1,2,1); a.Draw(4); a.Draw(5);
				cam.RenderToBitmap(image,false);
				t.Check(a.Uploads==2 && b.Uploads==1 && image.GetPixel(122,72).g>0.6f &&
					image.GetPixel(122,90).g<0.5f && image.GetPixel(260,72).g<0.5f,"LCD catch up and settle independently");
			}
			a.Dispose();b.Dispose();
		}
	}
	finally{scene.Destroy();}
}

// A new scene per housing gives each camera a fresh render list.
void CheckLcdFace( SWChecks t, SWLcdCase body, SWGlassPlan plan )
{
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var cam=new GameObject().AddComponent<CameraComponent>();
			cam.WorldPosition=body.Center+Vector3.Up*50;
			cam.WorldRotation=Rotation.LookAt(Vector3.Down,Vector3.Forward);
			cam.Orthographic=true; cam.ZNear=.1f; cam.ZFar=100; cam.EnablePostProcessing=false;
			cam.OrthographicHeight=MathF.Max(body.Width,body.Height)*1.1f;
			var glass=new SWGlassView();
			glass.Create(plan,body,1,null);
			glass.SetByte(0,102,0,true); glass.SetByte(1,1,0,true); glass.Draw(0);
			using ( var image=new Bitmap(384,384) )
			{
				cam.RenderToBitmap(image,false);
				float x=body.Width*192/cam.OrthographicHeight,y=body.Height*192/cam.OrthographicHeight;
				foreach ( int i in new int[]{-1,1} ) foreach ( int j in new int[]{-1,1} )
				{
					var c=image.GetPixel((int)(192+x*i*0.94f),(int)(192+y*j*0.94f));
					t.Check(c.g>0.6f && c.r>0.5f && c.b<0.15f,"LCD visible glass "+body.Key+" corner "+i+","+j);
				}
				var up=image.GetPixel((int)(192+x*0.54f),(int)(192-y*0.3f));
				var down=image.GetPixel((int)(192+x*0.54f),(int)(192+y*0.3f));
				t.Check(up.g>0.3f && up.g<0.5f && down.g>0.6f,"LCD orientation "+body.Key);
			}
			glass.Dispose();
		}
	}
	finally { scene.Destroy(); }
}
