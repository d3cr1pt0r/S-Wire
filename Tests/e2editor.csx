// All library and recovery checks run in memory. Native text selection needs
// rendered lines, so its Play checks are documented in Expression2-Reliability.
void CheckExpression2Documents( SWChecks t, SW2Chip chip )
{
	CheckExpression2Editing(t);
	CheckExpression2Workspace(t,chip);
	CheckExpression2Diagnostics(t);
	var ui = new SW2Editor();
	ui.Transient = true;
	ui.Open(null);
	var panel = ui.Code.Ancestors.First(x=>x.HasClass("sw2"));
	var original = ui.Active;
	ui.Code.Text = "void OnTick(){ print(1); }";
	ui.FileAction("Save");
	t.Check(original.File=="Adder" && !original.Dirty,"E2 draft binds to file on save");
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Insert(" // draft");
	var field = ui.Code;
	string edited = field.Text;
	ui.NewTab("Adder",SW2Chip.Example);
	var example = ui.Active;
	t.Check(panel.Descendants.OfType<SW2Action>().Any(x=>x.HasClass("tabname") && x.Text.Contains("Adder.cs")) &&
		panel.Descendants.OfType<SW2Action>().Any(x=>x.HasClass("tabname") && x.Text=="Adder"),"E2 saved file and example have distinct captions");
	t.Check(!ui.Save("Moved","Rename",false) && !ui.Save("Adder","Delete",true) &&
		ui.Files["Adder"]==original.Saved,"E2 example cannot rename or delete namesake");
	t.Check(!ui.Save("Adder","Save",false),"E2 unbound draft needs overwrite confirmation");
	ui.OpenFile("Adder");
	t.Check(ui.Active==original && ui.Code==field && ui.Code.Text==edited && ui.Code.CanUndo,
		"E2 reopen bound file preserves unsaved text and history");
	ui.Code.Undo();
	t.Check(ui.Code.Text==original.Saved && ui.Code.CanRedo,"E2 undo survives tab switch");
	ui.Drop(example);
	t.Check(ui.Code==field && field.CanRedo,"E2 closing background tab preserves redo");
	ui.Code.Redo();
	t.Check(ui.Code.Text==edited,"E2 redo survives closing background tab");

	ui.NewTab("Copy",original.Saved);
	t.Check(!ui.Save("Adder","Save",false),"E2 matching text alone does not authorize replacement");
	t.Check(ui.Save("Bus/Test","Save",false),"E2 save a second file");
	var filter = panel.Descendants.OfType<SW2Entry>().First(x=>x.HasClass("example-search"));
	filter.Text = "bus/te";
	ui.Tick(0.01f);
	var items = panel.Descendants.OfType<SW2Action>().Where(x=>x.HasClass("item")).ToArray();
	t.Check(items.Any(x=>x.Text=="Bus/Test.cs") && !items.Any(x=>x.Text=="Adder.cs"),
		"E2 search local files by path");
	t.Check(!ui.Save("Adder","Rename",false) && ui.Save("Adder","Rename",true) &&
		original.File=="" && original.Code==edited && original.Dirty,"E2 overwritten file detaches previous draft");
	t.Check(ui.Save("Adder","Delete",true) && ui.Active.File=="","E2 delete severs file binding");
	t.Check(ui.Save("Adder","Save",false),"E2 rebind after delete");
	ui.Code.Text = "unsaved";
	ui.Validate();
	var data = ui.RecoveryData();
	var restored = new SW2Documents();
	restored.Transient = true;
	restored.Files = ui.Files;
	restored.RestoreTabs(data,false);
	t.Check(restored.Tabs[0].File=="" && restored.Active.File=="Adder" && restored.Active.Dirty &&
		restored.Active.Code=="unsaved" && !restored.Active.Target.IsValid(),"E2 recovery preserves only explicit file identity");
	var changed = new SW2Documents();
	changed.Transient = true;
	changed.Files["Adder"] = "newer library entry";
	changed.RestoreTabs(data,false);
	t.Check(changed.Active.File=="" && changed.Active.Code=="unsaved" && !changed.Save("Adder","Save",false),
		"E2 changed recovery target requires confirmation");
	var legacy = new SW2Documents();
	legacy.Transient = true;
	legacy.Files = ui.Files;
	legacy.RestoreTabs(new string[]{"20","light","0","Adder","old draft"},true);
	t.Check(legacy.Active.File=="" && legacy.Active.Code=="old draft" && legacy.Light && legacy.Font==20 &&
		!legacy.Save("Adder","Delete",true),"E2 legacy recovery keeps text without guessing file identity");

	ui.Edit(chip,"first",1);
	var linked = ui.Active;
	ui.Code.Text = "sent";
	ui.Validate();
	int ticket = ui.BeginUpload(chip);
	ui.Code.Text = "typed while waiting";
	ui.Validate();
	int retry = ui.BeginUpload(chip);
	ui.NewTab("Other","unrelated");
	var other = ui.Active;
	ui.Uploaded(chip,2,retry+1);
	t.Check(linked.Revision==1,"E2 unrelated acknowledgement ignored");
	ui.Uploaded(chip,2,ticket);
	t.Check(ui.Active==other && linked.Revision==2 && linked.ChipSource=="sent" && linked.PendingUpload &&
		linked.Code=="typed while waiting","E2 delayed upload acknowledges submitted snapshot only");
	ui.Uploaded(chip,3,retry);
	t.Check(linked.Revision==2 && linked.ChipSource=="sent" && linked.Submissions.Count==0,
		"E2 retry for an older revision cannot advance a newer one");
	ui.Edit(chip,"sent",2);
	t.Check(ui.Active==linked && ui.Code.Text=="typed while waiting","E2 edit after upload survives");
	t.Check(ui.Save("LocalChip","Save",false) && !linked.Dirty && linked.PendingUpload,
		"E2 file save does not clear pending upload");
	ui.Edit(chip,"newer",3);
	t.Check(ui.Active!=linked && ui.Code.Text=="newer" && linked.Revision==2 && linked.File=="LocalChip" &&
		linked.Code=="typed while waiting","E2 fresh source preserves saved but unsubmitted old revision");
	var latest = ui.Active;
	t.Check(ui.Save("SecondChip","Save",false),"E2 bind current chip to a file");
	ui.Code.Text = "new upload";
	ui.Validate();
	ui.Uploaded(chip,4,ui.BeginUpload(chip));
	t.Check(latest.Dirty && !latest.PendingUpload && latest.File=="SecondChip" && ui.Files["SecondChip"]=="newer",
		"E2 chip upload does not replace a saved file");
	int read = ui.BeginEdit();
	ui.OpenFile("LocalChip");
	ui.ReceiveEdit(chip,"new upload",4,read);
	t.Check(ui.Active==linked,"E2 delayed read cannot steal a different tab");
	for ( int i=0; i<10; i++ ) ui.BeginUpload(chip);
	t.Check(linked.Submissions.Count==8,"E2 missing acknowledgements retain bounded snapshots");
	int dropped = ui.BeginUpload(chip);
	ui.Drop(linked);
	ui.Drop(linked);
	ui.Uploaded(chip,3,dropped);
	t.Check(!ui.Tabs.Contains(linked) && latest.ChipSource=="new upload" && linked.Revision==2,
		"E2 acknowledgement for closed tab does not advance another document");
	var entries = panel.Descendants.OfType<SW2Entry>().ToArray();
	ui.Close();
	t.Check(entries.All(x=>!x.IsValid()),"E2 all per-tab fields are removed on close");
}

