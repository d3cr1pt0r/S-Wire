[Title( "S&Wire" ), Icon( "cable" ), Order( -99 )]
public sealed class SWTab : Sandbox.UI.Panel, IUtilityTab
{
	UIGroupedList _search;
	SWComponentTree _components;
	Sandbox.UI.Panel _body;
	ToolMode _mode;
	UISheet _settings;
	SWGatePicker _picker;
	SWHelp _help;
	GameObject _inspected;
	string _pending;
	int _index;
	float _timeout;
	PlayerInventory _inventory;

	const string BrowseHint = "Open a category to choose a tool or device. Use the search icon to find a name or category.";

	public SWTab()
	{
		Classes = "tab swtab";
		StyleSheet.AddInline( Sheet, "swire/tab" );
		// Sandbox ToolsMenu binds its search button to a direct UIGroupedList
		// child. Use only its Filter, leaving all visible rows to the tree.
		_search = AddChild<UIGroupedList>();
		_search.Style.Display = Sandbox.UI.DisplayMode.None;
		_components = AddChild<SWComponentTree>();
		_components.Build( this );
		_body = AddChild<Sandbox.UI.Panel>();
		_body.Classes = "swdetails";
		TitleRow( "S&Wire" );
		Note( BrowseHint );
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
		string id = tool.IsValid() ? tool.ToolId : mode is SWPlaceWheel ? "SWPlaceWheel" : mode is SWWiringTool ? "SWWiringTool" :
			mode is SWDebugger ? "SWDebugger" : mode is SWPointer ? "SWPointer" : mode is SWWirelinkTool ? "SWWirelinkTool" : "";
		ApplyGate( tool );
		bool gate = tool.IsValid() && tool.IsGate;
		if ( _mode == mode && !_inspected.IsValid() && (!gate || _picker.IsValid()) ) return;
		_inspected = null;
		_mode = mode;
		_components.Present( gate ? "SWPlaceGate" : id );
		// Different gate types have different settings sheets. Keep the tree,
		// search field and scroll position alive while those sheets change.
		string page = "";
		if ( gate && _picker.IsValid() )
		{
			if ( _help.IsValid() ) { page = _help.Page; _help.Delete( true ); }
			if ( _settings.IsValid() ) _settings.Delete( true );
		}
		else
		{
			_body.DeleteChildren( true );
			_body.ScrollOffset = Vector2.Zero;
			TitleRow( id == "" ? "S&Wire" : gate ? "Wire Gate" : mode.Name );
			if ( id == "" ) { Note( BrowseHint ); return; }
			if ( gate ) _picker = _body.AddChild<SWGatePicker>();
		}
		if ( gate ) _picker.Bind( this, tool );
		_help = _body.AddChild<SWHelp>();
		_help.Bind( id, mode, page );
		_settings = _body.AddChild<UISheet>();
		if ( tool.IsValid() ) _settings.Target = tool;
		else _settings.Target = Game.TypeLibrary.GetSerializedObject( mode ).Where( p => UISheet.PropertiesAndButtons( p ) ).ToList();
	}

