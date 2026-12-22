// Like wire_adv, select the receiving input before picking the sending device.
// Selection and the loose end are local. Only the host changes the actual cables.
public sealed class SWSocket
{
	public Component Device;
	public SWPin Pin;
	public Vector3 Point;
	public int Revision;
	public bool ConnectedToSelection;
	public string DeviceLabel()
	{
		var chip = Device as SWDevice;
		return chip == null ? Device.GameObject.Name : chip.SignalDisplayName;
	}
	public string Label() => DeviceLabel() + " / " + Pin.Label( Device );
}

public enum SWStage { Input, Source, Output }

[HiddenToolMode]
[Title( "Wiring Tool" ), Group( "Wire" ), Icon( "cable" )]
public sealed class SWWiringTool : ToolMode
{
	[Property, Title( "Scroll to cycle ports" )] public bool ScrollPorts { get; set; } = true;
	[Property, Title( "Cable color" )] public Color Tint { get; set; } = new Color( 0.1f, 0.65f, 1f );
	[Property, Range( 0.1f, 3f ), Title( "Cable width" )] public float Width { get; set; } = 0.45f;
	public SWStage Stage { get; private set; }
	public int SelectedCount => _selected.Count;
	public int BendCount => _anchors.Count;
	public string SelectedPort => Current == null ? "" : Current.Pin.Name;
	List<SWSocket> _selected = new List<SWSocket>();
	List<SWSocket> _inputs = new List<SWSocket>();
	List<SWSocket> _outputs = new List<SWSocket>();
	List<GameObject> _anchors = new List<GameObject>();
	List<Vector3> _offsets = new List<Vector3>();
	SWCable _blinking;
	void Blink( SWCable cable )
	{
		if ( _blinking == cable ) return;
		if ( _blinking.IsValid() ) _blinking.Blinking = false;
		_blinking = cable;
		if ( cable.IsValid() ) cable.Blinking = true;
	}

	SWLine _preview = new SWLine();
	SWPortHud _hud = new SWPortHud();
	public Rect PortBounds( bool left ) => _hud.Bounds( left );
	GameObject _focus;
	SWDevice _dynamic;
	string _schema;
	int _layout;
	int _index;
	int _outputIndex;
	SWSocket Current => Stage == SWStage.Output ? Output : Receiver;
	SWSocket Receiver => _inputs.Count == 0 ? null : _inputs[_index];
	SWSocket Output => _outputIndex < 0 || _outputIndex >= _outputs.Count ? null : _outputs[_outputIndex];
	string _info = "Aim at the receiving chip";
	string _screen = "Wire";

	public override string Description => _info;
	protected override string ToolgunScreenText => _screen;
	public override string PrimaryAction => Stage == SWStage.Input ? "Select input" : (Stage == SWStage.Source ? "Choose source" : "Connect output");
	public override string SecondaryAction => Stage == SWStage.Source ? "Add bend" : ScrollPorts ? "Next port or scroll" : "Next port";
	public override string ReloadAction => Stage == SWStage.Input && _selected.Count == 0 ? "Unlink" : "Cancel";
	public override string MenuAction => Stage == SWStage.Source && BendCount > 0 ? "Undo bend" : null;

	void AddPins( Component device )
	{
		if ( !device.IsValid() || !device.Active ) return;
		var ports = SWPorts.For( device );
		if ( ports == null ) return;
		foreach ( var pin in ports.Inputs )
		{
			var socket = new SWSocket();
			socket.Device = device;
			socket.Pin = pin;
			_inputs.Add( socket );
		}
		foreach ( var pin in ports.Outputs )
		{
			var socket = new SWSocket();
			socket.Device = device;
			socket.Pin = pin;
			_outputs.Add( socket );
		}
	}

	string CurrentSchema() => _dynamic.IsValid() && _dynamic is SW2Chip chip ? chip.Schema : "";

	bool ValidSelection()
	{
		foreach ( var item in _selected )
		{
			if ( !item.Device.IsValid() || !item.Device.Active ) return false;
			if ( !(item.Device is SWDevice device) || !device.TracksInputChanges ) continue;
			var pin = SWPorts.Find( item.Device, item.Pin.Name, false );
			if ( pin == null || pin.Kind != item.Pin.Kind || device.InputRevision( pin.Name ) != item.Revision ) return false;
			item.Pin = pin;
		}
		return Stage != SWStage.Output || (_focus.IsValid() && Output != null && Output.Device.IsValid() && Output.Device.Active);
	}

