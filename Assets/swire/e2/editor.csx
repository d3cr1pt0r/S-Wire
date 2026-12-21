// Input stays in the normal game UI. The host sees only explicit tool requests.
public sealed class SW2Action : Sandbox.UI.Label
{
	public Action Run, Context, Middle;
	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e ) { if ( Context!=null ) { e.StopPropagation(); Context(); } }
	protected override void OnMiddleClick( Sandbox.UI.MousePanelEvent e ) { if ( Middle!=null ) { e.StopPropagation(); Middle(); } }
	public void Activate() { if ( Run != null ) Run(); }
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) { Activate(); }
}

public sealed class SW2Divider : Sandbox.UI.Panel
{
	public bool Vertical;
	public Action<int> Adjust;
	float _pending;
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		if ( e.Button!="mouseleft" ) return;
		_pending = 0;
		SetMouseCapture(true);
		e.StopPropagation();
	}
	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		if ( !HasMouseCapture ) return;
		_pending += (Vertical ? e.MouseDelta.x : e.MouseDelta.y)*ScaleFromScreen;
		int delta = (int)_pending;
		_pending -= delta;
		if ( delta!=0 ) Adjust(delta);
	}
	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		if ( HasMouseCapture ) SetMouseCapture(false);
	}
}

public sealed class SW2Status : Sandbox.UI.Label
{
	public string Key;
	public void Refresh( SW2Availability availability )
	{
		Text = availability.Status(Key);
		Classes = "explain availability";
		SetClass("disabled",availability.Disabled(Key));
	}
}

public sealed class SW2UndoSelection
{
	public string Source;
	public int First, Last, Anchor, Edge, Caret;
	public Vector2 Scroll;
}

public sealed class SW2Entry : Sandbox.UI.TextEntry
{
	public SW2Editor Owner;

	// TextEntry records the selection it replaces. For whole-line commands
	// that is a temporary range. Associate the original view with the exact
	// native undo string, without duplicating text or replaying edits.
	public readonly List<SW2UndoSelection> Views = new List<SW2UndoSelection>();
	public override void OnValueChanged()
	{
		base.OnValueChanged();
		if ( Owner?.Code!=this || !CanRedo || Views.Count==0 ) return;
		for ( int i=Views.Count-1; i>=0; i-- )
		{
			var view = Views[i];
			if ( !object.ReferenceEquals(view.Source,Text) ) continue;
			var label = Owner.TextLabel();
			if ( label==null || label.SelectionStart!=view.First || label.SelectionEnd!=view.Last ) continue;
			CaretPosition = view.Caret;
			label.SetSelection(view.Anchor,view.Edge);
			ScrollOffset = view.Scroll;
			return;
		}
	}

