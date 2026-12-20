// This page lives in the spawn and context menus. UIGroupedList integrates
// with Sandbox's sidebar search, while the toolgun retains its normal settings.
[Title( "S&Wire" ), Icon( "cable" ), Order( -99 )]
public sealed class SWTab : Sandbox.UI.Panel, IUtilityTab
{
	UIGroupedList _list;
	Sandbox.UI.Panel _body;
	ToolMode _mode;
	UISheet _settings;
	SWGatePicker _picker;
	SWHelp _help;
	GameObject _inspected;
	string _group;
	List<UIGroupedList.ListItem> _items;
	string _pending;
	int _index;
	float _timeout;
	PlayerInventory _inventory;

	public SWTab()
	{
		Classes = "tab swtab";
		StyleSheet.AddInline( Sheet, "swire/tab" );
		_list = AddChild<UIGroupedList>();
		_list.OnSelect = obj => Choose( (string)obj );
		Entry( "Tools", "Wiring Tool", "SWWiringTool" );
		Entry( "Tools", "Debugging Tool", "SWDebugger" );
		Entry( "Tools", "Pointer", "SWPointer" );
		SWCatalog.Fill( this );
		_body = AddChild<Sandbox.UI.Panel>();
		_body.Classes = "swdetails";
		TitleRow( "S&Wire" );
		Note( "Select a tool or device. Use the search icon to filter the list." );
	}

	public void Entry( string group, string title, string id )
	{
		if ( group != _group )
		{
			_group = group;
			_items = new List<UIGroupedList.ListItem>();
			_list.Groups.Add( new UIGroupedList.ListGroup( group.Replace( "/", " / " ), _items ) );
		}
		_items.Add( new UIGroupedList.ListItem( title, id, false ) );
	}

	void TitleRow( string text )
	{
		var label = _body.AddChild<Sandbox.UI.Label>();
		label.Classes = "swtitle";
		label.Text = text;
	}
	void Note( string text )
	{
		var label = _body.AddChild<Sandbox.UI.Label>();
		label.Classes = "swnote";
		label.Text = text;
	}

	PlayerInventory Local()
	{
		if ( Game.ActiveScene is null ) return null;
		if ( _inventory.IsValid() && _inventory.Scene == Game.ActiveScene && !_inventory.IsProxy && _inventory.Network.Owner == Connection.Local ) return _inventory;
		_inventory = null;
		foreach ( var candidate in Game.ActiveScene.GetAllComponents<PlayerInventory>() )
			if ( !candidate.IsProxy && candidate.Network.Owner == Connection.Local )
			{
				_inventory = candidate;
				break;
			}
		return _inventory;
	}

	public void Choose( string id )
	{
		_pending = null;
		_ignored = _inspected;
		_inspected = null;
		_mode = null;
		var inventory = Local();
		if ( inventory.IsValid() ) inventory.SetToolMode( id );
	}
	public void PickGate( string id, int index )
	{
		if ( _mode is SWPlacement current && current.ToolId == id )
		{
			current.GateIndex = index;
			return;
		}
		Choose( id );
		_pending = id;
		_index = index;
		_timeout = Time.Now + 3f;
		// Local changes can complete before the next UI tick.
		var gun = _inventory.IsValid() ? _inventory.GetWeapon<Toolgun>() : null;
		if ( gun.IsValid() ) ApplyGate( gun.GetCurrentMode() as SWPlacement );
	}

	void ApplyGate( SWPlacement tool )
	{
		if ( _pending == null ) return;
		if ( Time.Now > _timeout ) { _pending = null; return; }
		if ( !tool.IsValid() || tool.ToolId != _pending ) return;
		tool.GateIndex = _index;
		_pending = null;
	}

