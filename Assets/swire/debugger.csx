// Keep each pin's title and directions separate even in compact mode.
public sealed class SWDebugWatch
{
	Sandbox.UI.Panel _card;
	Sandbox.UI.Label _title, _inputs, _outputs;

	Sandbox.UI.Label Group( string css, string heading )
	{
		var row = _card.AddChild<Sandbox.UI.Panel>();
		row.Classes = "direction hidden " + css;
		SWDebugHud.Label( row, "heading" ).Text = heading;
		return SWDebugHud.Label( row, "ports" );
	}

	public void Create( Sandbox.UI.Panel list )
	{
		_card = list.AddChild<Sandbox.UI.Panel>();
		_card.Classes = "watch";
		_title = SWDebugHud.Label( _card, "device" );
		_inputs = Group( "inputs", "IN" );
		_outputs = Group( "outputs", "OUT" );
	}

	void SetGroup( Sandbox.UI.Label label, string text )
	{
		if ( label.Text == text ) return;
		label.Text = text;
		label.Parent.SetClass( "hidden", text == "" );
	}

	public void Show( int number, string title, string inputs, string outputs )
	{
		_card.SetClass( "hidden", false );
		_title.Text = "#" + number + "   " + title;
		SetGroup( _inputs, inputs );
		SetGroup( _outputs, outputs );
	}

	public void Hide() { _card.SetClass( "hidden", true ); }
}

// The HUD belongs to the local player. It can keep watching a pinned device
// when the player switches tools. Only the host reads live ports.
public sealed class SWDebugHud : Component
{
	public SWDebugger Tool;
	public Component Focus;
	public bool Watching;
	public Component[] ZonePins;
	Sandbox.UI.Label _inputs, _outputs;
	Sandbox.UI.Panel _list;
	public Rect Bounds( bool left )
	{
		var panel = left ? _inputs : _outputs;
		if ( !panel.IsValid() || panel.HasClass("hidden") ) return default;
		// Box.Rect is the layout box before the card's translateY(-50%).
		var box = panel.Box.Rect;
		return new Rect( box.Left, box.Top - box.Height * 0.5f, box.Width, box.Height );
	}
	List<SWDebugWatch> _watches = new List<SWDebugWatch>();
	float _next;

