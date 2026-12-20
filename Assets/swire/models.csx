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
	public static string Name( int id )
	{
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
	static Model Body( int id ) => Model.Load( id >= 300 ? equipmentPaths[id-300] + ".vmdl" : "wiremodels/wire_"+id+".vmdl" );
	public ModelRenderer Case { get; private set; }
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
		var size = Body(id).Bounds.Size;
		if ( Fitting(id) ) return new Vector3( size.z, size.y, size.x ) * 2f;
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
	public void Create( GameObject parent, int id )
	{
		_id = id;
		_size = Size(id);
		Root = Part(parent,"Wire housing");
		var body = Part(Root,"Case").AddComponent<ModelRenderer>();
		Case = body;
		body.Model = Body(id);
		body.GameObject.LocalRotation = Rotation.FromYaw(Yaw(id));
		if ( id >= 300 )
		{
			if ( Fitting(id) )
			{
				body.GameObject.LocalRotation = Rotation.FromPitch(-90);
				body.GameObject.LocalScale = Vector3.One * 2f;
			}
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
			actuator.LocalScale = new Vector3(1,1,1-0.25f*_travel);
			height *= actuator.LocalScale.z;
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
	public void Destroy() { if ( Root.IsValid() ) Root.Destroy(); }
}