	public void Present( ToolMode mode )
	{
		var tool = mode as SWPlacement;
		string id = tool.IsValid() ? tool.ToolId : mode is SWWiringTool ? "SWWiringTool" :
			mode is SWDebugger ? "SWDebugger" : mode is SWPointer ? "SWPointer" : "";
		ApplyGate( tool );
		bool gate = tool.IsValid() && tool.IsGate;
		if ( _mode == mode && !_inspected.IsValid() && (!gate || _picker.IsValid()) ) return;
		_inspected = null;
		_mode = mode;
		_list.Selected = gate ? "SWPlaceGate" : id;
		// Different gate types have different settings sheets. Keep the tree,
		// search field and scroll position alive while those sheets change.
		if ( gate && _picker.IsValid() )
		{
			if ( _help.IsValid() ) _help.Delete( true );
			if ( _settings.IsValid() ) _settings.Delete( true );
		}
		else
		{
			_body.DeleteChildren( true );
			_body.ScrollOffset = Vector2.Zero;
			TitleRow( id == "" ? "S&Wire" : gate ? "Wire Gate" : mode.Name );
			if ( id == "" ) { Note( "Select a device from the list to configure it." ); return; }
			if ( gate ) _picker = _body.AddChild<SWGatePicker>();
		}
		if ( gate ) _picker.Bind( this, tool );
		string hint = mode is SWWiringTool ? "Select an input first, then the matching output. Middle click removes a bend." : mode.Description;
		_help = _body.AddChild<SWHelp>();
		_help.Bind( hint );
		_settings = _body.AddChild<UISheet>();
		if ( tool.IsValid() ) _settings.Target = tool;
		else _settings.Target = Game.TypeLibrary.GetSerializedObject( mode ).Where( p => UISheet.PropertiesAndButtons( p ) ).ToList();
	}

	public override void Tick()
	{
		base.Tick();
		if ( !IsVisible && _pending == null ) return;
		// Breen invalidates stored callbacks on script reload, including in an open menu.
		_list.OnSelect = obj => Choose( (string)obj );
		var inventory = Local();
		if ( !inventory.IsValid() ) return;
		var gun = inventory.GetWeapon<Toolgun>();
		var mode = gun.IsValid() ? gun.GetCurrentMode() : null;
		if ( !IsVisible ) { ApplyGate( mode as SWPlacement ); return; }
		var context = SpawnMenuHost.GetActiveMode() as ContextMenuHost;
		if ( context != null && context.Inspector != null && context.Inspector.Selected.Count == 1 )
		{
			var obj = context.Inspector.Selected.First();
			if ( obj.IsValid() && obj != _ignored )
			{
				if ( obj == _inspected ) return;
				if ( Inspect( obj ) ) return;
			}
		}
		else _ignored = null;
		Present( mode );
	}
	GameObject _ignored;

	public bool Inspect( GameObject obj )
	{
		string hint = SWCatalog.HelpFor( obj );
		if ( string.IsNullOrEmpty( hint ) ) return false;
		_inspected = obj;
		_body.DeleteChildren( true );
		_body.ScrollOffset = Vector2.Zero;
		TitleRow( obj.Name );
		_body.AddChild<SWHelp>().Bind( hint );
		_body.AddChild<GameObjectInspector>();
		return true;
	}

	const string Sheet = """
	.swtab {
		width: 100%; height: 100%; flex-direction: row;
		.swdetails { flex-direction: column; flex-grow: 1; flex-basis: 0; min-width: 0; height: 100%;
			overflow-y: scroll; padding: 14px; gap: 10px; background-color: #1a232e; color: #e8f4ff; }
		.swdetails > * { flex-shrink: 0; width: 100%; }
		.swtitle { font-size: 19px; font-weight: 700; }
		.swnote { font-size: 14px; white-space: normal; opacity: 0.85; }
	}
	.sandbox-light .swtab .swdetails { background-color: #e7eef4; color: #142a40; }
	""";
}

public sealed class SWHelp : Sandbox.UI.Panel
{
	// Sandbox switches to the native inspector when the player selects a prop.
	// Keep the same disclosure there, scoped to this selection and UI lifetime.
	static readonly RealTimeUntil[] _poll = new RealTimeUntil[1];
	public static void UpdateInspector()
	{
		if ( !_poll[0] ) return;
		_poll[0] = 0.12f;
		var context = SpawnMenuHost.GetActiveMode() as ContextMenuHost;
		if ( context == null || context.Inspector == null ) return;
		var inspector = context.Descendants.OfType<GameObjectInspector>().FirstOrDefault();
		if ( inspector == null || inspector.Parent is SWTab || inspector.Parent.HasClass("swdetails") ) return;
		var body = inspector.Children.FirstOrDefault( p => p.HasClass( "body" ) );
		if ( body == null ) return;
		var selected = context.Inspector.Selected;
		var target = selected.Count == 1 ? selected.First() : null;
		Attach( body, target );
	}
	GameObject _target;
	public static void Attach( Sandbox.UI.Panel body, GameObject target )
	{
		var help = body.Children.OfType<SWHelp>().FirstOrDefault();
		if ( help != null )
		{
			if ( target.IsValid() && help._target == target ) return;
			help.Delete( true );
		}
		string message = SWCatalog.HelpFor( target );
		if ( message == "" ) return;
		help = body.AddChild<SWHelp>();
		help._target = target;
		help.Bind( message );
		body.SetChildIndex( help, 0 );
	}

