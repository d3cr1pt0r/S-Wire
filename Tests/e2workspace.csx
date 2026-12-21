void CheckExpression2Workspace( SWChecks t, SW2Chip chip )
{
	var ui = new SW2Editor();
	ui.Transient = true;
	ui.Open(null);
	var root = ui.Code.Ancestors.First(x=>x.HasClass("sw2"));
	var first = ui.Active;
	var field = ui.Code;
	t.Check(ui.Organize("New folder","","Bus") && ui.Organize("New folder","","Bus/Spare"),"E2 nested explicit folders");
	t.Check(!ui.Organize("New folder","","Bus") && !ui.Organize("New file","","Bus/../Old") &&
		!ui.Organize("New file","","Bus//Old") && !ui.Organize("New folder","","Bus/ /Test"),"E2 invalid paths rejected");
	t.Check(ui.Save("Bus/Source","Save",false) && ui.Organize("New file","","Bus2/Other.cs"),"E2 sibling file paths");
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Insert(" // draft");
	ui.Validate();
	first.Target = chip;
	first.Revision = 15;
	first.ChipSource = "before";
	int ticket = ui.BeginUpload(chip);
	t.Check(ui.Organize("Copy file",first.File,"Bus/Deep/Copy") && ui.Files["Bus/Deep/Copy"]==first.Saved && first.Dirty,
		"E2 saved copy excludes local changes");
	t.Check(!ui.Organize("Delete folder","Bus","") && !ui.Organize("Move folder","Bus","Bus/Deep/Moved") &&
		!ui.Organize("Move folder","Bus","Bus2") && !ui.Organize("Move folder","Bus",new string('a',56)) &&
		!ui.Organize("Move file",first.File,"Bus2/Other") && first.File=="Bus/Source" && ui.Files.Count==3,
		"E2 no partial changes on collision, child move, overflow or nonempty delete");
	t.Check(ui.Organize("Move folder","Bus","New/Group") && first.File=="New/Group/Source" &&
		ui.Files.ContainsKey("New/Group/Deep/Copy") && ui.Files.ContainsKey("Bus2/Other") && ui.Folders.Contains("New/Group/Spare"),
		"E2 move subtree by path segment");
	t.Check(ui.Organize("Move file",first.File,"New/Name") && first.Name=="New/Name" && first.Dirty && field.CanUndo &&
		first.PendingUpload && first.Revision==15 && first.Submissions[ticket]==first.Code,"E2 file move retains live draft and submission");
	var restored = new SW2Documents();
	restored.RestoreLibrary(ui.LibraryData(ui.Files,ui.Folders));
	restored.RestoreTabs(ui.RecoveryData(),false);
	t.Check(restored.AllFolders().Contains("New/Group/Spare") && restored.Active.File=="New/Name" && restored.Active.Dirty &&
		!restored.Active.Target.IsValid(),"E2 restore folder markers and moved binding");
	t.Check(ui.Organize("Delete folder","New/Group/Spare","") && ui.Organize("Delete file","New/Name","") &&
		first.File=="" && first.PendingUpload && first.Code==field.Text,"E2 library delete detaches only");
	first.Target = null;
	ui.FileAction("Save");
	ui.NewTab("Other","void OnTick() {}");
	var other = ui.Active;
	var otherField = ui.Code;
	var title = root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("tabname") && x.Text.Contains(".cs"));
	title.Context();
	WorkspaceOption(root,"Move right");
	t.Check(ui.Tabs[1]==first && ui.Active==other && ui.Code==otherField,"E2 move background tab by identity");
	ui.OpenFile(first.File);
	t.Check(ui.Code==field && field.CanUndo,"E2 retained field across file and tab moves");
	field.Undo();
	ui.Validate();
	ui.OpenFile(first.File);
	root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("tabname") && x.Text.Contains(".cs")).Context();
	WorkspaceOption(root,"Reload saved file");
	t.Check(first.Dirty,"E2 reload requires confirmation");
	WorkspaceOption(root,"Confirm reload");
	t.Check(!first.Dirty && field.Text==first.Saved,"E2 reload saved file");
	ui.NewTab("Third","third");
	ui.Drop(ui.Active);
	t.Check(ui.Active==first && ui.Code==field,"E2 close returns to previously viewed tab");
	root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("tabname") && x.Text=="Other").Activate();
	otherField.Text = "edited";
	ui.OpenFile(first.File);
	root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("tabname") && x.Text.Contains(".cs")).Context();
	WorkspaceOption(root,"Close others");
	t.Check(ui.Tabs.Count==2,"E2 close others guards dirty background tab");
	WorkspaceOption(root,"Discard and close others");
	t.Check(ui.Tabs.Count==1 && ui.Code==field && !otherField.IsValid(),"E2 close others releases only discarded fields");

	root.Descendants.OfType<SW2Action>().First(x=>x.Text=="+ Folder").Activate();
	var path = root.Descendants.OfType<SW2Entry>().First(x=>x.HasClass("destination"));
	path.Text = "New/Empty";
	t.Check(ui.Shortcut(path,"enter",false) && ui.Folders.Contains("New/Empty"),"E2 new folder prompt");
	var folder = root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("folder") && x.Text.Contains("Empty"));
	folder.Context();
	WorkspaceOption(root,"New file");
	path = root.Descendants.OfType<SW2Entry>().First(x=>x.HasClass("destination"));
	t.Check(path.Text=="New/Empty/","E2 browser uses selected folder");
	path.Text += "Test";
	ui.Shortcut(path,"enter",false);
	t.Check(ui.Active.File=="New/Empty/Test" && ui.Code.Text=="","E2 new file bound in folder");
	var empty = ui.Active;
	ui.Code.Text = "saved by background action";
	ui.OpenFile(first.File);
	root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("tabname") && x.Text.Contains("Test.cs")).Context();
	WorkspaceOption(root,"Save");
	t.Check(ui.Active==first && ui.Code==field && ui.Files[empty.File]==empty.Code && !empty.Dirty,
		"E2 save background tab leaves active field alone");
	root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("file") && x.Text=="Test.cs").Context();
	WorkspaceOption(root,"Open saved copy in new tab");
	var copy = ui.Active;
	t.Check(copy.File=="" && copy.Code==empty.Code && copy!=empty,"E2 saved copy cannot claim file");
	ui.Code.Text = "replaced";
	ui.Shortcut(ui.Code,"s",true,true);
	path = root.Descendants.OfType<SW2Entry>().First(x=>x.HasClass("destination"));
	ui.Shortcut(path,"enter",false);
	t.Check(empty.File!="" && copy.File=="" && ui.Files[empty.File]==empty.Code,"E2 Save as prompt guards overwrite");
	ui.Shortcut(path,"enter",false);
	t.Check(empty.File=="" && empty.Code=="saved by background action" && copy.File=="New/Empty/Test" &&
		ui.Files[copy.File]=="replaced","E2 Save as explicitly rebinds and preserves displaced document");
	root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("tabname") && x.Text.Contains("Test.cs")).Context();
	WorkspaceOption(root,"Copy all file paths");
	t.Check(ui.ClipboardText==first.File+".cs;New/Empty/Test.cs","E2 tab paths skip unbound copies");
	for ( int i=3; i<12; i++ ) ui.NewTab("Draft","void OnTick(){}");
	root.Descendants.OfType<SW2Action>().First(x=>x.Text=="Tabs").Activate();
	t.Check(root.Descendants.Count(x=>x.HasClass("menu-command"))==13 && ui.Add("Extra","")==null,"E2 all 12 tabs accessible");
	ui.Escape();
	var grips = root.Descendants.OfType<SW2Divider>().ToArray();
	grips[0].Adjust(80);
	grips[1].Adjust(-40);
	grips[2].Adjust(-65);
	grips[3].Adjust(-20);
	root.Descendants.OfType<SW2Action>().First(x=>x.Text=="Preferences").Activate();
	WorkspaceOption(root,"Line numbers   ·   On");
	WorkspaceOption(root,"Automatic suggestions   ·   On");
	WorkspaceOption(root,"Parameter hints   ·   On");
	WorkspaceOption(root,"Highlight selected word   ·   On");
	WorkspaceOption(root,"Automatic indentation   ·   On");
	WorkspaceOption(root,"Jump to warnings   ·   On");
	WorkspaceOption(root,"Done");
	root.Descendants.OfType<SW2Action>().First(x=>x.Text=="Library").Activate();
	root.Descendants.OfType<SW2Action>().First(x=>x.Text=="Maximize").Activate();
	root.Descendants.OfType<SW2Action>().First(x=>x.Text.StartsWith("Problems")).Activate();
	var values = ui.PreferenceData();
	restored.RestorePreferences(values);
	var p = restored.Preferences;
	t.Check(p.LibraryWidth==344 && p.ReferenceWidth==415 && p.ProblemHeight==232 && p.InspectorHeight==200 &&
		!p.Library && p.Problems && p.Reference && p.Fullscreen,"E2 divider sizes, visibility and maximize round trip");
	t.Check(!p.LineNumbers && !p.AutoComplete && !p.Hints && !p.Occurrences && !p.AutoIndent && !p.JumpWarnings,
		"E2 editing preferences round trip");
	values[0] = -100;
	values[1] = 10000;
	restored.RestorePreferences(values);
	t.Check(p.LibraryWidth==240 && p.ReferenceWidth==560,"E2 clamp saved sizes");
	values[4] = 12;
	values[1] = 300;
	restored.RestorePreferences(values);
	restored.RestorePreferences(new int[]{1});
	t.Check(p.ReferenceWidth==560,"E2 malformed preferences ignored");
	ui.Code.Text = "void OnTick(){ pri";
	ui.Code.CaretPosition = ui.Code.Text.Length;
	ui.Shortcut(ui.Code,"space",true);
	t.Check(!root.Descendants.First(x=>x.HasClass("suggestions")).HasClass("hidden"),"E2 manual completion with automatic disabled");
	root.Descendants.OfType<SW2Action>().First(x=>x.Text=="Preferences").Activate();
	WorkspaceOption(root,"Reset preferences and layout");
	t.Check(ui.Preferences.Library && ui.Preferences.AutoIndent && !ui.Preferences.Fullscreen && !ui.Light && ui.Font==18 &&
		ui.Tabs.Count==12 && ui.Files.Count>0,"E2 reset leaves documents alone");
	ui.Close();
	var full = new SW2Documents();
	full.Transient = true;
	full.Add("First","");
	for ( int i=0; i<128; i++ ) full.Files.Add("Test"+i,"");
	t.Check(!full.Organize("Copy file","Test1","Extra") && full.Files.Count==128 && full.Organize("Move file","Test1","Extra"),
		"E2 file capacity permits moves only");
}
void WorkspaceOption( Sandbox.UI.Panel root, string title )
{
	root.Descendants.OfType<SW2Action>().First(x=>x.HasClass("menu-command") && x.Text==title).Activate();
}
