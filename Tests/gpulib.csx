// Wiremod 7d8a345, gmod_wire_gpulib_controller.lua and wire/gpulib.lua
void CheckGpuSwitcher( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			new GameObject().AddComponent<CameraComponent>();
			var gpu = GameObject.Clone("swire/media/gpulib_switcher.prefab").GetComponent<SWGpuSwitcher>();
			gpu.GetComponent<Rigidbody>().MotionEnabled = false;
			var pins = gpu.Pins();
			t.Check(SWLimits.Current().Family(gpu)=="max_gpulib_switcher","GPULib limit");
			t.Check(SWGuide.Build("SWPlaceGpulibSwitcher",gpu).Rows.Any(x=>x.Title=="LocalPosition"),"GPULib help");
			t.Check(gpu.BodyId == 304 && pins.Inputs.Count == 1 && pins.Inputs[0].Name == "Target" && pins.Inputs[0].Kind == SWLink.Entity,"GPULib siren and target");
			t.Check(string.Join(",",pins.Outputs.Select(p=>p.Name)) == "Screen,Target,LocalPosition,LocalAngle,Resolution" &&
				pins.Outputs[2].Kind == SWLink.Vector && pins.Outputs[3].Kind == SWLink.Angle,"GPULib outputs");
			var prop = new GameObject();
			var box = prop.AddComponent<BoxCollider>();
			box.Scale = new Vector3(1,32,12);
			prop.WorldPosition = Vector3.Left * 120;
			var marker = new GameObject().AddComponent<SWMarker>();
			marker.Support = prop;
			SWCable.Connect(marker,"Entity",gpu,"Target");
			scene.GameTick(0.06);
			t.Check(!gpu.Target.IsValid() && gpu.Resolution.Value == 0 && !gpu.AcceptLink(prop),"GPULib empty");
			foreach ( var path in new[]{"outputs/screen","outputs/text_screen","outputs/digital","media/consolescreen","outputs/lcd","outputs/scope","outputs/graphics","controls/graphics_tablet"} )
			{
				var obj = GameObject.Clone("swire/"+path+".prefab");
				obj.GetComponent<Rigidbody>().MotionEnabled = false;
				var source = obj.GetComponent<SWDevice>();
				var part = obj.Children.First(x=>x.Name=="Glass" || x.Name=="Lens" || x.Name=="Surface");
				scene.GameTick(0.06);
				var home = part.LocalTransform;
				t.Check(gpu.ToggleLink(obj),"GPULib link "+path);
				scene.GameTick(0.06);
				t.Check(gpu.Marked == obj && gpu.EntityAt(1) == prop && gpu.PositionAt(2) == Vector3.Forward*0.5f && gpu.PositionAt(3).Length>1,"GPULib geometry "+path);
				t.Near(gpu.Resolution.Value,11.5f/1024,"GPULib scale");
				prop.WorldRotation *= Rotation.FromYaw(24);
				scene.GameTick(0.06);
				var frame = gpu.Face.Frame;
				t.Check((part.WorldPosition-frame.Position).Length<0.1f && source.Projector==gpu,"GPULib moved "+path);
				if ( source is SWGraphics canvas )
				{
					var mid = (canvas.Min+canvas.Max)*0.5f;
					t.Check((canvas.ToWorld(mid)-frame.Position).Length<0.001f,"GPULib EGP position");
					t.Check((canvas.Intersect(frame.Position+frame.Rotation.Up,-frame.Rotation.Up,0,true,canvas.Min,canvas.Max)-mid).Length<0.01f,"GPULib EGP cursor");
				}
				if ( source is SWTablet tablet )
				{
					tablet.Contact(frame.Position,true);
					t.Near(tablet.CursorX,0.5f,"GPULib tablet X");
					t.Near(tablet.CursorY,0.5f,"GPULib tablet Y");
				}
				SWCable.Unlink(gpu,"Target");
				scene.GameTick(0.06);
				t.Check(gpu.Target==obj && (part.LocalPosition-home.Position).Length<0.001f && (part.LocalScale-home.Scale).Length<0.001f &&
					(part.LocalRotation.Up-home.Rotation.Up).Length<0.001f,"GPULib restore "+path);
				SWCable.Connect(marker,"Entity",gpu,"Target");
				scene.GameTick(0.06);
				gpu.DirectLinks=null;
				scene.GameTick(0.06);
				t.Check(!source.Projector.IsValid() && !gpu.Marked.IsValid() && gpu.Resolution.Value==0 && gpu.PositionAt(2)==Vector3.Zero,"GPULib clear "+path);
				obj.Destroy();
			}
			var panel = GameObject.Clone("swire/outputs/digital.prefab").GetComponent<SWDigital>();
			panel.GetComponent<Rigidbody>().MotionEnabled=false;
			gpu.ToggleLink(panel.GameObject);
			scene.GameTick(0.06);
			var other = new GameObject().AddComponent<SWGpuSwitcher>();
			other.ToggleLink(panel.GameObject);
			scene.GameTick(0.06);
			t.Check(other.Target==prop && !other.Routing && panel.Projector==gpu,"GPULib shared screen reports actual target");
			prop.Destroy();
			scene.GameTick(0.06);
			t.Check(gpu.Target==panel.GameObject && !panel.Projector.IsValid(),"GPULib deleted target");
			marker.Support = new GameObject();
			marker.Support.AddComponent<BoxCollider>().Scale = new Vector3(12,40,1);
			scene.GameTick(0.06);
			t.Check(gpu.Target==marker.Support && panel.Projector==gpu,"GPULib live marker change");
			gpu.Enabled=false;
			scene.GameTick(0.06);
			t.Check(!panel.Projector.IsValid() && other.Target==panel.GameObject && gpu.Resolution.Value==0,"GPULib controller cleanup");
			panel.GameObject.Destroy();
			scene.GameTick(0.06);
			t.Check(!other.Screen.IsValid() && other.Resolution.Value==0,"GPULib deleted screen");
		}
	}
	finally { scene.Destroy(); }
}
