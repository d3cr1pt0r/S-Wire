// The same tool can have several locations. Each location needs its own
// parent for TreeView, but only the primary one appears in name searches.
public sealed class SWToolNode
{
	public string Title;
	public string Tool;
	public string Icon;
	public string SearchText;
	public SWToolNode Parent;
	public List<SWToolNode> Children;
	public List<SWToolNode> Matches;
	public bool WasOpen;
	public int Count;
}

public sealed class SWTreeButton : Sandbox.UI.Panel
{
	public SWComponentTree Menu;
	public bool Expand;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) => Menu.SetExpanded( Expand );
}

public sealed class SWComponentTree : Sandbox.UI.Panel
{
	public Sandbox.UI.TreeView<SWToolNode> Tree { get; private set; }
	public Dictionary<string, SWToolNode> Primary { get; private set; } = new Dictionary<string, SWToolNode>();
	List<SWToolNode> _groups = new List<SWToolNode>();
	List<SWToolNode> _roots = new List<SWToolNode>();
	SWTab _tab;
	Sandbox.UI.Label _empty;
	SWToolNode _active, _picked, _beforeSearch;
	Vector2 _beforeScroll;
	string _query;

	public void Build( SWTab tab )
	{
		_tab = tab;
		Classes = "swcomponents";
		StyleSheet.AddInline( Sheet, "swire/components" );
		var bar = AddChild<Sandbox.UI.Panel>();
		bar.Classes = "actions";
		Button( bar, "Expand all", true );
		Button( bar, "Collapse all", false );

		SWCatalog.Fill( this );
		Entry( "Tools", "Debugging Tool", "SWDebugger" );
		Entry( "Tools", "Pointer", "SWPointer" );
		Entry( "Tools", "Wirelink", "SWWirelinkTool" );
		Entry( "Tools", "Wiring Tool", "SWWiringTool" );
		foreach ( var group in _groups )
			group.Children = group.Children.OrderBy( item => item.Tool != null ).ThenBy( item => item.Title ).ToList();

		Tree = AddChild<Sandbox.UI.TreeView<SWToolNode>>();
		Tree.RowHeight = 28;
		Tree.IndentWidth = 14;
		Tree.Roots = _roots;
		_empty = AddChild<Sandbox.UI.Label>();
		_empty.Classes = "empty";
		_empty.Text = "No matching tools";
		UpdateFilter( "" );
	}

	void Button( Sandbox.UI.Panel bar, string title, bool expand )
	{
		var button = bar.AddChild<SWTreeButton>();
		button.Classes = "action";
		button.Menu = this;
		button.Expand = expand;
		button.AddChild<Sandbox.UI.Label>().Text = title;
	}

	string Icon( string title )
	{
		switch ( title )
		{
			case "Chips, Gates": return "memory";
			case "Visuals": return "monitor";
			case "Detection": return "radar";
			case "Input, Output": return "tune";
			case "Vehicle Control": return "directions_car";
			case "Physics": return "orbit";
			case "Other": return "widgets";
			case "Memory": return "storage";
			case "Advanced": return "developer_board";
			case "Tools": return "build";
		}
		return "folder";
	}

	public void Entry( string path, string title, string tool )
	{
		SWToolNode parent = null;
		foreach ( var name in path.Split( '/' ) )
		{
			var group = _groups.FirstOrDefault( g => g.Parent == parent && g.Title == name );
			if ( group == null )
			{
				group = new SWToolNode { Parent = parent, Title = name, Icon = parent == null ? Icon( name ) : null,
					Children = new List<SWToolNode>(), Matches = new List<SWToolNode>() };
				_groups.Add( group );
				if ( parent != null ) parent.Children.Add( group );
			}
			parent = group;
		}
		var leaf = new SWToolNode { Parent = parent, Title = title, Tool = tool, SearchText = (path + " " + title).ToLowerInvariant() };
		parent.Children.Add( leaf );
		if ( !Primary.ContainsKey( tool ) ) Primary.Add( tool, leaf );
	}

	void Pick( SWToolNode item )
	{
		if ( item == null || !Tree.IsSelected( item ) ) return;
		if ( item.Tool == null ) { Tree.Toggle( item ); return; }
		_picked = item;
		_tab.Choose( item.Tool );
	}

	public void Present( string tool )
	{
		var item = _picked != null && _picked.Tool == tool ? _picked : Primary.GetValueOrDefault( tool );
		_picked = null;
		if ( _active == item ) return;
		_active = item;
		if ( item != null && item.Parent.Matches.Contains( item ) ) Tree.ScrollTo( item );
		Tree.RebindRows();
	}