	public override void Tick()
	{
		base.Tick();
		if ( !IsVisible && _pending == null ) return;
		_components.UpdateFilter( _search.Filter );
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
				if ( obj == _inspected )
				{
					// The stock inspector includes hidden client-editable fields.
					// Housing is selected by thumbnail in Q, never by its numeric ID.
					if ( _housingInspector.IsValid() )
					{
						var sheet = _housingInspector.Descendants.OfType<UISheet>().FirstOrDefault();
						if ( sheet.IsValid() )
						{
							sheet.PropertyFilter = property => UISheet.PropertiesAndButtons( property );
							sheet.Rebuild();
							_housingInspector = null;
						}
					}
					return;
				}
				if ( Inspect( obj ) ) return;
			}
		}
		else _ignored = null;
		Present( mode );
	}
	GameObject _ignored;
	GameObjectInspector _housingInspector;

	public bool Inspect( GameObject obj )
	{
		string id = SWCatalog.ToolFor( obj );
		if ( id == "" ) return false;
		_inspected = obj;
		_body.DeleteChildren( true );
		_body.ScrollOffset = Vector2.Zero;
		TitleRow( obj.Name );
		var device = SWDevice.AtHit( obj );
		_body.AddChild<SWHelp>().Bind( id, device );
		if ( device is SWDiskHead head ) _body.AddChild<SWDiskHeadPicker>().Inspect( head );
		if ( device is SWDisk disk )
		{
			var inventory = Local();
			var gun = inventory.IsValid() ? inventory.GetWeapon<Toolgun>() : null;
			_body.AddChild<SWDiskPicker>().Setup( gun.IsValid() ? gun.GetMode<SWPlaceCdDisk>() : null, disk );
		}
		var host = _body;
		if ( device is SWMotor ) host = _body.AddChild<SWMotorSettings>().Bind( device );
		if ( device is SWConstants ) host = _body.AddChild<SWConstantSettings>().Bind();
		var inspector = host.AddChild<GameObjectInspector>();
		_housingInspector = device != null && (device is SWDisk || device is SWDiskHead || device is SWGraphics || device.TracksInputChanges || device.TracksOutputChanges) ? inspector : null;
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

// Keep Sandbox’s native property bindings, including the inspector's host edit path.
// UISheet defaults to buttons for two options and script properties cannot use ShowIf.
public sealed class SWMotorSettings : Sandbox.UI.Panel
{
	Component _subject;
	EnumControl _mode;
	UISheetRow _rpm, _friction;
	Sandbox.UI.Label _torque;
	int _shown = -1;

	public SWMotorSettings Bind( Component subject )
	{
		_subject = subject;
		StyleSheet.AddInline( "SWMotorSettings { flex-direction: column; width: 100%; }", "swire/motorsettings" );
		return this;
	}

	public override void Tick()
	{
		base.Tick();
		Refresh();
	}

	public void Refresh()
	{
		if ( !_subject.IsValid() ) return;
		// The inspector creates the sheet after selection and can replace its rows.
		if ( !_mode.IsValid() )
		{
			bool paired = _subject is SWMotor motor && motor.Paired;
			foreach ( var row in Descendants.OfType<UISheetRow>().ToList() )
			{
				var label = row.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
				if ( label == null ) continue;
				switch ( label.Text )
				{
					case "Drive mode": _mode = row.Descendants.OfType<EnumControl>().FirstOrDefault(); break;
					case "RPM": _rpm = row; break;
					case "Friction": _friction = row; break;
					case "Torque": _torque = label; break;
					case "Show laser": case "Reach": row.SetClass( "hidden", paired ); break;
					case "Position Offset": row.SetClass( "hidden", _subject is SWMotor ); break;
				}
			}
			if ( !_mode.IsValid() ) return;
			_mode.ButtonGroupOptionCount = 0;
			_shown = -1;
		}
		int current = SWGuide.OperationIndex( _subject );
		if ( current == _shown ) return;
		_shown = current;
		bool speed = current == (int)SWMotorMode.ConstantSpeed;
		if ( _rpm.IsValid() ) _rpm.SetClass( "hidden", !speed );
		if ( _friction.IsValid() ) _friction.SetClass( "hidden", speed );
		if ( _torque.IsValid() ) _torque.Text = speed ? "Max torque" : "Torque";
	}
}

// Keep the native property editors and their bindings alive while browsing slots.
public sealed class SWConstantPage : Sandbox.UI.Label
{
	public SWConstantSettings Settings;
	public int First;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) => Settings.ShowSlots( First );
}

public sealed class SWConstantSettings : Sandbox.UI.Panel
{
	const int PageSize = 4;
	int _first = 1;
	UISheetRow _anchor;
	public SWConstantSettings Bind()
	{
		StyleSheet.AddInline( """
		SWConstantSettings {
			flex-direction: column; width: 100%;
			.slot-pages { gap: 4px; padding: 4px 0; }
			.slot-page { flex-grow: 1; text-align: center; padding: 6px; font-size: 13px;
				pointer-events: all; cursor: pointer; color: white; background-color: #193952; }
			.slot-page:hover { background-color: #26749b; }
			.slot-page.active { background-color: #106e61; }
		}
		""", "swire/valuesettings" );
		var bar = AddChild<Sandbox.UI.Panel>();
		bar.Classes = "slot-pages";
		for ( int i = 1; i <= SWConstantSlots.Count; i += PageSize )
		{
			var page = bar.AddChild<SWConstantPage>();
			page.Settings = this;
			page.First = i;
			page.Text = i + "–" + (i + PageSize - 1);
			page.Classes = "slot-page";
			page.SetClass( "active", i == _first );
		}
		return this;
	}

