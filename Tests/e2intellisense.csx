SW2Completion E2Choices( SW2Reference reference, string source )
{
	var probe = new SW2Completion();
	probe.Collect(reference,source.Replace("|",""),source.IndexOf('|'),true);
	return probe;
}

void CheckE2Hint( SWChecks t, SW2Reference reference, string source, int argument, string expected, string key )
{
	var probe = new SW2Completion();
	var item = probe.Hint(reference,source.Replace("|",""),source.IndexOf('|'));
	var best = item==null ? null : item.Overloads[probe.Best];
	t.Check(best!=null && probe.Compatible && probe.Argument==argument && best.Detail==expected &&
		(key=="" ? best.Signature==null : best.Signature==SW2Api.Library().Entries[key]),"E2 hint "+source+" got "+best?.Detail+" at "+probe.Argument);
}

void CheckIntelliSense( SWChecks t, SW2Reference reference )
{
	var api = SW2Api.Library();
	string body = "void OnTick(){ ";
	foreach ( var source in new string[] { "} pri|",body+"Missing.|",body+"Missing.writeP|",body+"// pri|",body+"print(\"pri|",body+"float a=1.|",body+"/* x| */" } )
		t.Check(E2Choices(reference,source).Choices.Count==0,"E2 quiet manual completion "+source);
	t.Check(E2Choices(reference,body+"PRi|ZZ /* arg */ (1)").Choices.Any(x=>x.Insert=="print"),"E2 preserve parentheses across comments");
	t.Check(E2Choices(reference,body+"int current; print(cur|); } float later;").Choices.Any(x=>x.Name=="current"),"E2 local at body depth one");
	var scope = E2Choices(reference,"void Demo(float formal){ float outer; { int inner; | } } float later; void Below(){}");
	foreach ( var name in new string[] { "formal","outer","inner","later","Below" } )
		t.Check(scope.Choices.Any(x=>x.Name==name),"E2 current draft scope "+name);
	var closed = E2Choices(reference,body+"{ int gone; } go| }");
	t.Check(!closed.Choices.Any(x=>x.Name=="gone"),"E2 closed block");
	t.Check(!E2Choices(reference,"void OnT|\nvoid OnTick(){}").Choices.Any(x=>x.Name=="OnTick"),"E2 no duplicate later callback");
	t.Check(E2Choices(reference,body+"Later.writeP| } [Input] Wirelink Later;").Choices.Any(x=>x.Name=="writePixels"),"E2 forward receiver");
	t.Check(E2Choices(reference,"[|").Choices.Count==4,"E2 attribute context");
	var vec = E2Choices(reference,body+"vec|").Choices.Single(x=>x.Name=="vec");
	t.Check(vec.Overloads.Count==7 && vec.Overloads.Any(x=>x.Args=="q") && vec.Overloads.Any(x=>x.Args=="nnn"),"E2 vec across groups");
	var names = new HashSet<string>();
	foreach ( var sig in api.Entries.Values ) names.Add(sig.Name.ToLower());
	t.Check(names.Count==927 && api.Entries.Count==1710,"E2 call inventory");
	var complete = E2Choices(reference,body+"|");
	var seen = new HashSet<SW2Signature>();
	var offered = new HashSet<string>();
	foreach ( var choice in complete.Choices )
	{
		if ( choice.Overloads.Count==0 ) continue;
		t.Check(offered.Add(choice.Name.ToLower()),"E2 single insertion per API name "+choice.Name);
		foreach ( var call in choice.Overloads )
			t.Check(call.Signature!=null && seen.Add(call.Signature) && api.Resolve(choice.Name,call.Args)==call.Signature,
				"E2 resolved completion "+call.Detail);
	}
	t.Check(seen.Count==api.Entries.Count && offered.Count==names.Count,"E2 all signatures in completion");
	t.Check(!E2Choices(reference,body+"{ int gone; bad(); } go|").Choices.Any(x=>x.Name=="gone"),"E2 failed statement cannot leak locals");
	foreach ( var overload in vec.Overloads )
		t.Check(api.Resolve("vec",overload.Args)==overload.Signature,"E2 vec overload "+overload.Args);

	CheckE2Hint(t,reference,body+"vec(1, round(2, |), 3)",1,"round(float, float) → float","round:nn");
	CheckE2Hint(t,reference,body+"vec(1, round(2, 1), |3)",2,"vec(float, float, float) → Vector3","vec:nnn");
	CheckE2Hint(t,reference,body+"vec(1,\n /* ), */ (2+3), |",2,"vec(float, float, float) → Vector3","vec:nnn");
	CheckE2Hint(t,reference,body+"Vector3 point; round(point,|2); } float later;",1,"round(Vector3, float) → Vector3","round:vn");
	CheckE2Hint(t,reference,body+"round(vec(1),|2)",1,"round(Vector3, float) → Vector3","round:vn");
	CheckE2Hint(t,reference,body+"Angles(|1)",0,"Angles(float) → Angles","angles:n");
	CheckE2Hint(t,reference,body+"angles(owner()|)",0,"angles(Entity) → Angles","angles:e");
	CheckE2Hint(t,reference,body+"Vector3.vec(1,2,|3)",2,"Vector3.vec(float, float, float) → Vector3","vec:nnn");
	CheckE2Hint(t,reference,body+"vec(1).round(|2)",0,"round(float) → Vector3","round:vn");
	CheckE2Hint(t,reference,body+"MathF.Sin(|1)",0,"MathF.Sin(float) → float","math.sin:n");
	CheckE2Hint(t,reference,body+"Screen.writeCell(1, |2); } Wirelink Screen;",1,"writeCell(float, float) → float","writecell:wnn");
	CheckE2Hint(t,reference,body+"owner().aimPos(|)",0,"aimPos() → Vector3","aimpos:e");
	CheckE2Hint(t,reference,body+"Show(\"a,\\\")\", // ,\n |2); } void Show(string msg, float n){}",1,"Show(string msg, float n) → void","");
	CheckE2Hint(t,reference,"void Twice(float value){} "+body+"Twice(|",0,"Twice(float value) → void","");
	foreach ( var source in new string[] { body+"round(1)",body+"// vec(",body+"print(2); /* vec(", "void OnTick(",body+"if(",body+"Missing.writeCell(" } )
		t.Check(new SW2Completion().Hint(reference,source,source.Length)==null,"E2 no in-call hint "+source);
	var invalid = new SW2Completion();
	t.Check(invalid.Hint(reference,body+"round(\"x\")",body.Length+8)!=null && !invalid.Compatible,"E2 incompatible arguments");
	CheckIntelliSensePanel(t);
	CheckIntelliSenseAvailability(t);
}

