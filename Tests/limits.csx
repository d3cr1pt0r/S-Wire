// Use isolated in-memory rules. The editor harness restores the host file's
// original values even if a script fails. No UI setters here write to disk.
void CheckServerLimits( SWChecks t )
{
	var limits = SWLimits.Current();
	var defaults = limits.Rules;
	var scene = new Scene();
	try
	{
		limits.Rules = new SWLimits().Rules;
		var rules = limits.Rules;
		foreach ( var rule in rules.Values )
		{
			t.Check( rule.Default >= rule.Min && rule.Default <= rule.Max && rule.Step > 0, "bounded default " + rule.Key );
			if ( rule.Key.StartsWith("ext_") )
				t.Check( SW2Api.Library().Entries.Values.Any( sig => sig.Extension == rule.Key ), "registered E2 extension " + rule.Key );
		}
		var pages = new HashSet<string>();
		foreach ( var page in new SWLimitPage[]{ new SWExpressionLimitsPage(), new SWExtensionsPage(), new SWScreenLimitsPage(),
			new SWDeviceLimitsPage(), new SWGateLimitsPage(), new SWLimitPage() } )
		{
			t.Check( pages.Add(page.Section) && rules.Values.Any( rule => rule.Group == page.Section ), "settings for " + page.Section );
			page.Delete(true);
		}
		foreach ( var rule in rules.Values ) t.Check( pages.Contains(rule.Group), "reachable host setting " + rule.Key );
		var config = new Dictionary<string,int>();
		config["ops"] = -1;
		config["timers"] = 100000;
		config["obsolete"] = 7;
		limits.Load( config );
		t.Check( SWLimits.Get("ops")==2048 && SWLimits.Get("timers")==32 && !rules.ContainsKey("obsolete"), "bound host file and ignore obsolete keys" );
		using ( scene.Push() )
		{
			string path = "swire/computing/expression2.prefab";
			rules["limit_host"].Value = 1;
			t.Check( SWLimits.Get("max_multisegmentlcd")==20, "default LCD quota" );
			var lcd = new GameObject(false,"Disabled LCD").AddComponent<SWMultiSegmentLcd>();
			var lcdBatch = new List<GameObject>{lcd.GameObject};
			rules["max_multisegmentlcd"].Value=0;
			t.Check( !limits.Allows(scene,null,lcdBatch), "LCD duplicate counts while disabled" );
			rules["max_multisegmentlcd"].Value=20;
			lcd.Design=SWGlass.Preset("Elevator").Save();
			t.Check( limits.Allows(scene,null,lcdBatch), "LCD duplicate with valid design" );
			rules["lcd_shapes"].Value=1;
			t.Check( !limits.Allows(scene,null,lcdBatch), "LCD duplicate revalidated against current host budget" );
			rules["lcd_shapes"].Value=8192;
			lcd.Design="malformed";
			t.Check( !limits.Allows(scene,null,lcdBatch), "LCD duplicate rejects bad layout" );
			lcd.GameObject.Destroy();
			rules["max_expressions"].Value = 0;
			t.Check( SWSpawn.Begin(scene,null,path,Transform.Zero)==null, "host zero blocks placement" );
			rules["max_expressions"].Value = 1;
			t.Check( SWSpawn.Begin(scene,null,path,Transform.Zero)!=null, "first placement allowed" );
			var chip = new GameObject().AddComponent<SW2Chip>();
			t.Check( SWSpawn.Begin(scene,null,path,Transform.Zero)==null, "second placement denied at capacity" );
			var batch = new List<GameObject>();
			batch.Add( chip.GameObject );
			t.Check( limits.Allows(scene,null,batch), "published object counted once" );
			var another = new GameObject(false,"Disabled device");
			another.AddComponent<SW2Chip>();
			batch.Add(another);
			t.Check( !limits.Allows(scene,null,batch), "whole dupe rejected, including disabled objects" );
			another.Destroy();
			rules["max_wheel"].Value = 0;
			t.Check( !limits.CanAddWheel(scene,null), "native wheel adapter admission" );
			rules["limit_host"].Value = 0;
			t.Check( SWSpawn.Begin(scene,null,path,Transform.Zero)!=null && limits.CanAddWheel(scene,null), "host exemption" );
			rules["egp_screen"].Value = 0;
			t.Check( SWSpawn.Begin(scene,null,"swire/outputs/graphics.prefab",Transform.Zero)==null, "disabled EGP screen" );
			var gate = new GameObject().AddComponent<SWGate>();
			batch.Clear();
			batch.Add(gate.GameObject);
			rules["gate_logic"].Value = 0;
			gate.Operation = SWBinaryOp.And;
			t.Check( !limits.Allows(scene,null,batch), "disallowed gate operation" );
			gate.Operation = SWBinaryOp.Add;
			t.Check( limits.Allows(scene,null,batch), "other gate family still allowed" );
			var highspeed = new GameObject().AddComponent<SWReadPort>();
			var server = new GameObject().AddComponent<SWServer>();
			var reports = new List<GameObject> { server.GameObject };
			rules["gate_highspeed"].Value = 0;
			t.Check( !limits.Allows( scene, null, new List<GameObject> { highspeed.GameObject } ) && limits.Allows( scene, null, reports ), "independent Highspeed ban" );
			rules["gate_server"].Value = 0;
			t.Check( !limits.Allows( scene, null, reports ), "Server gate ban" );
			rules["gate_server"].Value = 1;
			rules["gate_highspeed"].Value = 1;
			var screen = new GameObject().AddComponent<SWGraphics>();
			screen.Make(3,1);
			var frame = screen.Snapshot();
			screen.Clear();
			rules["egp_objects"].Value = 2;
			screen.Make(1,1);
			screen.Copy(3,1);
			screen.Restore(frame,true);
			t.Check( !screen.HasObject(3) && screen.HasObject(1) && screen.Make(3,1)==null, "EGP limits cover create, copy and saved frames" );

			t.Check( chip.Upload("float n; float hi; float soft; void OnTick(){n++; hi=hardQuota(); soft=softQuota();}"), "host quota reader" );
			scene.GameTick(0.02);
			var machine = chip.Machine;
			t.Check( machine.Fields[1].N==2048, "quota at upload" );
			rules["ops"].Value = 8192;
			rules["soft_percent"].Value = 50;
			scene.GameTick(0.02);
			t.Check( machine==chip.Machine && machine.Fields[0].N==2 && machine.Fields[1].N==8192 && machine.Fields[2].N==4096,
				"live quota updates preserve running state" );
			rules["find_max"].Value = 7;
			rules["file_chars"].Value = 110;
			rules["holos"].Value = 3;
			t.Check( chip.Upload("float n; void OnTick(){ n=findMax()+fileMaxSize()+holoMaxAmount(); }"), "host resource queries" );
			scene.GameTick(0.02);
			t.Check( chip.Problem=="" && chip.Machine.Fields[0].N==120, "resource queries follow the host" );
			rules["find_burst"].Value = 2;
			t.Check( chip.Upload("float n; void OnStart(){findInSphere(vec(0,0,0),100);n=findCanQuery();findInSphere(vec(0,0,0),100);n+=findCanQuery();} void OnTick(){findMax();}"), "find credits program" );
			scene.GameTick(0.02);
			t.Check( chip.Problem=="" && chip.Machine.Fields[0].N==1, "find burst limits scene searches" );
			rules["ext_Find"].Value = 0;
			scene.GameTick(0.02);
			t.Check( chip.Problem.Contains("disabled by host"), "extension blocked in running program" );
			rules["ext_Wire"].Value = 0;
			var ram = new GameObject().AddComponent<SWRam>();
			t.Check( chip.Upload("[Input] Wirelink Ram; void OnTick(){Ram[3]=45;}"), "indexed Wirelink program" );
			SWCable.Connect(ram,"Memory",chip,"Ram");
			scene.GameTick(0.02);
			t.Check( chip.Problem.Contains("disabled by host") && ram.Read(3)==0, "indexed writes cannot bypass extension policy" );
			rules["timers"].Value = 0;
			t.Check( chip.Upload("void OnStart(){timer(\"a\",10);}"), "timer quota program" );
			scene.GameTick(0.02);
			t.Check( chip.Problem.Contains("Timer limit") && chip.Machine.Timers.Count==0, "timer limit checked before addition" );
			chip.GameObject.Destroy();
			scene.GameTick(0.02);
			rules["limit_host"].Value = 1;
			t.Check( SWSpawn.Begin(scene,null,path,Transform.Zero)!=null, "removal frees device slot" );
			var budget = new SW2Budget();
			rules["scene_us"].Value = 1000;
			budget.Record(null,0.99);
			t.Check( budget.Available(null), "admit under CPU limit" );
			budget.Record(null,0.01);
			t.Check( !budget.Available(null), "defer at CPU limit" );
		}
	}
	finally
	{
		scene.Destroy();
		limits.Rules = defaults;
	}
}
