// Only the controlling player's tool creates these panels. They never handle input.
public sealed class SWPortColumn
{
	Sandbox.UI.Panel _side;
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
			root.StyleSheet.Load( "/swire/porthud.scss" );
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

	void Inputs( List<SWSocket> inputs, int index, List<SWSocket> selected )
	{
		var chip = Heading( inputs );
		_left.Show( "Inputs", chip, inputs.Count > 1 ? "Wheel / RMB to cycle" : "Click to select input", inputs.Count );
		for ( int i = 0; i < inputs.Count; i++ )
		{
			var port = inputs[i];
			bool picked = false;
			foreach ( var pick in selected )
				if ( pick.Device == port.Device && pick.Pin.Name == port.Pin.Name ) picked = true;
			bool wired = SWCable.At( port.Device, port.Pin.Name ) != null;
			string state = picked ? "Selected" : (wired ? "Wired" : "");
			if ( state == "" && port.Pin.Kind != SWLink.Number ) state = port.Pin.Kind.ToString();
			_left.Row( i, port.Pin.Name, chip == "" ? port.DeviceLabel() + "  " + state : state, i == index, picked, wired, false );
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
		_right.Show( "Outputs", chip, hint, outputs.Count );
		for ( int i = 0; i < outputs.Count; i++ )
		{
			var port = outputs[i];
			bool blocked = stage != SWStage.Input;
			foreach ( var pick in selected )
				if ( pick.Pin.Compatible( port.Pin, port.Device ) ) blocked = false;
			string state = blocked ? "Incompatible" : (port.Pin.Reference ? "Link" : "");
			_right.Row( i, port.Pin.Name, chip == "" ? port.DeviceLabel() + "  " + state : state, i == index, false, false, blocked );
		}
	}

	public void Update( CameraComponent camera, SWStage stage, List<SWSocket> inputs, int index,
		List<SWSocket> outputs, int outputIndex, List<SWSocket> selected )
	{
		if ( (inputs.Count == 0 && outputs.Count == 0 && selected.Count == 0) || !camera.IsValid()
			|| SpawnMenuHost.IsOpen || !Hud.IsVisible( HudElement.ToolInfo ) )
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
}