	public void Focus( GameObject obj )
	{
		if ( !ValidSelection() ) Cancel();
		// During output selection the source stays locked even if aim moves.
		// Keep the chosen socket by identity through a layout change.
		var choice = Stage == SWStage.Output ? Output : null;
		if ( choice != null )
		{
			if ( choice.Device is SWDevice source && source.OutputRevision( choice.Pin.Name ) != choice.Revision )
			{
				Cancel();
				choice = null;
			}
			else if ( !_dynamic.IsValid() || !(_dynamic.TracksInputChanges || _dynamic.TracksOutputChanges) || _layout == _dynamic.PortLayout ) return;
			else obj = _focus;
		}
		var focused = obj.IsValid() ? SWDevice.AtHit( obj ) : null;
		if ( obj == _focus && obj.IsValid() && focused == _dynamic && (!_dynamic.IsValid() || (_dynamic.PortLayout == _layout && CurrentSchema() == _schema)) ) return;
		var input = obj == _focus && _dynamic.IsValid() && _dynamic.TracksOutputChanges ? Receiver : null;
		_dynamic = focused;
		_layout = _dynamic.IsValid() ? _dynamic.PortLayout : 0;
		_schema = CurrentSchema();
		_focus = obj;
		_index = 0;
		_outputIndex = 0;
		_inputs.Clear();
		_outputs.Clear();
		if ( !obj.IsValid() ) return;
		var chip = _dynamic;
		if ( chip is SWServo servo && servo.Mounted && !servo.Paired )
		{
			var rotor = servo.GameObject.Parent;
			foreach ( var child in rotor.Children )
			{
				var attachment = child.GetComponent<SWServo>();
				if ( attachment.IsValid() ) AddPins( attachment );
			}
			foreach ( var component in obj.GetComponents<Component>() )
				if ( !(component is SWServo) ) AddPins( component );
		}
		else if ( chip != null )
		{
			foreach ( var device in chip.GameObject.GetComponentsInChildren<SWDevice>() ) AddPins( device );
		}
		else
		{
			foreach ( var component in obj.GetComponents<Component>() ) AddPins( component );
		}
		if ( input != null )
		{
			for ( int i = 0; i < _inputs.Count; i++ )
				if ( _inputs[i].Device == input.Device && _inputs[i].Pin.Name == input.Pin.Name ) _index = i;
		}
		if ( choice == null ) return;
		var point = choice.Device.WorldTransform.PointToWorld( choice.Point );
		int index = -1;
		for ( int i = 0; i < _outputs.Count; i++ )
		{
			var socket = _outputs[i];
			socket.Point = socket.Device.WorldTransform.PointToLocal( point );
			if ( socket.Device is SWDevice device ) socket.Revision = device.OutputRevision( socket.Pin.Name );
			if ( socket.Device == choice.Device && socket.Pin.Name == choice.Pin.Name && socket.Pin.Kind == choice.Pin.Kind ) index = i;
		}
		if ( index < 0 ) Cancel();
		else _outputIndex = index;
	}

	public void Cycle( int direction )
	{
		if ( Stage == SWStage.Input && _inputs.Count > 0 ) _index = (_index + _inputs.Count + direction) % _inputs.Count;
		if ( Stage == SWStage.Output && _outputs.Count > 0 ) _outputIndex = (_outputIndex + _outputs.Count + direction) % _outputs.Count;
	}

	void Select( SWSocket socket, Vector3 hit )
	{
		if ( socket == null || _selected.Count >= 16 ) return;
		foreach ( var other in _selected )
			if ( other.Device == socket.Device && other.Pin.Name == socket.Pin.Name ) return;
		var pick = new SWSocket();
		pick.Device = socket.Device;
		pick.Pin = socket.Pin;
		if ( socket.Device is SWDevice device ) pick.Revision = device.InputRevision( socket.Pin.Name );
		pick.Point = socket.Device.WorldTransform.PointToLocal( hit );
		_selected.Add( pick );
	}

