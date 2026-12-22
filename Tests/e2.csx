// Runtime, editor, and tool tests use real addon classes in detached scenes.
// Transient editor sessions never read or write a player's private documents.
void CheckExpression2( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var chip = new GameObject().AddComponent<SW2Chip>();
			var l = new GameObject().AddComponent<SWValue>();
			var s = new GameObject().AddComponent<SWScreen>();
			l.Value = 11;
			for ( int i=0; i<2; i++ ) scene.GameTick(0.02);
			SWCable.Connect(l,"Out",chip,"A");
			SWCable.Connect(chip,"Out",s,"A");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(s.First,11,"E2 default circuit");
			string source = "[Input] float A; [Input] Wirelink Ram; [Output] float Out; [Output] Vector3 Pos; [Output] string Label; void OnTick() { Out = A*3; Pos = entity().pos(); Label = \"Hi\"; Ram[2] = Out; }";
			t.Check(chip.Upload(source),"E2 schema change");
			var ram = new GameObject().AddComponent<SWRam>();
			SWCable.Connect(ram,"Memory",chip,"Ram");
			var screen = new GameObject().AddComponent<SWTextScreen>();
			SWCable.Connect(chip,"Label",screen,"Source");
			var gate = new GameObject().AddComponent<SWVectorGate>();
			SWCable.Connect(chip,"Pos",gate,"A");
			chip.WorldPosition = new Vector3(2,7,9);
			for ( int i=0; i<5; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem == "", "E2 healthy " + chip.Problem);
			t.Near(s.First,33,"E2 retained cables");
			t.Near(ram.Read(2),33,"E2 indexed memory write");
			t.Check(screen.Source.IsValid() && screen.Source.Text=="Hi","E2 text output");
			t.Check(gate.A.IsValid() && gate.A.Sample == chip.WorldPosition,"E2 vector output");
			var previous = chip.Machine;
			int revision = chip.Revision;
			foreach ( var invalid in new string[] {
				"", "void OnTick(){Game.ActiveScene.Destroy();}", "void OnTick(){ System.IO.File.Delete(\"file\"); }",
				"void OnTick(){ Math.Entity(); }", "void OnTick(){ var bad = print(1); }",
				"[Input] float A; void OnTick(){ A = 7; }", "[Input] Entity X; [Output] float X; void OnTick(){}",
				"void OnTimer(float bad){}", "void OnTick(){ if(1) float x=5; else print(x); }",
				"[Output] float Fault; void OnTick(){}", "void OnTick(){ break; }", "void OnTick(){ /*" } )
			{
				t.Check(!chip.Upload(invalid),"E2 rejects invalid program "+invalid);
				t.Check(chip.Revision==revision && chip.Machine==previous && chip.SourceCode==source,"E2 invalid upload is atomic");
			}
			chip.Control("Pause");
			l.Value = 7;
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(s.First,33,"E2 pause retains output");
			chip.Control("Restart");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(s.First,21,"E2 restart preserves wire levels");
			t.Near(ram.Read(2),21,"E2 restart retains memory link");
			t.Check(chip.Upload("[Output] float Out; void OnTick(){while(true){}}"),"E2 bounded loop compiles");
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Check(chip.Problem.Contains("Instruction limit"),"E2 infinite loop quota");
			t.Near(s.First,0,"E2 fault clears output");
			t.Check(SWCable.At(chip,"A")==null && SWCable.At(screen,"Source")==null && SWCable.At(gate,"A")==null,"E2 invalidated pins disconnected");
			t.Check(chip.Upload("[Output] float Out; int F(int n){return F(n+1);} void OnTick(){Out=F(0);}"),"E2 recursive program");
			scene.GameTick(0.02);
			t.Check(chip.Problem.Contains("Call depth"),"E2 recursion quota");
			t.Check(chip.Upload("[Output] float Out; int fib(int n){ if(n<2) return n; return fib(n-1)+fib(n-2); } void OnStart(){ Out=fib(6); for(int i=0;i<6;i++){ if(i==2)continue; if(i==4)break; Out+=i; } if(false && fib(50)>0) Out=0; }"),"E2 nested calls");
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Near(s.First,12,"E2 return, loop and short circuit");
			t.Check(chip.Upload("[Output] float Out; void OnStart(){ Timer(\"step\",30,3); } void OnTimer(string name){ if(name==\"step\") Out++; }"),"E2 timer");
			for ( int i=0; i<18; i++ ) scene.GameTick(0.02);
			t.Near(s.First,3,"E2 finite timer");
			t.Check(chip.Upload("[Output] float Out; void OnStart(){ Array a=array(1,2); a.insert(1,3); a.unshift(4); Table b=table(); b.setString(\"g\",\"ok\"); if(b.getString(\"g\")==\"ok\") Out=a.sum()+vec(1,2,2).Length; }"),"E2 mixed values");
			for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
			t.Near(s.First,13,"E2 vector, table and array");
			t.Check(chip.Upload("[Output] float Out; void OnSignal(string key,float amount){ if(key==\"test\") Out=amount+gGetNumber(\"G\",\"N\"); }"),"E2 signal receiver");
			var sender = new GameObject().AddComponent<SW2Chip>();
			t.Check(sender.Upload("void OnStart(){gSetNumber(\"G\",\"N\",2); SignalSend(\"test\",3);}"),"E2 signal sender");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(s.First,5,"E2 signal and group delivery");
			var display = GameObject.Clone("swire/outputs/graphics.prefab").GetComponent<SWGraphics>();
			t.Check(chip.Upload("[Input] Graphics D; [Output] float Out; void OnTick(){ D.egpText(1,\"Hi\",vec2(125,75)); D.egpBox(2,vec2(40,40),vec2(10,20)); D.egpAngle(2,60); D.egpColor(2,12,100,230,215); D.egpRoundedBox(3,vec2(72,20),vec2(18,30)); D.egpRadius(3,10); D.egpOrderAbove(1,2); Out = D.egpAlpha(2)+D.egpNumObjects(); }"),"E2 graphics");
			SWCable.Connect(display,"EGP",chip,"D");
			for ( int i=0; i<18; i++ ) scene.GameTick(.02);
			t.Near(s.First,218,"E2 graphic properties");
			t.Check(display.Frame.Length>4 && display.Option(1,"egpOrder")==2,"E2 extended frame and drawing order");
			t.Check(chip.Upload("[Output] Entity H; void OnStart(){ H=holoCreate(1); HoloLocalAng(1,ang(0,40,0)); }"),"E2 hologram");
			scene.GameTick(0.02);
			var holo = chip.Machine.Fields[0].Object;
			t.Check(holo.IsValid(),"E2 created hologram");
			chip.Upload(SW2Chip.Example);
			scene.GameTick(0.02);
			t.Check(!holo.IsValid(),"E2 cleanup on replacement");
			CheckExpression2HoloRemoval(t,scene);
			var listener = new GameObject().AddComponent<SWTestSpawnListener>();
			listener.Deny = true;
			string spawn = "[Output] Entity P; void OnStart(){ P=propSpawn(\"cube\",vec(0),ang(0,0,0),1); }";
			chip.CreateDelay = 0f;
			t.Check( chip.Upload(spawn), "E2 spawn program" );
			scene.GameTick(0.02);
			t.Check( listener.Before == 1 && listener.After == 0 && !chip.Machine.Fields[0].Object.IsValid(), "E2 observes spawn cancellation" );
			listener.Deny = false;
			chip.CreateDelay = 0f;
			chip.Upload(spawn);
			scene.GameTick(0.02);
			var spawned = chip.Machine.Fields[0].Object;
			t.Check( listener.After == 1 && listener.Created == spawned && spawned.IsValid() && spawned.GetComponent<Prop>().IsValid() &&
				spawned.GetComponent<ModelRenderer>().IsValid() && !spawned.GetComponent<Rigidbody>().MotionEnabled, "E2 creates a frozen Sandbox prop" );
			listener.Enabled = false;
			t.Check(chip.Upload("[Output] float Out; void OnStart(){ Out=sqrt(comp(-4,0)).imag()+matrix().setRow(1,1,2,3).row(1).z+lerp(vec(0),vec(4),0.25).x; }"),"E2 algebra program");
			scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,6,"E2 complex root, matrix setter and vector interpolation");
			t.Check(chip.Upload("[Output] float Out; void OnStart(){ Out=dateUTC(0).getNumber(\"year\")+toNumber(toString(255,16),16)+convertUnit(\"m\",\"cm\",2); }"),"E2 conversions");
			scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,2425,"E2 UTC, base conversion and distance units");
			// Pass collections through live pins and mutate the receiving copy.
			t.Check(chip.Upload("[Output] Array A; [Output] Table T; void OnStart(){ A=array(1,2); T.setNumber(\"n\",6); }"),"E2 typed outputs");
			t.Check(sender.Upload("[Input] Array Data; [Input] Table T; [Output] float Out; void OnTick(){ Out=Data.sum()+T.getNumber(\"n\"); Data.add(5); }"),"E2 typed inputs");
			SWCable.Connect(chip,"A",sender,"Data");
			SWCable.Connect(chip,"T",sender,"T");
			for ( int i=0; i<6; i++ ) scene.GameTick(0.02);
			t.Near(sender.Machine.Fields[2].N,9,"E2 collection delivery");
			t.Check(chip.Machine.Fields[0].Items.Keys.Count==2,"E2 collection isolation");
			t.Check(chip.Upload("[Output] float Out; void OnStart(){dsJoinGroup(\"team\");} void OnDataSignal(string name){ Out+=dsGetVector().Length; } void OnRemote(Entity sender){Out+=dsGetTable().getNumber(\"n\");}"),"E2 data receiver");
			scene.GameTick(0.02);
			t.Check(sender.Upload("void OnStart(){dsSend(\"gps\",\"team\",vec(3,4,0));Table t=table(); t.setNumber(\"n\",2);broadcastRemoteEvent(t);}"),"E2 data sender");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,7,"E2 named group and remote table event");
			t.Check(chip.Upload("void OnStart(){fileWrite(\"state\",jsonEncode(array(4,5)));}"),"E2 save state");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Check(chip.Upload("[Output] float Out; void OnStart(){fileLoad(\"state\");} void OnFile(string path,float result){ Wirelink mem=wirelink(); mem[3]=jsonDecodeArray(fileRead()).sum(); Out=mem[3]; }"),"E2 restore state");
			for ( int i=0; i<4; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,9,"E2 storage across programs, JSON and chip memory");
			var touch = new GameObject();
			touch.WorldPosition = new Vector3(800,0,0);
			touch.AddComponent<BoxCollider>().Scale = new Vector3(14,20,3);
			touch.AddComponent<Rigidbody>().MotionEnabled = false;
			var sensor = touch.AddComponent<SW2Chip>();
			t.Check(sensor.Upload("[Output] float Hits; void OnTouch(Entity other){ Hits++; }"),"E2 touch program");
			var other = new GameObject();
			other.AddComponent<BoxCollider>().Scale = Vector3.One*3f;
			other.WorldPosition = new Vector3(800,0,3.05f);
			for ( int i=0; i<6; i++ ) scene.GameTick(0.02);
			t.Near(sensor.Machine.Fields[0].N,1,"E2 touch edge");
			var npcObject = GameObject.Clone("entities/sents/npc/scientist.prefab");
			var npc = npcObject.GetComponent<BaseNpc>();
			t.Check(chip.Upload("[Input] Entity Actor; [Output] float Out; void OnStart(){ Out=Actor.npcGoWalk(vec(200,150,0)) + Actor.npcFace(vec(30,40,50)); }"),"E2 NPC commands");
			chip.Machine.InputValue(0,SW2Value.Entity(npcObject));
			chip.Machine.Begin(0.02f);
			chip.Machine.End();
			t.Near(chip.Machine.Fields[1].N,2,"E2 NPC movement and look target");
			t.Check(npc.Movement.MoveTarget==new Vector3(200,150,0),"E2 scientist destination");
			chip.Upload(SW2Chip.Example);
			t.Check(npc.Movement.MoveTarget==null,"E2 releases NPC movement");
			CheckExpression2Editor(t,scene,chip);
			CheckExpression2Documents(t,chip);
		}
	}
	finally { scene.Destroy(); }
	CheckExpression2Tool(t);
	CheckExpression2API(t);
	CheckE2Connections(t);
}

