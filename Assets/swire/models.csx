// Stable IDs used by saved tools, prefabs and the replicated device property.
// Converted from the supplied Wiremod archive by Tools/import_wire_models.py.
public sealed class SWModel
{
	static readonly string[] packages = "Capacitor|Logic|Controller I|Controller II|Processor|Resistor|Transistor I|Transistor II".Split('|');
	static readonly string[] boards = "AMD Test|CPU|CPU II|Mini Chip|Mini CPU|Nano Chip|Nano Compare|Nano Logic|Nano Math|Nano Memory|Nano Select|Nano Timer|Nano Trig|RAM|Large Cap|Medium Cap|Small Cap|Control Chip|Gate|Power Cap|Low Poly Gate|Transistor|Small Transistor|Inductor|E2 Controller|E2 Expression|E2 Microchip|E2 Interface|E2 Processor|E2 Modern".Split('|');
	static readonly string[] extras = "Mini CPU II|Nano CPU|Nano Value|Value|Relay".Split('|');
	static readonly string[] caps = "0 1 2 3 4 5 6 7 8 9 Activate Aim Air Alert Arm Cake Charge Clear Clock Compile Coolant Deactivate Divide Down Easy Energy Enter Equals Fire Go Left Minus Muffin Multiply Override Plus Power Blue Green Red Reset Right Set Start Stop Test Toggle Up".Split(' ');
	static readonly string[] classic = "Arm Clear Enter Fire Minus Muffin Plus Reset Set Start Stop".Split(' ');
	static readonly string[] switches = "Toggle|Rocker|Key".Split('|');
	static readonly string[] dynamicCaps = "Tall|Flat|Medium||Tall Small|Flat Small|Medium Small".Split('|');