	public static Sandbox.UI.Label Label( Sandbox.UI.Panel root, string css )
	{
		var label = root.AddChild<Sandbox.UI.Label>();
		label.Classes = css;
		label.Tokenize = false;
		label.IsRich = false;
		label.Selectable = false;
		return label;
	}
	public void Create( SWDebugger tool )
	{
		Tool = tool;
		var screen = GameObject.AddComponent<ScreenPanel>();
		screen.AutoScreenScale = true;
		var root = screen.GetPanel();
		root.Style.Set("pointer-events: none;");
		root.StyleSheet.AddInline(Sheet,"swire/debugger");
		_inputs = Label( root, "debugcard inputs hidden" );
		_outputs = Label( root, "debugcard outputs hidden" );
		_list = root.AddChild<Sandbox.UI.Panel>();
		_list.Classes = "watches";
	}
	void Set( Sandbox.UI.Label label, string text )
	{
		if ( label.Text == text ) return;
		label.Text = text;
		label.SetClass( "hidden", text == "" );
	}
	public void Show( string inputs, string outputs, string[] watches )
	{
		Set(_inputs,inputs);
		Set(_outputs,outputs);
		int count = watches.Length / 3;
		Watching = count > 0;
		while ( _watches.Count < count )
		{
			var card = new SWDebugWatch();
			card.Create( _list );
			_watches.Add( card );
		}
		for ( int i = 0; i < count; i++ )
			_watches[i].Show( i + 1, watches[i*3], watches[i*3+1], watches[i*3+2] );
		for ( int i = count; i < _watches.Count; i++ ) _watches[i].Hide();
	}
	public void Aim( Component target, int action )
	{
		var previous = Focus;
		Focus = Tool.ShowAimedPorts ? target : null;
		bool changed = Focus != previous;
		if ( changed ) { Set(_inputs,""); Set(_outputs,""); }
		// Pin actions still need the traced device with aimed readouts off.
		if ( action != 0 || changed && Focus.IsValid() && _next <= 0 ) Read(target,action);
	}
	void Read( Component target, int action )
	{
		_next = 0.15f;
		Tool.Request(target,action,Tool.OnePortPerLine);
	}
	protected override void OnUpdate()
	{
		if ( !Tool.IsValid() || Tool.IsProxy ) { GameObject.Destroy(); return; }
		if ( !Tool.Active || !Tool.ShowAimedPorts || !Focus.IsValid() )
		{
			Focus = null;
			Set(_inputs,"");
			Set(_outputs,"");
			if ( !Watching && !Tool.Active ) { GameObject.Destroy(); return; }
		}
		if ( Tool.ShowZones && ZonePins != null )
		{
			foreach ( var pin in ZonePins )
				if ( pin.IsValid() && pin is SWTrigger trigger ) trigger.DrawZone();
		}
		_next -= Time.Delta;
		if ( _next <= 0 && (Focus.IsValid() || Watching) ) Read(Focus,0);
	}
	const string Sheet = """
	.hidden { display: none; }
	.debugcard {
		position: absolute; background-color: rgba(13,22,32,0.94);
		border-radius: 8px; padding: 14px 18px; font-family: Inconsolata;
		font-size: 19px; font-weight: 600; white-space: pre-wrap; max-width: 37%;
		pointer-events: none; overflow: hidden; max-height: 78%;
		&.inputs { right: 54%; top: 50%; transform: translateY(-50%); color: #82efd1; }
		&.outputs { left: 54%; top: 50%; transform: translateY(-50%); color: #92cdff; }
	}
	.watches {
		position: absolute; top: 12%; right: 2%; max-height: 84%; width: 23%;
		flex-direction: column; align-items: flex-end; gap: 6px;
		font-family: Inconsolata; font-size: 14px; font-weight: 500;
		color: #edf4fa; pointer-events: none;
		.watch {
			flex-direction: column; min-width: 178px; max-width: 100%;
			background-color: rgba(13,22,32,0.93); border-radius: 6px;
			padding: 6px 10px; gap: 3px; overflow: hidden;
		}
		.device {
			font-size: 15px; font-weight: 700; color: #f7d49e;
			white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
		}
		.direction { align-items: flex-start; }
		.heading { width: 34px; flex-shrink: 0; font-weight: 700; }
		.inputs .heading { color: #82efd1; }
		.outputs .heading { color: #92cdff; }
		.ports { white-space: pre-wrap; overflow: hidden; }
	}
	""";
}

