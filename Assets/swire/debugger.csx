// The HUD belongs to the local player. It can keep watching a pinned device
// when the player switches tools. Only the host reads live ports.
public sealed class SWDebugHud : Component
{
	public SWDebugger Tool;
	public Component Focus;
	public bool Watching;
	public Component[] ZonePins;
	Sandbox.UI.Label _inputs, _outputs, _watch;
	float _next;

	Sandbox.UI.Label Card( Sandbox.UI.Panel root, string css )
	{
		var label = root.AddChild<Sandbox.UI.Label>();
		label.Classes = "debugcard "+css;
		label.Tokenize = false;
		label.IsRich = false;
		label.Selectable = false;
		label.Style.Set("display: none;");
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
		_inputs = Card(root,"inputs");
		_outputs = Card(root,"outputs");
		_watch = Card(root,"watch");
	}
	void Set( Sandbox.UI.Label label, string text )
	{
		if ( label.Text == text ) return;
		label.Text = text;
		label.Style.Set(text == "" ? "display: none;" : "display: flex;");
	}
	public void Show( string inputs, string outputs, string watch )
	{
		Set(_inputs,inputs);
		Set(_outputs,outputs);
		Set(_watch,watch);
		Watching = watch != "";
	}
	public void Aim( Component target, int action )
	{
		bool changed = Focus != target;
		Focus = target;
		if ( changed ) { Set(_inputs,""); Set(_outputs,""); }
		if ( action != 0 || changed && _next <= 0 ) Read(action);
	}
	void Read( int action )
	{
		_next = 0.15f;
		Tool.Request(Focus,action,Tool.Vertical);
	}
	protected override void OnUpdate()
	{
		if ( !Tool.IsValid() || Tool.IsProxy ) { GameObject.Destroy(); return; }
		if ( !Tool.Active || !Focus.IsValid() )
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
		if ( _next <= 0 && (Focus.IsValid() || Watching) ) Read(0);
	}
	const string Sheet = """
	.debugcard {
		position: absolute; background-color: rgba(13,22,32,0.94);
		border-radius: 8px; padding: 14px 18px; font-family: Inconsolata;
		font-size: 19px; font-weight: 600; white-space: pre-wrap; max-width: 37%;
		pointer-events: none; overflow: hidden; max-height: 78%;
		&.inputs { right: 54%; top: 50%; transform: translateY(-50%); color: #82efd1; }
		&.outputs { left: 54%; top: 50%; transform: translateY(-50%); color: #92cdff; }
		&.watch { left: 2%; top: 6%; color: #f7d49e; font-size: 17px; max-width: 60%; }
	}
	""";
}

[HiddenToolMode]
[Title( "Debugging Tool" ), Group( "Wire" ), Icon( "bug_report" )]
public sealed class SWDebugger : ToolMode
{
	[Property, Title( "Show ports while aiming" )] public bool ShowPorts { get; set; } = true;
	[Property, Title( "Show detection zones" )] public bool ShowZones { get; set; } = true;
	[Property, Title( "Vertical watch list" )] public bool Vertical { get; set; }
	public override string Description => "Aim to inspect live ports. Pin up to eight devices to keep watching while building.";
	public override string PrimaryAction => "Pin to HUD";
	public override string SecondaryAction => "Unpin";
	public override string ReloadAction => "Clear watches";
	SWDebugHud _hud;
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
			target = hit.GameObject.GetComponentInParent<SWDevice>();
			if ( !target.IsValid() )
				foreach ( var c in hit.GameObject.GetComponents<Component>() )
					if ( SWPorts.For(c) != null ) { target = c; break; }
		}
		IsValidState = target.IsValid();
		if ( ShowZones && target is SWTrigger trigger ) trigger.DrawZone();
		int action = Input.Pressed("reload") ? 3 : Input.Pressed("attack2") ? 2 : Input.Pressed("attack1") ? 1 : 0;
		_hud.Aim(ShowPorts || action != 0 ? target : null,action);
	}

	static string Clean( string value ) => SWText.Clip(value,48).Replace("\n"," ").Replace("\r"," ");
	static string Sample( Component source, SWPin pin )
	{
		if ( pin == null || !source.IsValid() ) return "—";
		if ( source is ButtonEntity button ) return button.IsPressed ? "1" : "0";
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
		var ports = SWPorts.For(device);
		if ( ports == null ) return "";
		var list = output ? ports.Outputs : ports.Inputs;
		if ( list.Count == 0 ) return "";
		string line = output ? "OUT" : "IN";
		foreach ( var pin in list )
		{
			if ( line.Length > 720 ) return line+" …";
			string value = "—";
			if ( output ) value = Sample(device,pin);
			else
			{
				var cable = SWCable.At(device,pin.Name);
				if ( cable.IsValid() ) value = Sample(cable.Source,SWPorts.Find(cable.Source,cable.Output,true));
			}
			string kind = pin.Kind == SWLink.Number ? "" : " ["+pin.Kind+"]";
			line += (vertical ? "\n" : "   ") + Clean(pin.Label(device)) + kind + " = " + value;
		}
		return line;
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
		string watch = "";
		var zones = new List<Component>();
		for ( int i=_pins.Count-1; i>=0; i-- )
		{
			var pin = _pins[i];
			if ( !Allowed(pin) ) { _pins.RemoveAt(i); continue; }
			if ( pin is SWTrigger trigger && trigger.CanPreview( Rpc.Caller ) ) zones.Add( pin );
			string gap = vertical ? "\n" : "    ";
			watch = (i+1)+"  "+TitleOf(pin)+gap+Ports(pin,false,vertical)+gap+Ports(pin,true,vertical)+"\n"+watch;
		}
		string inputs = "", outputs = "";
		if ( device.IsValid() )
		{
			inputs = Ports(device,false,true);
			outputs = Ports(device,true,true);
			if ( inputs != "" ) inputs = TitleOf(device)+"\n"+inputs;
			else outputs = TitleOf(device)+"\n"+outputs;
		}
		Reply(device,inputs,outputs,SWText.Clip(watch,3200),zones.ToArray());
	}
	[Rpc.Owner( NetFlags.HostOnly )]
	public void Reply( Component device, string inputs, string outputs, string watch, Component[] zones )
	{
		if ( !_hud.IsValid() ) return;
		bool visible = Active && ShowPorts && device == _hud.Focus;
		_hud.ZonePins = zones;
		_hud.Show(visible ? inputs : "",visible ? outputs : "",watch);
	}
}
