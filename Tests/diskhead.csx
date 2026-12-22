// Wiremod 7d8a345, cd_ray.Think, TriggerInput, ReadCell, WriteCell and DoJob.
void CheckDiskHead( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var head = GameObject.Clone("swire/memory/cd_ray.prefab").GetComponent<SWDiskHead>();
			var disk = GameObject.Clone("swire/memory/cd_disk.prefab").GetComponent<SWDisk>();
			var body = disk.GetComponent<Rigidbody>();
			body.Gravity = false;
			head.GetComponent<Rigidbody>().MotionEnabled = false;
			disk.WorldPosition = Vector3.Up*40;
			head.WorldPosition = Vector3.Left*13;
			t.Check( head.BodyId == 302 && head.ShowLaser && !head.DefaultZero && head.Range == 64 && head.Pins().Inputs.Count == 4 &&
				head.Pins().Outputs.Count == 8 && head.Read(0) == 0 && head.Read(1) == 0, "fresh head" );
			var bus = new GameObject().AddComponent<SWAddressBus>();
			t.Check( SWCable.Connect(head,"Memory",bus,"Memory1").IsValid() && bus.Memory1 == head, "head typed bank" );
			t.Check( !head.WriteCell(-.1f,1) && !head.WriteCell(1024,1) && !head.WriteCell(5,float.NaN) &&
				head.Read(-1) == 0 && head.Read(1024) == 0 && head.Read(1023) == 0, "head cell bounds" );
			t.Check( bus.WriteCell(511.9f,-2) && head.Read(511.5f) == -2 && head.WriteCell(1023.9f,3.5f) && bus.Read(1023)==3.5f, "floored command and final slot" );
			disk.WriteCell(11264,23);
			disk.WriteCell(11265,-7);
			body.AngularVelocity = Vector3.Up*MathF.PI;
			t.Check( head.Evaluate(0)==0 && head.Indicator==Color.White && disk.Read(11264)==23 && head.Read(8)==0, "idle leaves disk and buffer alone" );
			float[] coords = new float[] {22,9,3,0,11264,11264};
			for ( int i=0; i<6; i++ ) t.Near( head.Read(i+2),coords[i],"head coordinate "+i );
			t.Check( head.Summary().Contains("11264") && head.Sector.Value==22 && head.Track.Value==3 && head.Address.Value==11264 &&
				head.LocalSector.Value==9 && head.Stack.Value==0, "head outputs and tip" );
			t.Near(head.Read(21),180,"spin degrees");
			t.Near(head.Read(22),MathF.PI,"angle");
			t.Near(head.Read(23),13,"radius");
			t.Check( MathF.Abs(head.Read(24)-1.475f)<.01f, "lower face height" );
			float[] info = new float[] {4,172,8,2,512,88064,172,SWDevice.EntityNumber(disk.GameObject)};
			for ( int i=0; i<8; i++ ) t.Near(head.Read(i+25),info[i],"head metadata "+i);
			body.AngularVelocity = Vector3.Zero;
			body.MotionEnabled = false;
			head.WriteCell(8,1);
			t.Check( head.Read(8)==1 && head.Read(1023)==3.5f, "no implicit idle job" );
			head.WriteCell(1,1);
			head.WriteCell(8,1);
			t.Check( head.Read(8)==0 && head.Read(512)==23 && head.Read(513)==-7 && head.Read(1023)==0, "immediate whole block read" );
			head.WriteCell(513,0);
			head.WriteCell(512,42);
			head.WriteCell(1023,-1.25f);
			head.WriteCell(0,-2);
			head.WriteCell(10,1);
			head.WriteCell(11,11264);
			head.WriteCell(12,1);
			head.WriteCell(13,8);
			head.WriteCell(14,3);
			head.WriteCell(3,8);
			head.WriteCell(8,1);
			t.Check( head.Read(8)==1 && head.Read(3)==9 && disk.Read(11265)==-7, "wait for actual local sector, independent buffer" );
			head.WriteCell(13,9);
			head.WriteCell(14,2);
			head.Evaluate(0);
			t.Check( head.Read(8)==1 && disk.Read(11264)==23 && head.Indicator==Color.Red, "wait for track" );
			head.WriteCell(14,3);
			head.WriteCell(11,0);
			head.Evaluate(0);
			t.Check( head.Read(8)==1 && disk.Read(11264)==23, "also wait for in-stack address" );
			head.WriteCell(11,11264);
			head.Evaluate(0);
			t.Check( head.Read(8)==0 && disk.Read(11264)==42 && disk.Read(11265)==0 && disk.Read(11775)==-1.25f, "nonbinary Write wins and clears absent slots" );
			head.WriteCell(1023,0);
			head.Evaluate(0);
			t.Check( disk.Read(11775)==-1.25f && head.Read(511)==-2, "one-shot independent copy" );
			head.WriteCell(10,0);
			head.WriteCell(12,0);
			head.WriteCell(0,1);
			head.WriteCell(512,73);
			var blocker = new GameObject();
			blocker.WorldPosition = head.WorldPosition+Vector3.Up*24;
			blocker.AddComponent<BoxCollider>().Scale = Vector3.One*4;
			bus.WriteCell(8,1);
			t.Check( disk.Read(11264)==42 && head.Read(8)==1 && MathF.Abs(head.BeamOffset.z-22)<.01f, "immediate obstruction and beam clipping" );
			t.Check( head.Evaluate(0)==73 && head.Indicator==Color.Blue && head.Address.Value==0, "miss holds buffer" );
			for ( int i=2; i<=32; i++ ) if ( i<=7 || i>=21 ) t.Near(head.Read(i),0,"clear telemetry on miss "+i);
			head.DefaultZero = true;
			t.Check( head.Evaluate(0)==0 && head.Read(512)==73 && head.Read(8)==1, "mask only on miss" );
			blocker.Enabled = false;
			foreach ( float y in new float[] { 0,7,33 } )
			{
				head.WorldPosition = Vector3.Left*y;
				head.WriteCell(8,1);
				t.Check( head.Read(8)==1 && disk.Contents.Used==2 && disk.Read(11264)==42 && head.Read(4)==0, "reject hole or excluded track "+y );
			}
			head.WorldPosition = Vector3.Left*13;
			head.GameObject.AddComponent<Ownable>();
			head.WriteCell(8,1);
			head.Evaluate(0);
			t.Check( head.Read(8)==1 && disk.Read(11264)==42, "denied immediate and tick write stays ready" );
			head.GetComponent<Ownable>().Destroy();
			disk.WorldPosition += Vector3.Forward*100;
			var swap = GameObject.Clone("swire/memory/cd_disk.prefab").GetComponent<SWDisk>();
			swap.WorldPosition = Vector3.Up*40;
			head.WriteCell(8,1);
			t.Check( head.Read(8)==0 && swap.Read(11264)==73 && disk.Read(11264)==42 && head.Read(32)==SWDevice.EntityNumber(swap.GameObject), "immediate swap uses current disk" );
			swap.GameObject.Destroy();
			head.WriteCell(8,1);
			t.Check( head.Read(8)==1 && head.Read(32)==0, "removed disk cannot receive a job" );
			head.WriteCell(8,0);
			disk.WorldPosition = Vector3.Up*40;
			CheckHeadWires( t,head,disk );
			CheckHeadGeometry( t,head,disk );
			CheckHeadCopy( t,scene );
		}
	}
	finally { scene.Destroy(); }
}