	static readonly string[] equipment = "Range sensor|Grabber / Forcer|Beam caster|Speed sensor|Siren|Input|Output|Detonator|GPS|Hydraulic|Target finder|Water sensor|Keyboard|Number pad|Gyroscope|Tall gyroscope|Router|Wireless card|Pointer|Fan|Speaker|Subwoofer|Compact speaker|Medium speaker|Small speaker|Small pixel|Pixel|Large pixel|Mini LED|Nano LED|LED|Large LED|Plug|Socket|Small junction|Wide junction|Thruster".Split('|');
	static readonly string[] equipmentPaths = "models/swire/jaanus/wiretool/wiretool_range|models/swire/jaanus/wiretool/wiretool_grabber_forcer|models/swire/jaanus/wiretool/wiretool_beamcaster|models/swire/jaanus/wiretool/wiretool_speed|models/swire/jaanus/wiretool/wiretool_siren|models/swire/jaanus/wiretool/wiretool_input|models/swire/jaanus/wiretool/wiretool_output|models/swire/jaanus/wiretool/wiretool_detonator|models/swire/beer/wiremod/gps|models/swire/beer/wiremod/hydraulic|models/swire/beer/wiremod/targetfinder|models/swire/beer/wiremod/watersensor|models/swire/beer/wiremod/keyboard|models/swire/beer/wiremod/numpad|models/swire/bull/various/gyroscope|models/swire/cheeze/wires/gyroscope|models/swire/cheeze/wires/router|models/swire/cheeze/wires/wireless_card|models/swire/fasteroid/pointer|models/swire/fasteroid/computerfan|models/swire/bull/various/speaker|models/swire/bull/various/subwoofer|models/swire/cheeze/wires/speaker|models/swire/killa-x/speakers/speaker_medium|models/swire/killa-x/speakers/speaker_small|models/swire/jaanus/wiretool/wiretool_pixel_sml|models/swire/jaanus/wiretool/wiretool_pixel_med|models/swire/jaanus/wiretool/wiretool_pixel_lrg|models/swire/fasteroid/led_mini|models/swire/fasteroid/led_nano|models/swire/led|models/swire/led2|models/sbox/industrial/modular_pipe_kit/m_pipe_s_plug|models/sbox/industrial/modular_pipe_kit/m_pipe_s_base|models/sbox/industrial/wiring/wiring_junction_small|models/sbox/industrial/wiring/wiring_junction_wide|models/sbox/industrial/thrusters/thruster_small".Split('|');
	// IDs are persisted in presets and duplications. Append only.
	static readonly string[] stockNames = "MP5|M4A1|USP|1911|Magnum|Shotgun|M700|Car tyre|Bicycle wheel|Tractor wheel|Smooth wheel|Beach ball|Sphere|Medium thruster|Large thruster|Cola can|Studio projector|Desk lamp|Industrial light|Ceiling light|Security light|Bulb fitting|Strip light|Wall light|Valve|Small valve|Computer keyboard|Industrial button|Industrial button 2|Camera|CCTV|Segment|Segment 2|CCTV globe|Gas cylinder|Explosive drum".Split('|');
	static readonly string[] stockPaths = "weapons/mp5/w_mp5.vmdl|weapons/m4a1/w_m4a1.vmdl|weapons/usp/w_usp.vmdl|weapons/1911/w_1911.vmdl|weapons/magnum/w_magnum.vmdl|weapons/shotgun/w_spaghellim4.vmdl|weapons/m700/w_m700.vmdl|models/sbox/vehicles/wheels/car_tyre/car_tyre.vmdl|models/sbox/vehicles/wheels/bike_wheel/bike_wheel.vmdl|models/sbox/vehicles/wheels/tractor_wheel/tractor_wheel.vmdl|models/construction/wheels/wheel_smooth2.vmdl|models/citizen_props/beachball.vmdl|models/dev/sphere.vmdl|models/sbox/industrial/thrusters/thruster_medium.vmdl|models/sbox/industrial/thrusters/thruster_large.vmdl|models/sbox/kitchen/cola_can/cola_can.vmdl|models/sbox/office/studio_light_projector/studio_light_projector.vmdl|models/sbox/office/desk_lamp/desk_lamp.vmdl|models/sbox/industrial/industrial_light/industrial_light.vmdl|models/sbox/industrial/ceiling_light/ceiling_light.vmdl|models/sbox/street/security_light/security_light.vmdl|models/sbox/industrial/light_bulb_fitting/light_bulb_fitting.vmdl|models/sbox/industrial/industrial_strip_light/industrial_strip_light.vmdl|models/sbox/industrial/wall_light/wall_light.vmdl|models/sbox/industrial/modular_pipe_kit/m_pipe_valve_lever.vmdl|models/sbox/industrial/modular_pipe_kit/m_pipe_valve_leversmall.vmdl|models/sbox/office/computer_keyboard/computer_keyboard.vmdl|models/sbox/industrial/big_button/big_button.vmdl|models/sbox/industrial/big_button/big_button_2.vmdl|entities/camera/model/camera_entity.vmdl|models/sbox/street/cctv/cctv.vmdl|models/wiremod/segment.vmdl|models/wiremod/segment2.vmdl|models/sbox/street/cctv_globe/cctv_globe.vmdl|models/sbox/industrial/gas_cylinder/gas_cylinder_01a.vmdl|models/sbox/warehouse/oil_drums/oil_drum_explosive.vmdl".Split('|');
	// Sandbox AttackSound events in gun preset order (400–406). Both pistols
	// use the USP event. Keep the override empty so model changes follow the gun.
	static readonly string[] gunSounds = new string[]
	{
		"weapons/mp5/sounds/mp5_shoot.sound",
		"weapons/m4a1/sounds/m4a1_shoot.sound",
		"weapons/usp/sounds/glock_shoot.sound",
		"weapons/usp/sounds/glock_shoot.sound",
		"weapons/magnum/sounds/revolver_shoot.sound",
		"weapons/shotgun/sounds/shotgun_shoot.sound",
		"weapons/sniper/sounds/m700_shot.sound"
	};

	static string ModelPath( string value )
	{
		var path = value.Trim().ToLowerInvariant();
		return path.StartsWith("prop:") ? path.Substring(5).Trim() : path;
	}

	public static string GunSound( int id, string custom )
	{
		if ( !string.IsNullOrWhiteSpace(custom) )
		{
			var path = ModelPath(custom);
			for ( int i=0; i<gunSounds.Length; i++ )
				if ( stockPaths[i] == path ) return gunSounds[i];
		}
		return id >= 400 && id < 400 + gunSounds.Length ? gunSounds[id-400] : gunSounds[0];
	}