void CheckExpression2HoloRemoval( SWChecks t, Scene scene )
{
	// Wiremod 7d8a345, core/hologram.lua: destruct clears this chip's holos.
	var chip = new GameObject().AddComponent<SW2Chip>();
	var peer = new GameObject().AddComponent<SW2Chip>();
	Ownable.Set( chip.GameObject, Connection.Local );
	Ownable.Set( peer.GameObject, Connection.Local );
	t.Check( chip.Upload( "Entity A; Entity B; void OnStart(){ A=holoCreate(1); holoPos(1,vec(20,0,50)); } " +
		"void OnTick(){ if(holoCanCreate() && holoAmount()==1) B=holoCreate(32); }" ), "E2 multi-hologram program" );
	t.Check( peer.Upload( "Entity H; void OnStart(){ H=holoCreate(1); }" ), "E2 peer hologram program" );
	for ( int i=0; i<10; i++ ) scene.GameTick(0.02);
	var moved = ExampleField(chip,"A").Object;
	var last = ExampleField(chip,"B").Object;
	var other = ExampleField(peer,"H").Object;
	t.Check( moved.IsValid() && moved.WorldPosition == new Vector3(20,0,50) && last.IsValid() && other.IsValid(),
		"E2 owned holograms before removal" );
	chip.GameObject.Destroy();
	for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
	t.Check( !moved.IsValid() && !last.IsValid(), "E2 removal clears all its holograms" );
	t.Check( other.IsValid(), "E2 removal preserves another chip's hologram for the same player" );
	if ( other.IsValid() ) Ownable.Set( other, null );
	peer.GameObject.Destroy();
	for ( int i=0; i<3; i++ ) scene.GameTick(0.02);
	t.Check( other.IsValid(), "E2 removal preserves a hologram whose ownership changed" );
	if ( other.IsValid() ) other.Destroy();
}