void CheckHeadWires( SWChecks t, SWDiskHead head, SWDisk disk )
{
	var scene = head.Scene;
	var source = new GameObject().AddComponent<SWValue>();
	var sink = new GameObject().AddComponent<SWGate>();
	SWCable.Connect(head,"Data",sink,"A");
	SWCable.Connect(head,"Out",sink,"B");
	source.Value = 31;
	var wire = SWCable.Connect(source,"Out",head,"Value");
	for ( int i=0; i<4; i++ ) scene.GameTick(.02);
	t.Check( head.Read(8)==1 && head.Read(9)==1 && disk.Read(11264)==31 && sink.A==31 && sink.B==31, "Value arms continuous and both outputs agree" );
	disk.WriteCell(11264,1);
	scene.GameTick(.02);
	t.Near( disk.Read(11264),31,"continuous overwrite" );
	head.WriteCell(9,0);
	head.WriteCell(8,0);
	head.WriteCell(512,65);
	for ( int i=0; i<3; i++ ) scene.GameTick(.02);
	t.Check( head.Read(9)==0 && head.Read(8)==0 && head.Read(512)==65 && disk.Read(11264)==31, "steady wire leaves commands and buffer alone" );
	source.Value = 33;
	for ( int i=0; i<3; i++ ) scene.GameTick(.02);
	t.Check( disk.Read(11264)==33 && head.Read(9)==1 && head.Read(8)==1, "changed Value rearms" );
	SWSendLevel(head,"Write",0);
	SWSendLevel(head,"Read",-1);
	head.WorldPosition = Vector3.Left*18;
	head.ShowLaser = false;
	scene.GameTick(.02);
	t.Check( head.Read(512)==0 && head.Data.Value==0 && head.BeamOffset==Vector3.Zero && head.Track.Value==4, "empty sector clears buffer with laser hidden" );
	head.WorldPosition = Vector3.Left*13;
	head.ShowLaser = true;
	scene.GameTick(.02);
	t.Check( head.GetComponentInChildren<ModelRenderer>().Tint==Color.Red && head.Read(512)==33, "negative read and red housing" );
	head.WireChanged("Range",true);
	SWSendLevel(head,"Range",-1);
	scene.GameTick(.02);
	t.Check( head.Reach==0 && head.BeamOffset==Vector3.Zero && head.Read(32)==0, "wired zero range" );
	disk.WorldPosition = Vector3.Up*9000;
	SWSendLevel(head,"Range",50000);
	head.Evaluate(0);
	t.Check( head.Reach==32000 && head.BeamOffset.z>9000 && head.Read(4)==3, "extended head range" );
	head.WireChanged("Range",false);
	disk.WorldPosition = Vector3.Up*40;
	var tool = new GameObject().AddComponent<SWPlaceCdRay>();
	t.Check( tool.ModelId==302 && tool.Range==64 && tool.ShowLaser && !tool.DefaultZero, "head tool defaults" );
	var tab = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<SWTab>();
	tab.Present(tool);
	tab.Descendants.OfType<UISheet>().First().Rebuild();
	var tiles = tab.Descendants.OfType<SWModelTile>().Where(x=>x.Last==0).ToList();
	t.Check( tiles.Count==4, "four Q laser models" );
	tool.Range = 512;
	foreach ( var tile in tiles )
	{
		tile.Choose();
		tool.Preview( head.GameObject, head.WorldTransform );
		var obj = tool.Build(head.GameObject,Transform.Zero,false,false,tool.Settings());
		var model = head.GetComponentInChildren<ModelRenderer>();
		t.Check( !model.Model.IsError && scene.GetAllComponents<ModelRenderer>().Any(r=>r!=model && r.Model==model.Model &&
			(r.WorldPosition-model.WorldPosition).Length<.001f), "head preview pivot "+tile.ModelId );
		t.Check( obj.IsValid() && head.BodyId==tile.ModelId && tile.Tooltip==SWModel.Name(tile.ModelId) &&
			head.Reach==512 && head.Read(512)==33 && SWCable.At(head,"Value")==wire, "head edit "+tile.ModelId );
	}
	tool.Copy(head);
	t.Check( tool.Range==512 && tool.ModelId==head.BodyId && head.Read(512)==33, "head settings copy" );
	tool.Range = 513;
	t.Check( !tool.Build(head.GameObject,Transform.Zero,false,false,tool.Settings()).IsValid(), "head tool rejects oversize range" );
	t.Check( tab.Inspect(head.GameObject) && tab.Descendants.OfType<SWDiskHeadPicker>().First().Descendants.OfType<SWModelTile>().Count()==4, "inspector laser models" );
	head.Housing=302;
	head.RefreshBody();
	head.WriteCell(8,0);
	head.WriteCell(1,0);
}