void CheckExpression2Editing( SWChecks t )
{
	string lines = "one\ntwo\nthree";
	var edit = new SW2Edit(lines,8,2);
	edit.Block("Comment block");
	t.Check(edit.Start==0 && edit.End==7 && edit.Replacement=="/*one\ntwo*/" && edit.Anchor==11 && edit.Edge==0,
		"E2 comment reversed lines ending at column one");
	edit = new SW2Edit("/*one\ntwo*/\nthree",0,11);
	edit.Block("Uncomment block");
	t.Check(edit.Replacement=="one\ntwo" && edit.Edge==7,"E2 uncomment block round trip");
	edit = new SW2Edit(lines,1,6);
	edit.Block("Comment selection");
	t.Check(edit.Replacement=="/*ne\ntw*/" && edit.Anchor==1 && edit.Edge==10,"E2 comment exact selection");
	edit = new SW2Edit("o/*ne\ntw*/o",10,1);
	edit.Block("Uncomment selection");
	t.Check(edit.Replacement=="ne\ntw" && edit.Anchor==6 && edit.Edge==1,"E2 exact uncomment reversed");
	edit = new SW2Edit("one /*old*/ two",3,3);
	edit.Block("Comment block");
	t.Check(edit.Replacement==null && edit.Warning!=null,"E2 avoid nested comment terminator");
	edit.Block("Uncomment block");
	t.Check(edit.Replacement==null,"E2 leave unmatched delimiters intact");
	edit = new SW2Edit(lines,0,8);
	edit.Block("Comment lines");
	t.Check(edit.Replacement=="//one\n//two","E2 line comments exclude trailing row");
	edit = new SW2Edit("//one\ntwo\n////three",0,19);
	edit.Block("Uncomment lines");
	t.Check(edit.Replacement=="one\ntwo\n//three","E2 remove one prefix only");
	edit = new SW2Edit(lines,6,6);
	edit.Duplicate();
	t.Check(edit.Replacement=="two\ntwo" && edit.Edge==6 && edit.Anchor==6,"E2 duplicate line retains column");
	edit = new SW2Edit(lines,6,1);
	edit.Duplicate();
	t.Check(edit.Replacement=="ne\ntwne\ntw" && edit.Anchor==6 && edit.Edge==1,"E2 repeat selection exactly");
	edit = new SW2Edit("one\n",4,4);
	edit.Duplicate();
	t.Check(edit.Replacement=="\n" && edit.Start==4,"E2 duplicate blank last row");
	edit = new SW2Edit(lines,0,0);
	edit.RemoveLine(true);
	t.Check(edit.Copy=="one\n" && edit.End==4 && edit.Edge==0,"E2 cut first line with separator");
	edit = new SW2Edit(lines,5,5);
	edit.RemoveLine(false);
	t.Check(edit.Start==4 && edit.End==8 && edit.Copy==null && edit.Replacement=="","E2 delete without copy");
	edit = new SW2Edit(lines,10,10);
	edit.RemoveLine(true);
	t.Check(edit.Copy=="three" && edit.Start==7 && edit.End==13,"E2 cut unterminated last row");
	edit = new SW2Edit("one",2,2);
	edit.RemoveLine(false);
	t.Check(edit.Start==0 && edit.End==3 && edit.Edge==0,"E2 delete only row");
	edit = new SW2Edit("one\n\ntwo",4,4);
	edit.RemoveLine(true);
	t.Check(edit.Replacement==null && edit.Copy==null,"E2 empty row cut is inert");
	edit = new SW2Edit("x\n        ",10,10);
	edit.TypeBrace();
	t.Check(edit.Start==2 && edit.Replacement=="    }" && edit.Edge==7,"E2 brace removes one indent");
	edit = new SW2Edit("    x",4,4);
	edit.TypeBrace();
	t.Check(edit.Replacement==null,"E2 brace on occupied line uses native typing");
	edit.SpaceDelete(true);
	t.Check(edit.Start==0 && edit.End==4 && edit.Replacement=="","E2 backspace indent");
	edit = new SW2Edit("    x",0,0);
	edit.SpaceDelete(false);
	t.Check(edit.Start==0 && edit.End==4 && edit.Replacement=="","E2 delete leading indent");

	var pairs = new SW2Brackets();
	string source = "{(a[1]) // }\n\"\\\"}\" /* } */\n{}}";
	pairs.Scan(source);
	t.Check(pairs.Match(0)==source.Length-1 && pairs.Match(source.Length-1)==0 && pairs.Match(1)==6 &&
		pairs.Match(5)==3 && pairs.Match(source.IndexOf('}'))==-1,"E2 nested pairs skip comments and escaped quotes");
	pairs.Scan("    if (true) { // }");
	t.Check(pairs.Match(14)==-1 && pairs.Newline(pairs.Source.Length)=="\n        ","E2 indent incomplete open brace");
	pairs.Scan("    print(\"{\"); /* { */");
	t.Check(pairs.Newline(pairs.Source.Length)=="\n    ","E2 no indentation from literals or comments");
	pairs.Scan("[ /* ]");
	t.Check(pairs.Match(0)==-1 && pairs.Match(5)==-1,"E2 unfinished comment cannot close a pair");
	var other = SW2Brackets.Others("A A1 _A A_b a A // A",0,1);
	t.Check(other.Count==2 && other[0]==14 && other[1]==19,"E2 exact case and whole word occurrences");
	t.Check(SW2Brackets.Others("xA A",1,2).Count==0 && SW2Brackets.Others("x A",0,3).Count==0,
		"E2 no occurrences for partial words or phrases");

	var ui = new SW2Editor();
	ui.Transient = true;
	ui.Open(null);
	var field = ui.Code;
	var root = field.Ancestors.First(x=>x.HasClass("sw2"));
	var name = root.Descendants.OfType<SW2Entry>().First(x=>x.Placeholder=="Folder/Name");
	t.Check(!ui.Shortcut(name,"d",true) && !ui.Shortcut(name,"l",true) && !ui.Shortcut(name,"k",true),
		"E2 code shortcuts ignore name field");
	ui.Shortcut(field,"t",true);
	var second = ui.Code;
	ui.Insert("// draft");
	ui.Shortcut(second,"pageup",true);
	t.Check(ui.Code==field && second.CanUndo,"E2 previous tab keeps second history");
	ui.Shortcut(field,"pagedown",true);
	ui.Shortcut(second,"w",true);
	t.Check(ui.Code==second && ui.Tabs.Count==2,"E2 Ctrl+W confirms dirty draft");
	ui.Shortcut(second,"w",true);
	t.Check(ui.Code==field && ui.Tabs.Count==1,"E2 Ctrl+W confirms closure");
	ui.Shortcut(field,"h",true);
	t.Check(!root.Descendants.First(x=>x.HasClass("search")).HasClass("hidden"),"E2 Ctrl+H shows replace");
	ui.Shortcut(field,"g",true);
	var line = root.Descendants.OfType<SW2Entry>().First(x=>x.Placeholder=="Line number");
	line.Text = "2";
	ui.Shortcut(line,"enter",false);
	t.Check(field.CaretPosition==field.Text.IndexOf('\n')+1,"E2 go to line starts at column one");
	ui.ContextMenu();
	var menu = root.Descendants.First(x=>x.HasClass("code-menu"));
	var commands = menu.Descendants.OfType<SW2Action>().ToArray();
	t.Check(commands.Any(x=>x.Text=="Duplicate") && !commands.Any(x=>x.Text=="Cut" || x.Text=="Undo" ||
		x.Text=="Comment selection"),"E2 code menu availability follows selection and history");
	string text = field.Text;
	commands.First(x=>x.Text=="Copy with BBCode colors").Activate();
	t.Check(ui.ClipboardText.Contains("[color=") && ui.ClipboardText.EndsWith("[/font][/code]") && field.Text==text &&
		!field.CanUndo,"E2 colored copy leaves native history alone");
	ui.ClipboardText = "sample";
	t.Check(field.GetClipboardValue(false)=="sample","E2 native copy event exports editor clipboard");
	ui.Shortcut(field,"t",true);
	ui.Code.CaretPosition = 0;
	ui.Shortcut(ui.Code,"insert",false,true);
	t.Check(ui.Code.Text.StartsWith("sample") && ui.Code.CanUndo,"E2 paste across tabs");
	ui.Code.Undo();
	t.Check(!ui.Code.Text.StartsWith("sample") && ui.Code.CanRedo,"E2 undo local paste once");
	ui.Shortcut(ui.Code,"pageup",true);
	ui.ContextMenu();
	ui.Escape();
	t.Check(ui.Visible && !root.Descendants.Any(x=>x.HasClass("code-menu")),"E2 Escape dismisses menu first");
	ui.Shortcut(field,"q",true);
	t.Check(!ui.Visible,"E2 Ctrl+Q closes editor");
}