void CheckExpression2Help( SWChecks t )
{
	var api = SW2Api.Library();
	var reference = new SW2Reference();
	reference.Build(api);
	// Exercise the exact spelling shown in help, including static qualifiers.
	string fields = "int[] argi=new int[1]; float[] argf=new float[1]; ";
	foreach ( var tag in "n v 2 4 s a q c h e w m r t o".Split(' ') )
		fields += SW2Api.TypeName(tag)+" arg"+tag+"; ";
	var covered = new HashSet<string>();
	foreach ( var topic in reference.Topics )
	{
		for ( int i=0; i<topic.Calls.Count; i++ )
		{
			var sig = topic.Calls[i];
			string key = sig.Name.ToLower()+":"+sig.Args;
			string call = sig.DisplayName+"(";
			for ( int j=0; j<sig.Args.Length; j++ )
				call += (j==0 ? "" : ",")+"arg"+sig.Args.Substring(j,1);
			var sample = new SW2Compiler();
			t.Check(sample.Compile(fields+"void OnTick(){ "+call+"); }") && sample.Code.Any(x=>x.Native==sig),
				"E2 help call resolves "+key+" "+sample.Error);
			t.Check(covered.Add(key) && api.Entries[key]==sig && topic.Notes[i].Length>10 &&
				topic.Search.Contains(sig.Label().ToLower()),"E2 signature and description "+key);
		}
	}
	t.Check(covered.Count==api.Entries.Count,"E2 full reference coverage");
	t.Check(reference.Groups["Events"].Count==24 && api.Events.Count==24,"E2 event inventory");
	foreach ( var handler in api.Events.Values )
	{
		var compiler = new SW2Compiler();
		t.Check(handler.Description.Length>10 && compiler.Compile(handler.Declaration+" {}") &&
			compiler.Methods[handler.Name].Args==handler.Args,"E2 event declaration "+handler.Name);
		t.Check(new SW2Compiler().Compile("void "+handler.Name+"() {}"),"E2 event shorthand "+handler.Name);
	}
	t.Check(!new SW2Compiler().Compile("void OnFake() {}") &&
		!new SW2Compiler().Compile("void OnTick(float a) {}") &&
		!new SW2Compiler().Compile("void OnTick(){OnTick();}"),"E2 callbacks are typed declarations only");

	CheckIntelliSense(t,reference);
	foreach ( var sample in new string[] {
		"void OnTick(){ // pri", "void OnTick(){ /* pri", "void OnTick(){print(\"pri",
		"void OnTick(){ float x=1.5", "void OnTick(){ float x=1.", "void OnTick(){ Vector3 v; v.writeCe", "void OnTick(){ OnSta"
	} )
	{
		var completion = new SW2Completion();
		completion.Collect(reference,sample,sample.Length,false);
		t.Check(completion.Choices.Count==0,"E2 suppress invalid suggestions "+sample);
	}
	var first = new SW2Completion();
	string start = "void OnTick(){ Vector3 v; v.l";
	first.Collect(reference,start,start.Length,false);
	var next = new SW2Completion();
	next.Collect(reference,start+"en",start.Length+2,false,first);
	t.Check(next.Choices.Count==2 && next.Choices[0].Detail=="length() → float",
		"E2 continued typing retains receiver context and hides implicit argument");
	t.Check(reference.Groups["Math"].Any(x=>x.Search.Contains("mathf.sin") && x.Name=="Math.Sin") &&
		new SW2Compiler().Compile("void OnTick(){print(Math.Sin(1)+MathF.Sin(1));}"),"E2 static qualifier spelling and aliases");

	foreach ( var pair in new string[] {
		"void OnTick(){ pri|print(", "void OnTick(){MathF.Si|Sin(",
		"void OnTick(){ var v=vec(1); v.len|length()", "void OnTick(){ owner().aimP|aimPos()",
		"void OnInput(string port){ print(po|port", "void OnTick(){ var speed=1; print(spe|speed",
		"[Input] Wirelink Screen; void OnTick(){ Screen.writeP|writePixels(",
		"float Twice(float x){return x*2;} void OnTick(){ Twi|Twice(",
		"void OnTick(){ int[] data=new int[4]; data.ran|randomize(",
		"void OnTick(){ var hit=Ranger(3); hit.|hitNormal()"
	} )
	{
		var parts = pair.Split('|');
		var completion = new SW2Completion();
		completion.Collect(reference,parts[0],parts[0].Length,false);
		t.Check(completion.Choices.Count(x=>x.Insert==parts[1])==1,"E2 automatic completion "+pair);
	}
}

