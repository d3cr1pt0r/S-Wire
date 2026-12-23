// One bounded schema drives the host file, the S&Wire utility pages and enforcement.
// Breen scripts cannot declare the static ConVar properties used by ServerSettings.
public sealed class SWLimitRule
{
	public string Key, Title, Group, Description;
	public int Min, Max, Default, Value, Step;

	public int Read() => Value;
	public bool Enabled() => Value != 0;
	public void Toggle( bool on ) => Write( on ? 1 : 0 );
	public void Write( int value )
	{
		if ( !Networking.IsHost || !ServerSettings.CanEdit ) return;
		var limits = SWLimits.Current();
		if ( !limits.Rules.TryGetValue( Key, out var current ) || current != this ) return;
		int next = Math.Clamp( value, Min, Max );
		if ( next == Value ) return;
		Value = next;
		limits.SaveAfter = RealTime.Now + 0.25f;
	}
}

public sealed class SWLimits
{
	const string Path = "swire-server-limits.json";
	static readonly SWLimits[] Shared = new SWLimits[1];
	public Dictionary<string,SWLimitRule> Rules = new Dictionary<string,SWLimitRule>();
	bool _host;
	// Breen preserves static objects on hot reload. Gate categories track the
	// picker automatically. Bump Version for other changes to the rules.
	const int Version = 8;
	int _version;
	string _gateCategories;

	public static SWLimits Current()
	{
		var limits = Shared[0];
		if ( limits == null || limits._version != Version || limits._gateCategories != SWCatalog.GateCategories || limits._host != Networking.IsHost )
		{
			limits = new SWLimits();
			limits._version = Version;
			limits._host = Networking.IsHost;
			if ( limits._host )
			{
				try { limits.Load( FileSystem.Data.ReadJsonOrDefault<Dictionary<string,int>>( Path, null ) ); }
				catch ( Exception ) { Log.Warning( "S&Wire could not read " + Path + ". Using default limits." ); }
			}
			Shared[0] = limits;
		}
		return limits;
	}
	public static int Get( string key ) => Current().Rules[key].Value;
	public static bool On( string key ) => Get( key ) != 0;
	public void Load( Dictionary<string,int> values )
	{
		if ( values == null ) return;
		foreach ( var rule in Rules.Values )
			if ( values.ContainsKey( rule.Key ) ) rule.Value = Math.Clamp( values[rule.Key], rule.Min, rule.Max );
	}
	public float SaveAfter;
	public void Save()
	{
		if ( !Networking.IsHost || !ServerSettings.CanEdit || Current() != this ) return;
		SaveAfter = 0;
		var values = new Dictionary<string,int>();
		foreach ( var rule in Rules.Values )
			if ( rule.Value != rule.Default ) values[rule.Key] = rule.Value;
		try { FileSystem.Data.WriteJson( Path, values ); }
		catch ( Exception ) { Log.Warning( "S&Wire limits changed for this session only. Could not save " + Path ); }
	}

