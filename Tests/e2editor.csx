// All library and recovery checks run in memory. Native text selection needs
// rendered lines, so its Play checks are documented in Expression2-Reliability.
void CheckExpression2Documents( SWChecks t, SW2Chip chip )
{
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