void CheckExpression2Browser( SWChecks t, SW2Editor ui, Sandbox.UI.Panel panel )
{
	var query = panel.Descendants.OfType<SW2Entry>().First(x=>x.HasClass("api-search"));
	var library = panel.Descendants.First(x=>x.HasClass("left"));
	var starter = library.Descendants.OfType<SW2Action>().First(x=>x.HasClass("category") && x.Text.Contains("Start here"));
	var links = library.Descendants.OfType<SW2Action>().First(x=>x.HasClass("category") && x.Text.Contains("Wirelink tools"));
	t.Check(starter.HasClass("open") && !links.HasClass("open"),"E2 opens only starter projects by default");
	starter.Activate();
	links.Activate();
	t.Check(library.Descendants.OfType<SW2Action>().Any(x=>x.Text=="Reaction Lights") &&
		!library.Descendants.OfType<SW2Action>().Any(x=>x.Text=="Adder"),"E2 independent library groups");
	var events = panel.Descendants.OfType<SW2Action>().First(x=>x.HasClass("category") && x.Text.Contains("Events"));
	events.Activate();
	var tick = panel.Descendants.OfType<SW2Action>().First(x=>x.HasClass("leaf") && x.Text.Contains("OnTick"));
	tick.Activate();
	t.Check(panel.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.HasClass("explain") && x.Text.Contains("fixed step")) &&
		ui.Code.Text==SW2Chip.Example,"E2 open event help without changing the draft");
	events.Activate();
	t.Check(!events.HasClass("open"),"E2 collapse event group");
	query.Text = "packed RGB frame";
	ui.Tick(0.01f);
	var pixels = panel.Descendants.OfType<SW2Action>().First(x=>x.HasClass("signature") && x.Text.Contains("writePixels"));
	var filter = panel.Descendants.OfType<SW2Entry>().First(x=>x.HasClass("example-search"));
	pixels.Parent.Children.OfType<SW2Action>().First(x=>x.HasClass("related")).Activate();
	var matches = panel.Descendants.OfType<SW2Action>().Where(x=>x.HasClass("sample")).Select(x=>x.Text).ToList();
	t.Check(matches.Contains("RGB noise") && matches.Contains("Pixel garden") && matches.Count==2,"E2 exact WritePixels projects");
	ui.NewTab("Help","[Input] Wirelink Screen; void OnTick(){ Screen.");
	ui.Code.CaretPosition = ui.Code.Text.Length;
	pixels.Activate();
	t.Check(ui.Code.Text.EndsWith("Screen.writePixels("),"E2 search descriptions and insert a member");
	var draft = ui.Active;
	filter.Text = "sound emitter";
	ui.Tick(0.01f);
	panel.Descendants.OfType<SW2Action>().First(x=>x.HasClass("sample") && x.Text=="Cartridge jukebox").Activate();
	t.Check(ui.Active.Name=="Cartridge jukebox" && draft.Dirty && draft.Code.EndsWith("Screen.writePixels("),"E2 search opens a separate draft");
	ui.Drop(ui.Active);
	t.Check(ui.Active==draft && ui.Code.Text==draft.Code,"E2 return to unsaved work");
	library.Descendants.OfType<SW2Action>().First(x=>x.HasClass("example-clear")).Activate();
	t.Check(filter.Text=="" && library.Descendants.OfType<SW2Action>().Any(x=>x.Text=="Reaction Lights") &&
		!library.Descendants.OfType<SW2Action>().Any(x=>x.Text=="Pocket Sequencer"),"E2 search restores expansion");
	library.Descendants.OfType<SW2Action>().First(x=>x.HasClass("example-collapse")).Activate();
	t.Check(!library.Descendants.Any(x=>x.HasClass("sample")),"E2 collapse all examples");
	foreach ( var category in library.Descendants.OfType<SW2Action>().Where(x=>x.HasClass("category")).ToList() )
		category.Activate();
	t.Check(library.Descendants.OfType<SW2Action>().Where(x=>x.HasClass("sample")).Select(x=>x.Text).SequenceEqual(ui.Samples.Select(x=>x.Name)),
		"E2 each category opens its own projects in guide order");
	filter.Text = "Thruster";
	ui.Tick(0.01f);
	t.Check(library.Descendants.OfType<SW2Action>().Any(x=>x.Text=="Port Inspector"),"E2 search by ordinary device name");
	filter.Text = "";
	ui.Code.Text = "";
	ui.Tick(0.3f);
	query.Text = "oninput";
	ui.Tick(0.01f);
	panel.Descendants.OfType<SW2Action>().First(x=>x.HasClass("signature") && x.Text.StartsWith("void OnInput")).Activate();
	t.Check(ui.Code.Text.StartsWith("void OnInput(string name)") && ui.Validate(),"E2 insert named callback");
	query.Text = "";
	ui.Tick(0.01f);
	ui.Code.Text = "void onsta";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Complete();
	ui.Shortcut(ui.Code,"enter",false);
	t.Check(ui.Code.Text.StartsWith("void OnStart()") && ui.Code.CaretPosition==ui.Code.Text.Length-2 && ui.Validate(),
		"E2 handler completion fixes case and places caret in body");
	ui.Code.Text = "void OnTick(){ prinXYZ(1); }";
	ui.Code.CaretPosition = ui.Code.Text.IndexOf("XYZ");
	ui.Complete();
	ui.Shortcut(ui.Code,"tab",false);
	t.Check(ui.Code.Text=="void OnTick(){ print(1); }","E2 replace whole identifier and keep parentheses");
	ui.Code.Text = "void OnTick(){ Vector3 value; value.len";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Complete();
	ui.Shortcut(ui.Code,"down",false);
	ui.Shortcut(ui.Code,"enter",false);
	t.Check(ui.Code.Text.EndsWith("value.length2()"),"E2 keyboard selection and implicit receiver");
	ui.Code.Text = "void OnTick(){ pri";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Complete();
	ui.Escape();
	t.Check(ui.Visible && ui.Code.Text.EndsWith("pri"),"E2 Escape cancels completion first");
	ui.Complete();
	ui.NewTab("No popup","void OnTick(){}");
	ui.Shortcut(ui.Code,"tab",false);
	t.Check(ui.Code.Text.StartsWith("    "),"E2 tab change cancels completion and restores indentation");
	// Discard each dirty test tab using the confirmation workflow.
	for ( int i=0; i<2; i++ )
	{
		ui.Drop(ui.Active);
		ui.Drop(ui.Active);
	}
}