	public override void OnKeyTyped( char c )
	{
		if ( Owner?.Code==this && c=='}' && Owner.TypeBrace() ) return;
		base.OnKeyTyped(c);
	}
	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( Owner?.Code!=this ) { base.OnRightClick(e); return; }
		e.StopPropagation();
		Owner.ContextMenu();
	}
	public override string GetClipboardValue( bool cut )
	{
		// Breen exposes native copy events, but no direct system clipboard API.
		if ( Owner?.Code==this && !cut && Owner.TextLabel()?.HasSelection()!=true && Owner.ClipboardText!="" )
			return Owner.ClipboardText;
		string value = base.GetClipboardValue(cut);
		if ( Owner?.Code==this && !string.IsNullOrEmpty(value) ) Owner.ClipboardText = value;
		return value;
	}
	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		if ( Owner == null || SpawnMenuHost.IsOpen ) { base.OnEscape(e); return; }
		e.StopPropagation();
		// Tick can consume the same press before this queued event arrives.
		if ( Input.EscapePressed ) Owner.Escape();
	}
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( !e.HasAlt && Owner != null && Owner.Shortcut( this,e.Button,e.HasCtrl,e.HasShift ) )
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
	Sandbox.UI.Panel _problems;
	Sandbox.UI.Label _toggle, _status, _notice, _inspector, _position, _numbers, _target, _count;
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
	Sandbox.UI.Panel _area, _popup, _match, _goto;
	SW2Entry _line;
	SW2Completion _completion;
	int _selected, _choiceCaret, _overload, _argument, _hintCaret;
	SW2Suggestion _hint;
	string _hintText;
	List<SW2Token> _hintTokens;
	bool _compatible;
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
		Button(bar,"Library",()=>ShowSide(false,_left.HasClass("hidden")));
		Button(bar,"Reference",()=>ShowSide(true,_sidebar.HasClass("hidden")));
		Button(bar,"A−",()=>Resize(-1));
		Button(bar,"A+",()=>Resize(1));
		Button(bar,"Theme",()=>{ Light = !Light; Resize(0); });
		Button(bar,"Preferences",()=>Settings());
		_sizeButton = Button(bar,"Maximize",()=>{ Preferences.Fullscreen = !Preferences.Fullscreen; Layout(); Focus(Code); });
		Button(bar,"Close   Esc",()=>Close(),"close");
		var body = Row(_root,"expand");
		_left = Row(body,"left column");
		var files = Row(_left,"group");
		Button(files,"+ New",()=>BlankTab(),"primary");
		Button(files,"Duplicate",()=>{ Sync(); NewTab("Copy",Active.Code); });
		_name = Entry(_left,"Folder/Name");
		_name.MaxLength = 63;
		var actions = Row(_left,"group");
		Button(actions,"Save",()=>FileAction("Save"));
		Button(actions,"Rename",()=>FileAction("Rename"));
		Button(actions,"Delete",()=>FileAction("Delete"),"danger");
		_filter = Entry(_left,"Find files or examples");
		_filter.Classes = "entry example-search";
		_library = Row(_left,"expand scroll column");
		_leftGrip = Divider(body,true,n=>Preferences.LibraryWidth+=n);
		var main = Row(body,"column expand");
		var strip = Row(main,"group");
		_tabs = Row(strip,"tabs expand");
		Button(strip,"+",()=>BlankTab());
		Button(strip,"Tabs",()=>TabList());
		var controls = Row(main,"group controls");
		Button(controls,"Validate",()=>Jump());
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
		_goto = Row(main,"group search hidden");
		_line = Entry(_goto,"Line number");
		Button(_goto,"Go to line",()=>GoToLine());
		Button(_goto,"×",()=>{ _goto.AddClass("hidden"); Focus(Code); });
		_area = Row(main,"area expand");
		_gutter = Row(_area,"gutter");
		_numbers = Label(_gutter,"","digits");
		_match = Row(_area,"match hidden");
		_popup = Row(_area,"column suggestions hidden");
		_problemGrip = Divider(main,false,n=>Preferences.ProblemHeight-=n);
		var validation = Row(main,"group validation");
		_toggle = Button(validation,"Problems",()=>ToggleProblems());
		_status = Button(validation,"",()=>Jump(),"diagnostic expand");
		_problems = Row(main,"column scroll problems hidden");
		_rightGrip = Divider(body,true,n=>Preferences.ReferenceWidth-=n);
		_sidebar = Row(body,"column right");
		var top = Row(_sidebar,"group");
		_count = Label(top,"","heading expand");
		Button(top,"Collapse",()=>{ _expanded.Clear(); Browse(true); });
		_query = Entry(_sidebar,"Search calls, events, types or help");
		_query.Classes = "entry api-search";
		_results = Row(_sidebar,"scroll column expand");
		Divider(_sidebar,false,n=>Preferences.InspectorHeight-=n);
		Label(_sidebar,"INSPECTOR     /     CONSOLE","heading inspect");
		_watch = Row(_sidebar,"scroll watch column");
		_inspector = Label(_watch,"","readout");
		var footer = Row(_root,"bar footer");
		_notice = Label(footer,"","expand");
		Label(footer,"F1   Help      Ctrl+S   Save      Ctrl+Space   Complete      Ctrl+Enter   Upload","dim");
		Library();
		Switch(Active);
		Layout();
		Resize(0);
		if ( _reference==null )
		{
			_reference = new SW2Reference();
			_reference.Build(SW2Api.Library());
		}
		_refresh = 0;
		PollExtensions(0);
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
		_path = null;
		_submit = null;
		_selectedTab = null;
		_fields.Clear();
		_marks.Clear();
		_markCount = 0;
		_backdrop = null;
		_menu = null;
		Code = null;
		_measure = null;
		_editTicket = 0;
		_completion = null;
		_currentRow = null;
		_hint = null;
		_hintText = null;
		_hintTokens = null;
		_host = null;
		_availability.Clear();
		if ( _window.IsValid() ) _window.Destroy();
		_window = null;
		if ( _tool.IsValid() ) _tool.Closed();
		_tool = null;
	}
	Sandbox.UI.Panel _leftGrip, _rightGrip, _problemGrip, _watch, _selectedTab;
	Sandbox.UI.Label _sizeButton;
	int _width, _height;
	void Layout()
	{
		var p = Preferences;
		p.Clamp();
		_root.SetClass("full",p.Fullscreen);
		_sizeButton.Text = p.Fullscreen ? "Restore" : "Maximize";
		_width = (int)(_root.Box.Rect.Width*_root.ScaleFromScreen);
		_height = (int)(_root.Box.Rect.Height*_root.ScaleFromScreen);
		int width = _width>0 ? _width : 1500;
		int height = _height>0 ? _height : 900;
		// Keep the full toolbar and a useful code column. If both panes cannot
		// fit, temporarily show the last one requested without losing sizes.
		int room = width-660;
		bool left = p.Library, right = p.Reference;
		if ( left && right && room<516 )
		{
			if ( _preferRight ) left = false;
			else right = false;
		}
		int leftWidth = Math.Min(p.LibraryWidth,Math.Max(240,room-(right ? 276 : 8)));
		int rightWidth = Math.Min(p.ReferenceWidth,Math.Max(260,room-(left ? leftWidth+16 : 8)));
		_left.Style.Width = Sandbox.UI.Length.Pixels(leftWidth);
		_sidebar.Style.Width = Sandbox.UI.Length.Pixels(rightWidth);
		_left.SetClass("hidden",!left);
		_leftGrip.SetClass("hidden",!left);
		_sidebar.SetClass("hidden",!right);
		_rightGrip.SetClass("hidden",!right);
		_problems.SetClass("hidden",!p.Problems);
		_problemGrip.SetClass("hidden",!p.Problems);
		_toggle.SetClass("open",p.Problems);
		_problems.Style.Height = Sandbox.UI.Length.Pixels(Math.Min(p.ProblemHeight,Math.Max(96,height-470)));
		_watch.Style.Height = Sandbox.UI.Length.Pixels(Math.Min(p.InspectorHeight,Math.Max(80,height-430)));
		_gutter.SetClass("hidden",!p.LineNumbers);
		_root.SetClass("compact",width<1150);
		_root.SetClass("narrow",width<920);
		_selectedTab = _tabs.Children.FirstOrDefault(x=>x.HasClass("selected"));
		_backup = 1;
		_markCaret = -1;
	}
	bool _preferRight;
	void ShowSide( bool right, bool visible )
	{
		if ( right ) Preferences.Reference = visible;
		else Preferences.Library = visible;
		if ( visible ) _preferRight = right;
		Layout();
		Focus(Code);
	}
	SW2Divider Divider( Sandbox.UI.Panel parent, bool vertical, Action<int> adjust )
	{
		var grip = parent.AddChild<SW2Divider>();
		grip.Classes = vertical ? "divider vertical" : "divider horizontal";
		grip.Vertical = vertical;
		grip.Adjust = amount=>{ adjust(amount); Layout(); };
		return grip;
	}
	void Settings()
	{
		var p = Preferences;
		BeginMenu("Preferences");
		Option("Code theme   ·   "+(Light ? "Light" : "Dark"),()=>{ Light = !Light; Resize(0); Settings(); });
		Option("Font size   ·   "+Font+" px   ·   Smaller",()=>{ Resize(-1); Settings(); });
		Option("Font size   ·   "+Font+" px   ·   Larger",()=>{ Resize(1); Settings(); });
		Setting("Line numbers",p.LineNumbers,()=>p.LineNumbers = !p.LineNumbers);
		Setting("Automatic suggestions",p.AutoComplete,()=>p.AutoComplete = !p.AutoComplete);
		Setting("Parameter hints",p.Hints,()=>p.Hints = !p.Hints);
		Setting("Highlight selected word",p.Occurrences,()=>p.Occurrences = !p.Occurrences);
		Setting("Automatic indentation",p.AutoIndent,()=>p.AutoIndent = !p.AutoIndent);
		Setting("Jump to warnings",p.JumpWarnings,()=>p.JumpWarnings = !p.JumpWarnings);
		Option("Reset preferences and layout",()=>
		{
			Preferences = new SW2Preferences();
			_preferRight = false;
			Light = false;
			Font = 18;
			Resize(0);
			Layout();
		});
		Option("Done",()=>Focus(Code));
		PlaceMenu(true);
	}
	void Setting( string name, bool enabled, Action change )
	{
		Option(name+(enabled ? "   ·   On" : "   ·   Off"),()=>
		{
			change();
			_hintText = null;
			Layout();
			Settings();
		});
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
		if ( action == "Upload" && !Validate() ) { Navigate(Program.Diagnostics.Items[0]); return; }
		bool upload = action=="Upload";
		_tool.Request(Active.Target,action,Active.Revision,upload ? Active.Code : "",upload ? BeginUpload(Active.Target) : 0);
	}
	readonly HashSet<string> _openFolders = new HashSet<string>();
	SW2Entry _path;
	Action _submit;
	void BeginMenu( string title )
	{
		Sync();
		HideMenu();
		Dismiss();
		_backdrop = Button(_root,"",()=>{ HideMenu(); Focus(Code); },"backdrop");
		_menu = Row(_root,"column scroll code-menu workspace-menu");
		Label(_menu,title,"heading explain");
	}
	void Option( string title, Action run )
	{
		var menu = _menu;
		Button(menu,title,()=>
		{
			if ( menu!=_menu || !Visible || SpawnMenuHost.IsOpen ) return;
			HideMenu();
			Focus(Code);
			run();
		},"menu-command");
	}
	void Prompt( string action, string source, string initial )
	{
		BeginMenu(action+(source=="" ? "" : "   ·   "+source));
		_path = Entry(_menu,"Folder/Name");
		_path.Classes = "entry destination";
		_path.MaxLength = 63;
		_path.Text = initial;
		_path.CaretPosition = initial.Length;
		var error = Label(_menu,"Use / for folders","explain");
		var menu = _menu;
		var doc = Active;
		string overwrite = null;
		_submit = ()=>
		{
			if ( _menu!=menu || Active!=doc || !Visible || SpawnMenuHost.IsOpen ) return;
			string path = _path.Text.Trim();
			if ( action=="Save as" )
			{
				if ( !Save(path,"Save",path==overwrite) )
				{
					overwrite = path;
					error.Text = Notice;
					return;
				}
			}
			else if ( !Organize(action,source,path) ) { error.Text = Notice; return; }
			HideMenu();
			if ( path.EndsWith(".cs") ) path = path.Substring(0,path.Length-3);
			Reveal(path);
			if ( action=="New file" ) OpenFile(path);
			else Focus(Code);
		};
		Button(_menu,action,_submit,"primary");
		Option("Cancel",()=>Focus(Code));
		PlaceMenu();
		Focus(_path);
	}
	void Reveal( string path )
	{
		_confirm = "";
		_openFolders.IntersectWith(AllFolders());
		while ( path!="" )
		{
			path = ParentFolder(path);
			if ( path!="" ) _openFolders.Add(path);
		}
		_filter.Text = "";
		Library();
		TabBar();
		_name.Text = Active.Name;
		Message(Notice);
	}
	void BrowserMenu( string path, bool folder )
	{
		string parent = folder ? path : ParentFolder(path);
		string prefix = parent=="" ? "" : parent+"/";
		BeginMenu(folder ? path+"/" : path+".cs");
		if ( !folder )
		{
			Option("Open",()=>OpenFile(path));
			Option("Open saved copy in new tab",()=>NewTab(path,Files[path]));
			Option("Save active tab here…",()=>Prompt("Save as","",path));
			Option("Copy file",()=>Prompt("Copy file",path,path));
			Option("Move / rename file",()=>Prompt("Move file",path,path));
			Option("Delete file…",()=>DeleteEntry(path,false));
		}
		else
		{
			Option("Save active tab here…",()=>Prompt("Save as","",prefix+Leaf(Active.Name)));
			Option("Move / rename folder",()=>Prompt("Move folder",path,path));
			Option("Delete empty folder…",()=>DeleteEntry(path,true));
		}
		Option("New file",()=>Prompt("New file","",prefix));
		Option("New folder",()=>Prompt("New folder","",prefix));
		PlaceMenu();
	}
	void DeleteEntry( string path, bool folder )
	{
		BeginMenu("Remove "+path+(folder ? "/" : ".cs")+" from the library?");
		Option("Confirm delete",()=>
		{
			if ( Organize(folder ? "Delete folder" : "Delete file",path,"") ) Reveal("");
			else Message(Notice);
		});
		Option("Cancel",()=>Focus(Code));
		PlaceMenu();
	}
	string Leaf( string path ) { return path.Substring(path.LastIndexOf('/')+1); }
	void BrowserRow( string path, bool folder, int depth, bool searching )
	{
		bool open = _openFolders.Contains(path);
		string name = searching ? path : Leaf(path);
		var row = Row(_library,"group browser-row");
		row.Style.PaddingLeft = Sandbox.UI.Length.Pixels(Math.Min(72,depth*13));
		var item = Button(row,folder ? (open ? "−  " : "+  ")+name+"/" : name+".cs",()=>
		{
			if ( !folder ) { OpenFile(path); return; }
			if ( !_openFolders.Remove(path) ) _openFolders.Add(path);
			var offset = _library.ScrollOffset;
			Library();
			_library.ScrollOffset = offset;
		},folder ? "item expand folder" : "item expand file");
		item.Context = ()=>BrowserMenu(path,folder);
		Button(row,"…",item.Context,"more");
	}
	void FolderRows( string parent, List<string> folders, List<string> files, int depth )
	{
		foreach ( var folder in folders )
		{
			if ( ParentFolder(folder)!=parent ) continue;
			BrowserRow(folder,true,depth,false);
			if ( _openFolders.Contains(folder) ) FolderRows(folder,folders,files,depth+1);
		}
		foreach ( var path in files )
			if ( ParentFolder(path)==parent ) BrowserRow(path,false,depth,false);
	}
	void Library()
	{
		_library.DeleteChildren(true);
		_lastFilter = _filter.Text;
		string query = _lastFilter.Trim().ToLower();
		var files = new List<string>();
		foreach ( var path in Files.Keys )
			if ( query=="" || (path+".cs").ToLower().Contains(query) ) files.Add(path);
		files.Sort();
		var local = Row(_library,"group");
		Label(local,"FILES   "+files.Count,"heading expand");
		Button(local,"+ File",()=>Prompt("New file","",""));
		Button(local,"+ Folder",()=>Prompt("New folder","",""));
		if ( query=="" )
		{
			var folders = AllFolders().ToList();
			folders.Sort();
			FolderRows("",folders,files,0);
		}
		else foreach ( var path in files ) BrowserRow(path,false,0,true);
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
			ShowSide(false,true);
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
		Reveal(Active.Name);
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
	SW2Document _shown, _previous;
	string Caption( SW2Document doc, bool compact = false )
	{
		string live = doc.Target.IsValid() ? "  r"+doc.Revision+(doc.PendingUpload ? " ↑" : "") : "";
		string name = compact ? Leaf(doc.Name) : doc.Name;
		string title = name+(doc.File=="" ? "" : ".cs");
		if ( compact && Tabs.Any(x=>x!=doc && Leaf(x.Name)==name && (x.File=="")==(doc.File=="")) )
			title = (Tabs.IndexOf(doc)+1)+"  "+title;
		return (doc.Dirty ? "• " : "")+title+live;
	}
	void TabList()
	{
		BeginMenu("Open tabs   ·   "+Tabs.Count+" / 12");
		foreach ( var tab in Tabs )
		{
			var doc = tab;
			Option((doc==Active ? "›  " : "")+(Tabs.IndexOf(doc)+1)+"   "+Caption(doc),()=>Switch(doc));
		}
		Option("Active tab actions…",()=>TabMenu(Active));
		PlaceMenu();
	}
	void TabMenu( SW2Document doc )
	{
		if ( !Tabs.Contains(doc) ) return;
		BeginMenu(Caption(doc));
		Option("Save",()=>
		{
			if ( doc==Active ) FileAction("Save");
			else if ( doc.File=="" ) { Switch(doc); Prompt("Save as","",doc.Name); }
			else
			{
				if ( SaveDocument(doc,doc.File,"Save",false) ) { TabBar(); Library(); }
				Message(Notice);
			}
		});
		Option("Save as…",()=>{ if ( doc!=Active ) Switch(doc); Prompt("Save as","",doc.Name); });
		Option("Duplicate draft",()=>NewTab("Copy",doc.Code));
		if ( doc.File!="" )
		{
			Option("Reload saved file",()=>ReloadFile(doc,false));
			Option("Copy file path",()=>CopyText(doc.File+".cs"));
		}
		if ( Tabs.Any(x=>x.File!="") )
			Option("Copy all file paths",()=>CopyText(string.Join(";",Tabs.Where(x=>x.File!="").Select(x=>x.File+".cs"))));
		if ( Tabs.IndexOf(doc)>0 ) Option("Move left",()=>MoveTab(doc,-1));
		if ( Tabs.IndexOf(doc)+1<Tabs.Count ) Option("Move right",()=>MoveTab(doc,1));
		Option("Close",()=>Drop(doc));
		if ( Tabs.Count>1 ) Option("Close others",()=>CloseOthers(doc,false));
		PlaceMenu();
	}
	void MoveTab( SW2Document doc, int delta )
	{
		int index = Tabs.IndexOf(doc);
		Tabs.RemoveAt(index);
		Tabs.Insert(index+delta,doc);
		_confirm = "";
		TabBar();
		_backup = 1;
	}
	void ReloadFile( SW2Document doc, bool confirmed )
	{
		if ( !Tabs.Contains(doc) || !Files.ContainsKey(doc.File) ) return;
		if ( doc.Code==Files[doc.File] ) { Message("Already up to date"); return; }
		if ( Active!=doc ) Switch(doc);
		if ( !confirmed && (doc.Dirty || doc.PendingUpload) )
		{
			BeginMenu("Replace edits to "+doc.File+".cs with the saved text?");
			Option("Confirm reload",()=>ReloadFile(doc,true));
			Option("Cancel",()=>Focus(Code));
			PlaceMenu();
			return;
		}
		var edit = new SW2Edit(doc.Code,0,doc.Code.Length);
		edit.Replacement = Files[doc.File];
		edit.Anchor = edit.Edge = 0;
		Apply(edit);
		Validate();
	}
	void CloseOthers( SW2Document keep, bool confirmed )
	{
		int changes = Tabs.Count(x=>x!=keep && (x.Dirty || x.PendingUpload));
		if ( changes>0 && !confirmed )
		{
			BeginMenu("Keep "+Caption(keep)+" and discard changes in "+changes+" other tabs?");
			Option("Discard and close others",()=>CloseOthers(keep,true));
			Option("Cancel",()=>Focus(Code));
			PlaceMenu();
			return;
		}
		if ( keep!=Active ) Switch(keep);
		for ( int i=Tabs.Count-1; i>=0; i-- )
			if ( Tabs[i]!=keep ) RemoveTab(Tabs[i]);
		_confirm = "";
		TabBar();
		_backup = 1;
	}
	void TabBar()
	{
		_tabs.DeleteChildren(true);
		foreach ( var tab in Tabs )
		{
			var doc = tab;
			var group = Row(_tabs,tab == Active ? "tab selected" : "tab");
			if ( doc==Active ) _selectedTab = group;
			var title = Button(group,Caption(doc,true),()=>{ Sync(); Switch(doc); },"tabname");
			title.Context = ()=>TabMenu(doc);
			title.Middle = ()=>Drop(doc);
			Button(group,"×",()=>Drop(doc),"cross");
		}
	}
	void RemoveTab( SW2Document doc )
	{
		Tabs.Remove(doc);
		if ( _previous==doc ) _previous = null;
		if ( _shown==doc ) _shown = null;
		if ( _fields.ContainsKey(doc) )
		{
			_fields[doc].Delete(true);
			_fields.Remove(doc);
		}
	}
	public void Drop( SW2Document doc )
	{
		if ( !Tabs.Contains(doc) ) return;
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
		RemoveTab(doc);
		if ( Active != doc ) { TabBar(); _backup = 1; return; }
		Code = null;
		if ( Tabs.Count == 0 ) Add("Adder",SW2Chip.Example);
		Switch(_previous ?? Tabs[Tabs.Count-1]);
	}
	void BlankTab() { NewTab("Untitled","void OnTick()\n{\n    \n}\n"); }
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
		HideMenu();
		_markCaret = -1;
		Dismiss();
		Message("");
		_editTicket = 0;
		_hintText = null;
		_hintTokens = null;
		if ( _shown!=null && _shown!=doc ) _previous = _shown;
		_shown = doc;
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
			Code.Views.Clear();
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
		_markCaret = -1;
		_problems.DeleteChildren(true);
		_toggle.Text = "Problems";
		_status.SetClass("bad",false);
		_status.SetClass("warn",false);
		_status.Text = "Checking…";
	}
	public void Tick( float dt )
	{
		if ( !Visible ) return;
		if ( _width!=(int)(_root.Box.Rect.Width*_root.ScaleFromScreen) || _height!=(int)(_root.Box.Rect.Height*_root.ScaleFromScreen) ) Layout();
		if ( _selectedTab.IsValid() && _selectedTab.Box.Rect.Width>0 )
		{
			_tabs.ScrollIntoView(_selectedTab.Box.Rect);
			_selectedTab = null;
		}
		if ( Input.EscapePressed && !SpawnMenuHost.IsOpen && (_root.HasFocus || Code.HasFocus || _path?.HasFocus==true ||
			_line.HasFocus || _filter.HasFocus || _name.HasFocus || _find.HasFocus || _replace.HasFocus || _query.HasFocus) ) { Escape(); return; }
		bool edited = Code.Text!=Active.Code;
		if ( _menu.IsValid() && (edited || SpawnMenuHost.IsOpen) ) HideMenu();
		Sync();
		if ( Preferences.AutoComplete && edited && Code.HasFocus && !SpawnMenuHost.IsOpen ) Complete(false);
		else if ( _completion!=null && (edited || _choiceCaret!=Active.Caret || TextLabel()?.HasSelection()==true || SpawnMenuHost.IsOpen ||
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
			var label = TextLabel();
			int offset = label==null ? _caret : SourceOffset(label,_caret);
			for ( int i=0; i<offset && i<Active.Code.Length; i++ )
				if ( Active.Code[i] == '\n' ) { line++; column = 1; } else column++;
			if ( label!=null && label.TextLength!=Code.Text.Length ) column = _caret-NativeOffset(label,offset-column+1)+1;
			_position.Text = "Ln "+line+"    Col "+column;
		}
		PollExtensions(dt);
		UpdateHint();
		if ( CurrentChoice!=null ) PositionPopup();
		if ( !_search.HasClass("hidden") && (_find.HasFocus || _replace.HasFocus) ) ShowMatch();
		else _match.AddClass("hidden");
		ShowMarks();
		_gutter.ScrollOffset = new Vector2(0,Code.ScrollOffset.y);
		bool live = Active.Target.IsValid();
		_target.Text = live ? "Expression 2   /   "+Active.Name+"    r"+Active.Revision+(Active.PendingUpload ? "   ·   Not uploaded" : "") : "Local   /   "+Caption(Active);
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
		bool ok = Program.Analyze(Active.Code);
		_markCaret = -1;
		ShowProblems(Program.Diagnostics);
		Highlight();
		return ok;
	}
	public Sandbox.UI.Label TextLabel()
	{
		foreach ( var child in Code.Children ) if ( child is Sandbox.UI.Label label && label.Text == Code.Text ) return label;
		return null;
	}
	void ToggleProblems()
	{
		Preferences.Problems = !Preferences.Problems;
		Layout();
		Focus(Code);
	}

	// With Unicode text, measuring a native offset requires laying out a
	// prefix. Cache endpoints for scrolling and caret movement in this report.
	readonly Dictionary<int,int> _problemOffsets = new Dictionary<int,int>();
	int ProblemOffset( Sandbox.UI.Label label, int offset )
	{
		if ( label.TextLength==Code.Text.Length ) return offset;
		if ( !_problemOffsets.ContainsKey(offset) ) _problemOffsets[offset] = NativeOffset(label,offset);
		return _problemOffsets[offset];
	}

	void ShowProblems( SW2Diagnostics report )
	{
		_problemOffsets.Clear();
		_problems.DeleteChildren(true);
		_problems.ScrollOffset = Vector2.Zero;
		int count = report.Items.Count;
		_toggle.Text = "Problems  "+count+(report.Truncated ? "+" : "");
		_status.SetClass("bad",report.Errors>0);
		_status.SetClass("warn",count>0 && report.Errors==0);
		if ( count==0 )
		{
			_status.Text = "Ready     "+Program.Fields.Count+" fields     "+Program.Methods.Count+" methods     "+Active.Code.Length+" / 16384 chars";
			Label(_problems,"No problems found","heading");
			return;
		}
		var label = TextLabel();
		foreach ( var problem in report.Items )
		{
			if ( label!=null && label.TextLength!=Code.Text.Length )
				problem.Column = ProblemOffset(label,problem.Start)-ProblemOffset(label,problem.Start-problem.Column+1)+1;
			ProblemRow(problem);
		}
		_status.Text = report.Items[0].Caption;
	}

	void ProblemRow( SW2Problem problem )
	{
		var row = Row(_problems,"group issue");
		Button(row,problem.Caption,()=>Navigate(problem),problem.Warning ? "expand warning" : "expand error");
		if ( problem.Replacement!=null )
			Button(row,problem.Replacement=="" ? "Remove unreachable" : "Insert ;",()=>Fix(problem),"fix");
		Button(row,"Copy",()=>{ if ( Current(problem) ) { CopyText(problem.Caption); Focus(Code); } },"copy");
	}

	bool Current( SW2Problem problem )
	{
		return Visible && _validate<=0 && Code.Text==Program.Diagnostics.Source && Program.Diagnostics.Items.Contains(problem);
	}

	void Jump()
	{
		Dismiss();
		Validate();
		if ( Program.Diagnostics.Items.Count>0 && (Preferences.JumpWarnings || Program.Diagnostics.Errors>0) ) Navigate(Program.Diagnostics.Items[0]);
		else Focus(Code);
	}

	void Navigate( SW2Problem problem )
	{
		if ( !Current(problem) ) return;
		var label = TextLabel();
		if ( label==null ) return;
		Dismiss();
		Focus(Code);
		int first = ProblemOffset(label,problem.Start);
		Code.CaretPosition = first;
		label.SetSelection(ProblemOffset(label,problem.End),first);
		label.ScrollToCaret();
	}

	void Fix( SW2Problem problem )
	{
		if ( !Current(problem) || TextLabel()==null ) return;
		var edit = new SW2Edit(Code.Text,problem.Start,problem.End);
		edit.Replacement = problem.Replacement;
		edit.Anchor = edit.Edge = problem.Start+edit.Replacement.Length;
		Apply(edit);
		Validate();
	}
	string ColoredSource()
	{
		var parts = new List<string>();
		parts.Add("[code][font=Inconsolata]");
		Highlight(parts);
		parts.Add("[/font][/code]");
		return string.Join("",parts);
	}
	void Highlight( List<string> parts = null )
	{
		var label = TextLabel();
		if ( label == null || Program == null || Program.Diagnostics.Source!=Code.Text ) return;
		label.ClearStyleSpans();
		var colors = new Dictionary<string,Sandbox.UI.Styles>();
		int last = 0;
		int copied = 0;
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
			if ( text[0] == '"' ) color = Light ? "#9a4516" : "#ffbc82";
			else if ( SW2Compiler.Kind(text) != "" || " Input Output Persist Local ".Contains(" "+text+" ") ) color = Light ? "#006965" : "#67e6cb";
			else if ( " for if else while break continue return var new true false ".Contains(" "+text+" ") ) color = Light ? "#7a2eb0" : "#d8a4ff";
			else if ( SW2Compiler.Digit(text[0]) ) color = Light ? "#195fb8" : "#8bc6ff";
			else if ( SW2Compiler.Letter(text[0]) && last<Code.Text.Length && Code.Text[last]=='(' ) color = Light ? "#815917" : "#ffe097";
			if ( color != "" )
			{
				Span(label,colors,token.Start,last,color);
				if ( parts!=null )
				{
					parts.Add(Code.Text.Substring(copied,token.Start-copied));
					parts.Add("[color="+color+"]"+text+"[/color]");
					copied = last;
				}
			}
		}
		if ( last<Code.Text.Length && Code.Text.Substring(last).Trim().StartsWith("/") ) Span(label,colors,last,Code.Text.Length,Light ? "#526876" : "#849fae");
		if ( parts!=null ) parts.Add(Code.Text.Substring(copied));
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
	readonly SW2Availability _availability = new SW2Availability();
	Connection _host;
	float _refresh;
	string _shownExtensions;

	void PollExtensions( float dt )
	{
		if ( _host!=Connection.Host )
		{
			_host = Connection.Host;
			_refresh = 0;
			_availability.Clear();
		}
		_refresh -= dt;
		if ( !Networking.IsHost || _refresh<=0 ) _availability.Tick(dt,Networking.IsHost);
		if ( _refresh<=0 )
		{
			_refresh = Networking.IsHost ? 0.5f : 2;
			if ( !Networking.IsHost && _tool.IsValid() && _host!=null )
			{
				_availability.Request(++_ticket);
				_tool.ReadExtensions(_ticket);
			}
		}
		if ( _shownExtensions==_availability.Enabled ) return;
		_shownExtensions = _availability.Enabled;
		foreach ( var label in _root.Descendants.OfType<SW2Status>() ) label.Refresh(_availability);
	}

	public void ReceiveExtensions( int ticket, string enabled )
	{
		if ( Visible && !Networking.IsHost && _host!=null && _host==Connection.Host )
			_availability.Receive(ticket,enabled);
	}

	void Availability( Sandbox.UI.Panel parent, string key )
	{
		if ( _availability.Status(key)=="" ) return;
		var label = parent.AddChild<SW2Status>();
		label.Key = key;
		label.Refresh(_availability);
	}

	void ContextHelp()
	{
		var selection = Selection();
		if ( selection==null ) return;
		string text = Code.Text;
		int first = selection.Start, last = selection.End;
		if ( first==last )
		{
			while ( first>0 && SW2Completion.Identifier(text[first-1]) ) first--;
			while ( last<text.Length && SW2Completion.Identifier(text[last]) ) last++;
		}
		string word = text.Substring(first,last-first).Trim();
		var choice = CurrentChoice;
		if ( selection.Start==selection.End && _completion!=null && choice!=null ) word = choice.Name;
		else
		{
			choice = null;
			if ( (word=="MathF" || word=="Math" || word=="Vector2" || word=="Vector3") && last<text.Length && text[last]=='.' )
			{
				first = ++last;
				while ( last<text.Length && SW2Completion.Identifier(text[last]) ) last++;
				word = text.Substring(first,last-first);
			}
			if ( word!="" && !SW2Compiler.Digit(word[0]) )
			{
				var probe = new SW2Completion();
				probe.Collect(_reference,text,last,true,null,true);
				choice = probe.Choices.FirstOrDefault(x=>x.Overloads.Count>0);
			}
			string key = word.ToLower();
			if ( selection.Start==selection.End && choice==null && _hint!=null && !_reference.Topics.Any(x=>x.Key==key) )
			{
				choice = _hint;
				word = choice.Name;
			}
		}
		if ( word=="" ) { Message("Select a call or event, or place the caret on its name."); return; }
		Dismiss();
		ShowSide(true,true);
		_query.Text = word;
		Browse(false,choice,true);
	}

	void Browse( bool collapse, SW2Suggestion choice = null, bool context = false )
	{
		_lastQuery = _query.Text;
		string query = _lastQuery.Trim().ToLower();
		_results.DeleteChildren(true);
		int calls = 0, events = 0;
		if ( choice!=null && choice.Overloads.Count>0 )
		{
			// F1 shows only signatures available on this receiver or qualifier.
			Label(_results,choice.Name,"heading");
			Related(_results,choice.Name.ToLower());
			string previous = "";
			foreach ( var call in choice.Overloads )
			{
				if ( previous!=call.Note ) Label(_results,call.Note,"explain");
				previous = call.Note;
				var sig = call.Signature;
				if ( sig==null ) Label(_results,call.Detail,"prototype explain");
				else
				{
					Availability(_results,sig.Extension);
					Button(_results,call.Detail+"   ·   "+sig.BaseCost+" base ops",()=>AddCall(sig),"signature");
				}
			}
			_count.Text = "Context help";
			_results.ScrollOffset = Vector2.Zero;
			return;
		}
		bool exact = context && _reference.Topics.Any(x=>x.Key==query);
		var names = new List<string>(_reference.Groups.Keys);
		names.Remove("Events");
		names.Sort();
		names.Insert(0,"Events");
		foreach ( var group in names )
		{
			var matches = new List<SW2Topic>();
			foreach ( var topic in _reference.Groups[group] )
				if ( exact ? topic.Key==query : query=="" || topic.Search.Contains(query) ) matches.Add(topic);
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
				Availability(details,SW2Availability.EventKey(handler.Name));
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
				Availability(details,sig.Extension);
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
		var label = TextLabel();
		if ( label==null ) return;
		string before = Active.Code.Substring(0,SourceOffset(label,Active.Caret));
		// Inserting from the middle of a method must not nest a callback.
		var context = new SW2Compiler();
		bool outside = context.InspectPrefix(before) && !context.InBody;
		string header = handler.Declaration;
		if ( outside && before.EndsWith("void ") ) header = header.Substring(5);
		else if ( !outside || before.TrimEnd().Length>0 && !before.EndsWith("\n") )
		{
			Code.CaretPosition = label.TextLength;
			header = "\n\n"+header;
		}
		Insert(header+"\n{\n    \n}\n",3);
	}

	void AddCall( SW2Signature sig )
	{
		Sync();
		var label = TextLabel();
		if ( label==null ) return;
		int at = SourceOffset(label,Active.Caret);
		string before = Active.Code.Substring(0,at).TrimEnd();
		bool member = before.EndsWith(".");
		string name = sig.DisplayName;
		if ( member && name.StartsWith("Math.") ) name = name.Substring(5);
		bool receiver = member && !before.EndsWith("Math.") && !before.EndsWith("MathF.") &&
			!before.EndsWith("Vector2.") && !before.EndsWith("Vector3.");
		if ( !Active.Code.Substring(at).TrimStart().StartsWith("(") )
			name += sig.Args.Length==(receiver ? 1 : 0) ? "()" : "(";
		Insert(name);
	}

	void Dismiss()
	{
		_completion = null;
		_currentRow = null;
		_hint = null;
		_popup.AddClass("hidden");
		_popup.DeleteChildren(true);
	}

	public void Complete( bool manual = true )
	{
		Sync();
		var previous = _completion;
		Dismiss();
		var label = TextLabel();
		if ( label==null || label.HasSelection() ) return;
		var completion = new SW2Completion();
		completion.Collect(_reference,Active.Code,SourceOffset(label,Active.Caret),manual,previous);
		if ( completion.Choices.Count==0 )
		{
			if ( manual ) Message("No completions at the caret");
			return;
		}
		_completion = completion;
		_choiceCaret = Active.Caret;
		_selected = _overload = 0;
		ShowChoices();
	}

	void UpdateHint()
	{
		if ( !Preferences.Hints || _completion!=null || _menu.IsValid() || SpawnMenuHost.IsOpen ||
			(!Transient && !Code.HasFocus && !_popup.HasHovered) || TextLabel()?.HasSelection()==true )
		{
			if ( _hint!=null ) Dismiss();
			return;
		}
		if ( _hintText==Active.Code && _hintCaret==Active.Caret ) return;
		if ( _hintText!=Active.Code ) _hintTokens = null;
		_hintText = Active.Code;
		_hintCaret = Active.Caret;
		if ( _hint!=null ) Dismiss();
		var label = TextLabel();
		if ( label==null || Active.Caret==0 ) return;
		var probe = new SW2Completion();
		if ( _hintTokens==null ) _hintTokens = SW2Compiler.DraftTokens(Active.Code);
		_hint = probe.Hint(_reference,Active.Code,SourceOffset(label,Active.Caret),_hintTokens);
		if ( _hint==null ) return;
		_argument = probe.Argument;
		_overload = probe.Best;
		_compatible = probe.Compatible;
		ShowChoices();
	}

	SW2Suggestion CurrentChoice => _hint ?? _completion?.Choices[_selected];

	void Cycle( SW2Suggestion choice, int step )
	{
		if ( choice!=CurrentChoice || choice.Overloads.Count<2 ) return;
		int count = choice.Overloads.Count;
		_overload = (_overload+count+step)%count;
		Focus(Code);
		ShowChoices();
	}

	// A short code pane may not fit six candidates and the overload details.
	// Keep the chosen row visible when the popup first lays out or resizes.
	Sandbox.UI.Panel _currentRow;
	float _popupHeight;
	void ShowChoices()
	{
		var state = _completion;
		var choice = CurrentChoice;
		_currentRow = null;
		_popupHeight = 0;
		_popup.DeleteChildren(true);
		_popup.RemoveClass("hidden");
		_popup.ScrollOffset = Vector2.Zero;
		if ( state!=null )
		{
			var choices = state.Choices;
			float height = _area.Box.Rect.Height*_area.ScaleFromScreen;
			int rows = height<=0 ? 6 : Math.Clamp((int)((height*0.75f-140f)/26f),1,6);
			int start = Math.Max(0,Math.Min(_selected-Math.Min(2,rows/2),choices.Count-rows));
			for ( int i=start; i<Math.Min(start+rows,choices.Count); i++ )
			{
				int index = i;
				var row = Button(_popup,choices[i].Name,()=>Accept(state,index),i==_selected ? "candidate current" : "candidate");
				if ( i==_selected ) _currentRow = row;
			}
		}
		var calls = choice.Overloads;
		var call = calls.Count==0 ? null : calls[_overload];
		var title = Label(_popup,call?.Detail ?? choice.Detail,"prototype");
		if ( _hint!=null )
		{
			if ( _argument<call.Parameters.Count )
			{
				int start = title.Text.IndexOf('(')+1;
				for ( int i=0; i<_argument; i++ ) start += call.Parameters[i].Length+2;
				Span(title,new Dictionary<string,Sandbox.UI.Styles>(),start,start+call.Parameters[_argument].Length,"#ffcf6a");
				Label(_popup,"Argument "+(_argument+1)+" of "+call.Parameters.Count+"   ·   "+call.Parameters[_argument],"argument");
			}
			else if ( call.Parameters.Count==0 ) Label(_popup,"No arguments","argument");
			else Label(_popup,"Extra argument "+(_argument+1),"argument");
			if ( !_compatible ) Label(_popup,"No matching overload yet","explain");
		}
		if ( calls.Count>1 )
		{
			var row = Row(_popup,"group");
			Button(row,"‹",()=>Cycle(choice,-1),"cycle");
			Label(row,"Overload "+(_overload+1)+" / "+calls.Count,"explain");
			Button(row,"›",()=>Cycle(choice,1),"cycle");
			Label(row,"Ctrl+Shift+↑ ↓","dim");
		}
		Availability(_popup,call?.Extension ?? choice.Extension);
		string note = call?.Note ?? choice.Note;
		if ( note!="" ) Label(_popup,note,"explain");
		Label(_popup,(state==null ? "" : (_selected+1)+" / "+state.Choices.Count+"    ↑ ↓  Choose    Tab  Insert    ")+"F1  Help    Esc  Dismiss","hint");
		PositionPopup();
	}

	void PositionPopup()
	{
		if ( _area.Box.Rect.Width<=0 ) return;
		var label = TextLabel();
		if ( label==null ) return;
		var caret = label.GetCaretRect(Code.CaretPosition);
		var area = _area.Box.Rect;
		bool outside = caret.Bottom<=area.Top || caret.Top>=area.Bottom || caret.Left>area.Right || caret.Right<Code.Box.Rect.Left;
		_popup.SetClass("hidden",outside);
		if ( outside ) return;
		float scale = _area.ScaleFromScreen;
		float x = (caret.Left-area.Left)*scale;
		float y = (caret.Top-area.Top)*scale;
		float width = Math.Min(410f,area.Width*scale-8f);
		float height = _popup.Box.Rect.Height*scale;
		if ( _currentRow.IsValid() && _currentRow.Box.Rect.Height>0 && height!=_popupHeight )
		{
			_popup.ScrollIntoView(_currentRow.Box.Rect);
			_popupHeight = height;
		}
		float top = y+caret.Height*scale+4f;
		if ( top+height>area.Height*scale && y>height ) top = y-height-4f;
		_popup.Style.Width = Sandbox.UI.Length.Pixels(Math.Max(0f,width));
		_popup.Style.Left = Sandbox.UI.Length.Pixels(Math.Clamp(x,0f,Math.Max(0f,area.Width*scale-width-4f)));
		_popup.Style.Top = Sandbox.UI.Length.Pixels(Math.Clamp(top,0f,Math.Max(0f,area.Height*scale-height-4f)));
	}

	void Accept( SW2Completion state, int index )
	{
		if ( state==null || state!=_completion ) return;
		Dismiss();
		var label = TextLabel();
		if ( state.Source!=Code.Text || _choiceCaret!=Code.CaretPosition || label==null || label.HasSelection() ) return;
		var choice = state.Choices[index];
		var edit = new SW2Edit(state.Source,state.Start,state.End);
		edit.Replacement = choice.Insert;
		edit.Anchor = edit.Edge = edit.Start+choice.Insert.Length-choice.Back;
		Focus(Code);
		Apply(edit);
	}

	public void Insert( string text, int back = 0 )
	{
		if ( CurrentChoice!=null ) Dismiss();
		Focus(Code);
		Code.InsertText(text);
		if ( back>0 ) Code.CaretPosition = Math.Max(0,Code.CaretPosition-back);
		Sync();
	}
	void Search()
	{
		_goto.AddClass("hidden");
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
		return NativeLength(Code.Text.Substring(0,offset));
	}
	int NativeLength( string text )
	{
		if ( _measure==null ) _measure = Label(_root,"","hidden");
		_measure.Text = text;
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
		if ( _menu.IsValid() ) { HideMenu(); Focus(Code); }
		else if ( CurrentChoice!=null )
		{
			Dismiss();
			// Suppress the enclosing call tip until the next edit or move.
			if ( _hintText!=Code.Text ) _hintTokens = null;
			_hintText = Code.Text;
			_hintCaret = Code.CaretPosition;
		}
		else if ( !_goto.HasClass("hidden") ) { _goto.AddClass("hidden"); Focus(Code); }
		else if ( !_search.HasClass("hidden") ) { _search.AddClass("hidden"); Focus(Code); }
		else Close();
	}
	readonly SW2Brackets _brackets = new SW2Brackets();
	readonly List<Sandbox.UI.Panel> _marks = new List<Sandbox.UI.Panel>();
	List<int> _occurrences;
	int _markCount, _markCaret = -1, _markStart = -1, _markEnd = -1;
	Rect _markRect, _markView;
	int _markFont;

	void ScanBrackets()
	{
		if ( _brackets.Source==Code.Text ) return;
		_brackets.Scan(Code.Text);
		_markCaret = -1;
	}

	void Mark( Sandbox.UI.Label label, int start, int length, string css )
	{
		var a = label.GetCaretRect(start);
		var view = Code.Box.Rect;
		if ( a.Bottom<=view.Top || a.Top>=view.Bottom || a.Left>=view.Right ) return;
		var b = label.GetCaretRect(start+length);
		float left = Math.Max(a.Left,view.Left);
		float right = Math.Min(length==0 ? a.Left+6 : b.Left,view.Right);
		if ( right<=left || a.Top!=b.Top ) return;
		if ( _marks.Count==_markCount ) _marks.Add(Row(_area,"match"));
		var mark = _marks[_markCount++];
		mark.Classes = "match "+css;
		var area = _area.Box.Rect;
		float scale = _area.ScaleFromScreen;
		mark.Style.Left = Sandbox.UI.Length.Pixels((left-area.Left)*scale);
		mark.Style.Top = Sandbox.UI.Length.Pixels((a.Top-area.Top)*scale);
		mark.Style.Width = Sandbox.UI.Length.Pixels((right-left)*scale);
		mark.Style.Height = Sandbox.UI.Length.Pixels(a.Height*scale);
	}

	// Source ranges can cross several unwrapped lines. Use the same native
	// caret geometry and clipped overlay pool as bracket and word matches.
	void Underline( Sandbox.UI.Label label, SW2Problem problem )
	{
		int start = problem.Start;
		int native = ProblemOffset(label,start);
		string css = problem.Warning ? "warning" : "error";
		if ( start==problem.End ) { Mark(label,native,0,css); return; }
		if ( label.GetCaretRect(ProblemOffset(label,problem.End)).Bottom<=_markView.Top ) return;
		while ( start<problem.End )
		{
			if ( label.GetCaretRect(native).Top>=_markView.Bottom ) break;
			int end = Code.Text.IndexOf('\n',start,problem.End-start);
			if ( end<0 ) end = problem.End;
			int length = end-start;
			if ( length>0 )
			{
				if ( label.TextLength!=Code.Text.Length ) length = NativeLength(Code.Text.Substring(start,length));
				Mark(label,native,length,css);
			}
			start = end+1;
			native += length+1;
		}
	}

	void ShowMarks()
	{
		var label = TextLabel();
		if ( label==null || Code.Box.Rect.Width<=0 ) return;
		ScanBrackets();
		int caret = Code.CaretPosition;
		int start = label.SelectionStart, end = label.SelectionEnd;
		var rect = label.GetCaretRect(caret);
		bool changed = caret!=_markCaret || start!=_markStart || end!=_markEnd;
		if ( !changed && rect==_markRect && Code.Box.Rect==_markView && Font==_markFont ) return;
		_markCaret = caret;
		_markStart = start;
		_markEnd = end;
		_markRect = rect;
		_markView = Code.Box.Rect;
		_markFont = Font;
		int previous = _markCount;
		_markCount = 0;
		if ( start!=end && Preferences.Occurrences )
		{
			if ( changed )
			{
				int first = SourceOffset(label,Math.Min(start,end));
				int last = first+label.GetSelectedText().Length;
				_occurrences = SW2Brackets.Others(Code.Text,first,last);
				// Matches are ASCII words. Measure only the gaps between them
				// once, even when the file contains multi-unit graphemes.
				if ( label.TextLength!=Code.Text.Length )
				{
					int source = 0, native = 0;
					for ( int i=0; i<_occurrences.Count; i++ )
					{
						int next = _occurrences[i];
						native += NativeLength(Code.Text.Substring(source,next-source));
						_occurrences[i] = native;
						source = next;
					}
				}
			}
			// The match list is ordered. Skip rows above the viewport.
			int low = 0, high = _occurrences.Count;
			while ( low<high )
			{
				int mid = (low+high)/2;
				if ( label.GetCaretRect(_occurrences[mid]).Bottom<=_markView.Top ) low = mid+1;
				else high = mid;
			}
			for ( int i=low; i<_occurrences.Count; i++ )
			{
				int pos = _occurrences[i];
				if ( label.GetCaretRect(pos).Top>=_markView.Bottom ) break;
				Mark(label,pos,Math.Abs(end-start),"occurrence");
			}
		}
		else
		{
			int at = SourceOffset(label,caret)-1;
			if ( _brackets.Match(at)<0 ) at++;
			int other = _brackets.Match(at);
			if ( other>=0 )
			{
				Mark(label,NativeOffset(label,at),1,"pair");
				Mark(label,NativeOffset(label,other),1,"pair");
			}
		}
		if ( _validate<=0 && Program.Diagnostics.Source==Code.Text )
			foreach ( var problem in Program.Diagnostics.Items ) Underline(label,problem);
		for ( int i=_markCount; i<previous; i++ ) _marks[i].AddClass("hidden");
	}

	SW2Edit Selection()
	{
		var label = TextLabel();
		if ( label==null ) return null;
		label.ShouldDrawSelection = true;
		bool selected = label.SelectionStart!=label.SelectionEnd;
		int anchor = selected ? label.SelectionStart : Code.CaretPosition;
		int edge = selected ? label.SelectionEnd : anchor;
		int start = SourceOffset(label,Math.Min(anchor,edge));
		int end = start+(selected ? label.GetSelectedText().Length : 0);
		return anchor>edge ? new SW2Edit(Code.Text,end,start) : new SW2Edit(Code.Text,start,end);
	}

	void Apply( SW2Edit edit )
	{
		if ( edit.Warning!=null ) Message(edit.Warning);
		if ( edit.Replacement==null ) return;
		string original = edit.Slice();
		if ( edit.Replacement==original ) return;
		if ( Code.Text.Length+edit.Replacement.Length-(edit.End-edit.Start)>Code.MaxLength )
		{
			Message("Edit exceeds the source limit");
			return;
		}
		var label = TextLabel();
		int anchor = label.SelectionStart, edge = label.SelectionEnd;
		var scroll = Code.ScrollOffset;
		int previousCaret = Code.CaretPosition;
		int first = NativeOffset(label,edit.Start);
		int last = NativeOffset(label,edit.End);
		label.SetSelection(first,last);
		if ( label.GetSelectedText()!=original )
		{
			label.SetSelection(anchor,edge);
			// A detached field has no rendered lines for native range edits.
			if ( Transient && label.Box.Rect.Width<=0 )
			{
				Code.Text = Code.Text.Substring(0,edit.Start)+edit.Replacement+Code.Text.Substring(edit.End);
				Code.CaretPosition = NativeOffset(label,edit.Edge);
				Sync();
				return;
			}
			Message("Cannot select this range");
			return;
		}
		if ( edit.Copy!=null ) CopyText(edit.Copy);
		if ( anchor!=first || edge!=last )
		{
			var view = new SW2UndoSelection();
			view.Source = Code.Text;
			// Native Undo restores an insertion with selection (0,0),
			// regardless of the actual insertion caret.
			view.First = first==last ? 0 : first;
			view.Last = first==last ? 0 : last;
			view.Caret = previousCaret;
			view.Anchor = anchor;
			view.Edge = edge;
			view.Scroll = scroll;
			// Native TextEntry retains up to 200 edits per field.
			if ( Code.Views.Count>=200 ) Code.Views.RemoveAt(0);
			Code.Views.Add(view);
		}
		if ( first==last ) Code.CaretPosition = first;
		Insert(edit.Replacement);
		int caret = NativeOffset(label,edit.Edge);
		Code.CaretPosition = caret;
		label.SetSelection(NativeOffset(label,edit.Anchor),caret);
		Code.ScrollOffset = scroll;
		Sync();
	}

	public bool TypeBrace()
	{
		if ( !Preferences.AutoIndent || !Visible || SpawnMenuHost.IsOpen ) return false;
		var edit = Selection();
		if ( edit==null ) return false;
		edit.TypeBrace();
		if ( edit.Replacement==null ) return false;
		Apply(edit);
		return true;
	}

	void Command( string command )
	{
		Dismiss();
		Focus(Code);
		if ( command=="Undo" ) { Code.Undo(); Sync(); return; }
		if ( command=="Redo" ) { Code.Redo(); Sync(); return; }
		var edit = Selection();
		if ( edit==null ) return;
		if ( command=="Select all" )
		{
			var label = TextLabel();
			Code.CaretPosition = label.TextLength;
			label.SetSelection(0,label.TextLength);
			return;
		}
		if ( command=="Copy" ) { CopyText(edit.Slice()); return; }
		if ( command=="Copy with BBCode colors" )
		{
			if ( Code.Text!=Active.Code || _validate>0 ) Validate();
			CopyText(ColoredSource());
			return;
		}
		if ( command=="Paste" )
		{
			if ( string.IsNullOrEmpty(ClipboardText) ) { Message("Use Ctrl+V to paste from the system clipboard"); return; }
			edit.Replacement = ClipboardText;
			edit.Anchor = edit.Edge = edit.Start+ClipboardText.Length;
		}
		else if ( command=="Delete" || command=="Cut" )
		{
			if ( command=="Cut" ) edit.Copy = edit.Slice();
			edit.Replacement = "";
			edit.Anchor = edit.Edge = edit.Start;
		}
		else if ( command=="Duplicate" ) edit.Duplicate();
		else if ( command=="Cut line" || command=="Delete line" ) edit.RemoveLine(command=="Cut line");
		else edit.Block(command);
		Apply(edit);
	}

	public string ClipboardText = "";
	void CopyText( string text )
	{
		if ( string.IsNullOrEmpty(text) ) return;
		ClipboardText = text;
		Message("Copied in E2   ·   Shift+Insert to paste   ·   Ctrl+C with no selection to copy to system");
	}

	Sandbox.UI.Panel _menu, _backdrop;
	void HideMenu()
	{
		_path = null;
		_submit = null;
		if ( _menu.IsValid() ) _menu.Delete(true);
		if ( _backdrop.IsValid() ) _backdrop.Delete(true);
		_backdrop = null;
		_menu = null;
	}

	void MenuItem( string command, string keys = "" )
	{
		var menu = _menu;
		var row = Row(menu,"menu-row");
		Button(row,command,()=>
		{
			if ( _menu!=menu || !Visible || SpawnMenuHost.IsOpen ) return;
			HideMenu();
			Command(command);
		},"menu-command");
		if ( keys!="" ) Label(row,keys,"keys");
	}

	public void ContextMenu()
	{
		if ( !Visible || SpawnMenuHost.IsOpen ) return;
		HideMenu();
		Dismiss();
		Focus(Code);
		var edit = Selection();
		if ( edit==null ) return;
		bool selected = edit.Start!=edit.End;
		_backdrop = Button(_root,"",()=>{ HideMenu(); Focus(Code); },"backdrop");
		_menu = Row(_root,"column scroll code-menu");
		if ( Code.CanUndo ) MenuItem("Undo","Ctrl+Z");
		if ( Code.CanRedo ) MenuItem("Redo","Ctrl+Y");
		if ( selected ) { MenuItem("Cut","Shift+Del"); MenuItem("Copy","Ctrl+Ins"); }
		MenuItem("Paste","Shift+Ins");
		if ( selected ) MenuItem("Delete","Del");
		MenuItem("Select all","Ctrl+A");
		MenuItem("Duplicate","Ctrl+D");
		MenuItem("Cut line","Ctrl+L");
		MenuItem("Delete line","Ctrl+Shift+L");
		MenuItem("Indent","Ctrl+I");
		MenuItem("Outdent","Ctrl+O");
		MenuItem("Comment block","Ctrl+K");
		MenuItem("Uncomment block","Ctrl+Shift+K");
		if ( selected ) { MenuItem("Comment selection"); MenuItem("Uncomment selection"); }
		MenuItem("Comment lines");
		MenuItem("Uncomment lines");
		MenuItem("Copy with BBCode colors");
		PlaceMenu();
	}
	void PlaceMenu( bool settings = false )
	{
		var pos = _root.MousePosition*_root.ScaleFromScreen;
		float w = _root.Box.Rect.Width*_root.ScaleFromScreen;
		float h = _root.Box.Rect.Height*_root.ScaleFromScreen;
		bool workspace = _menu.HasClass("workspace-menu");
		float height = Math.Min(h-8f,workspace ? 40f+_menu.ChildrenCount*34f : 16f+_menu.ChildrenCount*32f);
		float width = workspace ? 388f : 300f;
		if ( settings ) pos = new Vector2(w-width-12f,62f);
		_menu.Style.Height = Sandbox.UI.Length.Pixels(Math.Max(0f,height));
		_menu.Style.Left = Sandbox.UI.Length.Pixels(Math.Clamp(pos.x,0f,Math.Max(0f,w-width)));
		_menu.Style.Top = Sandbox.UI.Length.Pixels(Math.Clamp(pos.y,0f,Math.Max(0f,h-height-4f)));
	}

	void GoToLine()
	{
		int line;
		if ( !int.TryParse(_line.Text,out line) || line<1 ) { Message("Enter a line number starting at 1"); return; }
		int pos = 0;
		while ( --line>0 )
		{
			pos = Code.Text.IndexOf('\n',pos)+1;
			if ( pos==0 ) { Message("Line is beyond the end of the program"); return; }
		}
		var label = TextLabel();
		if ( label==null ) return;
		_goto.AddClass("hidden");
		Focus(Code);
		Code.CaretPosition = NativeOffset(label,pos);
		label.SetSelection(Code.CaretPosition,Code.CaretPosition);
		label.ScrollToCaret();
	}

	void Indent( bool outdent )
	{
		if ( outdent || TextLabel()?.HasSelection()==true ) Command(outdent ? "Outdent" : "Indent");
		else if ( Code.Text.Length+4>Code.MaxLength ) Message("Indentation exceeds the source limit");
		else Insert("    ");
	}

	public bool Shortcut( SW2Entry field, string button, bool ctrl, bool shift = false )
	{
		if ( !Visible || SpawnMenuHost.IsOpen || field.Owner != this || field.Multiline && field!=Code ) return false;
		button = button.ToLower();
		if ( field==_path && button!="escape" )
		{
			if ( button!="enter" ) return false;
			_submit();
			return true;
		}
		if ( button!="escape" ) HideMenu();
		// Text input and a completion key can arrive before the next editor tick.
		if ( field==Code && _completion!=null && !ctrl && button!="escape" )
		{
			if ( _popup.HasClass("hidden") || shift && button=="tab" || TextLabel()?.HasSelection()==true ) Dismiss();
			else if ( Code.Text!=_completion.Source ) Complete(false);
			else if ( Code.CaretPosition!=_choiceCaret ) Dismiss();
		}
		if ( button == "escape" ) Escape();
		else if ( ctrl && shift && button=="s" ) Prompt("Save as","",Active.Name);
		else if ( ctrl && button == "s" ) FileAction("Save");
		else if ( ctrl && button == "f" ) Search();
		else if ( ctrl && button == "enter" ) Send("Upload");
		else if ( field==_line && button=="enter" ) GoToLine();
		else if ( (field==_find || field==_replace) && button=="enter" ) Find(false);
		else if ( field == _name && button == "enter" ) FileAction("Save");
		else if ( field != Code ) return false;
		else if ( !ctrl && button=="f1" ) ContextHelp();
		else if ( ctrl && shift && (button=="up" || button=="down") && CurrentChoice?.Overloads.Count>1 )
			Cycle(CurrentChoice,button=="up" ? -1 : 1);
		else if ( ctrl && button=="space" ) Complete(true);
		else if ( ctrl && button=="h" ) { Search(); if ( _find.Text!="" ) Focus(_replace); }
		else if ( ctrl && button=="g" )
		{
			Dismiss();
			_search.AddClass("hidden");
			_goto.RemoveClass("hidden");
			_line.Text = "";
			Focus(_line);
		}
		else if ( ctrl && button=="b" ) Jump();
		else if ( ctrl && button=="q" ) Close();
		else if ( ctrl && button=="t" ) BlankTab();
		else if ( ctrl && button=="w" ) Drop(Active);
		else if ( ctrl && (button=="pageup" || button=="pagedown" || button=="pgup" || button=="pgdn") )
		{
			Sync();
			int delta = button.EndsWith("up") ? -1 : 1;
			Switch(Tabs[(Tabs.IndexOf(Active)+Tabs.Count+delta)%Tabs.Count]);
		}
		else if ( ctrl && button=="insert" ) Command("Copy");
		else if ( !ctrl && shift && button=="insert" ) Command("Paste");
		else if ( !ctrl && shift && button=="delete" ) Command("Cut");
		else if ( ctrl && button=="d" ) Command("Duplicate");
		else if ( ctrl && button=="k" ) Command(shift ? "Uncomment block" : "Comment block");
		else if ( ctrl && button=="l" ) Command(shift ? "Delete line" : "Cut line");
		else if ( ctrl && (button=="i" || button=="o" || button=="tab") )
			Indent((button!="i")!=shift);
		else if ( ctrl && (button=="up" || button=="down") )
		{
			var label = TextLabel();
			if ( label!=null ) Code.ScrollOffset += new Vector2(0,(button=="up" ? -1 : 1)*label.GetCaretRect(Code.CaretPosition).Height);
		}
		else if ( ctrl ) return false;
		else if ( _completion!=null && (button=="up" || button=="down") )
		{
			_overload = 0;
			int count = _completion.Choices.Count;
			_selected = (_selected+count+(button=="up" ? -1 : 1))%count;
			ShowChoices();
		}
		else if ( _completion!=null && (button=="tab" || button=="enter") ) Accept(_completion,_selected);
		else if ( button=="tab" ) Indent(shift);
		else if ( button=="enter" )
		{
			var edit = Selection();
			if ( edit==null ) return false;
			ScanBrackets();
			string insert = Preferences.AutoIndent ? _brackets.Newline(edit.Start) : "\n";
			if ( Code.Text.Length+insert.Length-edit.Slice().Length>Code.MaxLength ) Message("Edit exceeds the source limit");
			else Insert(insert);
		}
		else if ( button=="home" )
		{
			var label = TextLabel();
			if ( label==null ) return false;
			int at = SourceOffset(label,Code.CaretPosition);
			int first = SW2Edit.LineStart(Code.Text,at);
			int content = first;
			while ( content<Code.Text.Length && (Code.Text[content]==' ' || Code.Text[content]=='\t') ) content++;
			label.SetCaretPosition(NativeOffset(label,at==content ? first : content),shift);
			label.ScrollToCaret();
		}
		else if ( button=="backspace" || button=="delete" && !shift )
		{
			var edit = Selection();
			if ( edit==null ) return false;
			edit.SpaceDelete(button=="backspace");
			if ( edit.Replacement==null ) return false;
			Apply(edit);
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
		&.full { left: 0; right: 0; top: 0; bottom: 0; border-radius: 0; }
		&.compact .bar { gap: 4px; padding: 6px; }
		&.compact .bar .action, &.compact .controls .action { font-size: 13px; padding: 5px; }
		&.compact .footer .dim, &.narrow .controls .dim { display: none; }
		&.narrow .controls, &.narrow .bar { flex-wrap: wrap; }
		&.narrow .controls .action { padding: 4px; font-size: 12px; }
		.bar .heading, .controls .dim { white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
		.divider { flex-shrink: 0; background-color: #223447; pointer-events: all; }
		.divider.vertical { width: 8px; cursor: ew-resize; }
		.divider.horizontal { height: 8px; cursor: ns-resize; }
		.divider:hover { background-color: #68e4c4; }
		.browser-row .more { padding: 1px 6px; color: #a4bbd1; background-color: transparent; }
		.browser-row .folder { color: #83dccb; }
		.browser-row .item { font-size: 14px; padding: 4px; }
		.left, .right { width: 232px; padding: 12px; gap: 9px; flex-shrink: 0; }
		.left .action { padding: 6px 8px; }
		.left .category { font-size: 14px; }
		.left .sample { padding: 5px 6px; }
		.right { width: 350px; }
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
		.availability { color: #80dfce; font-size: 13px; }
		.availability.disabled { color: #ffab86; }
		.suggestions
		{
			position: absolute; z-index: 20; pointer-events: all;
			width: 410px; max-height: 75%; overflow: scroll; padding: 6px;
			background-color: #152537; color: #e2edf7;
			border: 1px solid #486987; border-radius: 7px;
			box-shadow: 0 6px 20px rgba(0,0,0,0.5);
			.argument { color: #ffcf6a; font-size: 14px; padding: 0 6px 5px 6px; flex-shrink: 0; }
			.cycle { padding: 2px 10px; }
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
		.tab .tabname { max-width: 204px; }
		.tab .cross { color: #a7bacc; }
		.tab .action:hover { background-color: #32465c; color: white; }
		.tab.selected { background-color: #203d44; border-bottom: 2px solid #6be4c6; color: #82ecd7; }
		.controls, .search { padding: 7px; background-color: #172534; }
		.search .entry { flex-grow: 1; flex-basis: 0; }
		.controls .dim { padding-left: 8px; }
		.area { position: relative; background-color: #0b121c; overflow: hidden; }
		.match { position: absolute; z-index: 1; pointer-events: none; background-color: rgba(57, 173, 255, 0.35); }
		.match.pair { background-color: rgba(255, 143, 59, 0.46); }
		.match.occurrence { background-color: rgba(41, 183, 124, 0.34); }
		.action.backdrop, .action.backdrop:hover
		{
			position: absolute; z-index: 40; left: 0; top: 0; right: 0; bottom: 0;
			background-color: transparent; padding: 0; cursor: default;
		}
		.code-menu
		{
			position: absolute; z-index: 41; width: 296px; padding: 6px; background-color: #152537;
			border: 1px solid #486987; border-radius: 7px; pointer-events: all;
			box-shadow: 0 6px 20px rgba(0,0,0,0.5);
			&.workspace-menu { width: 384px; }
			&.workspace-menu .menu-command { min-height: 32px; white-space: normal; }
			&.workspace-menu .explain { padding: 6px; }
			.menu-row { width: 100%; height: 32px; flex-shrink: 0; align-items: center; }
			.menu-command { width: 100%; color: #e2edf7; background-color: transparent; padding: 2px 8px; overflow: visible; }
			.action:hover { background-color: #355372; }
			.keys { position: absolute; right: 8px; color: #a4bbd1; font-size: 13px; pointer-events: none; }
		}
		.gutter { background-color: #0e1823; width: 70px; padding: 14px 12px 14px 4px; overflow: hidden; }
		.digits, .code { font-family: Inconsolata; font-weight: 400; white-space: pre; }
		.digits { width: 100%; color: #63839e; text-align: right; flex-shrink: 0; }
		.code { pointer-events: all; padding: 14px; overflow: scroll; align-items: flex-start; color: #e3edf8; cursor: text; }
		.code label { white-space: pre; flex-shrink: 0; }
		&.light .area { background-color: #f2f6fa; }
		&.light .code { color: #162733; }
		.match.error, .match.warning { background-color: transparent; border-bottom: 2px solid #ff647b; }
		.match.warning { border-bottom-color: #ffcb55; }
		&.light .match.error { border-bottom-color: #b82137; }
		&.light .match.warning { border-bottom-color: #995400; }
		.validation { background-color: #172534; padding: 4px; }
		.problems { height: 22%; flex-shrink: 0; padding: 5px; gap: 4px; background-color: #0c1621; }
		.issue .action { font-size: 14px; }
		.issue .error, .issue .warning { white-space: normal; background-color: #172534; color: #ffabb7; }
		.issue .warning { color: #ffda84; }
		.issue .error:hover, .issue .warning:hover { background-color: #30455a; }
		.issue .fix { color: #85eed2; }
		.diagnostic.warn { background-color: #463825; color: #ffda84; }
		.diagnostic { background-color: #16353a; color: #84ecd1; border-radius: 0; padding: 9px 14px; }
		.diagnostic.bad { background-color: #462634; color: #ffb5b8; }
	}
	""";
}