	Sandbox.UI.Label _header;
	Sandbox.UI.Label _text;
	bool _open;
	public void Bind( string text )
	{
		Style.Set( "flex-direction:column; cursor:pointer; padding:9px; border-radius:5px; background-color:#203447; color:#d5eef9; font-size:14px;" );
		_header = AddChild<Sandbox.UI.Label>();
		_header.Text = "▸  How to use";
		_text = AddChild<Sandbox.UI.Label>();
		_text.Text = text;
		_text.Style.Set( "white-space:normal; margin-top:6px; display:none;" );
	}
	public void Toggle()
	{
		_open = !_open;
		_header.Text = _open ? "▾  How to use" : "▸  How to use";
		_text.Style.Display = _open ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
	}
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) { Toggle(); }
}

// One entry per category or operation. TreeView pools its visible rows, so
// selection and filtering live on the entries, independent of the row panels.
public sealed class SWGateChoice
{
	public string Title;
	public string SearchText;
	public string Icon;
	public string Tool;
	public int Index;
	public SWGateChoice Parent;
	public List<SWGateChoice> Gates;
	public List<SWGateChoice> Matches;
	public bool WasOpen;
}

public sealed class SWGateAction : Sandbox.UI.Panel
{
	public SWGatePicker Picker;
	public bool Reveal;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( Reveal ) Picker.Reveal();
		else Picker.ClearSearch();
	}
}

public sealed class SWGatePicker : Sandbox.UI.Panel
{
	SWTab _tab;
	SWPlacement _mode;
	Sandbox.UI.TextEntry _search;
	SWGateAction _clear;
	Sandbox.UI.Label _path;
	Sandbox.UI.Label _empty;
	public Sandbox.UI.TreeView<SWGateChoice> Tree { get; private set; }
	List<SWGateChoice> _groups = new List<SWGateChoice>();
	List<SWGateChoice> _roots = new List<SWGateChoice>();
	SWGateChoice _active;
	SWGateChoice _beforeSearch;
	Vector2 _beforeScroll;
	string _query = "";

	public void Bind( SWTab tab, SWPlacement mode )
	{
		_tab = tab;
		_mode = mode;
		if ( !Tree.IsValid() ) Build();
		SyncSelection();
	}

	Sandbox.UI.Label Icon( Sandbox.UI.Panel parent, string name )
	{
		var label = parent.AddChild<Sandbox.UI.Label>();
		label.Classes = "symbol";
		label.Text = name;
		return label;
	}

	void Build()
	{
		Classes = "swgate";
		StyleSheet.AddInline( Sheet, "swire/gatetree" );
		var current = AddChild<SWGateAction>();
		current.Classes = "current";
		current.Picker = this;
		current.Reveal = true;
		current.Tooltip = "Show selected gate";
		Icon( current, "account_tree" );
		_path = current.AddChild<Sandbox.UI.Label>();
		_path.Classes = "path";
		Icon( current, "my_location" );

		var bar = AddChild<Sandbox.UI.Panel>();
		bar.Classes = "searchbar";
		Icon( bar, "search" );
		_search = bar.AddChild<Sandbox.UI.TextEntry>();
		_search.Classes = "filter";
		_search.Placeholder = "Search gates";
		_search.AcceptsFocus = true;
		_search.Multiline = false;
		_search.MaxLength = 48;
		_clear = bar.AddChild<SWGateAction>();
		_clear.Classes = "clear";
		_clear.Picker = this;
		_clear.Tooltip = "Clear search";
		Icon( _clear, "close" );
		_clear.Style.Display = Sandbox.UI.DisplayMode.None;

		SWCatalog.Gates( this );
		Tree = AddChild<Sandbox.UI.TreeView<SWGateChoice>>();
		Tree.AddClass( "gatetree" );
		Tree.RowHeight = 28;
		Tree.IndentWidth = 36;
		Tree.Roots = _roots;
		Connect();
		_empty = AddChild<Sandbox.UI.Label>();
		_empty.Classes = "empty";
		_empty.Text = "No matching gates";
		_empty.Style.Display = Sandbox.UI.DisplayMode.None;
	}