	// Saved IDs 440–444 belong to the optical devices. The two clock sizes use
	// the same native mesh with different mounting faces.
	public const int IndicatorDrum = 445, IndicatorClock = 446, Gravestone = 447, TrafficCone = 448, StationClock = 449;
	public const int Beacon = 450, Locator = 451, Powerbox = 452;
	static readonly string[] indicatorNames = { "Water barrel", "Clock", "Gravestone", "Traffic cone", "Station clock" };
	static readonly string[] indicatorPaths = {
		"models/sbox/warehouse/water_drum/water_drum_01_base.vmdl",
		"models/sbox/home/clock_01/clock_01.vmdl",
		"swire/outputs/gravestone.vmdl",
		"models/sbox/street/traffic_cone/traffic_cone.vmdl",
		"models/sbox/home/clock_01/clock_01.vmdl"
	};
	static bool IndicatorProp( int id ) => id >= IndicatorDrum && id <= StationClock;

	public static int[] Choices( SWPlacement tool )
	{
		if ( tool is SWPlaceWaypoint ) return new int[] { Powerbox, 300, 304 };
		if ( tool is SWPlaceLocator ) return new int[] { Locator, 300, 304 };
		if ( tool is SWPlaceRtCamera ) return new int[] { 429, 430 };
		if ( tool is SWPlaceCdRay ) return SWDiskHead.Models;
		if ( tool is SWPlaceCdLock ) return new int[] { SWDiskLock.Spindle };
		if ( tool is SWPlaceCdDisk ) return new int[] { 440, 441, 442, 443 };
		if ( tool is SWPlaceAdvanced ) return new int[] { 313, 305, 306, 426, 334 };
		if ( tool is SWPlaceButton ) return new int[] { 427, 428 };
		if ( tool is SWPlaceDualInput ) return new int[] { 313, 305, 306, 426, 334 };
		if ( tool is SWPlaceDynamicButton ) return new int[] { 427, 428 };
		if ( tool is SWPlaceLever ) return new int[] { 424, 425 };
		if ( tool is SWPlaceInput ) return new int[] { 313, 305, 306, 426, 334 };
		if ( tool is SWPlaceTextentry ) return new int[] { 312, 305, 426 };
		if ( tool is SWPlaceGpulibSwitcher ) return new int[] { 304, 300, 335 };
		if ( tool is SWPlaceCam ) return new int[] { 304, 300, 429, 334, 335 };
		if ( tool is SWPlaceColorer ) return new int[] { 300, 304, 302, 328, 430, 334 };
		if ( tool is SWPlaceHudindicator ) return new int[] { 304, 327, 326, 325, 300, 330, 331, 431, 432, 328, 329, 421, 423 };
		if ( tool is SWPlaceIndicator ) return new int[] { 304, 327, 326, 325, 300, 330, 331, 431, 432, 328, 329,
			IndicatorDrum, IndicatorClock, Gravestone, 415, TrafficCone, StationClock, 421, 423 };
		if ( tool is SWPlaceLamp ) return new int[] { 416, 417, 418, 419, 420 };
		if ( tool is SWPlaceLight ) return new int[] { 421, 418, 422, 423, 420, 416 };
		if ( tool is SWPlacePainter ) return new int[] { 304, 300, 302, 328, 430, 334 };
		if ( tool is SWPlacePixel ) return new int[] { 304, 327, 326, 325, 300, 330, 331, 415, 431, 432, 328, 329 };
		if ( tool is SWPlaceTrail ) return new int[] { 300, 304, 334, 433 };
		if ( tool is SWPlaceBalloondeployer ) return new int[] { 434, 335 };
		if ( tool is SWPlaceClutch ) return new int[] { 304, 300, 334, 335 };
		if ( tool is SWPlaceDetonator ) return new int[] { 307, 428, 427 };
		if ( tool is SWPlaceExplosive ) return new int[] { 435, 434 };
		if ( tool is SWPlaceSimpleExplosive ) return new int[] { 435, 434 };
		if ( tool is SWPlaceHoverball ) return new int[] { 411, 412 };
		if ( tool is SWPlaceHydraulic ) return new int[] { 309, 304, 334, 335 };
		if ( tool is SWPlaceMotor || tool is SWPlaceServo ) return new int[] { 304, 42, 48, 334, 335 };
		if ( tool is SWPlaceThruster ) return new int[] { 336, 413, 414, 415 };
		if ( tool is SWPlaceTurret ) return new int[] { 400, 401, 402, 403, 404, 405, 406 };
		if ( tool is SWPlaceVthruster ) return new int[] { 336, 413, 414, 415, 303 };
		if ( tool is SWPlaceRanger ) return new int[] { 300, 304, 302, 328, 430, 433, 334 };
		if ( tool is SWPlaceTargetFinder ) return new int[] { 310, 334 };
		return null;
	}