void CheckExpression2Editor( SWChecks t, Scene scene, SW2Chip chip )
{
	var ui = new SW2Editor();
	ui.Transient = true;
	ui.Open(null);
	t.Check(ui.Visible && ui.Code.Multiline && ui.Code.AcceptsFocus,"E2 editable panel");
	var window = scene.GetAllComponents<ScreenPanel>().FirstOrDefault(x=>x.GameObject.Name=="Expression 2 editor");
	t.Check(SWHasStyle(window,"swire/e2/editor"),"E2 editor stylesheet loaded");
	t.Check(window.ZIndex>100,"E2 above Sandbox HUD layer");
	var panel = window.GetPanel();
	CheckExpression2Help(t);
	CheckExpression2Browser(t,ui,panel);
	ui.Shortcut(ui.Code,"f",true);
	var search = panel.Descendants.First(x=>x.HasClass("search"));
	t.Check(!search.HasClass("hidden"),"E2 opens search");
	ui.Shortcut(ui.Code,"escape",false);
	t.Check(ui.Visible && search.HasClass("hidden"),"E2 Escape dismisses search first");
	panel.Descendants.OfType<SW2Action>().First(x=>x.Text=="A+").Activate();
	panel.Descendants.OfType<SW2Action>().First(x=>x.Text=="Theme").Activate();
	t.Check(ui.Font==19 && ui.Light,"E2 font size and theme actions");
	var events = new HashSet<string>();
	foreach ( var sample in ui.Samples )
	{
		var name = sample.Name;
		ui.NewTab(name,ui.Template(name));
		t.Check(ui.Active.Name==name,"E2 opened "+name);
		ui.Tick(0.3f);
		t.Check(ui.Program.Error=="" && ui.Program.Bind(),"E2 example "+name+" "+ui.Program.Error);
		foreach ( var method in ui.Program.Methods.Keys ) events.Add(method);
		ui.Drop(ui.Active);
	}
	foreach ( var handler in SW2Api.Library().Events.Values )
		t.Check(events.Contains(handler.Name) && ui.Samples.Any(x=>x.Matches(handler.Name.ToLower()+"(")),"E2 example for "+handler.Name);
	ui.Code.Text = "void OnTick(){ prin";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Tick(0.4f);
	t.Check(ui.Program.Error!="","E2 editor diagnostics");
	ui.Shortcut(ui.Code,"space",true);
	ui.Shortcut(ui.Code,"tab",false);
	t.Check(ui.Code.Text=="void OnTick(){ print(","E2 completion");
	ui.Insert("5); }");
	t.Check(ui.Validate() && ui.Active.Dirty,"E2 editing and revalidation");
	t.Check(ui.Save("Vehicles/Test","Save",false),"E2 local library");
	t.Check(ui.Save("Vehicles/Copy","Rename",false) && !ui.Files.ContainsKey("Vehicles/Test"),"E2 library rename");
	t.Check(!ui.Save("../unsafe","Save",false),"E2 library key validation");
	t.Check(!ui.Save("Vehicles/Copy","Delete",false) && ui.Save("Vehicles/Copy","Delete",true),"E2 deletion confirmation");
	ui.Edit(chip,chip.SourceCode,chip.Revision);
	ui.Code.Text = "unfinished";
	ui.Edit(chip,chip.SourceCode,chip.Revision);
	t.Check(ui.Active.Code=="unfinished","E2 reopen retains unsaved edits");
	var entry = ui.Code;
	panel.Descendants.OfType<SW2Action>().First(x=>x.Text=="Close   Esc").Activate();
	t.Check(!ui.Visible && !entry.IsValid(),"E2 Close removes the code field immediately");
}