	string _group;
	SWLimitRule Add( string key, string title, int value, int min, int max, string help = "", int step = 1 )
	{
		var rule = new SWLimitRule { Key = key, Title = title, Default = value, Value = value,
			Group = _group, Min = min, Max = max, Step = step, Description = help };
		Rules.Add( key, rule );
		return rule;
	}
	void Switch( string key, string title, bool enabled = true, string help = "" )
	{
		Add( key, title, enabled ? 1 : 0, 0, 1, help );
	}
	void Device( string key, string title, int count )
	{
		Add( "max_" + key, title, count, 0, 999, "Maximum per player. Zero blocks new placements." );
	}
	public SWLimits()
	{
		_group = "Expression 2";
		Add( "ops", "E2 ops per step", 16384, 2048, 65536, "Weighted ops shared by all events in one step. Higher values allow longer uninterrupted runs.", 256 );
		Add( "soft_percent", "Soft quota (%)", 80, 1, 100, "Advisory threshold for perf() and softQuota()." );
		Add( "owner_us", "Owner CPU (µs)", 2000, 100, 10000, "Defer further chips for this owner after this much time in one tick.", 100 );
		Add( "scene_us", "Scene CPU (µs)", 5000, 100, 20000, "Defer further chips across all owners. A running chip can exceed this time.", 100 );
		Add( "timers", "Timers per chip", 32, 0, 32 );
		Add( "print_chars", "Characters per print", 240, 1, 240 );
		Add( "file_chars", "Characters per file", 1024, 1, 1024 );
		Add( "files", "Files per chip", 16, 0, 16 );
		Switch( "getowner", "Allow entity owner queries", true, "Controls the owner(entity) API. Ownership checks always apply to changes." );
		Add( "find_burst", "Find burst", 1, 1, 10, "Maximum saved scene searches per chip. One credit returns each interval." );
		Add( "find_max", "Find results", 64, 1, 64 );
		Add( "find_ms", "Find interval (ms)", 100, 100, 5000 );
		Add( "props", "Props per chip", 8, 0, 8 );
		Add( "prop_ms", "Prop interval (ms)", 250, 250, 5000 );
		Add( "constraints", "Constraints per chip", 12, 0, 12 );
		Add( "sounds", "Sound channels per chip", 4, 0, 4 );
		Add( "sound_ms", "Sound interval (ms)", 200, 200, 5000 );
		Add( "holos", "Holograms per chip", 32, 0, 32 );
		Add( "holo_ms", "Hologram interval (ms)", 50, 50, 5000 );
		Add( "holo_scale", "Maximum hologram scale", 20, 1, 20 );

		_group = "E2 extensions";
		Switch( "ext_Wire", "Wirelink and screen memory" );
		Switch( "ext_Graphics", "EGP" );
		Switch( "ext_Storage", "File storage" );
		Switch( "ext_Find", "Find" );
		Switch( "ext_Trace", "Ranger" );
		Switch( "ext_Signal", "Signals and global variables" );
		Switch( "ext_DataSignal", "Data signals" );
		Switch( "ext_Physics", "Physics and constraints" );
		Switch( "ext_Spawn", "Prop core" );
		Switch( "ext_Holo", "Holograms" );
		Switch( "ext_Sound", "Sound" );
		Switch( "ext_NPC", "NPC" );
		Switch( "ext_Player", "Player" );
		Switch( "ext_Entity", "Entity" );
		Switch( "ext_Server", "Server information" );

		_group = "Screens";
		Add( "lcd_bytes", "Multi-segment LCD layout bytes", 65536, 1, 65536 );
		Add( "lcd_overlap", "Multi-segment LCD overlapping glass areas", 64, 1, 64 );
		Add( "lcd_triangles", "Multi-segment LCD front triangles", 32768, 1, 32768 );
		Add( "lcd_bits", "Multi-segment LCD addressable bits", 32768, 1, 32768 );
		Add( "lcd_shapes", "Multi-segment LCD expanded shapes", 8192, 1, 8192 );
		Add( "lcd_vertices", "Multi-segment LCD vertices per polygon", 128, 1, 128 );
		Add( "lcd_depth", "Multi-segment LCD nesting depth", 16, 1, 16 );
		Add( "lcd_nodes", "Multi-segment LCD nodes", 512, 1, 512 );
		Switch( "egp_screen", "Allow EGP screens" );
		Switch( "egp_hud", "Allow EGP HUDs" );
		Switch( "egp_emitter", "Allow EGP emitters" );
		Add( "egp_bytes", "EGP bytes per second per chip", 262144, 1024, 262144, "", 1024 );
		Add( "egp_objects", "EGP objects", 128, 1, 128 );
		Add( "egp_vertices", "EGP polygon vertices", 64, 3, 64 );
		Add( "digital_bytes", "Digital screen raw bytes per second", 524288, 1024, 524288, "Refill rate for the raw frame buffer. A full frame can still be sent after waiting.", 1024 );
		Add( "scope_samples", "Oscilloscope samples", 100, 1, 200 );

		_group = "Devices";
		Add( "explosive_ms", "Explosive delay (ms)", 200, 200, 10000 );
		Add( "explosive_range", "Explosive radius", 512, 1, 512 );
		Add( "igniter_seconds", "Ignition duration (seconds)", 30, 1, 30 );
		Switch( "igniter_players", "Allow ignition of players" );
		Add( "turret_ms", "Turret minimum delay (ms)", 10, 10, 5000 );
		Switch( "turret_multi", "Allow multiple bullets per shot" );
		Switch( "turret_tracer", "Allow turret tracers" );
		Add( "spawner_ms", "Spawner minimum delay (ms)", 200, 200, 10000 );
		Add( "teleporter_ms", "Teleporter cooldown (ms)", 250, 250, 10000 );
		Add( "clutch_rate", "Clutch friction changes per second", 40, 1, 200 );
		Add( "clutch_links", "Clutch links", 10, 1, 10 );
		Switch( "pod_lock", "Allow locking occupied pods", false );
		Add( "emitter_ms", "Holo emitter batch interval (ms)", 300, 0, 5000 );
		Add( "pod_distance", "Pod exit distance", 1000, 1, 1000 );
		Add( "finder_targets", "Target Finder targets", 10, 1, 10 );
		Add( "finder_bogeys", "Target Finder extra candidates", 30, 0, 30 );
		Switch( "forcer_owner", "Restrict forcers to own props", false, "When off, forcers also accept shared props the owner can edit." );
		Add( "sound_level", "Sound emitter level", 140, 0, 140 );

		_group = "Allowed gate categories";
		_gateCategories = SWCatalog.GateCategories;
		foreach ( string name in _gateCategories.Split( '|' ) )
			Switch( "gate_" + name.ToLowerInvariant().Replace(" ", "_").Replace("-", "_"), name );

		_group = "Player limits";
		Switch( "limit_host", "Apply per-player counts to the host", false );
		Devices();
	}