	// Only the tools filter old selections. SWDevice still resolves chip IDs in saved builds.
	public static int ThrustHousing( int id ) => id >= 300 && id <= 336 || id >= 413 && id <= 415 ? id : 336;

	public static bool Dedicated( int id ) => id == 310 || id == Powerbox || id == Locator || id == SWDiskShape.Medium || id == 429 || id == 400 || id == 411 || id == 416 || id == 421 || id == 424;
	public static int Select( int id, int preset, bool indicator = false, bool rt = false )
	{
		if ( preset == 0 ) return 0;
		if ( id == 0 ) return preset;
		if ( indicator && IndicatorProp(id) ) return id;
		if ( preset==SWScreenFit.Auto ) return SWScreenFit.Design(id);
		if ( SWScreenFit.Known(preset) ) return SWScreenFit.Known(id) && id!=SWScreenFit.Auto && (id<=SWScreenFit.Last || rt || preset==SWScreenFit.Monitor && id<=SWScreenFit.LastLcd) ? id : preset;
		if ( preset == 310 ) return id == 334 ? id : preset;
		if ( preset == Locator || preset == Powerbox ) return id == 300 || id == 304 ? id : preset;
		if ( preset == Beacon || preset == SWDiskLock.Spindle ) return preset;
		if ( preset == SWDiskShape.Medium ) return SWDiskShape.Known(id) ? id : preset;
		if ( preset == 429 ) return id == 430 ? 430 : 429;
		if ( preset == 400 ) return id >= 400 && id <= 406 ? id : preset;
		if ( preset == 411 || preset == 424 ) return id == preset+1 ? id : preset;
		if ( preset == 416 || preset == 421 ) return id >= 416 && id <= 423 ? id : preset;
		if ( id == 427 || id == 428 ) return id;
		if ( (preset < 100 || preset >= 300) && id >= 413 && id < 400+stockNames.Length ) return id;
		return Resolve( id, preset >= 100 && preset < 250, preset >= 250 && preset < 300 );
	}
	static bool LocalSegment( int id ) => (id == 431 || id == 432) && !FileSystem.Mounted.FileExists(stockPaths[id-400]+"_c");
	static float ModelScale( int id ) => id == IndicatorClock ? 0.375f : Fitting(id) ? 2f : id == 432 && LocalSegment(id) ? 0.5f : 1f;
	public static Model Stock( int id )
	{
		if ( id == Powerbox ) return Model.Load("swire/sensors/powerbox.vmdl");
		if ( id == Locator ) return Model.Load("swire/sensors/locator_beacon.vmdl");
		if ( id == Beacon ) return Model.Load("swire/sensors/beacon_housing.vmdl");
		if ( IndicatorProp(id) ) return Model.Load( indicatorPaths[id-IndicatorDrum] );
		// These two optional models are supplied by Wiremod Port. Standalone games
		// use the S&Wire seven-segment mesh in two different sizes.
		if ( id == SWDiskLock.Spindle ) return Model.Load("wiremodels/optical/lock.vmdl");
		if ( SWDiskShape.Known(id) ) return SWDiskShape.Stock(id);
		if ( SWScreenFit.Known(id) ) return Model.Load(SWScreenFit.Body(id).Path);
		if ( LocalSegment(id) ) return Model.Load("swire/gates/segment.vmdl");
		var model = Model.Load( stockPaths[id-400] );
		if ( model != null && !model.IsError ) return model;
		return Model.Load( id == 431 || id == 432 ? "swire/gates/segment.vmdl" : "models/dev/box.vmdl" );
	}
	public static string Name( int id )
	{
		if ( id == Powerbox ) return "Powerbox";
		if ( id == Locator ) return "Locator puck";
		if ( id == Beacon ) return "Beacon Sensor";
		if ( IndicatorProp(id) ) return indicatorNames[id-IndicatorDrum];
		if ( id == SWDiskLock.Spindle ) return "Disk spindle";
		if ( SWDiskShape.Known(id) ) return SWDiskShape.Name(id);
		if ( id == SWScreenFit.Auto ) return "Flat panel";
		if ( SWScreenFit.Known(id) ) return SWScreenFit.Body(id).Title;
		if ( id >= 400 && id < 400 + stockNames.Length ) return stockNames[id-400];
		if ( id >= 300 && id < 300 + equipment.Length ) return equipment[id-300];
		if ( id >= 1 && id <= 24 ) return (id > 16 ? "Nano " : id > 8 ? "Mini " : "") + packages[(id-1)%8];
		if ( id >= 25 && id <= 54 ) return boards[id-25];
		if ( id >= 55 && id <= 66 ) return (id < 61 ? "Mini " : "Nano ")+boards[24+(id-55)%6];
		if ( id >= 67 && id <= 71 ) return extras[id-67];
		if ( id >= 100 && id <= 147 || id >= 150 && id <= 197 ) return caps[id%50];
		if ( id >= 200 && id <= 210 ) return classic[id-200];
		if ( id >= 220 && id <= 229 ) return caps[id-220];
		if ( id >= 230 && id <= 232 ) return switches[id-230];
		if ( id >= 250 && id <= 256 ) return dynamicCaps[id-250];
		return "";
	}
	public static int Resolve( int id, bool button, bool variable )
	{
		if ( variable ) return id >= 250 && id <= 256 && id != 253 ? id : 250;
		if ( button ) return id >= 100 && id < 250 && Name(id) != "" ? id : 136;
		return id >= 1 && id <= 71 || id >= 300 && id < 300 + equipment.Length ? id : 2;
	}
	public GameObject Root;
	ModelRenderer _moving;
	int _id;
	float _travel;
	Vector3 _size;
	static bool Separate( int id ) => id >= 100 && id <= 232;
	static Model Body( int id ) => id >= 400 ? Stock(id) : Model.Load( id >= 300 ? equipmentPaths[id-300] + ".vmdl" : "wiremodels/wire_"+id+".vmdl" );
	public ModelRenderer Case { get; private set; }
	public Vector3 Dimensions => _size;
	public Vector3 Outlet { get; private set; }
	public bool Box { get; private set; }
	public bool RawPivot => _id == SWDiskLock.Spindle || SWDiskShape.Known(_id) || _id >= 400 && _id <= 406;
	public Vector3 Center => RawPivot ? (Box ? Vector3.Zero : Case.Model.Bounds.Center) : Vector3.Up * (_size.z * 0.5f);
	Vector3 _scale = Vector3.One;

