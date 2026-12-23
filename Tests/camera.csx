void CheckCameraController( SWChecks t )
{
	var scene=new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool=new GameObject().AddComponent<SWPlaceCam>();
			var built=tool.Build(new GameObject(),Transform.Zero,true,false,tool.Settings());
			var placed=built.GetComponent<SWCameraControl>();
			t.Check(tool.ModelId==304 && placed.BodyId==304 && placed.PlayerView && placed.DrawPlayer && placed.DrawParent &&
				!placed.ClientMovement && !placed.FreeMove && !placed.LocalMove && !placed.AutoUnclip && !placed.IgnoreWater &&
				!placed.ClientZoom && !placed.ParentLocal && placed.MaxDistance==16000 && placed.FOV==0,"camera placement defaults");
			placed.ClientMovement=placed.IgnoreWater=placed.FreeMove=placed.LocalMove=placed.ClientZoom=placed.AutoUnclip=true;
			placed.DrawPlayer=placed.DrawParent=false;
			tool.Copy(placed);
			t.Check(tool.FreeMove && tool.LocalMove && tool.ClientZoom && tool.IgnoreWater && !tool.DrawParent && !tool.DrawPlayer,"camera copy");
			var panel=new GameObject().AddComponent<ScreenPanel>().GetPanel();
			tool.BuildSettingsSheet(panel);
			t.Check(panel.Descendants.OfType<SWLeaveCamera>().Any(),"leave camera control");
			var preview=panel.AddChild<SWHelp>();
			var inspector=panel.AddChild<SWHelp>();
			preview.Bind(tool.ToolId,tool,"Setup");
			inspector.Bind(tool.ToolId,placed,"Setup");
			tool.ClientMovement=placed.ClientMovement=false;
			preview.Tick();
			inspector.Tick();
			t.Check(preview.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.Contains("Use Angle or Direction")) &&
				inspector.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.Contains("Use Angle or Direction")),"camera help updates in Q and inspector");
			built.Destroy();
			scene.GameTick(.02);
			var cam=new GameObject().AddComponent<SWCameraControl>();
			Ownable.Set(cam.GameObject,Connection.Local);
			var signal=new GameObject().AddComponent<SWValue>();
			SWCable.Connect(signal,"Out",cam,"Activated");
			signal.Out.Emit(signal,-1);
			cam.PosX=300;
			cam.Calculate(.02f);
			t.Check(cam.On.Value==1 && SWViewers.Local(cam.Viewers) && cam.ViewFov==0,"camera default owner and negative high");
			var other=new GameObject().AddComponent<SWCameraControl>();
			Ownable.Set(other.GameObject,Connection.Local);
			other.Activated=1;
			other.Calculate(.02f);
			t.Check(other.On.Value==0,"second controller cannot take over");
			var fov=new GameObject().AddComponent<SWValue>();
			SWCable.Connect(fov,"Out",cam,"FOV");
			fov.Out.Emit(fov,130);
			cam.Calculate(.02f);
			t.Near(cam.ViewFov,90,"player FOV upper limit");
			SWCable.Unlink(cam,"FOV");
			cam.Calculate(.02f);
			t.Near(cam.ViewFov,0,"FOV release");
			cam.PosX=400;
			cam.Calculate(.02f);
			t.Near(cam.PositionAt(1).x,300,"camera output held");
			cam.Calculate(.1f);
			t.Near(cam.PositionAt(1).x,400,"camera output refresh");
			var marker=new GameObject().AddComponent<SWMarker>();
			var parent=new GameObject();
			marker.Support=parent;
			parent.WorldPosition=Vector3.Forward*100;
			SWCable.Connect(marker,"Entity",cam,"Parent");
			cam.Calculate(.1f);
			t.Near(cam.PositionAt(1).x,400,"world parenting retains pose");
			parent.WorldPosition+=Vector3.Forward*64;
			cam.Calculate(.1f);
			t.Near(cam.PositionAt(1).x,464,"world parenting follows movement");
			cam.ParentLocal=true;
			cam.Distance=50;
			cam.Calculate(.1f);
			t.Near(cam.PositionAt(1).x,514,"local coordinates and distance");
			parent.WorldRotation=Rotation.FromYaw(90);
			cam.ClientMovement=true;
			var orbit=cam.Lens(parent,Vector3.Zero,Rotation.FromYaw(45),Rotation.Identity,50);
			t.Near(orbit.Position.x,114,"world orbit ignores wired rotation");
			cam.LocalMove=true;
			orbit=cam.Lens(parent,Vector3.Zero,Rotation.Identity,Rotation.Identity,50);
			t.Near(orbit.Position.y,-50,"local orbit");
			var rolled=SWCameraControl.FreeLook(Rotation.FromRoll(45),new Angles(0,0,0),Rotation.Identity,true,0.1f);
			t.Check(rolled.Angles().roll>0 && rolled.Angles().roll<45,"unroll converges");
			cam.ClientMovement=cam.ParentLocal=false;
			SWCable.Unlink(cam,"Parent");
			cam.Distance=0;
			cam.AutoUnclip=true;
			var wall=new GameObject().AddComponent<BoxCollider>();
			wall.Scale=new Vector3(20,120,120);
			wall.WorldPosition=Vector3.Forward*150;
			signal.Value=1;
			for ( int i=0; i<10; i++ ) scene.GameTick(.02);
			t.Check(MathF.Abs(cam.PositionAt(1).x-132)<1,"camera hull stops before wall at "+cam.PositionAt(1));
			t.Check(cam.TraceEntity==wall.GameObject,"camera trace sees wall");
			var water=new GameObject().AddComponent<BoxCollider>();
			water.GameObject.Tags.Add("water");
			water.IsTrigger=true;
			water.Scale=new Vector3(20,120,120);
			water.WorldPosition=Vector3.Forward*80;
			scene.GameTick(.02);
			cam.Calculate(.1f);
			t.Check(MathF.Abs(cam.PositionAt(1).x-62)<1,"camera water hull at "+cam.PositionAt(1));
			cam.IgnoreWater=true;
			cam.Calculate(.1f);
			t.Check(MathF.Abs(cam.PositionAt(1).x-132)<1,"camera ignores water");
			var entities=new GameObject().AddComponent<SWArray>();
			entities.ArrayValue=SW2Value.Zero("r");
			entities.ArrayValue.Items.Store("0",SW2Value.Entity(wall.GameObject),true);
			t.Check(SWCable.Connect(entities,"Array",cam,"FilterEntities").IsValid(),"camera array filter");
			cam.Calculate(.1f);
			t.Check(cam.TraceEntity!=wall.GameObject,"camera filter does not change unclip");
			var chair=new GameObject().AddComponent<BaseChair>();
			Ownable.Set(chair.GameObject,Connection.Local);
			entities.ArrayValue.Items.Store("1",SW2Value.Entity(chair.GameObject),true);
			t.Check(SWCable.Connect(entities,"Array",cam,"Vehicles").IsValid(),"camera vehicle array");
			cam.Calculate(.1f);
			t.Check(cam.LinkedObject==chair.GameObject && cam.Viewers=="" && cam.On.Value==0 && cam.PositionAt(1)==Vector3.Zero,"camera empty seat");
			other.Calculate(.1f);
			t.Check(other.On.Value==1,"view released to other controller");
			other.Enabled=false;
			SWCable.Unlink(cam,"Vehicles");
			cam.Calculate(.1f);
			t.Check(!cam.LinkedObject.IsValid() && cam.On.Value==1,"owner after vehicle release");
			t.Check(SWPorts.Find(cam,"Angle",false).Kind==SWLink.Angle && SWPorts.Find(cam,"HitPos",true).Kind==SWLink.Vector &&
				SWCable.Connect(new GameObject().AddComponent<SWVector>(),"Vector",cam,"Angle").IsValid(),"typed camera ports and old vector");
			signal.Value=0;
			signal.Out.Emit(signal,0);
			cam.Calculate(.1f);
			t.Check(cam.On.Value==0 && cam.TracePosition==Vector3.Zero && cam.Viewers=="","camera release");
			var cell=new GameObject().AddComponent<SWCameraControl>();
			t.Check(!cell.WriteCell(0,1) && !cell.WriteCell(23,1) && !cell.WriteCell(4.5f,1),"camera register bounds");
			for ( int i=1; i<=22; i++ )
			{
				float value=i==2 ? SWDevice.EntityNumber(parent) : i>=21 ? 0f : i;
				t.Check(cell.WriteCell(i,value),"camera register "+i);
				if ( i>=14 ) t.Check(!cell.WriteCell(i,value),"camera unchanged flag "+i);
			}
			t.Check(cell.Activated==1 && cell.FOV==4 && cell.Infrared && cell.PosX==6 && cell.PosY==7 && cell.PosZ==8 && cell.Distance==9 &&
				cell.Pitch==10 && cell.Yaw==11 && cell.Roll==12 && cell.UnRoll && cell.ParentLocal && cell.ClientMovement && cell.FreeMove &&
				cell.LocalMove && cell.ClientZoom && cell.AutoUnclip && cell.IgnoreWater && !cell.DrawPlayer && !cell.DrawParent,"camera register mapping");
			cell.ExposeWirelink=true;
			var chip=new GameObject().AddComponent<SW2Chip>();
			t.Check(chip.Upload("[Input] Wirelink Cam; void OnTick() { Cam[4] = 62; }") &&
				SWCable.Connect(cell,"Wirelink",chip,"Cam").IsValid(),"camera E2 wirelink");
			for ( int i=0; i<8; i++ ) scene.GameTick(.02);
			t.Near(cell.FOV,62,"camera E2 write");
			cell.FOV=17;
			chip.WorldPosition=cell.WorldPosition+Vector3.Forward*8193;
			for ( int i=0; i<5; i++ ) scene.GameTick(.02);
			t.Near(cell.FOV,17,"camera E2 remote write rejected");
			var baseBody=new GameObject();
			baseBody.WorldPosition=Vector3.Up*500;
			baseBody.AddComponent<Rigidbody>().MotionEnabled=false;
			var obstacle=new GameObject();
			obstacle.WorldPosition=baseBody.WorldPosition+Vector3.Forward*100;
			obstacle.AddComponent<BoxCollider>().Scale=Vector3.One*30;
			obstacle.AddComponent<Rigidbody>().MotionEnabled=false;
			SWPlacement.CreatePlacementWeld(baseBody,obstacle,new Transform(Vector3.Forward*100),Transform.Zero);
			var target=new GameObject().AddComponent<BoxCollider>();
			target.WorldPosition=baseBody.WorldPosition+Vector3.Forward*220;
			target.Scale=Vector3.One*30;
			var aimed=baseBody.AddComponent<SWCameraControl>();
			Ownable.Set(baseBody,Connection.Local);
			aimed.PosZ=500;
			for ( int i=0; i<3; i++ ) scene.GameTick(.02);
			aimed.Activated=1;
			aimed.Calculate(.1f);
			t.Check(aimed.TraceEntity==target.GameObject,"camera trace skips welded blocker "+aimed.TracePosition);
			aimed.Enabled=false;
			var saved=new GameObject();
			var copyCam=saved.AddComponent<SWCameraControl>();
			var child=new GameObject();
			child.Parent=saved;
			child.AddComponent<BaseChair>();
			copyCam.ClientMovement=copyCam.FreeMove=true;
			copyCam.LinkVehicle(child);
			SWCable.Connect(child.AddComponent<SWValue>(),"Out",copyCam,"Activated");
			var data=saved.Serialize().ToJsonString();
			saved.Destroy();
			scene.GameTick(.02);
			var restored=new GameObject();
			restored.Deserialize(Json.ParseToJsonObject(data));
			for ( int i=0; i<4; i++ ) scene.GameTick(.02);
			var copy=restored.GetComponent<SWCameraControl>();
			t.Check(copy.LinkedObject==restored.Children.First() && copy.FreeMove && copy.ClientMovement && copy.Viewers=="" &&
				SWCable.At(copy,"Activated").Source.GameObject==copy.LinkedObject,"camera saved chair, settings and activation wire");
		}
	}
	finally { scene.Destroy(); }
}
