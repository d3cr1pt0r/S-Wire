void CheckEgpHud( SWChecks t )
{
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			void Advance() { for ( int i=0; i<10; i++ ) scene.GameTick(0.02); }
			var camera=new GameObject().AddComponent<CameraComponent>();
			var tool=new GameObject().AddComponent<SWPlaceEgpHud>();
			t.Check(tool.ModelId==250 && tool.Freeze && !tool.ShowOwner && tool.AllowGuests && !tool.Attach && !tool.MountToWorld,"HUD defaults");
			var root=new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var tab=root.AddChild<SWTab>();
			tab.Present(tool);
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			var guide=tab.Descendants.OfType<SWHelp>().First();
			guide.Toggle();
			Advance();
			var labels=tab.Descendants.OfType<Sandbox.UI.Label>().Select(x=>x.Text).ToList();
			t.Check(labels.Contains("Weld to props") && labels.Contains("Weld to world") && labels.Contains("Freeze on placement") &&
				labels.Contains("Disconnect from all EGP HUDs") && labels.Contains("Reload all HUD drawings") && labels.Contains("Show connection notices"),"HUD independent placement and personal options");
			tool.AllowGuests=false;
			guide.Tick();
			t.Check(guide.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.Contains("only join through a seat")),"HUD Q follows guest policy");
			tool.AllowGuests=true;
			tab.Delete(true);
			var support=new GameObject();
			var wall=SWPlacement.EmitterPose(Vector3.Zero,Vector3.Forward,0);
			var obj=tool.Build(support,wall,false,true,tool.Settings());
			var hud=obj.GetComponent<SWGraphicsHud>();
			Advance();
			t.Check(hud.BodyId==250 && !obj.GetComponent<Rigidbody>().MotionEnabled && !obj.GetComponentInChildren<FixedJoint>().IsValid() &&
				!hud.Visible() && hud.Users.Count==0 && !hud.Scaled && hud.Order.Count==0 && SWLimits.On("egp_hud") && SWLimits.Current().Family(hud)=="max_egp","HUD frozen, clear and opt-in");
			t.Check(hud.Pins().Inputs.Select(x=>x.Name).SequenceEqual(new string[]{"0 to 512","Vehicles","Clear","Seat","Seats"}) &&
				SWPorts.Find(hud,"Wirelink",true).Kind==SWLink.Wire && SWPorts.Find(hud,"EGP",true)!=null,"HUD ports");
			var chip=new GameObject().AddComponent<SW2Chip>();
			t.Check(chip.Upload(@"[Input] Wirelink Display;
[Output] float Calls;
[Output] float State;
[Output] float Width;
void OnEgpHudConnect(Wirelink screen, Entity player, float connected)
{
    if (screen == Display) { Calls++; State = connected; }
}
void OnTick() { Width=egpScrW(noentity()); }"),"HUD E2 event signature");
			var cable=SWCable.Connect(hud,"Wirelink",chip,"Display");
			Advance();
			t.Check(cable.IsValid() && chip.Problem=="" && chip.Machine.Fields[3].N==-1,"HUD invalid player size");
			var me=Connection.Local;
			hud.SetViewer(me,true);
			hud.SetViewer(me,true);
			Advance();
			t.Check(hud.Visible() && chip.Machine.Fields[1].N==1 && chip.Machine.Fields[2].N==1 && chip.Problem=="","HUD connected once");
			var input=new GameObject().AddComponent<SWValue>();
			input.Value=-1;
			SWCable.Connect(input,"Out",hud,"0 to 512");
			Advance();
			t.Check(hud.Scaled && hud.CanvasSize==new Vector2(512,512),"HUD scaled nonzero");
			var tracker=hud.Make(1,15);
			tracker.Point=camera.WorldPosition+camera.WorldRotation.Forward*128;
			var label=hud.Make(2,13);
			label.Text="Hello";
			label.Parent=1;
			Advance();
			var packet=new SWFigure();
			packet.Decode(hud.Frame,4);
			t.Check(packet.Anchor==1 && hud.Targets.ContainsKey(1) && hud.ProjectChild(packet) &&
				(packet.Pos-new Vector2(256,256)).Length<1,"HUD tracker center");
			tracker.Point=camera.WorldPosition-camera.WorldRotation.Forward*128;
			Advance();
			t.Check(!hud.ProjectChild(packet),"HUD tracker behind eye");
			SWCable.Unlink(hud,"0 to 512");
			hud.ReloadDrawing();
			Advance();
			t.Check(!hud.Scaled && hud.HasObject(2) && hud.Visible() && SWCable.At(chip,"Display")==cable,"HUD disconnect and reload");
			hud.SetViewer(me,false);
			Advance();
			t.Check(!hud.Visible() && chip.Machine.Fields[1].N==2 && chip.Machine.Fields[2].N==0,"HUD leave event");
			var graphics=SWLimits.Current().Rules["ext_Graphics"];
			var enabled=graphics.Value;
			try
			{
				graphics.Value=0;
				hud.SetViewer(me,true);
				Advance();
				hud.SetViewer(me,false);
				Advance();
				t.Check(chip.Machine.Fields[1].N==2,"HUD event obeys graphics extension");
			}
			finally { graphics.Value=enabled; }
			var seat=new GameObject().AddComponent<BaseChair>();
			var second=new GameObject().AddComponent<BaseChair>();
			var list=new GameObject().AddComponent<SWMarkerList>();
			list.Items.Add(seat.GameObject);
			list.Items.Add(support);
			t.Check(SWCable.Connect(list,"Entities",hud,"Vehicles").IsValid(),"HUD Vehicles list cable");
			Advance();
			list.Items.Clear();
			SWCable.Unlink(hud,"Vehicles");
			Advance();
			t.Check(hud.LinkedObject==seat.GameObject && !hud.ToggleLink(seat.GameObject) && hud.DirectLinks.Count==1,"HUD Vehicles persistent and duplicate rejected");
			var source=new GameObject().AddComponent<SW2Chip>();
			t.Check(source.Upload(@"[Input] Entity Chair;
[Output] Array Cars;
void OnInput(){Cars=array(); Cars.Push(Chair);}") && SWCable.Connect(source,"Cars",hud,"Vehicles").IsValid(),"HUD accepts E2 array");
			var marker=new GameObject().AddComponent<SWMarker>();
			marker.Support=second.GameObject;
			SWCable.Connect(marker,"Entity",source,"Chair");
			Advance();
			t.Check(hud.DirectLinks.Contains(second.GameObject) && source.Problem=="","HUD E2 vehicle resolved");
			seat.GameObject.Destroy();
			Advance();
			t.Check(hud.DirectLinks.Count==1 && hud.LinkedObject==second.GameObject,"HUD dead link cleanup");
			tool.ShowOwner=true;
			tool.Build(obj,wall,false,false,tool.Settings());
			tool.ShowOwner=false;
			tool.Copy(hud);
			t.Check(tool.ShowOwner && hud.LinkedObject==second.GameObject && SWCable.At(chip,"Display")==cable && !tool.Build(obj,wall,false,false,"{\"ShowOwner\":1}").IsValid(),"HUD copy, validation and settings preserve links");
			tool.Freeze=false;
			tool.WeldWorld=true;
			var welded=tool.Build(support,wall,false,true,tool.Settings());
			t.Check(welded.GetComponentInChildren<FixedJoint>().IsValid() && welded.GetComponent<Rigidbody>().MotionEnabled,"HUD independent world weld");
			tool.WeldWorld=false;
			var loose=tool.Build(support,wall,false,true,tool.Settings());
			t.Check(loose.GetComponent<Rigidbody>().MotionEnabled && !loose.GetComponentInChildren<FixedJoint>().IsValid(),"HUD loose placement");
			var prop=new GameObject();
			prop.AddComponent<Rigidbody>();
			t.Check(tool.Build(prop,wall,true,true,tool.Settings()).GetComponentInChildren<FixedJoint>().Body==prop,"HUD prop weld");
			var body=new GameObject();
			body.AddComponent<Rigidbody>();
			var chairBody=new GameObject();
			chairBody.AddComponent<Rigidbody>();
			chairBody.AddComponent<BaseChair>();
			SWPlacement.CreatePlacementWeld(body,chairBody,Transform.Zero,Transform.Zero);
			Advance();
			t.Check(hud.Chair(body)==chairBody,"HUD constrained chair lookup");
			var size=scene.GetSystem<SWEgpViews>();
			t.Check(size.Admit(me) && !size.Admit(me) && size.Admit(me,true),"HUD E2 cooldown independent from Use");
			t.Check(SW2Availability.EventKey("OnEgpHudConnect")=="ext_Graphics","HUD extension help");
			var save=new GameObject();
			var d=save.AddComponent<SWGraphicsHud>();
			var child=new GameObject();
			child.Parent=save;
			child.AddComponent<BaseChair>();
			d.LinkVehicle(child);
			SWCable.Connect(child.AddComponent<SWValue>(),"Out",d,"0 to 512");
			var data=save.Serialize().ToJsonString();
			save.Destroy();
			Advance();
			var copy=new GameObject();
			copy.Deserialize(Json.ParseToJsonObject(data));
			Advance();
			var restored=copy.GetComponent<SWGraphicsHud>();
			t.Check(restored.LinkedObject==copy.Children.First() && SWCable.At(restored,"0 to 512").Source.GameObject==restored.LinkedObject && !restored.Visible(),"HUD duplicated chair and cable");
		}
	}
	finally { scene.Destroy(); }
}