	void Devices()
	{
		Device( "addressbus", "Address Bus", 20 );
		Device( "adv_input", "Advanced Input", 20 );
		Device( "adv_emarker", "Advanced Marker", 10 );
		Device( "balloondeployer", "Balloon Deployer", 5 );
		Device( "sensor", "Beacon Sensor", 20 );
		Device( "buoyancy", "Buoyancy", 10 );
		Device( "button", "Button", 20 );
		Device( "cam", "Camera Controller", 20 );
		Device( "characterlcd", "Character LCD", 20 );
		Device( "multisegmentlcd", "Multi-segment LCD", 20 );
		Device( "clutch", "Clutch", 8 );
		Device( "colorer", "Colorer", 20 );
		Device( "consolescreen", "Console Screen", 20 );
		Device( "latch", "Constraint Latch", 15 );
		Device( "damage_detector", "Damage Detector", 10 );
		Device( "dataplug", "Data Plug", 20 );
		Device( "dataport", "Data Port", 20 );
		Device( "datarate", "Data Rate", 20 );
		Device( "datasocket", "Data Socket", 20 );
		Device( "data_store", "Data Store", 20 );
		Device( "data_transferer", "Data Transferer", 20 );
		Device( "detonator", "Detonator", 20 );
		Device( "digitalscreen", "Digital Screen", 20 );
		Device( "gpulib_switcher", "GPULib Screen Switcher", 20 );
		Device( "dual_input", "Dual Input", 20 );
		Device( "dhdd", "Dupe Drive", 20 );
		Device( "dynamic_button", "Dynamic Button", 20 );
		Device( "egp", "EGP screens, emitters and HUDs", 5 );
		Device( "emarker", "Entity Marker", 30 );
		Device( "exit_point", "Exit Point", 6 );
		Device( "explosive", "Explosive", 10 );
		Device( "expressions", "Expression 2", 20 );
		Device( "extbus", "Extended Bus", 20 );
		Device( "eyepod", "Eye Pod", 15 );
		Device( "fx_emitter", "FX Emitter", 20 );
		Device( "nailer", "Fastener", 20 );
		Device( "hdd", "Flash Drive", 20 );
		Device( "forcer", "Forcer", 20 );
		Device( "freezer", "Freezer", 10 );
		Device( "friendslist", "Friends List", 8 );
		Device( "gps", "GPS", 10 );
		Device( "gates", "Gates", 100 );
		Device( "gimbal", "Gimbal", 8 );
		Device( "grabber", "Grabber", 20 );
		Device( "graphics_tablet", "Graphics Tablet", 20 );
		Device( "gyroscope", "Gyroscope", 10 );
		Device( "hudindicator", "HUD Indicator", 20 );
		Device( "holoemitter", "Holo Emitter", 10 );
		Device( "hologrid", "Holo Grid", 20 );
		Device( "hoverball", "Hoverball", 30 );
		Device( "hydraulic", "Hydraulic", 16 );
		Device( "igniter", "Igniter", 20 );
		Device( "indicator", "Indicator", 21 );
		Device( "interactiveprop", "Interactive Panel", 20 );
		Device( "input", "Key Input", 20 );
		Device( "keyboard", "Keyboard", 20 );
		Device( "keypad", "Keypad", 10 );
		Device( "lamp", "Lamp", 10 );
		Device( "lever", "Lever", 10 );
		Device( "light", "Light", 8 );
		Device( "locator", "Locator", 30 );
		Device( "materializer", "Materializer", 20 );
		Device( "motor", "Motor", 10 );
		Device( "servo", "Servo", 30 );
		Device( "numpad", "Numpad", 20 );
		Device( "output", "Numpad Output", 10 );
		Device( "cd_disk", "Optical Disk", 20 );
		Device( "cd_lock", "Optical Disk Lock", 20 );
		Device( "cd_ray", "Optical Head", 20 );
		Device( "oscilloscope", "Oscilloscope", 20 );
		Device( "painter", "Painter", 20 );
		Device( "plug", "Plug", 20 );
		Device( "pod", "Pod Controller", 20 );
		Device( "las_receiver", "Pointer Receiver", 20 );
		Device( "spawner", "Prop Spawner", 10 );
		Device( "pixel", "RGB Pixel", 20 );
		Device( "rt_camera", "RT Camera", 20 );
		Device( "rt_screen", "RT Screen", 20 );
		Device( "radio", "Radio", 20 );
		Device( "ranger", "Ranger", 10 );
		Device( "relay", "Relay", 20 );
		Device( "data_satellitedish", "Satellite Dish", 20 );
		Device( "screen", "Screen", 20 );
		Device( "serverinfo", "Server Info", 20 );
		Device( "signal_bridge", "Signal Bridge", 20 );
		Device( "simple_explosive", "Simple Explosive", 20 );
		Device( "socket", "Socket", 20 );
		Device( "soundemitter", "Sound Emitter", 10 );
		Device( "spark", "Spark Light", 20 );
		Device( "speedometer", "Speedometer", 10 );
		Device( "switch", "Switch", 20 );
		Device( "target_finder", "Target Finder", 20 );
		Device( "teleporter", "Teleporter", 3 );
		Device( "textentry", "Text Entry", 20 );
		Device( "textreceiver", "Text Receiver", 10 );
		Device( "textscreen", "Text Screen", 20 );
		Device( "thruster", "Thruster", 10 );
		Device( "trail", "Trail", 20 );
		Device( "trigger", "Trigger", 64 );
		Device( "turret", "Turret", 20 );
		Device( "twoway_radio", "Two-way Radio", 20 );
		Device( "user", "User", 20 );
		Device( "value", "Values and value banks", 20 );
		Device( "vthruster", "Vector Thruster", 10 );
		Device( "vehicle", "Vehicle Controller", 20 );
		Device( "watersensor", "Water Sensor", 20 );
		Device( "waypoint", "Waypoint", 30 );
		Device( "weight", "Weight", 20 );
		Device( "wheel", "Wheel", 30 );
	}