void CheckIntelliSensePanel( SWChecks t )
{
	var ui = new SW2Editor();
	ui.Transient = true;
	ui.Open(null);
	var panel = ui.Code.Ancestors.First(x=>x.HasClass("sw2"));
	var popup = panel.Descendants.First(x=>x.HasClass("suggestions"));
	var right = panel.Descendants.First(x=>x.HasClass("right"));
	var query = right.Descendants.OfType<SW2Entry>().First();
	string body = "void OnTick(){ ";
	ui.NewTab("Scope","float OldField; "+body+"}");
	ui.Code.Text = "float Renamed; "+body+"OldF";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Complete();
	t.Check(!popup.Descendants.OfType<SW2Action>().Any(x=>x.Text=="OldField"),"E2 ignore stale validated field");
	ui.Code.Text = body+"pri";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Complete();
	var stale = popup.Descendants.OfType<SW2Action>().First(x=>x.Text=="print");
	ui.NewTab("Sibling",ui.Code.Text);
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Complete();
	stale.Activate();
	t.Check(!popup.HasClass("hidden") && ui.Code.Text==body+"pri","E2 old click ignored across identical tabs");
	stale = popup.Descendants.OfType<SW2Action>().First(x=>x.Text=="print");
	ui.Code.Text = body+"pr";
	stale.Activate();
	t.Check(ui.Code.Text==body+"pr","E2 old click ignored after edit");
	ui.Code.Text = body+"pri"+new string(' ',16384-body.Length-3);
	ui.Code.CaretPosition = body.Length+3;
	ui.Complete();
	ui.Shortcut(ui.Code,"tab",false);
	t.Check(ui.Code.Text.Length==16384 && ui.Code.Text.StartsWith(body+"pri ") && !ui.Code.CanUndo,"E2 completion limit");

	string text = body+"MathF.Sin(1); }";
	ui.Code.Text = text;
	right.AddClass("hidden");
	foreach ( int at in new int[] { text.IndexOf("Sin"), text.IndexOf("Sin")+3, text.IndexOf("MathF") } )
	{
		ui.Code.CaretPosition = at;
		t.Check(ui.Shortcut(ui.Code,"F1",false) && !right.HasClass("hidden") &&
			right.Descendants.OfType<SW2Action>().Any(x=>x.Text.Contains("MathF.Sin(float)")) &&
			ui.Code.Text==text && !ui.Code.CanUndo && ui.Code.CaretPosition==at,"E2 F1 qualified "+at);
	}
	ui.Code.CaretPosition = text.IndexOf("OnTick");
	ui.Shortcut(ui.Code,"f1",false);
	t.Check(right.Descendants.OfType<SW2Action>().Any(x=>x.Text=="void OnTick()"),"E2 F1 event");
	ui.Code.CaretPosition = text.Length;
	ui.Shortcut(ui.Code,"f1",false);
	t.Check(query.Text=="OnTick" && !ui.Shortcut(query,"f1",false),"E2 F1 blank and non-code field");
	ui.Code.Text = body+"vec";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Complete();
	var title = popup.Descendants.OfType<Sandbox.UI.Label>().First(x=>x.HasClass("prototype")).Text;
	ui.Shortcut(ui.Code,"down",true,true);
	t.Check(!popup.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text==title),"E2 cycle overloads");
	ui.Shortcut(ui.Code,"f1",false);
	t.Check(right.Descendants.Count(x=>x.HasClass("signature"))==7 && popup.HasClass("hidden"),"E2 F1 suggestion across categories");
	ui.Code.Text = body+"vec(1, round(2, ), 3)";
	ui.Code.CaretPosition = ui.Code.Text.IndexOf("),");
	ui.Tick(0.01f);
	t.Check(popup.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.Contains("Argument 2 of 2")),"E2 nested hint panel");
	ui.Code.CaretPosition += 2;
	ui.Tick(0.01f);
	t.Check(popup.Descendants.OfType<Sandbox.UI.Label>().Any(x=>x.Text.Contains("Argument 3 of 3")),"E2 caret back to outer call");
	ui.Escape();
	ui.Tick(0.01f);
	t.Check(ui.Visible && popup.HasClass("hidden"),"E2 Escape dismisses hint");
	ui.Close();
}