	public void PickInput( Vector3 hit, bool multiple, bool all )
	{
		if ( Stage != SWStage.Input ) return;
		if ( all ) { foreach ( var item in _inputs ) Select( item, hit ); }
		else Select( Receiver, hit );
		if ( multiple ) Cycle( 1 );
		else FinishInputs();
	}

	public void FinishInputs()
	{
		if ( Stage != SWStage.Input || _selected.Count == 0 ) return;
		Blink( null );
		Stage = SWStage.Source;
	}

	public void Bend( GameObject obj, Vector3 point )
	{
		if ( Stage != SWStage.Source || !obj.IsValid() || _anchors.Count >= 8 ) return;
		_anchors.Add( obj );
		_offsets.Add( obj.WorldTransform.PointToLocal( point ) );
	}

	public void UndoBend()
	{
		if ( _anchors.Count == 0 ) return;
		_anchors.RemoveAt( _anchors.Count - 1 );
		_offsets.RemoveAt( _offsets.Count - 1 );
	}

	int Preferred( SWSocket receiver, bool strict )
	{
		int first = -1;
		int matches = 0;
		for ( int i = 0; i < _outputs.Count; i++ )
		{
			var output = _outputs[i];
			if ( !receiver.Pin.Compatible( output.Pin, output.Device ) ) continue;
			if ( output.Pin.Name == receiver.Pin.Name ) return i;
			if ( first == -1 ) first = i;
			matches++;
		}
		return strict && matches != 1 ? -1 : first;
	}

	// Mark every existing driver in a batch. The first selected input with
	// a driver on this device determines the initial cursor, never Alt matching.
	int ConnectedOutput()
	{
		foreach ( var output in _outputs ) output.ConnectedToSelection = false;
		int first = -1;
		foreach ( var item in _selected )
		{
			var cable = SWCable.At( item.Device, item.Pin.Name );
			if ( cable == null || !cable.Source.IsValid() ) continue;
			for ( int i = 0; i < _outputs.Count; i++ )
			{
				var output = _outputs[i];
				if ( output.Device != cable.Source || output.Pin.Name != cable.Output ) continue;
				if ( !item.Pin.Compatible( output.Pin, output.Device ) ) continue;
				output.ConnectedToSelection = true;
				if ( first < 0 ) first = i;
				break;
			}
		}
		return first;
	}

	int PreferredOutput()
	{
		int existing = ConnectedOutput();
		if ( existing >= 0 ) return existing;
		foreach ( var item in _selected )
		{
			int match = Preferred( item, false );
			if ( match >= 0 ) return match;
		}
		return -1;
	}

	public bool PickSource( Vector3 hit )
	{
		if ( Stage != SWStage.Source ) return false;
		int match = PreferredOutput();
		if ( match < 0 ) return false;
		_outputIndex = match;
		// Capture revisions when locking the source, even if a quick edit
		// restored the layout since the player first aimed at the device.
		foreach ( var item in _outputs )
		{
			item.Point = item.Device.WorldTransform.PointToLocal( hit );
			if ( item.Device is SWDevice device ) item.Revision = device.OutputRevision( item.Pin.Name );
		}
		Stage = SWStage.Output;
		return true;
	}

	public void Cancel()
	{
		Blink( null );
		Stage = SWStage.Input;
		_selected.Clear();
		_anchors.Clear();
		_offsets.Clear();
		_preview.Clear();
		_hud.Hide();
		_screen = "Wire";
		_info = "Aim at the receiving chip";
	}

	protected override void OnDisabled()
	{
		Cancel();
		_hud.Clear();
		Focus( null );
		base.OnDisabled();
	}