void CheckHeadGeometry( SWChecks t, SWDiskHead head, SWDisk disk )
{
	var layout = disk.Geometry;
	int Local( float x, float y ) => SWDiskLayout.LocalOf(layout.Block(layout.AddressAt(new Vector3(x,y,2))));
	t.Check( Local(13,0)==14 && Local(-13,0)==4 && Local(0,13)==9 && Local(0,-13)==0, "source axes" );
	t.Check( Local(.01f,-13)==18 && Local(-.01f,-13)==0, "angle seam" );
	t.Check( layout.AddressAt(Vector3.Left*8)==6*512 && layout.AddressAt(Vector3.Left*31)==(128+21)*512, "first and last usable track" );
	disk.Spacing = 1;
	layout = disk.Geometry;
	foreach ( int face in new int[] { 1,2 } )
	{
		head.WorldRotation = face==1 ? Rotation.Identity : Rotation.FromPitch(180);
		head.WorldPosition = disk.WorldPosition+Vector3.Left*13.2f+Vector3.Up*(face==1?-30:30);
		head.Evaluate(0);
		int within = layout.Sector(0,13,40)*512;
		t.Check( head.Read(5)==face && head.Read(7)==within && head.Read(6)==within+face*layout.Sectors*512 &&
			head.Read(31)==layout.Sectors*4 && head.Read(25)==1, "dense face stack "+face );
	}
	var huge = new SWDiskLayout(new SWDiskShape(443).Bounds,1,10);
	int last = huge.Capacity-512;
	t.Check( huge.Capacity==63209472 && (int)(float)last==last && (float)(last+1)==(float)last &&
		huge.Block(last)==huge.Block(huge.Capacity-1), "Huge sector starts exact, adjacent floats round" );
}

void CheckHeadCopy( SWChecks t, Scene scene )
{
	var original = GameObject.Clone("swire/memory/cd_ray.prefab").GetComponent<SWDiskHead>();
	original.WorldPosition = Vector3.Left*500;
	original.GetComponent<Rigidbody>().MotionEnabled = false;
	original.Housing = 328;
	original.DefaultZero = true;
	original.Range = 125;
	original.WriteCell(0,1);
	original.WriteCell(512,42);
	original.WriteCell(8,1);
	scene.GameTick(.02);
	var origin = original.GetComponentInChildren<ModelRenderer>().WorldPosition;
	t.Check( (origin-original.WorldPosition).z>1.5f && MathF.Abs((original.WorldTransform.PointToWorld(original.BeamOffset)-origin).Length-125)<.001f,
		"Mini LED traces from model pivot" );
	var saved = original.GameObject.Serialize().ToJsonString();
	original.GameObject.Destroy();
	scene.GameTick(.02);
	var clone = new GameObject();
	clone.Deserialize(Json.ParseToJsonObject(saved));
	var pasted = clone.GetComponent<SWDiskHead>();
	t.Check( pasted.BodyId==328 && pasted.DefaultZero && pasted.Range==125 && pasted.Read(0)==0 && pasted.Read(8)==0 &&
		pasted.Read(512)==0, "head copy keeps configuration only" );
}