	public override void Tick()
	{
		base.Tick();
		if ( !_anchor.IsValid() ) ShowSlots( _first );
	}

	public void ShowSlots( int first )
	{
		_first = first;
		foreach ( var page in Descendants.OfType<SWConstantPage>() ) page.SetClass( "active", page.First == first );
		foreach ( var row in Descendants.OfType<UISheetRow>() )
		{
			var name = row.Children.OfType<Sandbox.UI.Label>().FirstOrDefault()?.Text;
			if ( name == null || (!name.StartsWith( "Type " ) && !name.StartsWith( "Value " )) ) continue;
			if ( !int.TryParse( name.Substring( name.IndexOf( ' ' ) + 1 ), out int slot ) ) continue;
			_anchor = row;
			row.SetClass( "hidden", slot < first || slot >= first + PageSize );
		}
	}
}

public sealed class SWHelpAction : Sandbox.UI.Panel
{
	public SWHelp Guide;
	public string Page;
	public string Code;
	public Sandbox.UI.Label Caption;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( Code != null )
		{
			Clipboard.SetText( Code );
			Caption.Text = "Copied";
		}
		else if ( Page == "" ) Guide.Toggle();
		else Guide.ShowPage( Page );
	}
}

public sealed class SWHelp : Sandbox.UI.Panel
{
	string _id;
	Component _subject;
	Sandbox.UI.Label _arrow;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _content;
	List<SWHelpAction> _tabs = new List<SWHelpAction>();
	SWGuide _guide;
	int _operation;
	bool _linked;
	string _portNames;
	public string Page { get; private set; } = "";

	Sandbox.UI.Label Label( Sandbox.UI.Panel parent, string css, string text )
	{
		var label = parent.AddChild<Sandbox.UI.Label>();
		label.Classes = css;
		label.Tokenize = false;
		label.IsRich = false;
		label.Text = text;
		return label;
	}

	SWHelpAction Action( Sandbox.UI.Panel parent, string page )
	{
		var button = parent.AddChild<SWHelpAction>();
		button.Classes = page == "" ? "guide-heading" : "guide-tab";
		button.Guide = this;
		button.Page = page;
		return button;
	}

	public void Bind( string id, Component subject, string page = "" )
	{
		_id = id;
		_subject = subject;
		Classes = "swhelp";
		StyleSheet.AddInline( Sheet, "swire/help" );
		var header = Action( this, "" );
		Label( header, "guide-icon", "menu_book" );
		Label( header, "guide-title", "How it works" );
		_arrow = Label( header, "guide-icon", "expand_more" );
		_body = AddChild<Sandbox.UI.Panel>();
		_body.Classes = "guide-body";
		if ( page != "" ) Open( page );
	}

	public void Toggle()
	{
		if ( Page == "" ) { Open( "Setup" ); return; }
		Page = "";
		_arrow.Text = "expand_more";
		_body.DeleteChildren( true );
		_tabs.Clear();
		_guide = null;
	}

