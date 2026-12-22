// Wiremod 7d8a345, cd_disk.Setup and cd_ray.Think. See Docs/OpticalDisk.md.
void CheckOpticalDisk( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var tool = new GameObject().AddComponent<SWPlaceCdDisk>();
			var floor = new GameObject();
			floor.Tags.Add("world");
			t.Check( !tool.Attach && tool.ModelId == 441 && tool.Spacing == 4 && tool.InnerRadius == 10 && tool.Finish == 0, "Disk fresh tool" );
			tool.Attach = true;
			t.Check( tool.Attach, "Disk explicit weld preference" );
			tool.Attach = false;
			var tab = new GameObject().AddComponent<ScreenPanel>().GetPanel().AddChild<SWTab>();
			tab.Present( tool );
			tab.Descendants.OfType<UISheet>().First().Rebuild();
			var picker = tab.Descendants.OfType<SWDiskPicker>().First();
			var tiles = picker.Descendants.OfType<SWModelTile>().ToList();
			t.Check( tiles.Count == 9 && picker.Descendants.OfType<SWDiskSizeButton>().Count() == 4, "Disk picker choices" );
			int[] tracks = new int[] { 5, 8, 12, 25 };
			int[] sectors = new int[] { 58, 172, 413, 1889 };
			for ( int i = 0; i < 4; i++ )
			{
				int id = 440+i;
				picker.ChooseSize( id );
				var model = SWModel.Stock( id );
				t.Check( !model.IsError && model.MaterialGroupCount == 9 && tool.ModelId == id, "Disk mesh " + id );
				var tx = new Transform( Vector3.Forward * 250 * i, Rotation.From( 17, 43, 61 ) );
				var obj = tool.Build( floor, tx, false, true, tool.Settings() );
				var disk = obj.GetComponent<SWDisk>();
				var geometry = disk.Geometry;
				t.Check( geometry.Tracks == tracks[i] && geometry.Sectors == sectors[i] && geometry.First == 2 && geometry.Stacks == 1, "Disk totals " + id );
				t.Check( geometry.Block(geometry.Capacity-1) == SWDiskLayout.Key(0,tracks[i]-1,SWDiskLayout.Count(tracks[i]-1)-1), "Disk last sector " + id );
				t.Check( disk.AddressAt(disk.WorldPosition) == -1 && disk.AddressAt(obj.WorldTransform.PointToWorld(new Vector3(0,13,2))) == 11264, "Disk local coordinates " + id );
				t.Check( disk.AddressAt(obj.WorldTransform.PointToWorld(new Vector3(0,tracks[i]*4+1,2))) < 0, "Disk excluded rim " + id );
				t.Check( obj.GetComponents<HullCollider>().Count() == 32 && !obj.GetComponent<BoxCollider>().IsValid() && obj.GetComponent<Rigidbody>().MotionEnabled, "Disk movable ring " + id );
				t.Check( (obj.WorldPosition + tx.Up*model.Bounds.Mins.z - tx.Position).Length < 0.001f, "Disk pivot " + id );
				foreach ( float y in new float[] { 0, 5, 13, model.Bounds.Size.y/2-1, model.Bounds.Size.y/2+1 } )
				{
					var point = obj.WorldTransform.PointToWorld( new Vector3(0.5f,y,0) );
					bool hit = scene.Trace.FromTo(point-tx.Up*5,point+tx.Up*5).Run().GameObject == obj;
					t.Check( hit == (y >= 13 && y < model.Bounds.Size.y/2), "Disk trace " + id + " y " + y );
				}
				foreach ( var tile in tiles )
				{
					tile.Choose();
					int skin = tile.ModelId-1;
					t.Check( tile.Preview.IsValid() && tile.Tooltip == SWDiskShape.Finish(skin) && tool.Finish == skin, "Disk thumbnail " + skin );
					var updated = tool.Build( obj, tx, false, false, tool.Settings() );
					var renderer = obj.GetComponentInChildren<ModelRenderer>();
					t.Check( updated == obj && renderer.Model == model && renderer.MaterialGroup == model.GetMaterialGroupName(skin), "Disk group " + id + " " + skin );
				}
				tool.Preview( floor, tx );
				var ghost = scene.GetAllComponents<ModelRenderer>().First(x => x.Model == model && x != obj.GetComponentInChildren<ModelRenderer>());
				t.Check( (ghost.WorldPosition-obj.WorldPosition).Length < 0.001f && ghost.MaterialGroup == "finish8", "Disk ghost " + id );
				if ( i == 3 )
				{
					disk.Spacing = 1;
					var dense = disk.Geometry;
					t.Check( dense.Stacks == 4 && dense.Tracks == 100 && dense.Sectors == 30864 && dense.Capacity == 63209472, "Disk dense Huge" );
					t.Check( dense.AddressAt(new Vector3(0,13,2.1f)) / 512 / dense.Sectors == 2, "Disk height stack" );
					t.Check( disk.WriteCell(63209472-512, -4.25f) && disk.Read(63209472-512) == -4.25f && !disk.WriteCell(63209472,1), "Disk last aligned float address" );
					t.Check( disk.WriteCell(16777216f,7) && disk.Read(16777217f) == 7 && disk.Read(16777218f) == 0 &&
						disk.Contents.BlockCount == 2, "Disk sparse float address boundary" );
				}
				obj.Destroy();
			}
			tool.Enabled = false;
			tool.Enabled = true;
			picker.ChooseSize( 441 );
			var mounted = tool.Build( floor, Transform.Zero, true, true, tool.Settings() );
			var medium = mounted.GetComponent<SWDisk>();
			t.Check( medium.Geometry.Capacity == 88064 && medium.Summary().Contains("88064") && medium.Summary().Contains("weld"), "Disk fixed tip" );
			t.Check( tab.Inspect(mounted) && tab.Descendants.OfType<SWModelTile>().Count() == 9 && tab.Descendants.OfType<SWDiskSizeButton>().Count() == 4, "Disk inspector picker" );
			CheckDiskStorage( t, medium, tool );
			CheckDiskProp( t, tool, floor );
		}
	}
	finally { scene.Destroy(); }
}

