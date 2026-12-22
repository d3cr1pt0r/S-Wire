void CheckEgpEmitter( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			void Advance() { for ( int i=0; i<8; i++ ) scene.GameTick(0.02); }
			var tool = new GameObject().AddComponent<SWPlaceEgpEmitter>();
			var prefs = new SWEmitterOptions();
			t.Check( tool.ModelId==250 && tool.Freeze && !tool.Attach && !tool.MountToWorld && tool.UseRenderTarget,
				"EGP emitter Dynamic Button, freeze, weld and render defaults" );
			t.Check( prefs.DrawEmitters && prefs.ExtraDistance==0 && !tool.Settings().Contains("DrawEmitters") &&
				!tool.Settings().Contains("ExtraDistance"), "EGP personal options stay local" );
			var root = new GameObject().AddComponent<ScreenPanel>().GetPanel();
			var tab = root.AddChild<SWTab>();
			tab.Present(tool);
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			var guide=tab.Descendants.OfType<SWHelp>().First();
			guide.Toggle();
			Advance();
			t.Check( tab.Descendants.OfType<SWReloadEmitters>().Any() && guide.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.StartsWith("Cached drawing")),
				"EGP Q shows personal reload and cached setup" );
			var labels=tab.Descendants.OfType<Sandbox.UI.Label>().Select(x=>x.Text).ToList();
			t.Check( labels.Contains("Weld to props") && labels.Contains("Weld to world") && labels.Contains("Freeze on placement") &&
				labels.Contains("Draw emitters for me") && labels.Contains("Extra emitter draw distance") &&
				!labels.Contains("Allow Weld to World") && !labels.Contains("Weld"), "EGP independent controls in Q" );
			tool.UseRenderTarget=false;
			guide.Tick();
			t.Check( guide.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.StartsWith("Direct drawing")), "EGP Q follows direct option" );
			tool.UseRenderTarget=true;
			tab.Delete(true);
			var wall = SWPlacement.EmitterPose(Vector3.Zero,Vector3.Forward,0);
			t.Check( (wall.Position-Vector3.Forward*0.25f).Length<0.001f && (wall.Up-Vector3.Forward).Length<0.001f,
				"EGP wall seating" );
			var support = new GameObject();
			var obj = tool.Build(support,Transform.Zero,false,false,tool.Settings());
			var e = obj.GetComponent<SWGraphicsEmitter>();
			Advance();
			t.Check( SWLimits.Get("max_egp")==5 && SWLimits.On("egp_emitter") && SWLimits.Current().Family(e)=="max_egp",
				"EGP shared five-device limit and permission" );
			t.Check( e.BodyId==250 && !obj.GetComponent<Rigidbody>().MotionEnabled && !obj.GetComponentInChildren<FixedJoint>().IsValid() &&
				e.Frame=="home" && e.Order.Count==0 && obj.GetComponent<SWHudUse>().IsValid(), "EGP frozen home screen and Use" );
			t.Check( (e.Center-Vector3.Up*71).Length<0.001f && (e.Plane.Up-Vector3.Right).Length<0.001f &&
				(e.ToWorld(Vector2.Zero)-new Vector3(-64,0,135)).Length<0.001f &&
				(e.ToWorld(new Vector2(512,512))-new Vector3(64,0,7)).Length<0.001f, "EGP upright exact corners" );
			var live=root.AddChild<SWHelp>();
			live.Bind(tool.ToolId,e,"Setup");
			var wire = new GameObject().AddComponent<SWWiringTool>();
			wire.Focus(obj);
			foreach ( string name in new string[] { "Scale","Position","Angle","Clear","Scale" } )
			{
				t.Check( wire.SelectedPort==name, "EGP input "+name );
				wire.Cycle(1);
			}
			var link = new SWPin { Kind=SWLink.Wire };
			t.Check( link.Compatible(SWPorts.Find(e,"Wirelink",true),e) && link.Compatible(SWPorts.Find(e,"EGP",true),e) &&
				!link.Compatible(SWPorts.Find(e,"User",true),e) && SWPorts.Find(e,"User",true).Kind==SWLink.Entity &&
				SWPorts.Find(e,"Angle",false).Kind==SWLink.Angle, "EGP typed outputs and Angle" );
			var eye=e.Center+Vector3.Right*100;
			Vector2 Project( Vector3 origin, Vector3 target, int dir )
			{
				return e.Intersect(origin,target-origin,dir,false,e.Min,e.Max);
			}
			var near=e.Center+Vector3.Right*50;
			var far=e.Center-Vector3.Right*100;
			t.Check( Project(eye,near,1).x==256 && Project(eye,near,-1).x<0 && Project(eye,far,1).x<0 &&
				Project(eye,far,-1).x==256 && Project(eye,eye+Vector3.Right,0).x<0, "EGP tracker directionality" );
			t.Near( Project(eye+Vector3.Forward*10,far,0).x,276,"EGP tracker parallax" );
			t.Check( e.Intersect(eye,e.Center-eye,0,true,e.Min,e.Max).x==256 &&
				e.Intersect(far,e.Center-far,0,true,e.Min,e.Max).x<0, "EGP front-only cursor" );
			SWSendLevel(e,"Clear",1);
			Advance();
			t.Check( e.Frame!="home" && e.Order.Count==0, "Clear removes home before first drawing" );
			var tracker=e.Make(1,15);
			tracker.Point=far;
			var label=e.Make(2,13);
			label.Text="Finish";
			label.Pos=new Vector2(12,9);
			label.Parent=1;
			var cursor=e.Make(3,3);
			cursor.Parent=-1;
			Advance();
			var packet=new SWFigure();
			int next=packet.Decode(e.Frame,4);
			t.Check( packet.Anchor==1 && packet.Pos==label.Pos && e.Targets.ContainsKey(1) &&
				new SWFigure().Decode(e.Frame,next)==e.Frame.Length && e.Targets.ContainsKey(-1), "EGP viewer-relative packet" );
			var camera=new GameObject().AddComponent<CameraComponent>();
			camera.WorldPosition=eye+Vector3.Forward*10;
			camera.WorldRotation=Rotation.LookAt(e.Center-camera.WorldPosition);
			Advance();
			t.Check( e.ProjectChild(packet) && (packet.Pos-new Vector2(288,265)).Length<0.01f, "EGP local camera projection" );
			var target = new GameObject();
			target.WorldPosition=far;
			tracker.Target=target;
			tracker.Point=Vector3.Zero;
			string stable=e.Frame;
			target.WorldPosition+=Vector3.Forward*10;
			Advance();
			t.Check( e.Frame==stable && e.Targets[1].x==target.WorldPosition.x, "EGP moving target retains relative frame" );
			e.Clear();
			e.Make(4,1).Size=new Vector2(60,40);
			e.Make(5,13).Text="Race";
			Advance();
			t.Check( e.Targets.Count==0, "EGP removes stale trackers" );
			var v=new GameObject().AddComponent<SWValue>();
			var cable=SWCable.Connect(v,"Out",e,"Scale");
			v.Value=0.5f;
			Advance();
			t.Near(e.Width,64,"EGP scale half");
			tool.UseRenderTarget=false;
			tool.Build(obj,Transform.Zero,false,false,tool.Settings());
			Advance();
			t.Check( !e.UseRenderTarget && SWCable.At(e,"Scale")==cable && e.Item(5).Text=="Race" &&
				(e.ToWorld(Vector2.Zero)-new Vector3(-64,0,135)).Length<0.001f, "EGP direct mode anchors top left and preserves drawing" );
			live.Tick();
			t.Check( live.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.StartsWith("Direct drawing")), "EGP inspector follows changed mode" );
			tool.UseRenderTarget=true;
			tool.Copy(e);
			t.Check( !tool.UseRenderTarget && !tool.Build(obj,Transform.Zero,false,false,"{\"UseRenderTarget\":1}").IsValid(), "EGP copy and validate" );
			e.ReloadDrawing();
			Advance();
			t.Check( e.HasObject(4) && e.HasObject(5) && SWCable.At(e,"Scale")==cable, "EGP reload preserves objects and wires" );
			tool.UseRenderTarget=true;
			tool.Build(obj,Transform.Zero,false,false,tool.Settings());
			var pos=new GameObject().AddComponent<SWVector>();
			var angle=new GameObject().AddComponent<SWVector>();
			pos.Offset=new Vector3(160,-160,15);
			angle.Offset=new Vector3(10,20,30);
			SWCable.Connect(pos,"Vector",e,"Position");
			SWCable.Connect(angle,"Vector",e,"Angle");
			obj.WorldRotation=Rotation.FromYaw(37);
			v.Value=3;
			Advance();
			t.Check( e.Width==256 && (obj.WorldTransform.PointToLocal(e.Center)-new Vector3(150,-150,15)).Length<0.001f &&
				(e.Plane.Up-obj.WorldRotation*Rotation.From(10,20,30).Up).Length<0.001f, "EGP rotated position clamp, legacy vector Angle and max size" );
			var corner=e.ToWorld(new Vector2(30,57));
			t.Check( (Project(e.Center+e.Plane.Up*40,corner,0)-new Vector2(30,57)).Length<0.001f, "EGP transformed world point round trip" );
			var typed = new GameObject().AddComponent<SWAngleGate>();
			typed.Operation=SWAngleOp.Compose;
			typed.Roll=90;
			t.Check( SWCable.Connect(typed,"Angle",e,"Angle").IsValid(), "EGP typed Angle cable" );
			Advance();
			t.Check( (e.Plane.Up-obj.WorldRotation.Right).Length<0.001f, "EGP typed Angle delivers local roll" );
			v.Value=-1;
			Advance();
			t.Near(e.Width,5.12f,"EGP negative scale");
			v.Value=1;
			Advance();
			foreach ( string name in new string[]{"Position","Angle","Scale"} ) SWCable.Unlink(e,name);
			Advance();
			t.Check( (e.Center-obj.WorldPosition).Length<0.001f && (e.Plane.Up-obj.WorldRotation.Up).Length<0.001f &&
				MathF.Abs(e.Width-5.12f)<0.001f, "EGP disconnect sends zero on each input" );
			var chip=new GameObject().AddComponent<SW2Chip>();
			t.Check( chip.Upload(@"[Input] Wirelink Board;
void OnTick() { if (Board.IsValid()) Board.egpBox(7,vec2(128,128),vec2(10,10)); }") &&
				SWCable.Connect(e,"Wirelink",chip,"Board").IsValid(), "EGP permanent Wirelink accepts E2" );
			Advance();
			t.Check( e.HasObject(7) && chip.Problem=="", "EGP draws via Wirelink" );
			chip.GameObject.Destroy();
			Advance();
			tool.Freeze=false;
			tool.WeldWorld=true;
			var mounted=tool.Build(support,wall,false,true,tool.Settings());
			t.Check( mounted.GetComponentInChildren<FixedJoint>().IsValid() && mounted.GetComponent<Rigidbody>().MotionEnabled, "EGP independent world weld" );
			tool.WeldWorld=false;
			var loose=tool.Build(support,wall,false,true,tool.Settings());
			t.Check( !loose.GetComponentInChildren<FixedJoint>().IsValid() && loose.GetComponent<Rigidbody>().MotionEnabled, "EGP loose placement" );
			var prop=new GameObject();
			prop.AddComponent<Rigidbody>();
			var fixedBase=tool.Build(prop,wall,true,true,tool.Settings());
			t.Check( fixedBase.GetComponentInChildren<FixedJoint>().Body==prop, "EGP prop weld independent of world" );
			var save=new GameObject();
			var device=save.AddComponent<SWGraphicsEmitter>();
			device.UseRenderTarget=false;
			var child=new GameObject();
			child.Parent=save;
			var source=child.AddComponent<SWValue>();
			source.Value=0.25f;
			SWCable.Connect(source,"Out",device,"Scale");
			Advance();
			string saved=save.Serialize().ToJsonString();
			save.Destroy();
			Advance();
			var copy=new GameObject();
			copy.Deserialize(Json.ParseToJsonObject(saved));
			Advance();
			var loaded=copy.GetComponent<SWGraphicsEmitter>();
			t.Check( !loaded.UseRenderTarget && loaded.Wired("Scale") && loaded.Width==32 &&
				SWCable.At(loaded,"Scale").Source.GameObject.Parent==copy, "EGP save remaps cable and restores direct mode" );
		}
	}
	finally { scene.Destroy(); }
}
