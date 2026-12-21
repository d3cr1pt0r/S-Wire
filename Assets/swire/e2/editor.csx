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
	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		if ( Owner == null || SpawnMenuHost.IsOpen ) { base.OnEscape(e); return; }
		e.StopPropagation();
		// Tick can consume the same press before this queued event arrives.
		if ( Input.EscapePressed ) Owner.Escape();
	}
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( Owner != null && Owner.Shortcut( this,e.Button,e.HasCtrl,e.HasShift ) )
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
	SW2Entry _name, _filter, _query, _find, _replace;
	Sandbox.UI.Label _measure;
	public SW2Entry Code;
	readonly Dictionary<SW2Document,SW2Entry> _fields = new Dictionary<SW2Document,SW2Entry>();
	int _ticket, _editTicket;
	public SW2Compiler Program;
	public bool Visible => _window.IsValid();
	string _lastQuery = "", _lastFilter = "";
	string _confirm = "";
	float _expiry, _validate, _backup, _poll;
	int _caret = -1;
	SW2Reference _reference;
	HashSet<string> _expanded = new HashSet<string>();
	HashSet<string> _exampleGroups = new HashSet<string> { "Start here" };
	Sandbox.UI.Panel _area, _popup, _match;
	SW2Completion _completion;
	int _selected;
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
	SW2Action Button( Sandbox.UI.Panel parent, string title, Action run, string css = "" )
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
		if ( !Transient && !SpawnMenuHost.IsOpen && field.IsValid() ) field.Focus();
	}
	public void Open( SWPlaceExpression2 tool )
	{
		if ( Visible ) return;
		Restore();
		_tool = tool;
		_window = new GameObject(true,"Expression 2 editor");
		try { Build(); }
		catch ( Exception e )
		{
			Release();
			Log.Warning("Could not open Expression 2 editor: "+e.Message);
			if ( tool.IsValid() ) tool.Notify("Could not open the editor. Check the console.");
		}
	}
	void Build()
	{
		_window.NetworkMode = NetworkMode.Never;
		_window.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
		var screen = _window.AddComponent<ScreenPanel>();
		// Sandbox draws its health and tool HUD on ScreenPanel layer 100.
		screen.ZIndex = 200;
		screen.AutoScreenScale = true;
		var host = screen.GetPanel();
		host.StyleSheet.AddInline( Sheet, "swire/e2/editor" );
		_root = Row(host,"sw2");
		// Clicks on non-editable children fall back to this panel. Escape can
		// still close the editor after a toolbar click without a global shortcut.
		_root.AcceptsFocus = true;
		_root.FocusOnClick = true;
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
		_filter = Entry(_left,"Find files or examples");
		_filter.Classes = "entry example-search";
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
		_area = Row(main,"area expand");
		_gutter = Row(_area,"gutter");
		_numbers = Label(_gutter,"","digits");
		_match = Row(_area,"match hidden");
		_popup = Row(_area,"column suggestions hidden");
		_status = Button(main,"",()=>Jump(),"diagnostic");
		_sidebar = Row(body,"column right");
		var top = Row(_sidebar,"group");
		_count = Label(top,"","heading expand");
		Button(top,"Collapse",()=>{ _expanded.Clear(); Browse(true); });
		_query = Entry(_sidebar,"Search calls, events, types or help");
		_query.Classes = "entry api-search";
		_results = Row(_sidebar,"scroll column expand");
		Label(_sidebar,"INSPECTOR     /     CONSOLE","heading inspect");
		_inspector = Label(Row(_sidebar,"scroll watch column"),"","readout");
		var footer = Row(_root,"bar footer");
		_notice = Label(footer,"","expand");
		Label(footer,"Ctrl+S   Save       Ctrl+Space   Complete       Ctrl+Enter   Upload","dim");
		Library();
		Switch(Active);
		Resize(0);
		if ( _reference==null )
		{
			_reference = new SW2Reference();
			_reference.Build(SW2Api.Library());
		}
		Browse(false);
		Message(Notice == "" ? "Local draft   ·   Close and left-click to place a chip" : Notice);
	}
	public void Close()
	{
		if ( !Visible ) return;
		try
		{
			Sync();
			Recover();
		}
		finally { Release(); }
	}
	void Release()
	{
		// Blur queues a focus change. Detach the editor subtree now, before
		// its ScreenPanel goes away, so a focused entry can't keep the keys.
		if ( _root.IsValid() ) _root.Delete(true);
		_fields.Clear();
		Code = null;
		_measure = null;
		_editTicket = 0;
		_completion = null;
		if ( _window.IsValid() ) _window.Destroy();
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
		if ( revision > Active.Revision ) Message("New revision available. Right-click the chip to reload.");
	}
	public int BeginEdit() { _editTicket = ++_ticket; return _editTicket; }
	public void ReceiveEdit( SW2Chip chip, string source, int revision, int ticket )
	{
		if ( !Visible || ticket==0 || ticket!=_editTicket ) return;
		_editTicket = 0;
		Edit(chip,source,revision);
	}
	public void Edit( SW2Chip chip, string source, int revision )
	{
		Sync();
		SW2Document reusable = null;
		bool preserved = false;
		foreach ( var tab in Tabs )
		{
			if ( tab.Target != chip ) continue;
			if ( tab.Revision > revision ) return;
			if ( tab.Revision == revision && tab.ChipSource == source )
			{
				Switch(tab, false);
				Message(tab.PendingUpload ? "Resumed your local edits" : "Connected");
				return;
			}
			// A saved local edit can still be waiting for Upload. Keep its old
			// revision so the host will reject a stale write from that tab.
			if ( tab.Dirty || tab.PendingUpload ) preserved = true;
			else reusable = tab;
		}
		string title = "Chip "+chip.GameObject.Id.ToString().Substring(0,6);
		var doc = reusable ?? Add(title,source);
		if ( doc == null ) { Message(Notice); return; }
		if ( reusable != null && doc.Code != source )
		{
			doc.File = "";
			doc.Name = title;
			doc.Code = source;
			doc.Saved = source;
			doc.Caret = 0;
		}
		doc.Target = chip;
		doc.ChipSource = source;
		doc.Revision = revision;
		doc.Submissions.Clear();
		Switch(doc, false);
		Message(preserved ? "Opened latest chip code. Earlier edits kept in their original tab." : "Editing a live chip   ·   Upload to apply changes");
	}
	public int BeginUpload( SW2Chip chip )
	{
		// Placing an unrelated draft over a chip does not submit its linked tab.
		if ( Active.Target != chip ) return 0;
		// A second submission can be sent before the first is acknowledged.
		// Bound the snapshots retained for lost or rejected requests.
		var pending = Active.Submissions;
		if ( pending.Count>=8 ) pending.Remove(pending.Keys.Min());
		int ticket = ++_ticket;
		pending.Add(ticket,Active.Code);
		return ticket;
	}
	public void Uploaded( SW2Chip chip, int revision, int ticket )
	{
		if ( ticket==0 ) return;
		foreach ( var doc in Tabs )
		{
			if ( doc.Target != chip || doc.Revision != revision-1 || !doc.Submissions.ContainsKey(ticket) ) continue;
			doc.Revision = revision;
			doc.ChipSource = doc.Submissions[ticket];
			if ( doc.File=="" ) doc.Saved = doc.ChipSource;
			doc.Submissions.Clear();
			if ( Visible ) TabBar();
			break;
		}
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
		bool upload = action=="Upload";
		_tool.Request(Active.Target,action,Active.Revision,upload ? Active.Code : "",upload ? BeginUpload(Active.Target) : 0);
	}
	void Library()
	{
		_library.DeleteChildren(true);
		_lastFilter = _filter.Text;
		string query = _lastFilter.Trim().ToLower();
		var files = new List<string>();
		foreach ( var path in Files.Keys )
			if ( query=="" || (path+".cs").ToLower().Contains(query) ) files.Add(path);
		if ( query=="" || files.Count>0 )
		{
			Label(_library,"LOCAL FILES   /   "+files.Count,"heading");
			foreach ( var path in files )
			{
				string key = path;
				Button(_library,key+".cs",()=>OpenFile(key),"item");
			}
		}
		var header = Row(_library,"group");
		var groups = new Dictionary<string,List<SW2Example>>();
		int count = 0;
		foreach ( var sample in Samples )
		{
			if ( !sample.Matches(query) ) continue;
			if ( !groups.ContainsKey(sample.Group) ) groups.Add(sample.Group,new List<SW2Example>());
			groups[sample.Group].Add(sample);
			count++;
		}
		Label(header,"EXAMPLES   "+count,"heading expand");
		if ( query=="" )
			Button(header,"Collapse",()=>{ _exampleGroups.Clear(); Library(); },"example-collapse");
		else
			Button(header,"Clear",()=>{ _filter.Text = ""; Library(); },"example-clear");
		foreach ( var group in groups.Keys )
		{
			var matches = groups[group];
			Action<Sandbox.UI.Panel> fill = list=>
			{
				foreach ( var item in matches )
				{
					var sample = item;
					Button(list,sample.Name,()=>NewTab(sample.Name,sample.Code),"item sample");
				}
			};
			Branch(_library,group,matches.Count,query=="" ? _exampleGroups : null,true,fill);
		}
		if ( count==0 && files.Count==0 ) Label(_library,"No files or examples. Try Radio or OnUse.","explain");
		_library.ScrollOffset = Vector2.Zero;
	}
	void Related( Sandbox.UI.Panel details, string key )
	{
		int count = 0;
		foreach ( var sample in Samples ) if ( sample.Matches(key+"(") ) count++;
		if ( count == 0 ) return;
		Button(details,"View examples ("+count+")",()=>
		{
			_left.RemoveClass("hidden");
			_filter.Text = key+"(";
			Library();
		},"item related");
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
			if ( doc.File == name ) { Switch(doc); return; }
		var file = Add(name,Files[name]);
		if ( file == null ) { Message(Notice); return; }
		file.File = name;
		Switch(file);
	}
	void TabBar()
	{
		_tabs.DeleteChildren();
		foreach ( var tab in Tabs )
		{
			var doc = tab;
			var group = Row(_tabs,tab == Active ? "tab selected" : "tab");
			string live = tab.Target.IsValid() ? "  r"+tab.Revision+(tab.PendingUpload ? " ↑" : "") : "";
			string title = tab.File=="" ? tab.Name : tab.File+".cs";
			Button(group,(tab.Dirty ? "• " : "")+title+live,()=>{ Sync(); Switch(doc); },"tabname");
			Button(group,"×",()=>Drop(doc),"cross");
		}
	}
	public void Drop( SW2Document doc )
	{
		Sync();
		string id = "drop"+Tabs.IndexOf(doc);
		if ( (doc.Dirty || doc.PendingUpload) && _confirm != id )
		{
			_confirm = id;
			_expiry = 4;
			Message("Click × again to discard changes to "+doc.Name);
			return;
		}
		_confirm = "";
		Tabs.Remove(doc);
		if ( _fields.ContainsKey(doc) )
		{
			_fields[doc].Delete(true);
			_fields.Remove(doc);
		}
		if ( Active != doc ) { TabBar(); _backup = 1; return; }
		Code = null;
		if ( Tabs.Count == 0 ) Add("Adder",SW2Chip.Example);
		Switch(Tabs[Tabs.Count-1]);
	}
	public void NewTab( string name, string text )
	{
		Sync();
		var doc = Add(name,text);
		if ( doc == null ) { Message(Notice); return; }
		Switch(doc);
	}
	// A delayed reply from the host must not pull focus back from another UI.
	void Switch( SW2Document doc, bool focus = true )
	{
		Dismiss();
		Message("");
		_editTicket = 0;
		Active = doc;
		_confirm = "";
		_poll = 0;
		_caret = -1;
		_name.Text = doc.Name;
		// History, caret and selection belong to the native field for this tab.
		// Replacing a clean tab from the host is the only external text change.
		if ( Code.IsValid() )
		{
			focus = focus || Code.HasFocus;
			Code.AddClass("hidden");
		}
		bool create = !_fields.ContainsKey(doc);
		if ( create )
		{
			var entry = Entry(_area,"// Ctrl+Space for completions");
			entry.Classes = "code expand";
			entry.Multiline = true;
			entry.MaxLength = 16384;
			_fields.Add(doc,entry);
		}
		Code = _fields[doc];
		Code.RemoveClass("hidden");
		Code.Style.Set("font-size:"+Font+"px;");
		if ( create || Code.Text != doc.Code )
		{
			Code.Text = doc.Code;
			Code.ClearUndoHistory();
			Code.CaretPosition = doc.Caret;
			Code.ScrollOffset = Vector2.Zero;
		}
		_inspector.Text = doc.Target.IsValid() ? "Connecting…" : "Right-click a chip to inspect its ports, state and output.";
		TabBar();
		if ( focus ) Focus(Code);
		Validate();
		_backup = 1;
	}
	void Sync()
	{
		Active.Caret = Code.CaretPosition;
		if ( Code.Text == Active.Code ) return;
		bool dirty = Active.Dirty, pending = Active.PendingUpload;
		Active.Code = Code.Text;
		if ( dirty != Active.Dirty || pending != Active.PendingUpload ) TabBar();
		_confirm = "";
		_caret = -1;
		_validate = 0.25f;
		_backup = 1.5f;
		_status.Text = "Checking…";
	}
	public void Tick( float dt )
	{
		if ( !Visible ) return;
		if ( Input.EscapePressed && !SpawnMenuHost.IsOpen && (_root.HasFocus || Code.HasFocus ||
			_filter.HasFocus || _name.HasFocus || _find.HasFocus || _replace.HasFocus || _query.HasFocus) ) { Escape(); return; }
		bool edited = Code.Text!=Active.Code;
		Sync();
		if ( edited && Code.HasFocus && !SpawnMenuHost.IsOpen ) Complete(false);
		else if ( _completion!=null && (edited || _completion.Caret!=Active.Caret || SpawnMenuHost.IsOpen ||
			(!Transient && !Code.HasFocus && !_popup.HasHovered)) ) Dismiss();
		if ( _expiry > 0 && (_expiry -= dt) <= 0 ) _confirm = "";
		if ( _validate > 0 && (_validate -= dt) <= 0 ) Validate();
		if ( _backup > 0 && (_backup -= dt) <= 0 && !Recover() ) Message(Notice);
		if ( _lastFilter != _filter.Text ) Library();
		if ( _lastQuery != _query.Text ) Browse(false);
		if ( _caret != Active.Caret )
		{
			_caret = Active.Caret;
			int line = 1;
			int column = 1;
			for ( int i=0; i<_caret && i<Active.Code.Length; i++ )
				if ( Active.Code[i] == '\n' ) { line++; column = 1; } else column++;
			_position.Text = "Ln "+line+"    Col "+column;
		}
		if ( _completion!=null ) PositionPopup();
		if ( !_search.HasClass("hidden") && (_find.HasFocus || _replace.HasFocus) ) ShowMatch();
		else _match.AddClass("hidden");
		_gutter.ScrollOffset = new Vector2(0,Code.ScrollOffset.y);
		bool live = Active.Target.IsValid();
		_target.Text = live ? "Expression 2   /   "+Active.Name+"    r"+Active.Revision+(Active.PendingUpload ? "   ·   Not uploaded" : "") : "Expression 2   /   Local";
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
	void Browse( bool collapse )
	{
		_lastQuery = _query.Text;
		string query = _lastQuery.Trim().ToLower();
		_results.DeleteChildren();
		int calls = 0, events = 0;
		var names = new List<string>(_reference.Groups.Keys);
		names.Remove("Events");
		names.Sort();
		names.Insert(0,"Events");
		foreach ( var group in names )
		{
			var matches = new List<SW2Topic>();
			foreach ( var topic in _reference.Groups[group] )
				if ( query=="" || topic.Search.Contains(query) ) matches.Add(topic);
			if ( matches.Count==0 ) continue;
			foreach ( var topic in matches )
			{
				if ( topic.Handler!=null ) events++;
				else calls += topic.Calls.Count;
			}
			Action<Sandbox.UI.Panel> fill = list=>
			{
				foreach ( var topic in matches ) Leaf(list,topic,matches.Count==1 || topic.Key==query);
			};
			Branch(_results,group,matches.Count,query=="" ? _expanded : null,!collapse && matches.Count<=80,fill);
		}
		_count.Text = "API   "+calls+(calls==1 ? " call" : " calls")+"   ·   "+events+(events==1 ? " event" : " events");
		if ( calls+events==0 ) Label(_results,"No matches. Try a name like OnTick or a type like Wirelink.","explain");
		_results.ScrollOffset = Vector2.Zero;
	}

	// Search shows temporary branches. Clearing it restores the unfiltered tree.
	void Branch( Sandbox.UI.Panel parent, string group, int count, HashSet<string> expanded, bool showMatches, Action<Sandbox.UI.Panel> populate )
	{
		bool open = expanded==null ? showMatches : expanded.Contains(group);
		var children = Row(parent,"column branch");
		var toggle = Button(children,"",null,"category");
		var list = Row(children,"column leaves");
		Action refresh = ()=>
		{
			toggle.Text = (open ? "−  " : "+  ")+group+"  ·  "+count;
			toggle.SetClass("open",open);
			list.DeleteChildren(true);
			if ( open ) populate(list);
		};
		toggle.Run = ()=>
		{
			open = !open;
			if ( expanded!=null )
			{
				if ( open ) expanded.Add(group);
				else expanded.Remove(group);
			}
			refresh();
		};
		refresh();
	}

	void Leaf( Sandbox.UI.Panel list, SW2Topic topic, bool open )
	{
		var toggle = Button(list,"",null,"item leaf");
		var details = Row(list,"column details");
		Action refresh = ()=>
		{
			toggle.Text = (open ? "− " : "+ ")+topic.Name+(topic.Calls.Count>1 ? "   ×"+topic.Calls.Count : "");
			toggle.SetClass("open",open);
			details.DeleteChildren();
			details.SetClass("hidden",!open);
			if ( !open ) return;
			var handler = topic.Handler;
			if ( handler!=null )
			{
				Label(details,handler.Description+(handler.Args=="" ? "" : " You can omit all parameters."),"explain");
				Button(details,handler.Declaration,()=>AddHandler(handler),"signature");
				Related(details,topic.Key);
				return;
			}
			Related(details,topic.Calls[0].Name.ToLower());
			if ( topic.Calls[0].Group=="Math" )
				Label(details,"Math and MathF also accept scalar calls. Their standard trig functions use radians.","dim explain");
			string previous = "";
			for ( int i=0; i<topic.Calls.Count; i++ )
			{
				var sig = topic.Calls[i];
				if ( previous!=topic.Notes[i] ) Label(details,topic.Notes[i],"explain");
				previous = topic.Notes[i];
				Button(details,sig.Label()+"   ·   "+sig.BaseCost+" base ops",()=>AddCall(sig),"signature");
			}
		};
		toggle.Run = ()=>{ open = !open; refresh(); };
		refresh();
	}

	void AddHandler( SW2Event handler )
	{
		Validate();
		if ( Program.Methods.ContainsKey(handler.Name) )
		{
			Message(handler.Name+" is already declared in this tab.");
			return;
		}
		string before = Active.Code.Substring(0,Active.Caret);
		// Inserting from the middle of a method must not nest a callback.
		var context = new SW2Compiler();
		bool outside = context.InspectPrefix(before) && !context.InBody;
		string header = handler.Declaration;
		if ( outside && before.EndsWith("void ") ) header = header.Substring(5);
		else if ( !outside || before.TrimEnd().Length>0 && !before.EndsWith("\n") )
		{
			Code.CaretPosition = Active.Code.Length;
			header = "\n\n"+header;
		}
		Insert(header+"\n{\n    \n}\n",3);
	}

	void AddCall( SW2Signature sig )
	{
		Sync();
		string before = Active.Code.Substring(0,Active.Caret).TrimEnd();
		bool member = before.EndsWith(".");
		string name = sig.DisplayName;
		if ( member && name.StartsWith("Math.") ) name = name.Substring(5);
		bool receiver = member && !before.EndsWith("Math.") && !before.EndsWith("MathF.") &&
			!before.EndsWith("Vector2.") && !before.EndsWith("Vector3.");
		if ( !Active.Code.Substring(Active.Caret).TrimStart().StartsWith("(") )
			name += sig.Args.Length==(receiver ? 1 : 0) ? "()" : "(";
		Insert(name);
	}

	void Dismiss()
	{
		_completion = null;
		_popup.AddClass("hidden");
		_popup.DeleteChildren();
	}

	public void Complete( bool manual = true )
	{
		Sync();
		var previous = _completion;
		Dismiss();
		var label = TextLabel();
		if ( label!=null && label.HasSelection() ) return;
		var completion = new SW2Completion();
		completion.Collect(_reference,Program,Active.Code,Active.Caret,manual,previous);
		if ( completion.Choices.Count==0 )
		{
			if ( manual ) Message("No completions at the caret");
			return;
		}
		_completion = completion;
		_selected = 0;
		ShowChoices();
	}

	void ShowChoices()
	{
		var choices = _completion.Choices;
		_popup.DeleteChildren();
		_popup.RemoveClass("hidden");
		int start = Math.Max(0,Math.Min(_selected-2,choices.Count-6));
		for ( int i=start; i<Math.Min(start+6,choices.Count); i++ )
		{
			int index = i;
			Button(_popup,choices[i].Name,()=>Accept(index),i==_selected ? "candidate current" : "candidate");
		}
		var choice = choices[_selected];
		Label(_popup,choice.Detail,"prototype");
		if ( choice.Note!="" ) Label(_popup,choice.Note,"explain");
		Label(_popup,(_selected+1)+" / "+choices.Count+"     ↑ ↓   Choose     Tab   Insert     Esc   Dismiss","hint");
		PositionPopup();
	}

	void PositionPopup()
	{
		if ( _area.Box.Rect.Width<=0 ) return;
		var label = TextLabel();
		if ( label==null ) return;
		var caret = label.GetCaretRect(Code.CaretPosition);
		var area = _area.Box.Rect;
		float scale = _area.ScaleFromScreen;
		float x = (caret.Left-area.Left)*scale;
		float y = (caret.Top-area.Top)*scale;
		float width = Math.Min(410f,area.Width*scale-8f);
		float height = _popup.Box.Rect.Height*scale;
		float top = y+caret.Height*scale+4f;
		if ( top+height>area.Height*scale && y>height ) top = y-height-4f;
		_popup.Style.Width = Sandbox.UI.Length.Pixels(Math.Max(0f,width));
		_popup.Style.Left = Sandbox.UI.Length.Pixels(Math.Clamp(x,0f,Math.Max(0f,area.Width*scale-width-4f)));
		_popup.Style.Top = Sandbox.UI.Length.Pixels(Math.Clamp(top,0f,Math.Max(0f,area.Height*scale-height-4f)));
	}

	void Accept( int index )
	{
		var state = _completion;
		Dismiss();
		if ( state==null || state.Source!=Code.Text || state.Caret!=Code.CaretPosition ) return;
		var choice = state.Choices[index];
		if ( Code.Text.Length+choice.Insert.Length-(state.End-state.Start)>Code.MaxLength )
		{
			Message("Completion exceeds the source limit");
			return;
		}
		Focus(Code);
		var label = TextLabel();
		if ( label==null ) return;
		string word = state.Source.Substring(state.Start,state.End-state.Start);
		if ( state.End==state.Caret && choice.Insert.StartsWith(word) )
		{
			Insert(choice.Insert.Substring(word.Length),choice.Back);
			return;
		}
		label.SetSelection(state.Start,state.End);
		if ( label.GetSelectedText()==word ) Insert(choice.Insert,choice.Back);
		else
		{
			// A detached or not-yet-laid-out label cannot select a text range.
			Code.Text = state.Source.Substring(0,state.Start)+choice.Insert+state.Source.Substring(state.End);
			Code.CaretPosition = state.Start+choice.Insert.Length-choice.Back;
			Sync();
		}
	}

	public void Insert( string text, int back = 0 )
	{
		if ( _completion!=null ) Dismiss();
		Focus(Code);
		Code.InsertText(text);
		if ( back>0 ) Code.CaretPosition = Math.Max(0,Code.CaretPosition-back);
		Sync();
	}
	void Search()
	{
		Dismiss();
		var label = TextLabel();
		if ( label!=null && label.SelectionStart!=label.SelectionEnd )
		{
			label.ShouldDrawSelection = true;
			string selected = label.GetSelectedText();
			if ( selected.Length>0 && selected.Length<=_find.MaxLength && !selected.Contains('\n') ) _find.Text = selected;
		}
		_search.RemoveClass("hidden");
		Focus(_find);
	}
	// TextEntry hides the native selection while Find owns the keyboard.
	// Follow the selected span as the player scrolls or resizes the text.
	void ShowMatch()
	{
		var label = TextLabel();
		if ( label==null || label.SelectionStart==label.SelectionEnd ) { _match.AddClass("hidden"); return; }
		var a = label.GetCaretRect(Math.Min(label.SelectionStart,label.SelectionEnd));
		var b = label.GetCaretRect(Math.Max(label.SelectionStart,label.SelectionEnd));
		float left = Math.Max(a.Left,Code.Box.Rect.Left);
		if ( a.Top!=b.Top || b.Left<=left ) { _match.AddClass("hidden"); return; }
		var area = _area.Box.Rect;
		float scale = _area.ScaleFromScreen;
		_match.Style.Left = Sandbox.UI.Length.Pixels((left-area.Left)*scale);
		_match.Style.Top = Sandbox.UI.Length.Pixels((a.Top-area.Top)*scale);
		_match.Style.Width = Sandbox.UI.Length.Pixels((b.Left-left)*scale);
		_match.Style.Height = Sandbox.UI.Length.Pixels(a.Height*scale);
		_match.RemoveClass("hidden");
	}
	// Native selection offsets count graphemes. String operations count UTF-16
	// units. Only measure prefixes for text where the two actually differ.
	int SourceOffset( Sandbox.UI.Label label, int caret )
	{
		if ( caret==0 || label.TextLength==Code.Text.Length ) return caret;
		int start = label.SelectionStart, end = label.SelectionEnd;
		label.SetSelection(0,caret);
		int offset = label.GetSelectedText().Length;
		label.SetSelection(start,end);
		return offset;
	}
	int NativeOffset( Sandbox.UI.Label label, int offset )
	{
		if ( offset==0 || label.TextLength==Code.Text.Length ) return offset;
		if ( _measure==null ) _measure = Label(_root,"","hidden");
		_measure.Text = Code.Text.Substring(0,offset);
		return _measure.TextLength;
	}
	public void Find( bool replace )
	{
		string word = _find.Text;
		if ( string.IsNullOrEmpty(word) ) return;
		Sync();
		var label = TextLabel();
		if ( label == null ) return;
		label.ShouldDrawSelection = true;
		string text = Active.Code;
		int start = text.IndexOf(word,SourceOffset(label,Active.Caret),StringComparison.Ordinal);
		if ( start < 0 ) start = text.IndexOf(word,StringComparison.Ordinal);
		if ( start < 0 ) { Message("No matches"); return; }
		if ( !replace )
		{
			int last = NativeOffset(label,start+word.Length);
			Code.CaretPosition = last;
			label.SetSelection(NativeOffset(label,start),last);
			label.ScrollToCaret();
			Focus(_find);
			return;
		}
		string result = text.Replace(word,_replace.Text);
		if ( result.Length > Code.MaxLength ) { Message("Replacement exceeds source limit"); return; }
		label.SetSelection(0,label.TextLength);
		if ( label.GetSelectedText() != text ) { Message("Select the code and try again"); return; }
		Insert(result);
	}
	public void Escape()
	{
		if ( !Visible || SpawnMenuHost.IsOpen ) return;
		Input.EscapePressed = false;
		if ( _completion!=null ) Dismiss();
		else if ( !_search.HasClass("hidden") ) { _search.AddClass("hidden"); Focus(Code); }
		else Close();
	}
	void Indent( bool outdent )
	{
		var label = TextLabel();
		if ( label==null ) return;
		bool selected = label.SelectionStart!=label.SelectionEnd;
		if ( !selected && !outdent )
		{
			if ( Code.Text.Length+4>Code.MaxLength ) Message("Indentation exceeds the source limit");
			else Insert("    ");
			return;
		}
		label.ShouldDrawSelection = true;
		int anchor = selected ? label.SelectionStart : Code.CaretPosition;
		int edge = selected ? label.SelectionEnd : anchor;
		string text = Code.Text;
		int start = SourceOffset(label,Math.Min(anchor,edge));
		int end = start+(selected ? label.GetSelectedText().Length : 0);
		// A selection ending at column one excludes the following line.
		if ( end>start && text[end-1]=='\n' ) end--;
		while ( start>0 && text[start-1]!='\n' ) start--;
		while ( end<text.Length && text[end]!='\n' ) end++;
		string block = text.Substring(start,end-start);
		var lines = block.Split('\n');
		for ( int i=0; i<lines.Length; i++ )
		{
			string line = lines[i];
			if ( !outdent ) lines[i] = "    "+line;
			else
			{
				int n = 0;
				while ( n<4 && n<line.Length && line[n]==' ' ) n++;
				if ( n==0 && line.StartsWith("\t") ) n = 1;
				lines[i] = line.Substring(n);
			}
		}
		string result = string.Join("\n",lines);
		if ( result==block ) return;
		if ( text.Length-block.Length+result.Length>Code.MaxLength ) { Message("Indentation exceeds the source limit"); return; }
		var scroll = Code.ScrollOffset;
		int first = NativeOffset(label,start);
		int last = NativeOffset(label,end);
		label.SetSelection(first,last);
		if ( label.GetSelectedText()!=block ) { label.SetSelection(anchor,edge); return; }
		Insert(result);
		last += result.Length-block.Length;
		if ( !selected ) Code.CaretPosition = Math.Max(first,anchor+result.Length-block.Length);
		else if ( anchor>edge ) { Code.CaretPosition = first; label.SetSelection(last,first); }
		else label.SetSelection(first,last);
		Code.ScrollOffset = scroll;
	}
	public bool Shortcut( SW2Entry field, string button, bool ctrl, bool shift = false )
	{
		if ( !Visible || SpawnMenuHost.IsOpen || field.Owner != this ) return false;
		button = button.ToLower();
		// Text input and a completion key can arrive before the next editor tick.
		if ( field==Code && _completion!=null && !ctrl && button!="escape" )
		{
			if ( shift && button=="tab" || TextLabel()?.HasSelection()==true ) Dismiss();
			else if ( Code.Text!=_completion.Source ) Complete(false);
			else if ( Code.CaretPosition!=_completion.Caret ) Dismiss();
		}
		if ( button == "escape" ) Escape();
		else if ( ctrl && button == "s" ) FileAction("Save");
		else if ( ctrl && button == "f" ) Search();
		else if ( ctrl && button == "enter" ) Send("Upload");
		else if ( field == _find && button == "enter" ) Find(false);
		else if ( field == _name && button == "enter" ) FileAction("Save");
		else if ( field != Code ) return false;
		else if ( ctrl && button == "space" ) Complete(true);
		else if ( _completion!=null && (button=="up" || button=="down") )
		{
			int count = _completion.Choices.Count;
			_selected = (_selected+count+(button=="up" ? -1 : 1))%count;
			ShowChoices();
		}
		else if ( _completion!=null && (button=="tab" || button=="enter") ) Accept(_selected);
		else if ( button == "tab" ) Indent(shift);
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

	// Workshop distributes the script but omits loose SCSS files.
	const string Sheet = """
	.sw2
	{
		position: absolute;
		left: 3%; right: 3%; top: 4%; bottom: 4%;
		flex-direction: column;
		pointer-events: all;
		font-family: Poppins;
		font-size: 15px;
		font-weight: 500;
		background-color: #111b26;
		color: #d7e5ef;
		border: 1px solid #405363;
		border-radius: 12px;
		box-shadow: 0 16px 70px rgba(0,0,0,0.65);
		overflow: hidden;

		.column { flex-direction: column; }
		.expand { flex-grow: 1; flex-basis: 0; min-height: 0; min-width: 0; }
		.scroll { overflow: scroll; align-items: stretch; }
		.hidden { display: none; }
		.bar, .group { align-items: center; gap: 5px; flex-shrink: 0; }
		.bar { background-color: #1b2b3b; padding: 10px 15px; gap: 9px; }
		.logo { font-size: 19px; font-weight: 800; border-radius: 5px; background-color: #6de6c8; color: #0c202a; padding: 3px 8px; }
		.heading { color: #a4bbd1; font-weight: 700; padding: 9px 5px; font-size: 14px; flex-shrink: 0; }
		.bar .heading { font-size: 17px; color: #f0f5ff; }
		.dim, .footer { color: #9fb6cc; font-size: 14px; }
		.footer { color: #e7f0ff; min-height: 42px; }
		.action
		{
			flex-shrink: 0;
			pointer-events: all;
			cursor: pointer;
			border-radius: 4px;
			background-color: #293d51;
			padding: 6px 10px;
			white-space: nowrap;
			overflow: hidden;
			text-overflow: ellipsis;
			&:hover { background-color: #405c77; color: white; }
			&.primary { background-color: #68e4c4; color: #081b23; font-weight: 700; }
			&.primary:hover { background-color: #a6f6de; }
			&.close:hover { background-color: #8e3c4d; }
			&.danger { color: #ffabba; }
		}
		.entry
		{
			pointer-events: all;
			background-color: #0c1520;
			padding: 7px;
			border: 1px solid #2a435b;
			border-radius: 5px;
			color: #ffffff;
			flex-shrink: 0;
			&:focus { border-color: #58dfbd; }
		}
		.left, .right { width: 232px; padding: 12px; gap: 9px; flex-shrink: 0; }
		.left .action { padding: 6px 8px; }
		.left .category { font-size: 14px; }
		.left .sample { padding: 5px 6px; }
		.right { width: 25%; min-width: 260px; max-width: 440px; }
		.item { background-color: transparent; padding: 6px; color: #d3e2f1; }
		.sample { color: #82ceff; }
		.branch, .leaves, .details { flex-shrink: 0; }
		.branch { margin-bottom: 3px; }
		.leaves { margin-left: 12px; border-left: 1px solid #354c63; padding-left: 5px; }
		.category { padding: 6px 9px; background-color: #1d3042; color: #bdd3e8; font-weight: 600; }
		.leaf, .signature, .candidate, .prototype { font-family: Inconsolata; font-size: 15px; }
		.open { color: #6be4c6; background-color: #1d373f; }
		.details { background-color: #0c1621; padding: 8px; gap: 5px; margin-bottom: 5px; }
		.explain { font-size: 14px; color: #c1d3e2; white-space: normal; flex-shrink: 0; }
		.action.signature { white-space: normal; color: #9ad8ff; background-color: #192c3f; padding: 6px; }
		.action.signature:hover { background-color: #2b5069; }
		.suggestions
		{
			position: absolute; z-index: 20; pointer-events: all;
			width: 410px; max-height: 75%; overflow: scroll; padding: 6px;
			background-color: #152537; color: #e2edf7;
			border: 1px solid #486987; border-radius: 7px;
			box-shadow: 0 6px 20px rgba(0,0,0,0.5);
			.candidate { background-color: transparent; padding: 3px 8px; }
			.candidate:hover { background-color: #355372; }
			.current { color: #081b23; background-color: #68e4c4; }
			.prototype { color: #9ad8ff; margin-top: 5px; padding: 6px; border-top: 1px solid #354c63; white-space: normal; flex-shrink: 0; }
			.explain { padding: 0 6px; }
			.hint { color: #92adc7; font-size: 12px; padding: 6px; flex-shrink: 0; }
		}
		.signature, .readout { font-family: Inconsolata; font-size: 14px; white-space: normal; }
		.inspect { border-top: 1px solid #354658; }
		.watch { height: 22%; padding: 8px; background-color: #0b141f; border-radius: 5px; }
		.readout { flex-shrink: 0; color: #99c5ef; white-space: pre-wrap; }
		.tabs { overflow: scroll; height: 48px; align-items: center; flex-shrink: 0; gap: 4px; }
		.tab { flex-shrink: 0; border-radius: 4px; background-color: #1e2d3b; }
		.tab .action { background-color: transparent; }
		.tab .tabname { max-width: 170px; }
		.tab .cross { color: #a7bacc; }
		.tab .action:hover { background-color: #32465c; color: white; }
		.tab.selected { background-color: #203d44; border-bottom: 2px solid #6be4c6; color: #82ecd7; }
		.controls, .search { padding: 7px; background-color: #172534; }
		.search .entry { flex-grow: 1; flex-basis: 0; }
		.controls .dim { padding-left: 8px; }
		.area { position: relative; background-color: #0b121c; overflow: hidden; }
		.match { position: absolute; z-index: 1; pointer-events: none; background-color: rgba(57, 173, 255, 0.35); }
		.gutter { background-color: #0e1823; width: 70px; padding: 14px 12px 14px 4px; overflow: hidden; }
		.digits, .code { font-family: Inconsolata; font-weight: 400; white-space: pre; }
		.digits { width: 100%; color: #63839e; text-align: right; flex-shrink: 0; }
		.code { pointer-events: all; padding: 14px; overflow: scroll; align-items: flex-start; color: #e3edf8; cursor: text; }
		.code label { white-space: pre; flex-shrink: 0; }
		&.light .area { background-color: #f2f6fa; }
		&.light .code { color: #162733; }
		.diagnostic { background-color: #16353a; color: #84ecd1; border-radius: 0; padding: 9px 14px; }
		.diagnostic.bad { background-color: #462634; color: #ffb5b8; }
	}
	""";
}