	string PortNames()
	{
		if ( _subject is SWPlaceColorer colorerTool ) return $"{colorerTool.OutputColour}";
		if ( _subject is SWColorer colorerDevice ) return $"{colorerDevice.OutputColour}";
		if ( _subject is SWPlaceSpeed speedometerTool ) return $"{speedometerTool.LocalAxes}|{speedometerTool.Angular}";
		if ( _subject is SWSpeedometer speedometerDevice ) return $"{speedometerDevice.LocalAxes}|{speedometerDevice.Angular}";
		if ( _subject is SWPlaceScreen screenTool ) return $"{screenTool.TwoRows}|{screenTool.Caption}|{screenTool.SecondLabel}|{screenTool.RoundDown}";
		if ( _subject is SWScreen screenDevice ) return $"{screenDevice.TwoRows}|{screenDevice.Caption}|{screenDevice.SecondLabel}|{screenDevice.RoundDown}";
		if ( _subject is SWPlaceRelay relayTool ) return $"{relayTool.Poles}|{relayTool.Throws}|{relayTool.NormalPosition}|{relayTool.Toggle}|{relayTool.NoKeySwitching}";
		if ( _subject is SWRelay relayDevice ) return $"{relayDevice.Poles}|{relayDevice.Throws}|{relayDevice.NormalPosition}|{relayDevice.Toggle}|{relayDevice.NoKeySwitching}";
		if ( _subject is SWPlaceLcd lcdTool ) return $"{lcdTool.ModelId}|{lcdTool.Interactive}";
		if ( _subject is SWPlaceScope scope ) return $"{scope.ModelId}|{scope.Interactive}";
		if ( _subject is SWLcdPanel lcd ) return $"{lcd.Body.Key}|{lcd.Interactive}";
		if ( _subject is SWPlaceRadio radioTool ) return $"{radioTool.Signals}|{radioTool.Channel}|{radioTool.Secure}";
		if ( _subject is SWRadio radioDevice ) return $"{radioDevice.Signals}|{radioDevice.Channel}|{radioDevice.Secure}";
		if ( _subject is SWPlaceTargetFinder finderTool ) return $"{finderTool.MaxTargets}|{finderTool.Shape}|{finderTool.ScanInterval}";
		if ( _subject is SWFinder finderDevice ) return $"{finderDevice.MaxTargets}|{finderDevice.Shape}|{finderDevice.ScanInterval}";
		if ( _subject is SWPlaceInteractiveprop interactivePropTool ) return $"{interactivePropTool.OpenPanel}|{interactivePropTool.SwitchCount}|{interactivePropTool.KnobCount}|{interactivePropTool.ButtonCount}";
		if ( _subject is SWInteractiveProp interactivePropDevice ) return $"{interactivePropDevice.OpenPanel}|{interactivePropDevice.SwitchCount}|{interactivePropDevice.KnobCount}|{interactivePropDevice.ButtonCount}";
		if ( _subject is SWPlaceRanger rangerTool ) return $"{rangerTool.ZeroOnMiss}|{rangerTool.HighResolution}|{rangerTool.Distance}|{rangerTool.OutputDistance}|{rangerTool.OutputPosition}|{rangerTool.OutputMotion}|{rangerTool.OutputAngle}|{rangerTool.OutputColour}|{rangerTool.OutputValue}|{rangerTool.OutputSteamId}|{rangerTool.OutputUniqueId}|{rangerTool.OutputIds}|{rangerTool.OutputNormal}";
		if ( _subject is SWRanger rangerDevice ) return $"{rangerDevice.ZeroOnMiss}|{rangerDevice.HighResolution}|{rangerDevice.Distance}|{rangerDevice.OutputDistance}|{rangerDevice.OutputPosition}|{rangerDevice.OutputMotion}|{rangerDevice.OutputAngle}|{rangerDevice.OutputColour}|{rangerDevice.OutputValue}|{rangerDevice.OutputSteamId}|{rangerDevice.OutputUniqueId}|{rangerDevice.OutputIds}|{rangerDevice.OutputNormal}";
		if ( _subject is SWPlaceTextreceiver textReceiverTool ) return $"{textReceiverTool.LuaPatterns}|{textReceiverTool.Matches}|{textReceiverTool.IgnoreCase}|{textReceiverTool.ListenToChat}|{textReceiverTool.Channel}|{textReceiverTool.Prefix}";
		if ( _subject is SWTextReceiver textReceiverDevice ) return $"{textReceiverDevice.LuaPatterns}|{textReceiverDevice.Matches}|{textReceiverDevice.IgnoreCase}|{textReceiverDevice.ListenToChat}|{textReceiverDevice.Channel}|{textReceiverDevice.Prefix}";
		if ( _subject is SWPlaceValues constantsTool ) return $"{constantsTool.OutputNames}|{constantsTool.Slots.Revision}";
		if ( _subject is SWConstants constantsDevice ) return $"{constantsDevice.OutputNames}|{constantsDevice.Slots.Revision}";
		if ( _subject is SWPlaceVthruster vectorThrusterTool ) return $"{vectorThrusterTool.Axes}|{vectorThrusterTool.AngleInputs}|{vectorThrusterTool.UseMagnitude}";
		if ( _subject is SWVectorThruster vectorThrusterDevice ) return $"{vectorThrusterDevice.Axes}|{vectorThrusterDevice.AngleInputs}|{vectorThrusterDevice.UseMagnitude}";
		if ( _subject is SWPlacePlug plugTool ) return $"{plugTool.ArrayInput}";
		if ( _subject is SWPlug plugDevice ) return $"{plugDevice.ArrayInput}";
		if ( _subject is SWPlaceSocket socketDeviceTool ) return $"{socketDeviceTool.ArrayInput}";
		if ( _subject is SWSocketDevice socketDeviceDevice ) return $"{socketDeviceDevice.ArrayInput}";
		if ( _subject is SWPlaceLight lightTool ) return $"{lightTool.Glow}|{lightTool.Directional}|{lightTool.Radiant}";
		if ( _subject is SWLight lightDevice ) return $"{lightDevice.Glow}|{lightDevice.Directional}|{lightDevice.Radiant}";
		if ( _subject is SWPlaceHudindicator gaugeTool ) return $"{gaugeTool.Style}|{gaugeTool.ShowOwner}|{gaugeTool.ShowValue}";
		if ( _subject is SWHudIndicator gauge ) return $"{gauge.Style}|{gauge.ShowOwner}|{gauge.ShowValue}";
		if ( _subject is SWPlaceGraphics graphicsTool ) return $"{graphicsTool.Transparent} {graphicsTool.CreateFlat}";
		if ( _subject is SWGraphics screen ) return $"{screen.Transparent} {screen.CreateFlat}";
		if ( _subject is SWPlaceEgpHud hudTool ) return $"{hudTool.ShowOwner} {hudTool.AllowGuests}";
		if ( _subject is SWGraphicsHud hud ) return $"{hud.ShowOwner} {hud.AllowGuests} {hud.Scaled}";
		if ( _subject is SWPlaceEgpEmitter emitterTool ) return $"{emitterTool.UseRenderTarget}";
		if ( _subject is SWGraphicsEmitter emitter ) return $"{emitter.UseRenderTarget}";
		if ( _subject is SWPlaceHologrid gridTool ) return $"{gridTool.StartGPS}";
		if ( _subject is SWHoloGrid gridDevice ) return $"{gridDevice.WorldMode}";
		if ( _subject is SWPlaceHoloemitter holoTool ) return $"{holoTool.KeepLatestDot}|{holoTool.MaxFadeTime}";
		if ( _subject is SWHolo holoDevice ) return $"{holoDevice.FrameMode}|{holoDevice.KeepLatestDot}|{holoDevice.MaxFadeTime}";
		if ( _subject is SWPlaceCam cameraTool ) return $"{cameraTool.PlayerView}|{cameraTool.ClientMovement}";
		if ( _subject is SWCameraControl cameraDevice ) return $"{cameraDevice.PlayerView}|{cameraDevice.ClientMovement}";
		if ( _subject is SWPlaceRtScreen renderScreenTool ) return $"{renderScreenTool.Effect}";
		if ( _subject is SWRenderScreen renderScreenDevice ) return $"{renderScreenDevice.Effect}";
		if ( _subject is SWPlaceButton buttonTool ) return $"{buttonTool.Toggle}|{buttonTool.OutputEntity}|{buttonTool.OnValue}|{buttonTool.OffValue}|{buttonTool.PositiveSetOnly}|{buttonTool.StartOn}";
		if ( _subject is SWPlaceDynamicButton dynamicTool ) return $"{dynamicTool.Toggle}|{dynamicTool.OutputEntity}|{dynamicTool.OnValue}|{dynamicTool.OffValue}";
		if ( _subject is SWButton b ) return $"{b.Toggle}|{b.OutputEntity}|{b.OnValue}|{b.OffValue}|{b.PositiveSetOnly}|{b.StartOn}";
		if ( _subject is SWButtonBase button ) return $"{button.Toggle}|{button.OutputEntity}|{button.OnValue}|{button.OffValue}";
		if ( _subject is SWPlaceLatch tool && (int)tool.Mode >= 4 ) return $"{tool.OnValue}|{tool.OffValue}";
		if ( _subject is SWLatch latch && (int)latch.Mode >= 4 ) return $"{latch.OnValue}|{latch.OffValue}";
		if ( _subject is SW2Chip chip ) return chip.Schema;
		return "";
	}