void CheckIntelliSenseAvailability( SWChecks t )
{
	var limits = SWLimits.Current();
	var saved = limits.Rules;
	var ui = new SW2Editor();
	ui.Transient = true;
	try
	{
		limits.Rules = new SWLimits().Rules;
		var api = SW2Api.Library();
		var status = new SW2Availability();
		t.Check(status.Status("ext_Find").Contains("unknown") && status.Status("ext_Math")=="" &&
			status.Status(null)=="","E2 unknown remote status and internal operations");
		status.Request(1);
		status.Clear();
		status.Receive(1,"|");
		t.Check(status.Enabled==null,"E2 ignore policy after reconnect");
		status.Request(2);
		status.Request(3);
		status.Receive(2,"|");
		t.Check(status.Enabled==null,"E2 reject out of order policy");
		status.Receive(3,SW2Availability.Snapshot());
		t.Check(status.Status("ext_Wire").Contains("Enabled"),"E2 fresh remote policy");
		status.Tick(6.1f,false);
		t.Check(status.Enabled==null,"E2 expire lost host policy");
		limits.Rules["ext_Holo"].Value = 0;
		status.Tick(0,true);
		t.Check(status.Disabled(api.Resolve("holoCreate","n").Extension) && !status.Disabled(api.Resolve("propSpawn","svan").Extension),"E2 holograms independent of prop core");
		limits.Rules["ext_Holo"].Value = 1;
		limits.Rules["ext_Spawn"].Value = 0;
		status.Tick(0,true);
		t.Check(!status.Disabled("ext_Holo") && status.Disabled("ext_Spawn"),"E2 prop core independent of holograms");
		t.Check(SW2Availability.EventKey("OnTick")==null && SW2Availability.EventKey("OnDeath")=="ext_Player" &&
			SW2Availability.EventKey("OnRemote")=="ext_DataSignal" && SW2Availability.EventKey("OnSignal")=="ext_Signal","E2 event delivery rules");
		ui.Open(null);
		var panel = ui.Code.Ancestors.First(x=>x.HasClass("sw2"));
		var popup = panel.Descendants.First(x=>x.HasClass("suggestions"));
		var right = panel.Descendants.First(x=>x.HasClass("right"));
		foreach ( var name in new string[] { "findByClass","readCell" } )
		{
			string key = name=="readCell" ? "ext_Wire" : "ext_Find";
			ui.Code.Text = "void OnTick(){ "+name;
			ui.Code.CaretPosition = ui.Code.Text.Length;
			ui.Complete();
			t.Check(popup.Descendants.OfType<SW2Status>().Any(x=>x.Text.Contains("Enabled")),"E2 enabled completion "+name);
			limits.Rules[key].Value = 0;
			ui.Tick(0.6f);
			t.Check(popup.Descendants.OfType<SW2Status>().Any(x=>x.Text.Contains("Disabled")),"E2 disabled completion "+name);
			ui.Shortcut(ui.Code,"f1",false);
			ui.Insert("(");
			ui.Tick(0.1f);
			t.Check(right.Descendants.OfType<SW2Status>().Any(x=>x.Text.Contains("Disabled")) &&
				popup.Descendants.OfType<SW2Status>().Any(x=>x.Text.Contains("Disabled")),"E2 disabled help and hint "+name);
			limits.Rules[key].Value = 1;
			ui.Tick(0.6f);
			t.Check(right.Descendants.OfType<SW2Status>().Any(x=>x.Text.Contains("Enabled")) &&
				popup.Descendants.OfType<SW2Status>().Any(x=>x.Text.Contains("Enabled")),"E2 refresh open help and hint "+name);
		}
	}
	finally { ui.Close(); limits.Rules = saved; }
}
