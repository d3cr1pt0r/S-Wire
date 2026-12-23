// Only the controlling player's tool creates these panels. They never handle input.
public sealed class SWPortColumn
{
	Sandbox.UI.Panel _side;
	Sandbox.UI.Panel _card;
	public Rect Bounds => _card.IsValid() && !_side.HasClass("hidden") ? _card.Box.Rect : default;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _detail;
	Sandbox.UI.Label _hint;
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	List<Sandbox.UI.Label> _names = new List<Sandbox.UI.Label>();
	List<Sandbox.UI.Label> _states = new List<Sandbox.UI.Label>();

	Sandbox.UI.Label Label( Sandbox.UI.Panel parent, string css )
	{
		var label = parent.AddChild<Sandbox.UI.Label>();
		label.Classes = css;
		label.Tokenize = false;
		label.IsRich = false;
		return label;
	}

	public void Create( Sandbox.UI.Panel root, string side )
	{
		_side = root.AddChild<Sandbox.UI.Panel>();
		_side.Classes = "swire-ports " + side;
		var card = _side.AddChild<Sandbox.UI.Panel>();
		_card = card;
		card.Classes = "card";
		var heading = card.AddChild<Sandbox.UI.Panel>();
		heading.Classes = "heading";
		_title = Label( heading, "title" );
		_detail = Label( heading, "detail" );
		_body = card.AddChild<Sandbox.UI.Panel>();
		_body.Classes = "body";
		_hint = Label( card, "hint" );
	}

	public void Hide() { _side.SetClass( "hidden", true ); }

	public void Show( string title, string detail, string hint, int count )
	{
		_side.SetClass( "hidden", false );
		_title.Text = title;
		_detail.Text = detail;
		_hint.Text = hint;
		_hint.SetClass( "hidden", hint == "" );
		while ( _rows.Count < count )
		{
			var row = _body.AddChild<Sandbox.UI.Panel>();
			row.Classes = "row";
			_rows.Add( row );
			_names.Add( Label( row, "port" ) );
			_states.Add( Label( row, "state" ) );
		}
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "hidden", i >= count );
	}

	public void Row( int index, string name, string state, bool current, bool picked, bool wired, bool blocked )
	{
		var row = _rows[index];
		row.SetClass( "current", current );
		row.SetClass( "picked", picked );
		row.SetClass( "wired", wired );
		row.SetClass( "blocked", blocked );
		_names[index].Text = name;
		_states[index].Text = state;
	}
}

public sealed class SWPortHud
{
	ScreenPanel _screen;
	SWPortColumn _left;
	SWPortColumn _right;
	public Rect Bounds( bool left )
	{
		var column = left ? _left : _right;
		return column == null ? default : column.Bounds;
	}

	void EnsurePanel( CameraComponent camera )
	{
		if ( !_screen.IsValid() )
		{
			var obj = new GameObject( true, "Wire port list" );
			obj.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
			obj.NetworkMode = NetworkMode.Never;
			_screen = obj.AddComponent<ScreenPanel>();
			_screen.AutoScreenScale = true;
			var root = _screen.GetPanel();
			root.Style.Set( "pointer-events: none;" );
			root.StyleSheet.AddInline( Sheet, "swire/porthud" );
			_left = new SWPortColumn();
			_right = new SWPortColumn();
			_left.Create( root, "left" );
			_right.Create( root, "right" );
		}
		if ( _screen.TargetCamera != camera ) _screen.TargetCamera = camera;
	}

	public void Hide()
	{
		if ( !_screen.IsValid() ) return;
		_left.Hide();
		_right.Hide();
	}

	public void Clear()
	{
		if ( _screen.IsValid() ) _screen.GameObject.Destroy();
		_screen = null;
		_left = null;
		_right = null;
	}

	// Combined boards can have several devices with ports called A, Out, etc.
	string Heading( List<SWSocket> ports )
	{
		foreach ( var port in ports ) if ( port.Device != ports[0].Device ) return "";
		return ports[0].DeviceLabel();
	}

	// Keep the cursor visible even for an eight-pole, ten-position relay.
	const int VisibleRows = 16;
	int FirstRow( int count, int index ) => Math.Clamp( index - VisibleRows / 2, 0, Math.Max( 0, count - VisibleRows ) );
	string WindowHint( string hint, int first, int count )
	{
		if ( count <= VisibleRows ) return hint;
		return (first + 1) + "–" + (first + VisibleRows) + " / " + count + "   " + hint;
	}
	void Inputs( List<SWSocket> inputs, int index, List<SWSocket> selected )
	{
		var chip = Heading( inputs );
		int first = FirstRow( inputs.Count, index );
		int count = Math.Min( VisibleRows, inputs.Count );
		string hint = inputs.Count > 1 ? "Wheel / RMB to cycle" : "Click to select input";
		_left.Show( "Inputs", chip, WindowHint( hint, first, inputs.Count ), count );
		for ( int i = first; i < first + count; i++ )
		{
			var port = inputs[i];
			bool picked = false;
			foreach ( var pick in selected )
				if ( pick.Device == port.Device && pick.Pin.Name == port.Pin.Name ) picked = true;
			bool wired = SWCable.At( port.Device, port.Pin.Name ) != null;
			string state = picked ? "Selected" : (wired ? "Wired" : "");
			if ( state == "" && port.Pin.Kind != SWLink.Number ) state = port.Pin.BeaconInput ? "Beacon / Vector" : port.Pin.Kind.ToString();
			_left.Row( i - first, port.Pin.Name, chip == "" ? port.DeviceLabel() + "  " + state : state, i == index, picked, wired, false );
		}
	}