	// A new operation, E2 upload or port rename can leave the same menu open.
	public override void Tick()
	{
		base.Tick();
		if ( Page == "" || !_subject.IsValid() ) return;
		if ( _operation != SWGuide.OperationIndex( _subject ) || (_subject is SWDevice device && _linked != device.ExposeWirelink)
			|| _portNames != PortNames() || _guide.ClockChanged( _subject ) || _guide.BeaconChanged( _subject ) ) Open( Page );
	}

	void Open( string page )
	{
		_operation = SWGuide.OperationIndex( _subject );
		_linked = _subject is SWDevice device && device.ExposeWirelink;
		_portNames = PortNames();
		_guide = SWGuide.Build( _id, _subject );
		_arrow.Text = "expand_less";
		_body.DeleteChildren( true );
		_tabs.Clear();
		Label( _body, "guide-summary", _guide.Summary );
		var bar = _body.AddChild<Sandbox.UI.Panel>();
		bar.Classes = "guide-bar";
		foreach ( string name in new string[] { "Setup", "Inputs", "Outputs", "Memory" } )
		{
			if ( !_guide.Rows.Any( r => r.Page == name ) ) continue;
			var tab = Action( bar, name );
			Label( tab, "guide-caption", name );
			_tabs.Add( tab );
		}
		if ( _tabs.Count <= 1 ) bar.Style.Display = Sandbox.UI.DisplayMode.None;
		_content = _body.AddChild<Sandbox.UI.Panel>();
		_content.Classes = "guide-content";
		ShowPage( page );
	}