void CheckDiskStorage( SWChecks t, SWDisk disk, SWPlaceCdDisk tool )
{
	int n = 11264;
	t.Check( !disk.WriteCell(-1,1) && !disk.WriteCell(88064,1) && !disk.WriteCell(0,float.NaN) && disk.Contents.Used == 0, "Disk reject invalid writes" );
	t.Check( disk.Read(n) == 0 && disk.Contents.BlockCount == 0 && disk.Geometry.Block(n) == SWDiskLayout.Key(0,3,9), "Disk empty sparse read" );
	var bus = new GameObject().AddComponent<SWExtendedBus>();
	SWCable.Connect( disk, "Memory", bus, "Memory1" );
	bus.WriteCell(1,88063);
	t.Check( bus.WriteCell(32+n,-1.25f) && disk.WriteCell(n+511,4.125f) && bus.Read(32+n+511) == 4.125f, "Disk bus through Memory" );
	disk.AddrRead = n;
	t.Near( disk.Evaluate(0), -1.25f, "Disk AddrRead" );
	var key = disk.Geometry.Block(n);
	var block = disk.Contents.CopyBlock(key);
	block.Remove(511);
	t.Check( disk.Read(n+511) == 4.125f && disk.Contents.Replace(key,block) && disk.Read(n+511) == 0, "Disk full block replacement" );
	block[0] = 15;
	t.Check( disk.Read(n) == -1.25f && disk.WriteCell(n+511,4.125f), "Disk no shared buffer" );
	tool.Housing = 440;
	tool.InnerRadius = 48;
	tool.Finish = 3;
	tool.Build( disk.GameObject, Transform.Zero, false, false, tool.Settings() );
	t.Check( disk.BodyId == 441 && disk.Geometry.Sectors == 0 && disk.Summary().Contains("No usable") && !disk.WriteCell(0,7) && disk.ValidCopy(), "Disk update preserves size and hidden sectors" );
	tool.Copy( disk );
	t.Check( tool.ModelId == 441 && tool.InnerRadius == 48 && tool.Finish == 3 && !tool.Settings().Contains("Saved"), "Disk settings copy" );
	tool.InnerRadius = 10;
	tool.Build( disk.GameObject, Transform.Zero, false, false, tool.Settings() );
	t.Check( disk.Read(n) == -1.25f && disk.Read(n+511) == 4.125f && SWCable.At(bus,"Memory1").IsValid(), "Disk edits retain contents and wiring" );
	tool.Spacing = 17;
	t.Check( !tool.Build( disk.GameObject, Transform.Zero, false, false, tool.Settings() ).IsValid() && disk.Spacing == 4, "Disk reject invalid tool spacing" );
	tool.Spacing = 4;
	string valid = tool.Settings();
	foreach ( string field in new string[] { "Finish", "Housing", "SamplePath", "SampleGroup" } )
	{
		var request = Json.ParseToJsonObject( valid );
		if ( field == "Finish" || field == "Housing" ) request[field] = 9;
		else request[field] = "../unmounted.vmdl";
		t.Check( !SWPlaceCdDisk.Validate( request.ToJsonString() ), "Disk reject " + field );
	}
	var imported = new SWDiskLayout( disk.Shape.Bounds, 80, -1 );
	t.Check( imported.Spacing == 64 && imported.First == 0 && imported.Sectors == 0, "Disk setup bounds" );
	var saved = disk.GameObject.Serialize().ToJsonString();
	var data = disk.Contents.Saved;
	var invalid = new GameObject().AddComponent<SWDiskContents>();
	invalid.Saved = data + data;
	t.Check( invalid.Invalid, "Disk reject duplicate keys" );
	disk.WriteCell(n,999);
	disk.GameObject.Destroy();
	bus.Scene.GameTick(0.02);
	var clone = new GameObject();
	clone.Deserialize( Json.ParseToJsonObject(saved) );
	var paste = clone.GetComponent<SWDisk>();
	t.Check( paste.ValidCopy() && paste.Finish == 3 && paste.Read(n) == -1.25f && paste.Read(n+511) == 4.125f, "Disk reload after deletion" );
	var other = new GameObject().AddComponent<SWDiskContents>();
	other.Saved = data;
	paste.WriteCell(n,17);
	t.Check( other.Read(key,0) == -1.25f && other.Used == 2, "Disk independent paste" );
	other.Saved = "not valid";
	t.Check( other.Invalid, "Disk reject malformed copy" );
	foreach ( int offset in new int[] { 0, 4, 8 } )
	{
		var bytes = System.Convert.FromBase64String( data );
		System.Buffer.BlockCopy( System.BitConverter.GetBytes(int.MaxValue), 0, bytes, offset, 4 );
		paste.Contents.Saved = System.Convert.ToBase64String( bytes );
		t.Check( !paste.ValidCopy(), "Disk invalid coordinates, slot or nonfinite number " + offset );
	}
	paste.Contents.Saved = "";
	for ( int j = 0; j <= SWDiskContents.CopyLimit; j++ ) paste.WriteCell(j,1);
	t.Check( paste.Contents.Saved == "!" && paste.Read(SWDiskContents.CopyLimit) == 1, "Disk oversize keeps original" );
	var batch = new List<GameObject>();
	batch.Add( clone );
	t.Check( !SWLimits.Current().Allows( bus.Scene, null, batch ), "Disk host rejects oversized copy" );
	other.Saved = paste.Contents.Saved;
	t.Check( other.Invalid, "Disk oversized paste fails closed" );
	paste.WriteCell(0,0);
	t.Check( paste.Contents.Saved.Length == SWDiskContents.CopyLimit*16, "Disk exact copy boundary" );
}