	// Script callbacks expire after an editor hotload. Keep the existing tree
	// and replace only the callbacks, so the open branches stay intact.
	void Connect()
	{
		Tree.GetChildren = item => item.Matches;
		Tree.GetParent = item => item.Parent;
		Tree.CanExpand = item => item.Parent == null;
		Tree.OnRow = (row, item) => BindRow( row, item );
		Tree.OnSelect = item => Pick( item );
	}

	string CategoryIcon( string family )
	{
		switch ( family )
		{
			case "Arithmetic": return "calculate";
			case "Logic": return "schema";
			case "Comparison": return "balance";
			case "Bitwise": return "memory";
			case "Trigonometry": return "show_chart";
			case "Functions": return "functions";
			case "Multi-input": return "merge";
			case "Vector": return "open_with";
			case "Vector measures": return "straighten";
			case "Text": return "text_fields";
			case "Collections": return "data_array";
		}
		return "folder";
	}

	public void Item( string family, string title, string tool, int index )
	{
		var group = _groups.FirstOrDefault( x => x.Title == family );
		if ( group == null )
		{
			group = new SWGateChoice();
			group.Title = family;
			group.Icon = CategoryIcon( family );
			group.Gates = new List<SWGateChoice>();
			group.Matches = new List<SWGateChoice>();
			_groups.Add( group );
			_roots.Add( group );
		}
		var gate = new SWGateChoice();
		gate.Parent = group;
		gate.Title = title;
		gate.SearchText = (" " + family + " " + title).ToLowerInvariant();
		gate.Tool = tool;
		gate.Index = index;
		group.Gates.Add( gate );
		group.Matches.Add( gate );
	}

	void BindRow( Sandbox.UI.TreeRow row, SWGateChoice item )
	{
		bool branch = item.Parent == null;
		bool selected = item == _active;
		row.SetClass( "category", branch );
		row.SetClass( "last-gate", !branch && item.Parent.Matches.Last() == item );
		row.SetClass( "current-group", branch && _active != null && item == _active.Parent );
		row.SetClass( "chosen", selected );
		row.Label.Tokenize = false;
		row.Text = item.Title;
		row.IconName = item.Icon;
		var badge = row.UserData as Sandbox.UI.Label;
		if ( !badge.IsValid() )
		{
			row.AddChild<Sandbox.UI.Panel>().Classes = "stem";
			row.AddChild<Sandbox.UI.Panel>().Classes = "elbow";
			badge = row.AddChild<Sandbox.UI.Label>();
			row.UserData = badge;
		}
		badge.Classes = branch ? "count" : "mark";
		badge.Text = branch ? item.Matches.Count.ToString() : selected ? "check" : "";
	}

	void Pick( SWGateChoice item )
	{
		if ( item == null || !Tree.IsSelected( item ) ) return;
		if ( item.Parent == null ) { Tree.Toggle( item ); return; }
		_tab.PickGate( item.Tool, item.Index );
		SyncSelection();
	}

	void SyncSelection()
	{
		if ( !_mode.IsValid() ) return;
		if ( _active != null && _active.Tool == _mode.ToolId && _active.Index == _mode.GateIndex ) return;
		foreach ( var group in _groups )
		{
			foreach ( var gate in group.Gates )
			{
				if ( gate.Tool != _mode.ToolId || gate.Index != _mode.GateIndex ) continue;
				_active = gate;
				_path.Text = group.Title + "   /   " + gate.Title;
				if ( group.Matches.Contains( gate ) ) Tree.ScrollTo( gate );
				Tree.RebindRows();
				return;
			}
		}
	}

	public void ClearSearch()
	{
		_search.Text = "";
		Filter( "" );
	}

	public void Reveal()
	{
		ClearSearch();
		if ( _active != null ) Tree.ScrollTo( _active );
	}