	public void ShowPage( string page )
	{
		if ( !_tabs.Any( tab => tab.Page == page ) ) page = "Setup";
		Page = page;
		foreach ( var tab in _tabs ) tab.SetClass( "chosen", tab.Page == page );
		_content.DeleteChildren( true );
		foreach ( var item in _guide.Rows )
		{
			if ( item.Page != page ) continue;
			var row = _content.AddChild<Sandbox.UI.Panel>();
			row.Classes = "guide-row";
			Label( row, "guide-key", item.Title );
			Label( row, "guide-copy", item.Text );
			if ( item.Example != null )
			{
				Label( row, "guide-code", item.Example );
				var copy = Action( row, "Copy" );
				copy.Code = item.Example;
				copy.Caption = Label( copy, "guide-caption", "Copy code" );
			}
		}
	}

	const string Sheet = """
	.swhelp {
		flex-direction: column; font-family: Inter; font-size: 14px; font-weight: 400; color: #d3e2ef;
		background-color: #121e2a; border-radius: 7px; border: 1px solid #35495c;
		.guide-heading, .guide-tab { cursor: pointer; align-items: center; flex-shrink: 0; border-radius: 5px; }
		.guide-heading { padding: 9px 12px; gap: 9px; color: #e6f4ff; background-color: #203447; }
		.guide-heading:hover, .guide-tab:hover { background-color: #2a435a; }
		.guide-icon { font-family: Material Symbols Outlined; font-size: 19px; color: #86d9c6; pointer-events: none; }
		.guide-title { font-weight: 650; flex-grow: 1; pointer-events: none; }
		.guide-body, .guide-content, .guide-row { flex-direction: column; flex-shrink: 0; min-width: 0; width: 100%; }
		.guide-summary, .guide-copy, .guide-key { white-space: normal; flex-shrink: 0; width: 100%; }
		.guide-summary { color: #f0f7ff; font-size: 15px; padding: 12px; }
		.guide-bar { padding: 0 10px 10px; gap: 4px; flex-wrap: wrap; flex-shrink: 0; }
		.guide-tab { flex-grow: 1; justify-content: center; padding: 6px 9px; color: #bccee1; background-color: #1d3043; }
		.guide-caption { font-size: 13px; font-weight: 600; pointer-events: none; }
		.guide-tab.chosen { background-color: #24534e; color: #a4ffdf; }
		.guide-row { border-top: 1px solid #2a3c4d; padding: 10px 12px; gap: 4px; }
		.guide-key { color: #86e5cd; font-weight: 650; }
		.guide-code { font-family: Inconsolata; font-size: 15px; white-space: pre; margin-top: 4px; padding: 9px; background-color: #0a141e; border-radius: 4px; }
	}
	.sandbox-light .swhelp {
		background-color: #f8fbff; border-color: #bccedf; color: #274258;
		.guide-heading, .guide-tab { background-color: #dce9f4; color: #1d3b53; }
		.guide-heading:hover, .guide-tab:hover { background-color: #c9deef; }
		.guide-summary { color: #122e44; }
		.guide-row { border-color: #cedeea; }
		.guide-icon, .guide-key { color: #066553; }
		.guide-code { background-color: #e6eef4; }
		.guide-tab.chosen { background-color: #b7ecdd; color: #084c3c; }
	}
	""";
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

	public void Item( string family, string title, string tool, int index, string alias = "" )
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
		gate.SearchText = (" " + family + " " + title + " " + alias).ToLowerInvariant();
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