	// Resolve a mounted mesh only. This never instantiates a user-supplied prefab.
	public static Model Custom( string value )
	{
		if ( string.IsNullOrWhiteSpace(value) || value.Length > 200 ) return null;
		string path = ModelPath(value);
		if ( path == "box" ) return Model.Load("models/dev/box.vmdl");
		if ( !path.EndsWith(".vmdl") || path.StartsWith("/") || path.Contains("..") || path.Contains(":") || path.Contains("\\") ) return null;
		if ( !FileSystem.Mounted.FileExists(path+"_c") && !FileSystem.Mounted.FileExists(path) ) return null;
		var model = Model.Load(path);
		if ( model == null || model.IsError || !(model.Bounds.Size.Length > 0 && model.Bounds.Size.Length <= 1024) ) return null;
		return model;
	}
	static bool Fitting( int id ) => id == 332 || id == 333;
	static Model Cap( int id ) => Model.Load("wiremodels/cap_"+id+".vmdl");
	static float Yaw( int id )
	{
		if ( id == 313 ) return 180f; // Number row 7–9 faces the top of the placement.
		if ( id == 71 || id >= 230 ) return 0f;
		if ( id >= 100 && id < 200 ) return 180f;
		return -90f;
	}
	public static Vector3 Size( int id )
	{
		if ( SWScreenFit.Known(id) ) return SWScreenFit.Body(id).Size;
		var size = Body(id).Bounds.Size * ModelScale(id);
		if ( Fitting(id) ) return new Vector3( size.z, size.y, size.x );
		if ( Separate(id) ) size.z = MathF.Max(size.z,Cap(id).Bounds.Maxs.z);
		// AMD Test is a single plane. Give it a selectable collision surface.
		size.z = MathF.Max(size.z,0.05f);
		return Yaw(id) == -90f ? new Vector3(size.y,size.x,size.z) : size;
	}
	GameObject Part( GameObject parent, string name )
	{
		var obj = new GameObject(true,name);
		obj.NetworkMode = NetworkMode.Never;
		obj.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		if ( parent.IsValid() ) obj.Parent = parent;
		obj.LocalPosition = Vector3.Zero;
		obj.LocalRotation = Rotation.Identity;
		obj.LocalScale = Vector3.One;
		return obj;
	}
	// The native camera looks along +X and CCTV along -Y. Mount both facing local +Z.
	public static Vector3 CameraSize( int id )
	{
		var size = Stock(id).Bounds.Size;
		return id == 430 ? new Vector3(size.z,size.x,size.y) : new Vector3(size.z,size.y,size.x);
	}
	public void Create( GameObject parent, int id, string custom = "", bool thruster = false, bool indicator = false, bool camera = false )
	{
		_id = id;
		_size = Size(id);
		Root = Part(parent,"Wire housing");
		var body = Part(Root,"Case").AddComponent<ModelRenderer>();
		Case = body;
		if ( camera && (id == 429 || id == 430) )
		{
			body.Model = Stock(id);
			_size = CameraSize(id);
			body.LocalRotation = Rotation.FromPitch(-90) * Rotation.FromYaw(id == 430 ? 90 : 0);
			body.LocalPosition = Center - body.LocalRotation * body.Model.Bounds.Center;
			body.RenderType = ModelRenderer.ShadowRenderType.Off;
			return;
		}
		var replacement = id == Beacon || id == SWDiskLock.Spindle ? null : Custom(custom);
		if ( id == SWDiskLock.Spindle || SWDiskShape.Known(id) )
		{
			body.Model = replacement ?? Body(id);
			_size = body.Model.Bounds.Size;
			return;
		}
		if ( thruster && (id >= 300 || replacement != null) )
		{
			body.Model = replacement ?? Body( id );
			Box = replacement != null && ModelPath( custom ) == "box";
			var path = replacement != null ? ModelPath( custom ) : id >= 400 ? stockPaths[id-400] : equipmentPaths[id-300] + ".vmdl";
			int nozzle = path == equipmentPaths[36] + ".vmdl" ? 336 : path == stockPaths[13] ? 413 :
				path == stockPaths[14] ? 414 : path == stockPaths[15] ? 415 : 0;
			body.LocalRotation = nozzle == 336 || nozzle == 413 || nozzle == 414 ? Rotation.FromPitch( 180 ) :
				replacement != null ? Rotation.Identity : Fitting( id ) ? Rotation.FromPitch( -90 ) : Rotation.FromYaw( Yaw( id ) );
			var bounds = body.Model.Bounds;
			body.LocalScale = Box ? _size / bounds.Size : Vector3.One * (replacement == null ? ModelScale( id ) : 1f);
			var size = bounds.Size * body.LocalScale;
			// The only rotations are signed axis permutations.
			_size = (body.LocalRotation * size).Abs();
			body.LocalPosition = Center - body.LocalRotation * (bounds.Center * body.LocalScale);
			// Sandbox makeshift_{small,medium,large} and can effect offsets
			// relative to their model pivots, translated to the new seat.
			Outlet = nozzle == 0 ? Vector3.Up * _size.z : body.LocalPosition + Vector3.Up *
				(nozzle == 336 ? 0.50056f : nozzle == 413 ? 0.7425f : nozzle == 414 ? -2.30262f : 8.112f);
			return;
		}
		if ( replacement != null )
		{
			body.Model = replacement;
			var bounds = replacement.Bounds;
			Box = ModelPath(custom) == "box";
			if ( Box ) _scale = _size / bounds.Size;
			else _size = bounds.Size;
			body.LocalScale = _scale;
			body.LocalPosition = Center - bounds.Center * _scale;
			if ( id >= 100 && id < 300 ) { _id = 427; _moving = body; }
			return;
		}
		body.Model = Body(id);
		if ( SWScreenFit.Known(id) ) { SWScreenFit.Body(id).FitModel(body,Vector3.One); return; }
		body.GameObject.LocalRotation = Rotation.FromYaw(Yaw(id));
		if ( id >= 300 )
		{
			if ( id == 427 || id == 428 ) _moving = body;
			if ( Fitting(id) ) body.GameObject.LocalRotation = Rotation.FromPitch(-90);
			// The local segment is already face-up. Mounted ports may supply the
			// original X-facing mesh instead. Seat the rotated bounds in either case.
			if ( indicator && (id == IndicatorDrum || id == 415) )
				body.LocalRotation = Rotation.FromPitch(180);
			if ( id == StationClock || indicator && (id == 431 || id == 432) && _size.x < _size.z )
			{
				body.LocalRotation = Rotation.LookAt( Vector3.Up, Vector3.Forward );
				_size = new Vector3( _size.z, _size.y, _size.x );
			}
			body.GameObject.LocalScale = Vector3.One * ModelScale(id);
			if ( id >= 400 && id <= 406 ) return;
			body.GameObject.LocalPosition = Vector3.Up * (_size.z * 0.5f)
				- body.GameObject.LocalRotation * body.Model.Bounds.Center * body.GameObject.LocalScale.x;
		}
		else if ( Separate(id) )
		{
			_moving = Part(Root,"Actuator").AddComponent<ModelRenderer>();
			_moving.Model = Cap(id);
			_moving.GameObject.LocalRotation = body.GameObject.LocalRotation;
		}
		else if ( id >= 250 ) _moving = body;
	}
	TextRenderer _legend;
	public void PreviewButton( string caption, Color tint )
	{
		if ( string.IsNullOrWhiteSpace(caption) )
		{
			if ( _legend.IsValid() && _legend.Enabled ) _legend.Enabled = false;
			Animate(null,false,tint,1f);
			return;
		}
		if ( !_legend.IsValid() )
		{
			_legend = Part(Root,"Legend").AddComponent<TextRenderer>();
			_initial = true; // Position a new label even if the actuator is stationary.
		}
		string text = SWText.Clip(caption,40);
		if ( _legend.Text != text ) _legend.Text = text;
		_legend.Scale = MathF.Min(0.045f,0.45f/Math.Max(1,text.Length));
		if ( !_legend.Enabled ) _legend.Enabled = true;
		Animate(_legend,false,tint,1f);
	}
	bool _initial = true;
	public void Animate( TextRenderer label, bool pushed, Color tint, float dt )
	{
		float target = pushed ? 1f : 0f;
		if ( _moving.Tint != tint ) _moving.Tint = tint;
		if ( !_initial && target == _travel ) return;
		_initial = false;
		_travel += Math.Clamp(target-_travel,-dt*10f,dt*10f);
		var actuator = _moving.GameObject;
		float height = _size.z;
		if ( _id == 230 || _id == 231 )
		{
			var pivot = Vector3.Up * (_id == 230 ? 0.6f : 0.19f);
			var turn = Rotation.FromPitch(_id == 230 ? -44f*_travel : 12f*_travel-6f);
			actuator.LocalPosition = pivot-turn*pivot;
			actuator.LocalRotation = turn;
		}
		else if ( _id == 232 ) actuator.LocalRotation = Rotation.FromYaw(90f*_travel);
		else if ( _id >= 250 )
		{
			float factor = 1f-0.25f*_travel;
			actuator.LocalScale = new Vector3(_scale.x,_scale.y,_scale.z*factor);
			height *= factor;
			if ( _id >= 400 ) actuator.LocalPosition = Vector3.Up*(height*0.5f) - _moving.Model.Bounds.Center * actuator.LocalScale;
		}
		else
		{
			float shift = -height*0.24f*_travel;
			actuator.LocalPosition = Vector3.Up*shift;
			height += shift;
		}
		if ( label.IsValid() )
		{
			label.GameObject.LocalPosition = Vector3.Up * (height+0.03f);
			label.GameObject.LocalRotation = Rotation.FromPitch(90);
			label.GameObject.LocalScale = Vector3.One * (_size.y*0.05f);
		}
	}
	public void Destroy() { if ( Root.IsValid() ) { Root.Enabled = false; Root.Destroy(); } }
}