	public string Family( SWDevice d )
	{
		if ( d is SWAddressBus ) return "max_addressbus";
		if ( d is SWAdvancedInput ) return "max_adv_input";
		if ( d is SWMarkerList ) return "max_adv_emarker";
		if ( d is SWBalloon ) return "max_balloondeployer";
		if ( d is SWBeacon ) return "max_sensor";
		if ( d is SWBuoyancy ) return "max_buoyancy";
		if ( d is SWButton ) return "max_button";
		if ( d is SWCameraControl ) return "max_cam";
		if ( d is SWMultiSegmentLcd ) return "max_multisegmentlcd";
		if ( d is SWLcd ) return "max_characterlcd";
		if ( d is SWClutch ) return "max_clutch";
		if ( d is SWColorer ) return "max_colorer";
		if ( d is SWConsole ) return "max_consolescreen";
		if ( d is SWLatchJoint ) return "max_latch";
		if ( d is SWDamage ) return "max_damage_detector";
		if ( d is SWDataPlug ) return "max_dataplug";
		if ( d is SWDataPort && !(d is SWTransfer) ) return "max_dataport";
		if ( d is SWDataRate ) return "max_datarate";
		if ( d is SWDataSocket ) return "max_datasocket";
		if ( d is SWDataStore ) return "max_data_store";
		if ( d is SWTransfer ) return "max_data_transferer";
		if ( d is SWDetonator ) return "max_detonator";
		if ( d is SWDigital ) return "max_digitalscreen";
		if ( d is SWGpuSwitcher ) return "max_gpulib_switcher";
		if ( d is SWDualInput ) return "max_dual_input";
		if ( d is SWDupeDrive ) return "max_dhdd";
		if ( d is SWDynamicButton ) return "max_dynamic_button";
		if ( d is SWEgpCanvas ) return "max_egp";
		if ( d is SWMarker ) return "max_emarker";
		if ( d is SWExit ) return "max_exit_point";
		if ( d is SWExplosive ) return "max_explosive";
		if ( d is SW2Chip ) return "max_expressions";
		if ( d is SWExtendedBus ) return "max_extbus";
		if ( d is SWEyePod ) return "max_eyepod";
		if ( d is SWEffects ) return "max_fx_emitter";
		if ( d is SWFastener ) return "max_nailer";
		if ( d is SWDrive ) return "max_hdd";
		if ( d is SWForcer ) return "max_forcer";
		if ( d is SWFreezer ) return "max_freezer";
		if ( d is SWFriends ) return "max_friendslist";
		if ( d is SWGps ) return "max_gps";
		if ( d is SWAngleGate || d is SWArray && !(d is SWDupeDrive) && !(d is SW2ArrayPin) && !(d is SWArrayChannel) || d is SWCalendar || d is SWCounter ||
			d is SWClock || d is SWDelay || d is SWTimer || d is SWEntityGate ||
			d is SWFunction || d is SWGate || d is SWGridRam || d is SWIf ||
			d is SWMeasure || d is SWMulti || d is SWQuadratic || d is SWRange ||
			d is SWRouter || d is SWUnits || d is SWVectorGate || d is SWWriteOnly ||
			d is SWRam || d is SWRom || d is SWLatch || d is SWReadPort ||
			d is SWWritePort || d is SWEntityProbe || d is SWText || d is SWVector ||
			d is SWDecoder ) return "max_gates";
		if ( d is SWGimbal ) return "max_gimbal";
		if ( d is SWGrabber ) return "max_grabber";
		if ( d is SWTablet ) return "max_graphics_tablet";
		if ( d is SWGyroscope ) return "max_gyroscope";
		if ( d is SWHudIndicator ) return "max_hudindicator";
		if ( d is SWHolo ) return "max_holoemitter";
		if ( d is SWHoloGrid ) return "max_hologrid";
		if ( d is SWHover ) return "max_hoverball";
		if ( d is SWHydraulic ) return "max_hydraulic";
		if ( d is SWIgniter ) return "max_igniter";
		if ( d is SWIndicator ) return "max_indicator";
		if ( d is SWInteractiveProp ) return "max_interactiveprop";
		if ( d is SWInput && !(d is SWAdvancedInput) && !(d is SWDualInput) ) return "max_input";
		if ( d is SWKeyboard ) return "max_keyboard";
		if ( d is SWKeypad ) return "max_keypad";
		if ( d is SWLamp ) return "max_lamp";
		if ( d is SWLever ) return "max_lever";
		if ( d is SWLight ) return "max_light";
		if ( d is SWLocator && !(d is SWWaypoint) ) return "max_locator";
		if ( d is SWMaterial ) return "max_materializer";
		if ( d is SWServo ) return "max_servo";
		if ( d is SWMotor ) return "max_motor";
		if ( d is SWNumpad ) return "max_numpad";
		if ( d is SWKeyOutput ) return "max_output";
		if ( d is SWDisk ) return "max_cd_disk";
		if ( d is SWDiskLock ) return "max_cd_lock";
		if ( d is SWDiskHead ) return "max_cd_ray";
		if ( d is SWScope ) return "max_oscilloscope";
		if ( d is SWPainter ) return "max_painter";
		if ( d is SWPlug ) return "max_plug";
		if ( d is SWPod ) return "max_pod";
		if ( d is SWLaserReceiver ) return "max_las_receiver";
		if ( d is SWSpawner ) return "max_spawner";
		if ( d is SWPixel ) return "max_pixel";
		if ( d is SWRenderCamera ) return "max_rt_camera";
		if ( d is SWRenderScreen ) return "max_rt_screen";
		if ( d is SWRadio ) return "max_radio";
		if ( d is SWRanger ) return "max_ranger";
		if ( d is SWRelay ) return "max_relay";
		if ( d is SWDish ) return "max_data_satellitedish";
		if ( d is SWScreen ) return "max_screen";
		if ( d is SWServer ) return "max_serverinfo";
		if ( d is SWSignalBridge ) return "max_signal_bridge";
		if ( d is SWSimpleExplosive ) return "max_simple_explosive";
		if ( d is SWSocketDevice ) return "max_socket";
		if ( d is SWSound ) return "max_soundemitter";
		if ( d is SWSpark ) return "max_spark";
		if ( d is SWSpeedometer ) return "max_speedometer";
		if ( d is SWSwitch ) return "max_switch";
		if ( d is SWFinder ) return "max_target_finder";
		if ( d is SWTeleporter ) return "max_teleporter";
		if ( d is SWTextEntry ) return "max_textentry";
		if ( d is SWTextReceiver ) return "max_textreceiver";
		if ( d is SWTextScreen ) return "max_textscreen";
		if ( d is SWThruster ) return "max_thruster";
		if ( d is SWTrail ) return "max_trail";
		if ( d is SWTrigger ) return "max_trigger";
		if ( d is SWTurret ) return "max_turret";
		if ( d is SWDuplex ) return "max_twoway_radio";
		if ( d is SWUser ) return "max_user";
		if ( d is SWValue || d is SWConstants ) return "max_value";
		if ( d is SWVectorThruster ) return "max_vthruster";
		if ( d is SWVehicle ) return "max_vehicle";
		if ( d is SWWater ) return "max_watersensor";
		if ( d is SWWaypoint ) return "max_waypoint";
		if ( d is SWWeight ) return "max_weight";
		if ( d is SWWheel ) return "max_wheel";
		return "";
	}