[HiddenToolMode]
[Title( "Debugging Tool" ), Group( "Wire" ), Icon( "bug_report" )]
public sealed class SWDebugger : ToolMode
{
	// Sandbox keys tool preferences by property name. Older sessions can
	// still save ShowPorts=false and Vertical=false after an update.
	[Property, Title( "Show ports while aiming" )] public bool ShowAimedPorts { get; set; } = true;
	[Property, Title( "Show detection zones" )] public bool ShowZones { get; set; } = true;
	[Property, Title( "One port per line in watches" )] public bool OnePortPerLine { get; set; } = true;
	public override string Description => ShowAimedPorts
		? "Aim to inspect live ports. Pin up to eight devices to keep watching while building."
		: "Pinned devices only. Turn on Show ports while aiming in the tool settings.";
	public override string PrimaryAction => "Pin to HUD";
	public override string SecondaryAction => "Unpin";
	public override string ReloadAction => "Clear watches";
	SWDebugHud _hud;
	public Rect PortBounds( bool left ) => _hud.IsValid() ? _hud.Bounds( left ) : default;
	List<Component> _pins = new List<Component>();
	float _nextRead;
	[Property, Title( "Shift + F switches tools" )] public bool QuickSwitch { get; set; } = true;
	public override void OnControl()
	{
		if ( SpawnMenuHost.IsOpen ) return;
		if ( QuickSwitch && Input.Down("run") && Input.Pressed("Flashlight") )
		{
			Input.Clear("Flashlight");
			GetComponent<Toolgun>().SetToolMode("SWWiringTool");
			return;
		}
		if ( !_hud.IsValid() )
		{
			var obj = new GameObject(true,"Wire debugger");
			obj.NetworkMode = NetworkMode.Never;
			obj.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
			_hud = obj.AddComponent<SWDebugHud>();
			_hud.Create(this);
		}
		var hit = TraceSelect();
		Component target = null;
		if ( hit.IsValid() && !hit.IsPlayer )
		{
			target = SWDevice.AtHit( hit.GameObject );
			if ( !target.IsValid() )
				foreach ( var c in hit.GameObject.GetComponents<Component>() )
					if ( SWPorts.For(c) != null ) { target = c; break; }
		}
		IsValidState = target.IsValid();
		if ( ShowZones && target is SWTrigger trigger ) trigger.DrawZone();
		int action = Input.Pressed("reload") ? 3 : Input.Pressed("attack2") ? 2 : Input.Pressed("attack1") ? 1 : 0;
		_hud.Aim(target,action);
	}