void CheckExpression2Tool( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var obj = new GameObject();
			var gun = obj.AddComponent<Toolgun>();
			gun.CreateToolComponents();
			var avatar = GameObject.Clone("prefabs/engine/player.prefab");
			var player = avatar.GetComponent<Player>();
			player.Controller.EyeAngles = new Angles(0f,0f,0f);
			new GameObject().AddComponent<CameraComponent>();
			scene.GameTick(0.02);
			obj.Parent = avatar;
			avatar.NetworkSpawn(true,Connection.Local);
			var aim = player.EyeTransform;
			gun.SetToolMode("SWPlaceExpression2");
			var tool = gun.GetMode<SWPlaceExpression2>();
			tool.Editor = new SW2Editor();
			var ui = tool.Editor;
			ui.Transient = true;
			var screen = GameObject.Clone("swire/outputs/screen.prefab").GetComponent<SWScreen>();
			screen.WorldRotation = Rotation.LookAt( aim.Up, -aim.Forward );
			screen.WorldPosition = aim.Position+aim.Forward*100f;
			SWPress(tool,"attack2");
			t.Check(ui.Visible && tool.AbsorbMouseInput,"E2 secondary opens editor");
			ui.Code.Text = "[Output] float Out; void OnTick(){ Out=55; }";
			// A detached editor owns no keyboard focus. Only a routed event belongs to it.
			bool previousEscape = Input.EscapePressed;
			try
			{
				Input.EscapePressed = true;
				ui.Tick(0.02f);
				t.Check(ui.Visible && Input.EscapePressed, "unfocused E2 leaves Escape for the foreground UI");
				var entry = ui.Code;
				ui.Shortcut(entry,"escape",false);
				t.Check(!ui.Visible && !tool.AbsorbMouseInput && !Input.EscapePressed,
					"E2 consumes an Escape routed to its own entry");
				// Check before the next scene tick. Destroying only the window
				// left the field alive to receive a queued Escape after close.
				t.Check(!entry.IsValid(),"E2 Escape removes its keyboard target immediately");
			}
			finally { Input.EscapePressed = previousEscape; }
			for ( int i=0; i<16; i++ ) scene.GameTick(0.02);
			SWPress(tool,"attack1");
			var chip = scene.GetAllComponents<SW2Chip>().FirstOrDefault();
			t.Check(chip.IsValid(),"E2 placement through tool");
			if ( !chip.IsValid() ) return;
			for ( int i=0; i<28; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,55,"E2 placed source");
			var machine = chip.Machine;
			tool.ChangeModel(chip,51);
			t.Check(chip.BodyId == 51 && chip.Revision == 1 && chip.Machine == machine,"E2 case swap preserves running program");
			t.Check(SWDebugger.Ports(chip,true,true).Contains("Out = 55"),"debugger reads E2 output");
			chip.WorldPosition = player.EyeTransform.Position+player.EyeTransform.Forward*40;
			SWPress(tool,"attack2");
			t.Check(ui.Visible && ui.Active.Target == chip && ui.Active.Revision==1,"E2 owner edit request");
			ui.Tick(0.1f);
			ui.Code.Text = "[Output] float Out; void OnTick(){ Out=66; }";
			var panel = scene.GetAllComponents<ScreenPanel>().First(x=>x.GameObject.Name=="Expression 2 editor").GetPanel();
			panel.Descendants.OfType<SW2Action>().First(x=>x.Text=="Upload").Activate();
			t.Check(chip.Revision==2 && ui.Active.Revision==2,"E2 acknowledges upload");
			for ( int i=0; i<28; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,66,"E2 uploaded source runs");
			tool.Request(chip,"Upload",1,SW2Chip.Example,0);
			t.Check(chip.Revision==2 && chip.SourceCode==ui.Active.Code,"E2 stale upload rejected");
			ui.Send("Pause");
			t.Check(chip.Paused,"E2 host pause");
			// Left-click the same chip using a different, unlinked draft.
			var linked = ui.Active;
			string replacement = "[Output] float Out; void OnTick(){ Out=99; }";
			ui.NewTab("Replacement",replacement);
			ui.Close();
			for ( int i=0; i<25; i++ ) scene.GameTick(0.02);
			chip.WorldPosition = player.EyeTransform.Position+player.EyeTransform.Forward*40;
			SWPress(tool,"attack1");
			t.Check(chip.Revision==3 && chip.SourceCode==replacement && linked.Revision==2,
				"E2 unrelated upload leaves linked tab at its original revision");
			for ( int i=0; i<25; i++ ) scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,99,"E2 replacement runs");
			chip.WorldPosition = player.EyeTransform.Position+player.EyeTransform.Forward*40;
			SWPress(tool,"attack2");
			t.Check(ui.Active==linked && ui.Code.Text==replacement && linked.Revision==3 && !linked.PendingUpload,
				"E2 reopen refreshes clean chip from host");
			gun.SetToolMode("SWPlaceGate");
			t.Check(!ui.Visible && !tool.AbsorbMouseInput,"E2 switch closes editor");
			t.Check(chip.Upload("[Output] float Out; void OnPlayerDamage(Entity who,float dmg){Out+=dmg;} void OnDeath(Entity who){Out+=deathClk();} void OnSpawn(Entity who){Out+=spawnClk();} void OnLand(Entity who,float height){Out+=height;} void OnPlayerConnect(Entity who){}"),"E2 player event handlers");
			var listener = chip.GetComponent<SW2Players>();
			var damage = new PlayerDamageParams();
			damage.DamageTaken = 20;
			listener.OnPlayerDamage(player,damage);
			listener.OnPlayerDied(player,new PlayerDiedParams());
			listener.OnPlayerSpawned(player);
			listener.OnPlayerLanded(player,7,Vector3.Zero);
			t.Near(chip.Machine.Fields[0].N,0,"E2 player callbacks wait for host step");
			scene.GameTick(0.02);
			t.Near(chip.Machine.Fields[0].N,29,"E2 dispatches player events");
			t.Check(chip.Upload(ui.Template("Landing records")),"records upload");
			ExampleSteps(t,scene,chip,8,"first load");
			t.Check(ExampleField(chip,"Status").S=="No record yet","missing file");
			listener.OnPlayerJumped(player);
			ExampleSteps(t,scene,chip,16,"flight");
			listener.OnPlayerLanded(player,7,Vector3.Zero);
			ExampleSteps(t,scene,chip,20,"save landing");
			float record = ExampleField(chip,"AirMs").N;
			t.Check(record>0 && ExampleField(chip,"Status").S=="Saved","saved JSON record");
			chip.Receive("Restart",1,true,null);
			ExampleSteps(t,scene,chip,10,"reload landing");
			t.Check(ExampleField(chip,"BestMs").N==record && ExampleField(chip,"Status").S=="Loaded","reload JSON after restart");
			chip.Machine.Fire("OnUse");
			ExampleSteps(t,scene,chip,20,"list records");
			t.Check(ExampleField(chip,"Status").S=="jumps/best","list saved record");

			chip.Upload(SW2Chip.Example);
			scene.GameTick(0.02);
			t.Check(!listener.IsValid(),"E2 releases event listener");

			// Death holsters the toolgun before removing the player. There is
			// no Escape event and no more editor ticks to sync the last edit.
			gun.SetToolMode("SWPlaceExpression2");
			ui.Open(tool);
			ui.Shortcut(ui.Code,"f",true);
			var fields = ui.Code.Ancestors.First(x=>x.HasClass("sw2")).Descendants.OfType<SW2Entry>().ToArray();
			ui.Code.Text = "// unsaved at death";
			obj.Enabled = false;
			t.Check(!ui.Visible && !tool.AbsorbMouseInput && fields.All(x=>!x.IsValid()),
				"E2 holster immediately removes every keyboard target");
			t.Check(ui.Active.Code=="// unsaved at death" && ui.Active.Dirty,"E2 holster captures the last edit");
		}
	}
	finally { scene.Destroy(); }
}
// Check the public registry against runtime dispatch. Each entry is run in
// isolation with neutral arguments. This verifies types, not behavioral parity.
void CheckExpression2API( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			var chip = new GameObject().AddComponent<SW2Chip>();
			chip.Upload("void OnTick(){}");
			var vm = chip.Machine;
			var code = vm.Program.Code;
			// Bind each signature separately. Direct compilation uses argument
			// and result types as well as the arity and the native operation.
			var lib = SW2Api.Library();
			var run = new SW2Op();
			run.Op = "api";
			var end = new SW2Op();
			end.Op = "ret";
			foreach ( var sig in lib.Entries.Values )
			{
				code.Clear();
				for ( int i=0; i<sig.Args.Length; i++ )
				{
					var kind = sig.Args.Substring(i,1);
					var arg = new SW2Op();
					arg.Op = "push";
					arg.Literal = SW2Value.Zero(kind);
					if ( kind=="e" ) arg.Literal.Object = chip.GameObject;
					if ( kind=="w" ) arg.Literal.Link = chip;
					if ( kind=="q" || (kind=="n" && sig.Group=="Core") ) arg.Literal.N = 1;
					code.Add(arg);
				}
				run.Native = sig;
				run.Index = sig.Args.Length;
				code.Add(run);
				if ( sig.Result!="-" )
				{
					var pop=new SW2Op();
					pop.Op="pop";
					code.Add(pop);
				}
				code.Add(end);
				vm.Program.Executable = null;
				vm.Program.Methods["OnTick"].End = code.Count;
				if ( !vm.Program.Bind() )
				{
					t.Check(false,"E2 bind test call "+sig.Name+" "+vm.Program.Error);
					return;
				}
				vm.Error = "";
				vm.Restart = false;
				vm.Ticking = true;
				vm.Begin(0.02f);
				vm.End();
				t.Check(sig.Name=="error" ? vm.Error!="" : vm.Error=="", "E2 API "+sig.Label()+" "+vm.Error);
			}
			Log.Info("SWire E2 tested "+lib.Entries.Count+" signatures");
		}
	}
	finally { scene.Destroy(); }
}