	// Use the categories shown by SWCatalog.Gates. A configured gate can
	// differ from its prefab, so check the final object at publication.
	public static string BinaryGroup( SWBinaryOp op )
	{
		int i = (int)op;
		if ( i >= (int)SWBinaryOp.And && i <= (int)SWBinaryOp.Xnor ) return "gate_logic";
		if ( i >= (int)SWBinaryOp.Equal && i <= (int)SWBinaryOp.GreaterOrEqual ) return "gate_comparison";
		if ( i >= (int)SWBinaryOp.BitAnd && i <= (int)SWBinaryOp.ShiftRight ) return "gate_bitwise";
		if ( i >= (int)SWBinaryOp.Atan2 && i <= (int)SWBinaryOp.AngleDifferenceDegrees ) return "gate_trigonometry";
		return "gate_arithmetic";
	}
	public static string UnaryGroup( SWUnaryOp op )
	{
		if ( op == SWUnaryOp.Not ) return "gate_logic";
		if ( op == SWUnaryOp.BitNot ) return "gate_bitwise";
		if ( (int)op >= (int)SWUnaryOp.Sin && (int)op <= (int)SWUnaryOp.ToRadians ) return "gate_trigonometry";
		return "gate_functions";
	}
	string GateGroup( SWDevice d )
	{
		if ( d is SWGate gate ) return BinaryGroup( gate.Operation );
		if ( d is SWFunction f ) return UnaryGroup( f.Operation );
		if ( d is SWIf || d is SWRouter ) return "gate_logic";
		if ( d is SWRange ) return "gate_comparison";
		if ( d is SWMulti ) return "gate_multi_input";
		if ( d is SWVectorGate || d is SWVector ) return "gate_vector";
		if ( d is SWMeasure ) return "gate_vector_measures";
		if ( d is SWText ) return "gate_text";
		if ( d is SWClock || d is SWDelay || d is SWTimer || d is SWCalendar ) return "gate_time";
		if ( d is SWReadPort || d is SWWritePort ) return "gate_highspeed";
		if ( d is SWServer ) return "gate_server";
		if ( d is SWAngleGate ) return "gate_angle";
		if ( d is SWEntityGate || d is SWEntityProbe ) return "gate_entity";
		if ( d is SWArray ) return "gate_collections";
		if ( d is SWUnits || d is SWQuadratic ) return "gate_arithmetic";
		if ( d is SWGridRam || d is SWWriteOnly || d is SWCounter || d is SWLatch || d is SWRam ) return "gate_memory";
		return "";
	}