	void Filter( string query )
	{
		if ( _query == query ) return;
		if ( _query == "" )
		{
			_beforeSearch = _active;
			_beforeScroll = Tree.ScrollOffset;
			foreach ( var group in _groups ) group.WasOpen = Tree.OpenItems.Contains( group );
		}
		_query = query;
		bool searching = query != "";
		// Match from a word boundary so "AND" finds "Bit And" without "Random".
		string term = " " + query;
		_clear.Style.Display = searching ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_roots.Clear();
		foreach ( var group in _groups )
		{
			group.Matches.Clear();
			foreach ( var gate in group.Gates )
				if ( !searching || gate.SearchText.Contains( term ) )
					group.Matches.Add( gate );
			if ( group.Matches.Count == 0 ) continue;
			_roots.Add( group );
			if ( searching || group.WasOpen ) Tree.Open( group );
			else Tree.Close( group );
		}
		Tree.Refresh();
		Tree.ScrollOffset = searching ? Vector2.Zero : _beforeScroll;
		bool empty = _roots.Count == 0;
		Tree.Style.Display = empty ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
		_empty.Style.Display = empty ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		if ( !searching && _active != _beforeSearch ) Tree.ScrollTo( _active );
	}

	public override void Tick()
	{
		base.Tick();
		if ( !Tree.IsValid() || !_mode.IsValid() ) return;
		Connect();
		SyncSelection();
		Filter( (_search.Text ?? "").Trim().ToLowerInvariant() );
	}

	const string Sheet = """
	.swgate {
		flex-direction: column; font-family: Inter; font-size: 14px; color: #dce5ef;
		background-color: #111a24; border-radius: 7px; border: 1px solid #354454;
		.symbol, .mark { font-family: Material Symbols Outlined; font-size: 17px; pointer-events: none; }
		.current, .searchbar { flex-shrink: 0; align-items: center; padding: 0 10px; height: 36px; gap: 8px; }
		.current { color: #72e1c0; background-color: #183637; cursor: pointer; }
		.current:hover { background-color: #204746; }
		.path { font-weight: 600; flex-grow: 1; min-width: 0; text-overflow: ellipsis; pointer-events: none; }
		.searchbar { border-bottom: 1px solid #324253; color: #98adc1; }
		.filter { min-width: 0; flex-grow: 1; height: 100%; color: #edf4ff; align-items: center; }
		.clear { cursor: pointer; padding: 4px; border-radius: 4px; }
		.clear:hover { background-color: #304357; color: white; }
		.empty { height: 100px; justify-content: center; align-items: center; color: #a4b8ce; }
		.gatetree { height: 336px; flex-shrink: 0; overflow-y: scroll; margin: 4px; }
		.tree-row {
			cursor: pointer; align-items: center; padding-right: 14px; border-radius: 4px; color: #b7c9da;
			.stem, .elbow { position: absolute; left: 28px; pointer-events: none; background-color: #3c5269; }
			.stem { width: 1px; top: 0; height: 100%; }
			.elbow { height: 1px; top: 50%; width: 14px; }
			&.last-gate .stem { height: 50%; }
			&.category .stem, &.category .elbow { display: none; }
			.tree-label { min-width: 0; flex-grow: 1; text-overflow: ellipsis; margin-left: 6px; }
			.tree-icon, .tree-expander { font-family: Material Symbols Outlined; width: 18px; font-size: 16px; }
			.tree-icon { color: #91acc9; }
			.tree-expander { color: #8299b1; }
			.count { font-size: 11px; font-weight: 600; color: #aac1d9; background-color: #243444;
				padding: 1px 5px; border-radius: 5px; pointer-events: none; }
			&.category { font-weight: 600; color: #e6edf7; }
			&.current-group, &.current-group .tree-icon { color: #72e1c0; }
			&:hover, &.selected { background-color: #233649; }
			&.chosen { background-color: #23504e; color: #a0ffdf; font-weight: 650; }
		}
	}
	.sandbox-light .swgate {
		background-color: #f9fbfe; border-color: #c2d0de; color: #1a3043;
		.current { background-color: #d4f1ea; color: #08614f; }
		.current:hover { background-color: #c0e8df; }
		.searchbar { border-color: #c2d0de; color: #516e87; }
		.filter, .empty, .tree-row, .tree-row.category { color: #1c344b; }
		.tree-row {
			.tree-icon, .tree-expander { color: #54708b; }
			.stem, .elbow { background-color: #b6cadd; }
			.count { color: #425f78; background-color: #e4ecf5; }
			&.current-group, &.current-group .tree-icon { color: #08614f; }
			&:hover, &.selected { background-color: #e4edf7; }
			&.chosen { background-color: #b6e9dc; color: #064636; }
		}
	}
	""";
}
