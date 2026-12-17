// Input stays in the normal game UI. The host sees only explicit tool requests.
public sealed class SW2Action : Sandbox.UI.Label
{
	public Action Run;
	public void Activate() { if ( Run != null ) Run(); }
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) { Activate(); }
}

public sealed class SW2Entry : Sandbox.UI.TextEntry
{
	public SW2Editor Owner;
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( Owner != null && Owner.Shortcut( this,e.Button,e.HasCtrl ) )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped(e);
	}
}

public sealed class SW2Editor : SW2Documents
{
	GameObject _window;
	SWPlaceExpression2 _tool;
	Sandbox.UI.Panel _root, _tabs, _library, _results, _sidebar, _left, _search, _gutter;
	Sandbox.UI.Label _status, _notice, _inspector, _position, _numbers, _target, _count;
	SW2Entry _name, _query, _find, _replace;
	public SW2Entry Code;
	public SW2Compiler Program;
	public bool Visible => _window.IsValid();
	string _lastQuery = "";
	string _confirm = "";
	float _expiry, _validate, _backup, _poll;
	int _caret = -1;
	int _page;
	string _completion = "";
	int _prefix;
	bool _completing;
	Sandbox.UI.Panel Row( Sandbox.UI.Panel parent, string css )
	{
		var p = parent.AddChild<Sandbox.UI.Panel>();
		p.Classes = css;
		return p;
	}
	Sandbox.UI.Label Label( Sandbox.UI.Panel parent, string text, string css )
	{
		var label = parent.AddChild<Sandbox.UI.Label>();
		label.Classes = css;
		label.Tokenize = false;
		label.IsRich = false;
		label.Text = text;
		return label;
	}
	Sandbox.UI.Label Button( Sandbox.UI.Panel parent, string title, Action run, string css = "" )
	{
		var label = parent.AddChild<SW2Action>();
		label.Classes = "action "+css;
		label.Tokenize = false;
		label.IsRich = false;
		label.Selectable = false;
		label.Text = title;
		label.Run = run;
		return label;
	}
	SW2Entry Entry( Sandbox.UI.Panel parent, string hint )
	{
		var entry = parent.AddChild<SW2Entry>();
		entry.Owner = this;
		entry.AcceptsFocus = true;
		entry.Multiline = false;
		entry.AllowEmojiReplace = false;
		entry.Placeholder = hint;
		entry.MaxLength = 128;
		entry.Classes = "entry";
		return entry;
	}
	void Focus( SW2Entry field )
	{
		if ( !Transient && field.IsValid() ) field.Focus();
	}
	public void Open( SWPlaceExpression2 tool )
	{
		if ( Visible ) return;
		Restore();
		_tool = tool;
		_window = new GameObject(true,"Expression 2 editor");
		_window.NetworkMode = NetworkMode.Never;
		_window.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
		var screen = _window.AddComponent<ScreenPanel>();
		screen.ZIndex = 80;
		screen.AutoScreenScale = true;
		var host = screen.GetPanel();
		host.StyleSheet.Load("/swire/e2/editor.scss");
		_root = Row(host,"sw2");
		var bar = Row(_root,"bar");
		Label(bar,"E2","logo");
		_target = Label(bar,"Expression 2","expand heading");
		Button(bar,"Library",()=>_left.ToggleClass("hidden"));
		Button(bar,"Reference",()=>_sidebar.ToggleClass("hidden"));
		Button(bar,"A−",()=>Resize(-1));
		Button(bar,"A+",()=>Resize(1));
		Button(bar,"Theme",()=>{ Light = !Light; Resize(0); });
		Button(bar,"Close   Esc",()=>Close(),"close");
		var body = Row(_root,"expand");
		_left = Row(body,"left column");
		var files = Row(_left,"group");
		Button(files,"+ New",()=>NewTab("Untitled","void OnTick()\n{\n    \n}\n"),"primary");
		Button(files,"Duplicate",()=>{ Sync(); NewTab("Copy",Active.Code); });
		_name = Entry(_left,"Folder/Name");
		_name.MaxLength = 60;
		var actions = Row(_left,"group");
		Button(actions,"Save",()=>FileAction("Save"));
		Button(actions,"Rename",()=>FileAction("Rename"));
		Button(actions,"Delete",()=>FileAction("Delete"),"danger");
		_library = Row(_left,"expand scroll column");
		var main = Row(body,"column expand");
		_tabs = Row(main,"tabs");
		var controls = Row(main,"group controls");
		Button(controls,"Validate",()=>Validate());
		Button(controls,"Find",()=>Search());
		Button(controls,"Undo",()=>Code.Undo());
		Button(controls,"Redo",()=>Code.Redo());
		_position = Label(controls,"","expand dim");
		Button(controls,"Pause / Run",()=>Send("Pause"));
		Button(controls,"Restart",()=>Send("Restart"));
		Button(controls,"Upload",()=>Send("Upload"),"primary");
		_search = Row(main,"group search hidden");
		_find = Entry(_search,"Find text");
		_replace = Entry(_search,"Replace with");
		Button(_search,"Next",()=>Find(false));
		Button(_search,"Replace all",()=>Find(true));
		Button(_search,"×",()=>{ _search.AddClass("hidden"); Focus(Code); });
		var area = Row(main,"area expand");
		_gutter = Row(area,"gutter");
		_numbers = Label(_gutter,"","digits");
		Code = Entry(area,"// Ctrl+Space for completions");
		Code.Classes = "code expand";
		Code.Multiline = true;
		Code.MaxLength = 16384;
		_status = Button(main,"",()=>Jump(),"diagnostic");
		_sidebar = Row(body,"column right");
		var top = Row(_sidebar,"group");
		_count = Label(top,"","heading expand");
		Button(top,"‹",()=>Browse(-1));
		Button(top,"›",()=>Browse(1));
		_query = Entry(_sidebar,"Search API by name or group");
		_results = Row(_sidebar,"scroll column expand");
		Label(_sidebar,"INSPECTOR     /     CONSOLE","heading inspect");
		_inspector = Label(Row(_sidebar,"scroll watch column"),"","readout");
		var footer = Row(_root,"bar footer");
		_notice = Label(footer,"","expand");
		Label(footer,"Ctrl+S   Save       Ctrl+Space   Complete       Ctrl+Enter   Upload","dim");
		Library();
		Switch(Active);
		Resize(0);
		Browse(0);
		Message(Notice == "" ? "Local draft   ·   Close and left-click to place a chip" : Notice);
	}
	public void Close()
	{
		if ( !Visible ) return;
		Sync();
		Recover();
		foreach ( var entry in new SW2Entry[] { Code,_find,_replace,_name,_query } )
			if ( entry.IsValid() ) entry.Blur();
		_window.Destroy();
		_window = null;
		if ( _tool.IsValid() ) _tool.Closed();
		_tool = null;
	}
	void Resize( int change )
	{
		Font = Math.Clamp(Font+change,14,26);
		_root.SetClass("light",Light);
		string size = "font-size:"+Font+"px;";
		Code.Style.Set(size);
		_numbers.Style.Set(size);
		_backup = 1;
		Highlight();
	}
	public void Message( string text )
	{
		if ( Visible ) _notice.Text = text;
	}
	public void Inspect( string message, int revision )
	{
		_inspector.Text = message;
		if ( revision != Active.Revision ) Message("New revision available. Right-click the chip to reload.");
	}
	public void Edit( SW2Chip chip, string source, int revision )
	{
		Sync();
		foreach ( var tab in Tabs )
		{
			if ( tab.Target != chip || tab.Revision != revision ) continue;
			Switch(tab);
			Message(tab.Code == source ? "Connected" : "Resumed your local edits");
			return;
		}
		var doc = Add("Chip "+chip.GameObject.Id.ToString().Substring(0,6),source);
		if ( doc == null ) { Message(Notice); return; }
		doc.Target = chip;
		doc.Revision = revision;
		Switch(doc);
		Message("Editing a live chip   ·   Upload to apply changes");
	}
	public void Uploaded( SW2Chip chip, int revision )
	{
		foreach ( var doc in Tabs )
			if ( doc.Target == chip && doc.Revision == revision-1 ) doc.Revision = revision;
		_poll = 0;
	}
	public void Send( string action )
	{
		if ( !Active.Target.IsValid() || !_tool.IsValid() )
		{
			Message("Close and left-click to place, or right-click an existing chip to edit it");
			return;
		}
		if ( action == "Upload" && !Validate() ) { Jump(); return; }
		_tool.Request(Active.Target,action,Active.Revision,action == "Upload" ? Active.Code : "");
	}
	void Library()
	{
		_library.DeleteChildren();
		Label(_library,"LOCAL FILES   /   "+Files.Count,"heading");
		foreach ( var path in Files.Keys )
		{
			string key = path;
			Button(_library,key+".cs",()=>OpenFile(key),"item");
		}
		Label(_library,"EXAMPLES","heading");
		foreach ( var item in "Adder Cruise Counter Oscillator Radar Timer Beacon Balloon".Split(' ') )
		{
			string name = item;
			Button(_library,name,()=>NewTab(name,Template(name)),"item sample");
		}
	}
	public void FileAction( string action )
	{
		Sync();
		string key = action+":"+_name.Text;
		bool success = Save(_name.Text,action,_confirm == key);
		Message(Notice);
		_confirm = success ? "" : key;
		_expiry = 4;
		if ( !success ) return;
		Library();
		TabBar();
		_name.Text = Active.Name;
		Focus(Code);
	}
	public void OpenFile( string name )
	{
		Sync();
		foreach ( var doc in Tabs )
			if ( doc.Name == name && doc.Saved == Files[name] && !doc.Target.IsValid() ) { Switch(doc); return; }
		NewTab(name,Files[name]);
	}
	void TabBar()
	{
		_tabs.DeleteChildren();
		foreach ( var tab in Tabs )
		{
			var doc = tab;
			var group = Row(_tabs,tab == Active ? "tab selected" : "tab");
			Button(group,(tab.Dirty ? "• " : "")+tab.Name,()=>{ Sync(); Switch(doc); },"tabname");
			Button(group,"×",()=>Drop(doc),"cross");
		}
	}
	public void Drop( SW2Document doc )
	{
		Sync();
		string id = "drop"+Tabs.IndexOf(doc);
		if ( doc.Dirty && _confirm != id )
		{
			_confirm = id;
			_expiry = 4;
			Message("Click × again to discard changes to "+doc.Name);
			return;
		}
		Tabs.Remove(doc);
		if ( Tabs.Count == 0 ) Add("Adder",SW2Chip.Example);
		Switch(Active == doc ? Tabs[Tabs.Count-1] : Active);
	}
	public void NewTab( string name, string text )
	{
		Sync();
		var doc = Add(name,text);
		if ( doc == null ) { Message(Notice); return; }
		Switch(doc);
	}
	void Switch( SW2Document doc )
	{
		if ( _completing ) Browse(0);
		Active = doc;
		_confirm = "";
		_poll = 0;
		_caret = -1;
		_name.Text = doc.Name;
		Code.Text = doc.Code;
		Code.ClearUndoHistory();
		Code.CaretPosition = doc.Caret;
		Code.ScrollOffset = Vector2.Zero;
		_inspector.Text = doc.Target.IsValid() ? "Connecting…" : "Right-click a chip to inspect its ports, state and output.";
		TabBar();
		Focus(Code);
		Validate();
		_backup = 1;
	}
	void Sync()
	{
		Active.Caret = Code.CaretPosition;
		if ( Code.Text == Active.Code ) return;
		bool dirty = Active.Dirty;
		Active.Code = Code.Text;
		if ( dirty != Active.Dirty ) TabBar();
		_confirm = "";
		_caret = -1;
		_validate = 0.25f;
		_backup = 1.5f;
		_status.Text = "Checking…";
	}
	public void Tick( float dt )
	{
		if ( !Visible ) return;
		Sync();
		if ( _expiry > 0 && (_expiry -= dt) <= 0 ) _confirm = "";
		if ( _validate > 0 && (_validate -= dt) <= 0 ) Validate();
		if ( _backup > 0 && (_backup -= dt) <= 0 && !Recover() ) Message(Notice);
		if ( _lastQuery != _query.Text ) { _page = 0; Browse(0); }
		if ( _caret != Active.Caret )
		{
			_caret = Active.Caret;
			int line = 1;
			int column = 1;
			for ( int i=0; i<_caret && i<Active.Code.Length; i++ )
				if ( Active.Code[i] == '\n' ) { line++; column = 1; } else column++;
			_position.Text = "Ln "+line+"    Col "+column;
			if ( _completing && Code.HasFocus ) Complete();
		}
		_gutter.ScrollOffset = new Vector2(0,Code.ScrollOffset.y);
		bool live = Active.Target.IsValid();
		_target.Text = live ? "Expression 2   /   "+Active.Name+"    r"+Active.Revision : "Expression 2   /   Local";
		_poll -= dt;
		if ( live && _tool.IsValid() && _poll <= 0 )
		{
			_poll = 0.6f;
			Send("Inspect");
		}
	}
	public bool Validate()
	{
		Sync();
		_validate = 0;
		Program = new SW2Compiler();
		bool ok = Program.Compile(Active.Code);
		_status.SetClass("bad",!ok);
		_status.Text = ok ? "Ready     "+Program.Fields.Count+" fields     "+Program.Methods.Count+" methods     "+Active.Code.Length+" / 16384 chars" : Program.Error;
		Highlight();
		return ok;
	}
	Sandbox.UI.Label TextLabel()
	{
		foreach ( var child in Code.Children ) if ( child is Sandbox.UI.Label label && label.Text == Code.Text ) return label;
		return null;
	}
	void Jump()
	{
		if ( Validate() ) return;
		Focus(Code);
		Code.CaretPosition = Program.Offset;
	}
	void Highlight()
	{
		var label = TextLabel();
		if ( label == null || Program == null ) return;
		label.ClearStyleSpans();
		var colors = new Dictionary<string,Sandbox.UI.Styles>();
		int last = 0;
		foreach ( var token in Program.Tokens )
		{
			string text = token.Text;
			if ( text.Length == 0 ) continue;
			if ( token.Start > last+1 )
			{
				string gap = Code.Text.Substring(last,token.Start-last);
				if ( gap.Contains("/") ) Span(label,colors,last,token.Start,Light ? "#526876" : "#849fae");
			}
			last = token.Start+text.Length;
			string color = "";
			if ( token.Line == Program.ErrorLine && token.Start == Program.Offset ) color = Light ? "#b82137" : "#ff7987";
			else if ( text[0] == '"' ) color = Light ? "#9a4516" : "#ffbc82";
			else if ( SW2Compiler.Kind(text) != "" || " Input Output Persist Local ".Contains(" "+text+" ") ) color = Light ? "#006965" : "#67e6cb";
			else if ( " for if else while break continue return var new true false ".Contains(" "+text+" ") ) color = Light ? "#7a2eb0" : "#d8a4ff";
			else if ( SW2Compiler.Digit(text[0]) ) color = Light ? "#195fb8" : "#8bc6ff";
			else if ( SW2Compiler.Letter(text[0]) && last<Code.Text.Length && Code.Text[last]=='(' ) color = Light ? "#815917" : "#ffe097";
			if ( color != "" ) Span(label,colors,token.Start,last,color);
		}
		if ( last<Code.Text.Length && Code.Text.Substring(last).Trim().StartsWith("/") ) Span(label,colors,last,Code.Text.Length,Light ? "#526876" : "#849fae");
		var lines = new List<string>();
		int count = Code.Text.Split('\n').Length;
		for ( int i=1; i<=count; i++ ) lines.Add(i.ToString());
		_numbers.Text = string.Join("\n",lines);
	}
	void Span( Sandbox.UI.Label label, Dictionary<string,Sandbox.UI.Styles> colors, int start, int end, string color )
	{
		if ( !colors.ContainsKey(color) )
		{
			var style = new Sandbox.UI.Styles();
			style.Set("color:"+color+";");
			colors.Add(color,style);
		}
		label.SetStyleSpan(start,end,colors[color]);
	}
	public void Browse( int delta )
	{
		_completing = false;
		_lastQuery = _query.Text;
		string query = _query.Text.Trim().ToLower();
		_results.DeleteChildren();
		var found = new List<SW2Signature>();
		foreach ( var sig in SW2Api.Library().Entries.Values )
			if ( query == "" || sig.Name.ToLower().Contains(query) || sig.Group.ToLower().Contains(query) ) found.Add(sig);
		int pages = Math.Max(1,(found.Count+39)/40);
		_page = Math.Clamp(_page+delta,0,pages-1);
		_count.Text = "API   "+found.Count+"      "+(_page+1)+" / "+pages;
		string group = "";
		for ( int i=_page*40; i<Math.Min(found.Count,_page*40+40); i++ )
		{
			var sig = found[i];
			if ( group != sig.Group ) { group = sig.Group; Label(_results,group,"category"); }
			Choice(sig.Label(),sig.Name+(sig.Args == "" ? "()" : "("));
		}
		_results.ScrollOffset = Vector2.Zero;
	}
	void Choice( string label, string insert )
	{
		Button(_results,label,()=>Insert(insert),"item signature");
		if ( _completion == "" ) _completion = insert;
	}
	public void Complete()
	{
		Sync();
		_sidebar.RemoveClass("hidden");
		_completing = true;
		_results.DeleteChildren();
		_completion = "";
		int end = Math.Min(Active.Caret,Active.Code.Length);
		_prefix = end;
		while ( _prefix>0 && (SW2Compiler.Letter(Active.Code[_prefix-1]) || SW2Compiler.Digit(Active.Code[_prefix-1])) ) _prefix--;
		string word = Active.Code.Substring(_prefix,end-_prefix).ToLower();
		_count.Text = "COMPLETE    /    Tab";
		foreach ( var f in Program.Fields ) if ( f.Name.ToLower().StartsWith(word) ) Choice(f.Name+"   "+SW2Api.TypeName(f.Kind),f.Name);
		foreach ( var name in Program.Methods.Keys ) if ( name.ToLower().StartsWith(word) ) Choice(name+"(…)",name+"(");
		int count = 0;
		foreach ( var sig in SW2Api.Library().Entries.Values )
		{
			if ( !sig.Name.ToLower().StartsWith(word) ) continue;
			Choice(sig.Label(),sig.Name+(sig.Args == "" ? "()" : "("));
			if ( ++count == 48 ) break;
		}
		if ( _completion == "" ) Label(_results,"No matches","dim");
		_results.ScrollOffset = Vector2.Zero;
	}
	public void Insert( string text )
	{
		Focus(Code);
		if ( _completing )
		{
			// Only insert the missing suffix. Clicking the reference list can
			// clear the native selection before the click callback runs.
			int typed = Math.Clamp(Code.CaretPosition-_prefix,0,text.Length);
			text = text.Substring(typed);
		}
		Code.InsertText(text);
		if ( _completing ) Browse(0);
		Sync();
	}
	void Search()
	{
		_search.RemoveClass("hidden");
		Focus(_find);
	}
	public void Find( bool replace )
	{
		string word = _find.Text;
		if ( string.IsNullOrEmpty(word) ) return;
		Sync();
		string text = Active.Code;
		int start = text.IndexOf(word,Math.Min(Active.Caret,text.Length));
		if ( start < 0 ) start = text.IndexOf(word);
		if ( start < 0 ) { Message("No matches"); return; }
		var label = TextLabel();
		if ( label == null ) return;
		Focus(Code);
		if ( !replace ) { Code.CaretPosition = start+word.Length; label.SetSelection(start,start+word.Length); return; }
		string result = text.Replace(word,_replace.Text);
		if ( result.Length > 16384 ) { Message("Replacement exceeds source limit"); return; }
		label.SetSelection(0,text.Length);
		if ( label.GetSelectedText() == text ) Insert(result);
		else { Code.Text = result; Code.CaretPosition = start; Sync(); }
	}
	public bool Shortcut( SW2Entry field, string button, bool ctrl )
	{
		if ( !Visible ) return false;
		button = button.ToLower();
		if ( button == "escape" )
		{
			if ( _completing ) Browse(0);
			else if ( !_search.HasClass("hidden") ) { _search.AddClass("hidden"); Focus(Code); }
			else Close();
		}
		else if ( ctrl && button == "s" ) FileAction("Save");
		else if ( ctrl && button == "f" ) Search();
		else if ( ctrl && button == "enter" ) Send("Upload");
		else if ( field == _find && button == "enter" ) Find(false);
		else if ( field == _name && button == "enter" ) FileAction("Save");
		else if ( field != Code ) return false;
		else if ( ctrl && button == "space" ) Complete();
		else if ( button == "tab" ) Insert(_completing && _completion != "" ? _completion : "    ");
		else if ( button == "enter" )
		{
			string before = Code.Text.Substring(0,Math.Min(Code.CaretPosition,Code.Text.Length));
			int start = before.LastIndexOf('\n')+1;
			int n = start;
			while ( n<before.Length && (before[n]==' ' || before[n]=='\t') ) n++;
			Insert("\n"+before.Substring(start,n-start)+(before.TrimEnd().EndsWith("{") ? "    " : ""));
		}
		else return false;
		return true;
	}
}