	// WheelTool spawns a native wheel first. The S&Wire adapter is added
	// only after that succeeds, so reserve its slot before the native action.
	public bool CanAddWheel( Scene scene, Connection player )
	{
		if ( !Rules["limit_host"].Enabled() && (player == null || player.IsHost) ) return true;
		int remaining = Rules["max_wheel"].Value;
		foreach ( var wheel in scene.GetComponentsInChildren<SWWheel>( true ) )
		{
			var own = wheel.GetComponentInParent<Ownable>();
			if ( (own.IsValid() ? own.Owner : null) == player ) remaining--;
		}
		return remaining > 0;
	}

	// Count only families present in this request, including disabled prefab
	// children. Derive ownership from live objects so undo, cleanup and transfer
	// need no separate bookkeeping. Exclude the batch itself on post-spawn.
	public bool Allows( Scene scene, Connection player, List<GameObject> objects, bool configured = true )
	{
		bool count = Rules["limit_host"].Enabled() || (player != null && !player.IsHost);
		var requested = new Dictionary<string,int>();
		var batch = new HashSet<SWDevice>();
		foreach ( var obj in objects )
		{
			if ( !obj.IsValid() ) continue;
			foreach ( var device in obj.GetComponentsInChildren<SWDevice>( true ) )
			{
				if ( !batch.Add( device ) ) continue;
				if ( configured && device is SWDisk disk && !disk.ValidCopy() )
				{
					if ( player != null && disk.GameObject.Network.Active )
						using ( Rpc.FilterInclude( player ) ) disk.RejectCopy();
					return false;
				}
				if ( configured && device is SWMultiSegmentLcd lcd && !lcd.ValidDesign() ) return false;
				if ( device is SWEgpCanvas )
				{
					string key = device is SWGraphicsHud ? "egp_hud" : device is SWGraphicsEmitter ? "egp_emitter" : "egp_screen";
					if ( !Rules[key].Enabled() ) return false;
				}
				string family = Family( device );
				if ( configured && (family == "max_gates" || device is SWServer) )
				{
					string gate = GateGroup( device );
					// A missing category must follow the rejected-spawn cleanup path.
					if ( gate != "" && (!Rules.TryGetValue( gate, out var rule ) || !rule.Enabled()) ) return false;
				}
				if ( !count || family == "" ) continue;
				if ( !requested.ContainsKey( family ) ) requested[family] = 0;
				requested[family]++;
				if ( requested[family] > Rules[family].Value ) return false;
			}
		}
		if ( requested.Count == 0 ) return true;
		foreach ( var device in scene.GetComponentsInChildren<SWDevice>( true ) )
		{
			if ( !device.IsValid() || batch.Contains( device ) ) continue;
			var own = device.GetComponentInParent<Ownable>();
			if ( (own.IsValid() ? own.Owner : null) != player ) continue;
			string family = Family( device );
			if ( !requested.ContainsKey( family ) ) continue;
			requested[family]++;
			if ( requested[family] > Rules[family].Value ) return false;
		}
		return true;
	}