	void Selected( List<SWSocket> selected )
	{
		var chip = Heading( selected );
		_left.Show( "Selected", chip, "R to cancel", selected.Count );
		for ( int i = 0; i < selected.Count; i++ )
			_left.Row( i, selected[i].Pin.Name, chip == "" ? selected[i].DeviceLabel() : "", false, true, false, false );
	}

	void Outputs( List<SWSocket> outputs, int index, List<SWSocket> selected, SWStage stage )
	{
		var chip = Heading( outputs );
		string hint = "Select an input first";
		if ( stage == SWStage.Source ) hint = index < 0 ? "No compatible output" : (outputs.Count == 1 ? "Click to connect" : "Click to choose output");
		if ( stage == SWStage.Output ) hint = "Wheel / RMB to cycle";
		int first = FirstRow( outputs.Count, index );
		int count = Math.Min( VisibleRows, outputs.Count );
		_right.Show( "Outputs", chip, WindowHint( hint, first, outputs.Count ), count );
		for ( int i = first; i < first + count; i++ )
		{
			var port = outputs[i];
			bool blocked = stage != SWStage.Input;
			foreach ( var pick in selected )
				if ( pick.Pin.Compatible( port.Pin, port.Device ) ) blocked = false;
			bool wired = stage != SWStage.Input && port.ConnectedToSelection;
			string state = wired ? "Connected" : blocked ? "Incompatible" : (port.Pin.Reference ? "Link" : "");
			_right.Row( i - first, port.Pin.Label( port.Device ), chip == "" ? port.DeviceLabel() + "  " + state : state, i == index, false, wired, blocked );
		}
	}

	public void Update( CameraComponent camera, SWStage stage, List<SWSocket> inputs, int index,
		List<SWSocket> outputs, int outputIndex, List<SWSocket> selected, bool inspecting = false )
	{
		if ( (inputs.Count == 0 && outputs.Count == 0 && selected.Count == 0) || !camera.IsValid()
			|| (SpawnMenuHost.IsOpen && !inspecting) || !Hud.IsVisible( HudElement.ToolInfo ) )
		{
			Hide();
			return;
		}
		EnsurePanel( camera );
		if ( stage == SWStage.Input && inputs.Count > 0 ) Inputs( inputs, index, selected );
		else if ( selected.Count > 0 ) Selected( selected );
		else _left.Hide();
		if ( outputs.Count > 0 && (stage != SWStage.Input || inputs.Count == 0) )
			Outputs( outputs, outputIndex, selected, stage );
		else _right.Hide();
	}

	// Workshop distributes the script but omits loose SCSS files.
	const string Sheet = """
	.swire-ports
	{
		position: absolute;
		top: 0;
		bottom: 0;
		flex-direction: column;
		justify-content: center;
		pointer-events: none;
		font-family: Poppins;
		color: #f1f6fc;
		font-size: 20px;
		font-weight: 600;

		&.left { right: 50%; margin-right: 98px; }
		&.right { left: 50%; margin-left: 98px; }
		&.hidden, .hidden { display: none; }

		.body { flex-direction: column; }
		.card
		{
			flex-direction: column;
			background-color: rgba(15, 21, 31, 0.94);
			border: 1px solid rgba(201, 225, 251, 0.2);
			border-radius: 10px;
			padding: 10px;
			min-width: 220px;
			max-width: 410px;
		}

		.heading, .row
		{
			align-items: center;
			justify-content: space-between;
			gap: 18px;
			padding: 0 10px;
			height: 36px;
		}

		.heading
		{
			margin-bottom: 5px;
			padding-bottom: 6px;
			border-bottom: 1px solid rgba(201, 225, 251, 0.18);
		}

		.title { color: #70efd0; }
		&.right .title { color: #81caff; }
		.detail, .state, .hint
		{
			font-size: 16px;
			font-weight: 500;
			color: #b6c7d9;
		}

		.detail, .port, .state
		{
			white-space: nowrap;
			overflow: hidden;
			text-overflow: ellipsis;
		}

		.title, .port { flex-shrink: 0; }
		.hint { padding: 8px 10px 0 10px; }
		.row { border-radius: 5px; }
		&.left .row.wired, &.left .row.wired .state { color: #ff8585; }
		&.right .row.wired, &.right .row.wired .state { color: #70efd0; }
		.row.picked { background-color: #204e48; }
		.row.blocked { color: #94a1b0; }
		.row.current { background-color: #68e4c4; }
		&.right .row.current { background-color: #81caff; }
		&.left .row.current.wired, &.left .row.current.wired .state { color: #801121; }
		&.right .row.current.wired, &.right .row.current.wired .state { color: #0a1c26; background-color: #70efd0; }
		.row.current.blocked { background-color: #ffc184; }
		.row.current, .row.current .state { color: #0a1c26; }
	}
	""";
}