void CheckDiskProp( SWChecks t, SWPlaceCdDisk tool, GameObject floor )
{
	var prop = new GameObject().AddComponent<Prop>();
	prop.Model = Model.Load("models/citizen_props/wheel01.vmdl");
	t.Check( SWDiskShape.Sample("../models/dev/box.vmdl","") == null && SWDiskShape.Sample("missing.vmdl","") == null, "Disk reject unavailable models" );
	t.Check( tool.Sample(prop), "Disk sample physics prop" );
	if ( tool.SamplePath == "" ) return;
	var tx = new Transform(Vector3.Up*100, Rotation.Identity);
	tool.Preview(floor,tx);
	t.Check( tool.Scene.GetAllComponents<ModelRenderer>().Any(r => r.Model == prop.Model && MathF.Abs(r.WorldPosition.z+prop.Model.Bounds.Mins.z-100)<0.001f), "Disk sampled prop preview" );
	var obj = tool.Build(floor,tx,false,true,tool.Settings());
	t.Check( obj.IsValid() && obj.GetComponent<ModelCollider>().Model == prop.Model && obj.GetComponentInChildren<ModelRenderer>().Model == prop.Model, "Disk prop collision and appearance" );
	t.Check( MathF.Abs(obj.WorldPosition.z+prop.Model.Bounds.Mins.z-100) < 0.001f, "Disk prop mount" );
}