	public void Populate( UISheet sheet, string group )
	{
		// Breen infers the native serialized property list from CreateRows.
		var rows = ServerSettings.CreateRows( "swire" );
		rows.Clear();
		foreach ( var rule in Rules.Values )
		{
			if ( rule.Group != group ) continue;
			var attributes = new List<Attribute>();
			attributes.Add( new PropertyAttribute() );
			if ( rule.Group == "Player limits" )
			{
				string section = rule.Key == "limit_host" ? "Apply limits" :
					rule.Title[0] <= 'F' ? "Maximum per player A–F" : rule.Title[0] <= 'P' ? "Maximum per player G–P" : "Maximum per player Q–Z";
				attributes.Add( new GroupAttribute( section ) );
			}
			string original = rule.Max == 1 ? (rule.Default == 1 ? "On" : "Off") : rule.Default.ToString();
			attributes.Add( new DescriptionAttribute( rule.Description + " Default = " + original ) );
			if ( rule.Min == 0 && rule.Max == 1 )
			{
				Func<bool> read = rule.Enabled;
				Action<bool> write = rule.Toggle;
				rows.Add( Game.TypeLibrary.CreateProperty<bool>( rule.Title, read, write, attributes.ToArray(), null ) );
			}
			else
			{
				attributes.Add( new RangeAttribute( rule.Min, rule.Max ) );
				attributes.Add( new StepAttribute( rule.Step ) );
				Func<int> read = rule.Read;
				Action<int> write = rule.Write;
				rows.Add( Game.TypeLibrary.CreateProperty<int>( rule.Title, read, write, attributes.ToArray(), null ) );
			}
		}
		sheet.Target = rows;
	}
}