	static string Clean( string value ) => SWText.Clip(value,48).Replace("\n"," ").Replace("\r"," ");
	static string Sample( Component source, SWPin pin )
	{
		if ( pin == null || !source.IsValid() ) return "—";
		if ( source is ButtonEntity button ) return button.IsPressed ? "1" : "0";
		if ( source is SWMultiSegmentLcd lcd && pin.Name == "Memory" ) return Clean(lcd.Summary());
		if ( pin.Port != null ) return SWMath.Format(pin.Port.Value);
		if ( source is SW2Chip chip && chip.Machine != null )
		{
			int slot = chip.Machine.Find(pin.Name);
			if ( slot >= 0 && chip.Machine.Program.Fields[slot].Mode == "Output" ) return Clean(chip.Machine.Fields[slot].Display());
		}
		if ( source is SWDevice device )
		{
			if ( pin.Kind == SWLink.Entity )
			{
				var obj = pin.Slot > 0 ? device.EntityAt( pin.Slot ) : device.Marked;
				return obj.IsValid() ? Clean( obj.Name ) : "—";
			}
			if ( pin.Kind == SWLink.EntityList ) return device.Entities.Count.ToString();
			if ( pin.Slot > 0 && pin.Kind == SWLink.Text ) return Clean( SWTextChannel.Read( device, pin.Slot ) );
			if ( pin.Slot > 0 ) return device.PositionAt( pin.Slot ).ToString();
		}
		var provider = pin.Provider ?? source;
		if ( provider is SWTextSource text ) return Clean(text.Text);
		if ( provider is SWVectorSource vector ) return vector.Sample.ToString();
		return provider.IsValid() ? Clean(provider.GameObject.Name) : "—";
	}
	public static string Ports( Component device, bool output, bool vertical )
	{
		var ports = SWPorts.For( device );
		if ( ports == null ) return "";
		string rows = Rows( device, ports, output, vertical, 720, 40 );
		if ( rows == "" ) return "";
		return (output ? "OUT" : "IN") + (vertical ? "\n" : "   ") + rows;
	}
	static string Rows( Component device, SWPorts ports, bool output, bool vertical, int limit, int maxRows )
	{
		var list = output ? ports.Outputs : ports.Inputs;
		string rows = "";
		int lineWidth = 0, lines = 0;
		foreach ( var pin in list )
		{
			string value = "—";
			if ( output ) value = Sample(device,pin);
			else
			{
				var cable = SWCable.At(device,pin.Name);
				if ( cable.IsValid() ) value = Sample(cable.Source,SWPorts.Find(cable.Source,cable.Output,true));
			}
			string kind = pin.Kind == SWLink.Number ? "" : " ["+pin.Kind+"]";
			string entry = Clean(pin.Label(device)) + kind + " = " + value;
			// Wrap compact lists between complete readings, including on narrow screens.
			bool newLine = vertical || lineWidth == 0 || lineWidth + 3 + entry.Length > 34;
			string gap = lines == 0 ? "" : newLine ? "\n" : "   ";
			if ( (newLine && lines >= maxRows) || rows.Length + gap.Length + entry.Length > limit - 2 )
				return rows + " …";
			if ( newLine ) lines++;
			lineWidth = newLine ? entry.Length : lineWidth + gap.Length + entry.Length;
			rows += gap + entry;
		}
		return rows;
	}
	string TitleOf( Component device )
	{
		if ( device is SW2Chip chip ) return Clean(chip.Status);
		if ( device is SWDevice wire ) return Clean(wire.SignalDisplayName);
		return Clean(device.GameObject.Name);
	}
	bool Allowed( Component device )
	{
		return device.IsValid() && device.Active && device.Scene == Scene && device.GetComponentInParent<Player>() == null &&
			CanTarget(device.GameObject) && (device.WorldPosition-Player.EyeTransform.Position).Length <= 4096f && SWPorts.For(device) != null;
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Request( Component device, int action, bool vertical )
	{
		if ( !Networking.IsHost || !Player.IsValid() || Player.Network.Owner != Rpc.Caller || action < 0 || action > 3 ) return;
		if ( !Active && (action != 0 || device.IsValid()) ) return;
		if ( action == 0 && Time.Now < _nextRead ) return;
		_nextRead = Time.Now + 0.09f;
		if ( action == 3 ) _pins.Clear();
		if ( !Allowed(device) ) device = null;
		if ( action == 1 && device.IsValid() && _pins.Count < 8 && !_pins.Contains(device) ) _pins.Add(device);
		if ( action == 2 ) _pins.Remove(device);
		for ( int i=_pins.Count-1; i>=0; i-- )
			if ( !Allowed(_pins[i]) ) _pins.RemoveAt(i);

		// Reserve room for every pin in the 3200-character watch budget.
		// Send complete title/input/output groups so values never need parsing.
		var zones = new List<Component>();
		var watches = new string[_pins.Count * 3];
		int count = Math.Max( 1, _pins.Count );
		int limit = Math.Min( 720, (3200 / count - 48) / 2 );
		// Allow two lines per card for the title and padding. Give unused
		// rows from a short direction to the other side.
		int rows = 50 / count - 2;
		for ( int i=0; i<_pins.Count; i++ )
		{
			var pin = _pins[i];
			if ( pin is SWTrigger trigger && trigger.CanPreview( Rpc.Caller ) ) zones.Add( pin );
			var ports = SWPorts.For( pin );
			int inputRows = Math.Max( rows / 2, rows - ports.Outputs.Count );
			int outputRows = rows - Math.Min( inputRows, ports.Inputs.Count );
			watches[i*3] = TitleOf( pin );
			watches[i*3+1] = Rows( pin, ports, false, vertical, limit, inputRows );
			watches[i*3+2] = Rows( pin, ports, true, vertical, limit, outputRows );
		}
		string inputs = "", outputs = "";
		if ( device.IsValid() )
		{
			inputs = Ports(device,false,true);
			outputs = Ports(device,true,true);
			if ( inputs != "" ) inputs = TitleOf(device)+"\n"+inputs;
			else outputs = TitleOf(device)+"\n"+outputs;
		}
		Reply(device,inputs,outputs,watches,zones.ToArray());
	}
	[Rpc.Owner( NetFlags.HostOnly )]
	public void Reply( Component device, string inputs, string outputs, string[] watches, Component[] zones )
	{
		if ( !_hud.IsValid() ) return;
		bool visible = Active && ShowAimedPorts && device == _hud.Focus;
		_hud.ZonePins = zones;
		_hud.Show(visible ? inputs : "",visible ? outputs : "",watches);
	}
}