	void BindRow( Sandbox.UI.TreeRow row, SWToolNode item )
	{
		bool folder = item.Tool == null;
		bool chosen = !folder && _active != null && _active.Tool == item.Tool;
		bool current = false;
		for ( var p = _active?.Parent; p != null; p = p.Parent )
			if ( p == item ) current = true;
		row.SetClass( "folder", folder );
		row.SetClass( "root-group", item.Parent == null );
		row.SetClass( "current-group", current );
		row.SetClass( "chosen", chosen );
		row.Label.Tokenize = false;
		row.Text = item.Title;
		row.IconName = item.Icon;
		var badge = row.UserData as Sandbox.UI.Label;
		if ( !badge.IsValid() )
		{
			badge = row.AddChild<Sandbox.UI.Label>();
			row.UserData = badge;
		}
		badge.Classes = folder ? "count" : "mark";
		badge.Text = folder ? item.Count.ToString() : chosen ? "check" : "";
	}

	public void SetExpanded( bool open )
	{
		foreach ( var group in _groups )
		{
			if ( open && group.Count > 0 ) Tree.Open( group );
			else Tree.Close( group );
		}
	}

	public void UpdateFilter( string filter )
	{
		// Breen invalidates script callbacks on hotload. Keep the tree and its
		// scroll state, refreshing just the callbacks while the tab is visible.
		Tree.GetChildren = item => item.Matches;
		Tree.GetParent = item => item.Parent;
		Tree.CanExpand = item => item.Tool == null;
		Tree.OnRow = (row, item) => BindRow( row, item );
		Tree.OnSelect = item => Pick( item );
		Tree.GetTooltip = item => item.Title;

		string query = (filter ?? "").Trim().ToLowerInvariant();
		if ( query == _query ) return;
		if ( _query == "" )
		{
			_beforeScroll = Tree.ScrollOffset;
			_beforeSearch = _active;
			foreach ( var group in _groups ) group.WasOpen = Tree.OpenItems.Contains( group );
		}
		_query = query;
		bool searching = query != "";
		_roots.Clear();
		// Groups are created parent first. Filter bottom up so an empty child
		// cannot leave a parent with a misleading expander or count.
		for ( int i = _groups.Count - 1; i >= 0; i-- )
		{
			var group = _groups[i];
			group.Matches.Clear();
			group.Count = 0;
			foreach ( var item in group.Children )
			{
				if ( item.Tool == null && item.Count == 0 ) continue;
				if ( searching && item.Tool != null )
				{
					if ( !item.SearchText.Contains( query ) ) continue;
					// Keep an alias when only its category matched.
					var primary = Primary[item.Tool];
					if ( primary != item && primary.SearchText.Contains( query ) ) continue;
				}
				group.Matches.Add( item );
				group.Count += item.Tool == null ? item.Count : 1;
			}
		}
		foreach ( var group in _groups )
		{
			if ( group.Parent == null && group.Count > 0 ) _roots.Add( group );
			if ( searching ? group.Count > 0 : group.WasOpen ) Tree.Open( group );
			else Tree.Close( group );
		}
		Tree.Refresh();
		Tree.ScrollOffset = searching ? Vector2.Zero : _beforeScroll;
		Tree.Style.Display = _roots.Count > 0 ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_empty.Style.Display = _roots.Count > 0 ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
		if ( !searching && _active != null && _active != _beforeSearch ) Tree.ScrollTo( _active );
	}

	const string Sheet = """
	.swcomponents {
		width: 214px; flex-shrink: 0; height: 100%; flex-direction: column; padding: 6px;
		background-color: #111a24; color: #dce5ef; font-family: Inter; font-size: 13px;
		.actions { flex-shrink: 0; gap: 4px; margin-bottom: 6px; }
		.action {
			flex-grow: 1; justify-content: center; align-items: center; height: 26px; border-radius: 4px;
			color: #c3d6e8; background-color: #213246; cursor: pointer; font-size: 12px; font-weight: 600;
			label { pointer-events: none; }
			&:hover { background-color: #30455d; }
		}
		.empty { align-self: center; margin-top: 16px; }
		.treeview { flex-grow: 1; min-height: 0; overflow-y: scroll; }
		.tree-row {
			padding-right: 8px; border-radius: 4px; color: #c1d1e0; font-weight: 450;
			.tree-label { min-width: 0; text-overflow: ellipsis; }
			.tree-icon, .tree-expander, .mark { font-family: Material Symbols Outlined; font-size: 16px; }
			.tree-expander { width: 16px; }
			.tree-icon { color: #95b0ce; }
			.count { font-size: 11px; color: #a7bfd6; margin-left: 3px; }
			&.folder { color: #e6edf7; font-weight: 600; }
			&.root-group { font-size: 14px; }
			&.current-group, &.current-group .tree-icon { color: #72e1c0; }
			&:hover, &.selected { background-color: #233649; }
			&.chosen { background-color: #23504e; color: #a0ffdf; font-weight: 600; }
		}
	}
	.sandbox-light .swcomponents {
		background-color: #f9fbfe; color: #274258;
		.action { background-color: #dce9f4; color: #1d3b53; }
		.action:hover { background-color: #c9deef; }
		.tree-row {
			.tree-icon, .count { color: #54708b; }
			&, &.folder { color: #1c344b; }
			&.current-group, &.current-group .tree-icon { color: #08614f; }
			&:hover, &.selected { background-color: #e4edf7; }
			&.chosen { background-color: #b6e9dc; color: #064636; }
		}
	}
	""";
}