// Sandbox discovers UtilityPage subclasses and groups them in Utilities.
// It also constructs each page to check permissions. Wait until it is actually
// mounted to create its controls, especially the per-player device list.
[Group( "S&Wire" ), Title( "Player Limits" ), Icon( "group" ), Order( 55 )]
public class SWLimitPage : UtilityPage
{
	public virtual string Section => "Player limits";
	public virtual string Note => "Maximum devices of each kind per player. Zero blocks new placements. Existing devices stay in place.";
	public override bool IsPageVisible() => Networking.IsHost && ServerSettings.CanEdit;

	public override void Tick()
	{
		base.Tick();
		if ( ChildrenCount != 0 || !IsPageVisible() ) return;
		AddClass( "page" );
		var note = AddChild<Sandbox.UI.Label>();
		note.AddClass( "note" );
		note.Text = Note;
		SWLimits.Current().Populate( AddChild<UISheet>(), Section );
	}
}

[Group( "S&Wire" ), Title( "Expression 2" ), Icon( "memory" ), Order( 50 )]
public sealed class SWExpressionLimitsPage : SWLimitPage
{
	public override string Section => "Expression 2";
	public override string Note => "Host settings apply on the next chip step. The default is 16,384 weighted ops. Higher limits can increase server frame time.";
}

[Group( "S&Wire" ), Title( "E2 Extensions" ), Icon( "extension" ), Order( 51 )]
public sealed class SWExtensionsPage : SWLimitPage
{
	public override string Section => "E2 extensions";
	public override string Note => "Calling a disabled extension stops the chip with a fault. Restart affected chips after enabling it again.";
}

[Group( "S&Wire" ), Title( "Screen Limits" ), Icon( "monitor" ), Order( 52 )]
public sealed class SWScreenLimitsPage : SWLimitPage
{
	public override string Section => "Screens";
	public override string Note => "Control EGP placement, drawing limits and display updates on this server.";
}

[Group( "S&Wire" ), Title( "Device Settings" ), Icon( "tune" ), Order( 53 )]
public sealed class SWDeviceLimitsPage : SWLimitPage
{
	public override string Section => "Devices";
	public override string Note => "These host limits also apply to values supplied through wire inputs.";
}

[Group( "S&Wire" ), Title( "Gate Categories" ), Icon( "account_tree" ), Order( 54 )]
public sealed class SWGateLimitsPage : SWLimitPage
{
	public override string Section => "Allowed gate categories";
	public override string Note => "Choose which kinds of gates players can place. Existing gates keep working.";
}

public sealed class SWServerLimits : GameObjectSystem, Global.ISpawnEvents
{
	public SWServerLimits( Scene scene ) : base( scene )
	{
		Listen( GameObjectSystem.Stage.StartUpdate, 0, Flush, "S&Wire limits" );
	}
	void Flush()
	{
		if ( Scene != Game.ActiveScene || !Networking.IsHost ) return;
		var limits = SWLimits.Current();
		// Sandbox does not expose ApplyOnRelease to scripts. Coalesce slider
		// changes on disk while the new value takes effect immediately.
		if ( limits.SaveAfter > 0 && (RealTime.Now >= limits.SaveAfter || !SpawnMenuHost.IsOpen) ) limits.Save();
	}
	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		if ( !Networking.IsHost || e.Cancelled || e.Spawner == null || e.Spawner is DuplicatorSpawner ) return;
		var prefab = e.Spawner.Prefab;
		if ( !prefab.IsValid() ) return;
		var objects = new List<GameObject>();
		objects.Add( prefab );
		if ( !SWLimits.Current().Allows( Scene, e.Player, objects, false ) ) e.Cancelled = true;
	}
	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( !Networking.IsHost || e.Spawner is SWSpawn || e.Objects == null || e.Objects.Count == 0 ) return;
		if ( SWLimits.Current().Allows( Scene, e.Player, e.Objects ) ) return;
		foreach ( var obj in e.Objects ) if ( obj.IsValid() ) obj.Destroy();
	}
}