	bool Allowed( Component endpoint, Vector3 local )
	{
		if ( !endpoint.IsValid() || !endpoint.Active || endpoint.Scene != Scene || !CanTarget( endpoint.GameObject ) ) return false;
		if ( endpoint.GetComponentInParent<Player>() != null ) return false;
		var world = endpoint.WorldTransform.PointToWorld( local );
		return (world - Player.EyeTransform.Position).Length <= 4096f;
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void ConnectRequest( Component source, string output, Vector3 from, Component target, string input, Vector3 to,
		GameObject[] anchors, Vector3[] offsets, float width, Color tint, int revision, int outputRevision = 0 )
	{
		if ( !Networking.IsHost || !Active || !Player.IsValid() ) return;
		if ( !Allowed( source, from ) || !Allowed( target, to ) ) return;
		if ( target is SWDevice device && (input == null || revision != device.InputRevision( input )) ) return;
		if ( source is SWDevice sender && (output == null || outputRevision != sender.OutputRevision( output )) ) return;
		if ( anchors == null || offsets == null || anchors.Length != offsets.Length || anchors.Length > 8 ) return;
		if ( !(width >= 0.1f && width <= 3f) ) return;
		for ( int i = 0; i < anchors.Length; i++ )
		{
			var obj = anchors[i];
			if ( !obj.IsValid() || obj.Scene != Scene || !CanTarget( obj ) || obj.GetComponentInParent<Player>() != null ) return;
			if ( !((obj.WorldTransform.PointToWorld( offsets[i] ) - Player.EyeTransform.Position).Length <= 4096f) ) return;
		}
		if ( !FireToolAction( ToolInput.Primary, true ) ) return;
		var cable = SWCable.Connect( source, output, target, input );
		if ( cable == null ) return;
		cable.From = from;
		cable.To = to;
		cable.Width = width;
		cable.Tint = tint;
		for ( int i = 0; i < anchors.Length; i++ )
		{
			cable.Anchors.Add( anchors[i] );
			cable.Offsets.Add( offsets[i] );
		}
		target.GameObject.Network.Refresh();
		FirePostToolAction( ToolInput.Primary );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void UnlinkRequest( Component target, string input )
	{
		if ( !Networking.IsHost || !Active || !Player.IsValid() || !Allowed( target, Vector3.Zero ) ) return;
		if ( !FireToolAction( ToolInput.Reload, true ) || !SWCable.Unlink( target, input ) ) return;
		target.GameObject.Network.Refresh();
		FirePostToolAction( ToolInput.Reload );
	}

	public void Complete( bool automatic )
	{
		if ( Stage == SWStage.Output ) Focus( _focus );
		if ( Stage != SWStage.Output || Output == null ) return;
		int count = 0;
		foreach ( var item in _selected )
		{
			int index = automatic ? Preferred( item, true ) : _outputIndex;
			if ( index < 0 ) continue;
			var output = _outputs[index];
			if ( !item.Pin.Compatible( output.Pin, output.Device ) ) continue;
			ConnectRequest( output.Device, output.Pin.Name, output.Point, item.Device, item.Pin.Name, item.Point,
				_anchors.ToArray(), _offsets.ToArray(), Width, Tint, item.Revision, output.Revision );
			count++;
		}
		if ( count > 0 ) Cancel();
	}

	void Readout()
	{
		if ( Stage == SWStage.Input )
		{
			IsValidState = Receiver != null;
			_screen = IsValidState ? "IN " + Receiver.Pin.Name : "Wire";
			_info = _outputs.Count > 0 ? "Output only. Select an input first" : "Aim at the receiving chip";
			var cable = Receiver == null ? null : SWCable.At( Receiver.Device, Receiver.Pin.Name );
			Blink( SpawnMenuHost.IsOpen ? null : cable );
			if ( !IsValidState ) return;
			_info = "IN " + (_index + 1) + "/" + _inputs.Count + "  " + Receiver.Label();
			if ( cable != null && cable.Source.IsValid() ) _info += "  ←  " + cable.Source.GameObject.Name + " / " + cable.Output;
			if ( SelectedCount > 0 ) _info += "  ·  " + SelectedCount + " selected";
			return;
		}

		if ( Stage == SWStage.Source )
		{
			_outputIndex = PreferredOutput();
			IsValidState = _outputIndex >= 0;
			_screen = _selected[0].Pin.Name + " <- ?";
			_info = "To " + _selected[0].Label() + (SelectedCount > 1 ? "  +" + (SelectedCount - 1) : "");
			if ( _outputs.Count > 0 && !IsValidState ) _info += "  ·  Incompatible";
			else if ( _outputs.Count > 0 ) _info += "  ←  " + _outputs[0].Device.GameObject.Name;
			return;
		}

		IsValidState = false;
		foreach ( var pick in _selected ) if ( pick.Pin.Compatible( Output.Pin, Output.Device ) ) IsValidState = true;
		_screen = "OUT " + Output.Pin.Label( Output.Device );
		_info = "OUT " + (_outputIndex + 1) + "/" + _outputs.Count + "  " + Output.Label();
		if ( !IsValidState ) _info += "  ·  Incompatible";
	}

	void ShowPorts( bool inspecting = false )
	{
		if ( Stage == SWStage.Output ) ConnectedOutput();
		int output = Stage == SWStage.Input ? -1 : _outputIndex;
		_hud.Update( Scene.Camera, Stage, _inputs, _index, _outputs, output, _selected, inspecting );
	}

	protected override void OnUpdate()
	{
		// Sandbox suspends tool controls while editing. Keep the existing aim
		// and refresh the HUD without treating menu clicks as wiring actions.
		if ( !SpawnMenuHost.IsOpen ) return;
		Blink( null );
		if ( !(_dynamic.IsValid() && (_dynamic.TracksInputChanges || _dynamic.TracksOutputChanges) || _selected.Any( x => x.Device is SWDevice d && d.TracksInputChanges )) ) return;
		Focus( _focus );
		Readout();
		ShowPorts( SpawnMenuHost.GetActiveMode() is ContextMenuHost );
	}

	[Property, Title( "Shift + F switches tools" )] public bool QuickSwitch { get; set; } = true;
	public override void OnControl()
	{
		if ( SpawnMenuHost.IsOpen ) return;
		if ( QuickSwitch && Input.Down("run") && Input.Pressed("Flashlight") )
		{
			Input.Clear("Flashlight");
			GetComponent<Toolgun>().SetToolMode("SWDebugger");
			return;
		}
		var hit = TraceSelect();
		bool valid = hit.IsValid() && !hit.IsPlayer;
		bool selecting = SelectedCount > 0;
		Focus( valid ? hit.GameObject : null );
		if ( selecting && SelectedCount == 0 ) return;
		bool shift = Input.Down( "run" );
		bool alt = Input.Down( "walk" );
		if ( !shift ) FinishInputs();
		if ( Input.Pressed( "reload" ) )
		{
			if ( Stage == SWStage.Input && SelectedCount == 0 && Receiver != null )
			{
				if ( alt ) { foreach ( var item in _inputs ) UnlinkRequest( item.Device, item.Pin.Name ); }
				else UnlinkRequest( Receiver.Device, Receiver.Pin.Name );
			}
			Cancel();
			Readout();
			ShowPorts();
			return;
		}
		float wheel = Input.MouseWheel.y;
		if ( ScrollPorts && wheel != 0f && (Stage == SWStage.Output || (Stage == SWStage.Input && Receiver != null)) )
		{
			Cycle( wheel < 0f ? 1 : -1 );
			Sandbox.Inventory.ConsumeMouseWheel();
		}
		var end = Player.EyeTransform.Position + Player.EyeTransform.Forward * 128f;
		if ( valid ) end = hit.WorldPosition() + hit.WorldTransform().Forward * (Width * 0.5f + 0.05f);
		if ( Input.Pressed( "attack2" ) )
		{
			if ( Stage == SWStage.Source && valid ) Bend( hit.GameObject, end );
			else Cycle( 1 );
		}
		if ( Input.Pressed( "ToolMenu" ) && Stage == SWStage.Source ) UndoBend();
		Readout();
		if ( Input.Pressed( "attack1" ) && (IsValidState || (alt && Stage == SWStage.Output)) )
		{
			if ( Stage == SWStage.Input ) PickInput( end, shift, alt );
			else if ( Stage == SWStage.Source )
			{
				if ( PickSource( end ) && (_outputs.Count == 1 || alt) ) Complete( alt );
			}
			else Complete( alt );
			if ( valid ) ShootEffects( hit );
			Readout();
		}
		ShowPorts();
		if ( SelectedCount == 0 ) return;
		if ( Stage == SWStage.Output ) end = Output.Device.WorldTransform.PointToWorld( Output.Point );
		var first = _selected[0];
		_preview.Draw( first.Device.WorldTransform.PointToWorld( first.Point ), end, _anchors, _offsets, Tint, Width );
	}
}
