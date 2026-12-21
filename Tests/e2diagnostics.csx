void CheckProblemRanges( SWChecks t, string code, bool valid, string expected )
{
	var c = new SW2Compiler();
	bool ok = c.Analyze(code);
	var report = c.Diagnostics;
	var slices = new List<string>();
	foreach ( var problem in report.Items )
	{
		t.Check(problem.Warning==valid && problem.Start>=0 && problem.End>=problem.Start && problem.End<=code.Length,
			"E2 diagnostic severity and bounds "+problem.Caption);
		slices.Add(code.Substring(problem.Start,problem.End-problem.Start));
	}
	string actual = string.Join("|",slices);
	t.Check(ok==valid && (c.Error=="")==valid && actual==expected,"E2 diagnostic ranges ["+actual+"] expected ["+expected+"] "+code);
	if ( !valid ) t.Check(report.Errors>0 && c.Offset==report.Items[0].Start && !c.Bind(),"E2 never bind recovered code");
}

void CheckExpression2Diagnostics( SWChecks t )
{
	CheckProblemRanges(t,"void OnTick(){ print(Missing); print(Other); }",false,"Missing|Other");
	CheckProblemRanges(t,"void OnTick(){bad(1); MathF.noSuch(2); float x = \"abc\";}",false,"bad|noSuch|\"abc\"");
	CheckProblemRanges(t,"void OnTick(){ int a=; int b=; print(\"abc\" - 1); }",false,";|;|-");
	CheckProblemRanges(t,"void OnTick(){if (true) {Nope(); Bad();}} void OnStart(){print(Why);}",false,"Nope|Bad|Why");
	CheckProblemRanges(t,"void OnTick(){ if(true){print(1)\nprint(2)\n} }",false,"|");
	CheckProblemRanges(t,"void OnTick(){ int[] data=new int[70000]; }",false,"data=new int[70000]");
	CheckProblemRanges(t,"[Input] int[] data=new int[3];",false,"int[]");
	CheckProblemRanges(t,"Wrong x; Bogus y; void OnTick(){}",false,"Wrong|Bogus");
	CheckProblemRanges(t,"void OnTypo(){} void OnTick(int x){}",false,"OnTypo|OnTick(int x)");
	CheckProblemRanges(t,"[Input] int A; void OnTick(){ A=2; int i=0; int i=9; }",false,"A|i");
	CheckProblemRanges(t,"void OnTick(){ for(int i=Bad; i<10; i++){ print(i); } print(More); }",false,"Bad|More");
	CheckProblemRanges(t,"void OnTick(){ print(1)\n print(2)\n}",false,"|");
	CheckProblemRanges(t,"void OnTick(){\n\"unfinished\n\"more\n}",false,"\"unfinished|\"more");
	CheckProblemRanges(t,"void OnTick(){} /* open\ncomment",false,"/* open\ncomment");
	CheckProblemRanges(t,"void OnTick(){ return; print(0); print(Bad); }",false,"Bad");
	CheckProblemRanges(t,"[Input] int A; [Output] int B; [Persist] int C; int D; void OnTick(){D=1; int _=1;}",true,"A|C|D");
	CheckProblemRanges(t,"void f(int a, int b){print(a);} void OnTick(){{int x=1;}{int x=1;print(x);} int y=0;y++;}",true,"b|x");
	CheckProblemRanges(t,"int[] arr=new int[8]; void OnTick(){arr[0]=1; int x=1; if(x) return; print(3);}",true,"");
	CheckProblemRanges(t,"void OnTick(){if(true) return; else return; print(1);print(2);}",true,"print(1);");
	CheckProblemRanges(t,"void OnTick(){while(true){if(true)break;else continue; print(1);} print(2);}",true,"print(1);");
	CheckProblemRanges(t,"void OnTick(){while(true){continue; print(3);} while(true){break; print(4);}}",true,"print(3);|print(4);");
	CheckProblemRanges(t,"void OnTick(){return; if(true){\n print(1);\n}}",true,"if(true){\n print(1);\n}");

	var c = new SW2Compiler();
	string source = "void OnTick(){\n\n";
	t.Check(!c.Analyze(source) && c.Offset==source.Length && c.ErrorLine==3 && c.Diagnostics.Items[0].Column==1,
		"E2 diagnostic at EOF after whitespace");
	c = new SW2Compiler();
	source = "void OnTick(){"+new string('x',100).Replace("x","bad();")+"}";
	t.Check(!c.Analyze(source) && c.Diagnostics.Truncated && c.Diagnostics.Errors==SW2Diagnostics.Limit,"E2 bounded recovery");
	c = new SW2Compiler();
	var host = new SW2Compiler();
	source = "[Output] int Result; void OnTick(){ int unused=1; Result=42; return; Result=0; }";
	t.Check(host.Compile(source) && host.Diagnostics==null && c.Analyze(source) && c.Diagnostics.Items.Count==2 &&
		c.Schema==host.Schema && c.Code.Select(x=>x.Op).SequenceEqual(host.Code.Select(x=>x.Op)) && c.Bind(),
		"E2 advisory warnings preserve host schema, operations and binding");

	var ui = new SW2Editor();
	ui.Transient = true;
	ui.Open(null);
	var panel = ui.Code.Ancestors.First(x=>x.HasClass("sw2"));
	var list = panel.Descendants.First(x=>x.HasClass("problems"));
	var toggle = panel.Descendants.OfType<SW2Action>().First(x=>x.Text.StartsWith("Problems"));
	t.Check(list.HasClass("hidden"),"E2 Problems starts collapsed");
	toggle.Activate();
	source = "void OnTick(){\n    print(1) // here\n}";
	ui.NewTab("Diagnostic",source);
	var issue = ui.Program.Diagnostics.Items[0];
	t.Check(!list.HasClass("hidden") && toggle.Text=="Problems  1" && issue.Line==2 && issue.Column==13 &&
		issue.Start==issue.End && issue.Replacement==";","E2 missing semicolon insertion before trailing comment");
	var stale = list.Descendants.OfType<SW2Action>().First(x=>x.HasClass("fix"));
	list.Descendants.OfType<SW2Action>().First(x=>x.HasClass("copy")).Activate();
	t.Check(ui.ClipboardText==issue.Caption && ui.Code.Text==source,"E2 copy located diagnostic");
	ui.NewTab("Other",source);
	stale.Activate();
	t.Check(ui.Code.Text==source && !ui.Code.CanUndo,"E2 ignore stale fix across tabs with identical text");
	var fix = list.Descendants.OfType<SW2Action>().First(x=>x.HasClass("fix"));
	ui.Code.Text = "void OnTick(){}";
	fix.Activate();
	t.Check(ui.Code.Text=="void OnTick(){}","E2 ignore stale fix before idle check");
	ui.Tick(0.01f);
	panel.Descendants.OfType<SW2Action>().First(x=>x.Text=="Theme").Activate();
	t.Check(!list.Descendants.Any(x=>x.HasClass("issue")),"E2 clear obsolete rows while checking");
	ui.Tick(0.4f);
	t.Check(toggle.Text=="Problems  0" && ui.Program.Error=="","E2 idle validation clears old problems");
	ui.Code.Text = source+new string(' ',16384-source.Length);
	ui.Validate();
	list.Descendants.OfType<SW2Action>().First(x=>x.HasClass("fix")).Activate();
	t.Check(ui.Code.Text.Length==16384 && ui.Code.Text.StartsWith(source) && !ui.Code.CanUndo,"E2 quick fix respects limit");
	ui.Close();
}
