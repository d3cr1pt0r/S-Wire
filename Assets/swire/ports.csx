// Breen discards delegates at script reload. Keep only the port description on a
// chip and dispatch through the current device code, even for an existing cable.
public enum SWLink { Number, Vector, Text, Memory, Bank, Graphics, Waypoint, Transfer, Ranger, Video, Entity, Grid, Array, Wire, Table, Matrix, Quaternion, Complex, Vector4, Trace, EntityList, Angle }

public sealed class SWPin
{
	public string Name;
	public SWLink Kind;
	public SWOutput Port;
	public bool Reference;
	public Component Provider;
	public int Slot;
	public bool BeaconInput;
	public bool AcceptVector;
	public bool AcceptArray;

	public string Label( Component source ) => source is SWConstants bank ? bank.Label( Name ) : Name;

	public bool Compatible( SWPin output, Component source )
	{
		if ( output == null || !source.IsValid() ) return false;
		if ( Kind == SWLink.Number ) return !output.Reference;
		if ( BeaconInput && !output.Reference ) return source is SWPod || source is SWLaserReceiver || source is SWFinder && output.Slot > 0;
		if ( !output.Reference ) return false;
		if ( Kind==SWLink.EntityList && AcceptArray && output.Kind==SWLink.Array ) return true;
		if ( Kind == SWLink.Wire ) return source is SWMemory || source is SWEgpCanvas && output.Name == "EGP" || output.Kind == SWLink.Wire;
		if ( Kind == SWLink.Vector && output.Kind == SWLink.Angle ) return true;
		if ( AcceptVector && (output.Kind == SWLink.Vector || output.Kind == SWLink.Number && source is SWVectorSource) ) return true;
		if ( output.Kind != SWLink.Number ) return Kind == output.Kind;
		switch ( Kind )
		{
			case SWLink.Vector: return source is SWVectorSource;
			case SWLink.Text: return source is SWTextSource;
			case SWLink.Memory: return source is SWMemory;
			case SWLink.Bank: return source is SWMemoryEndpoint;
			case SWLink.Graphics: return source is SWEgpCanvas;
			case SWLink.Waypoint: return source is SWWaypoint;
			case SWLink.Transfer: return source is SWTransfer;
			case SWLink.Ranger: return source is SWRanger;
			case SWLink.Video: return source is CameraFeed;
		}
		return false;
	}
}

public sealed class SWOutput
{
	public List<SWCable> Connections = new List<SWCable>();
	public float Value { get; private set; }

	public void Emit( SWDevice sender, float value )
	{
		Value = value;
		for ( int i = Connections.Count - 1; i >= 0; i-- )
		{
			var cable = Connections[i];
			if ( cable.IsValid() && cable.Active ) cable.Deliver( value );
		}
	}

	public void Emit( SWDevice sender )
	{
		Emit( sender, 1f );
		Emit( sender, 0f );
	}
}

public sealed class SWPorts
{
	public List<SWPin> Inputs = new List<SWPin>();
	public List<SWPin> Outputs = new List<SWPin>();

	SWPin Add( List<SWPin> list, string name )
	{
		var pin = new SWPin();
		pin.Name = name;
		list.Add( pin );
		return pin;
	}

	// One declaration describes both registration (no input) and delivery.
	// Each cable owns a separate delivery context, so chips never share write state.
	SWPin _input;
	bool _pressed;
	public int Index => _input == null ? -1 : _input.Slot - 1;
	public void Indexed( string name, int index )
	{
		if ( Registering ) Add( Inputs, name ).Slot = index + 1;
	}
	public bool Registering => _input == null;
	public bool Changed { get; private set; }
	public float Value { get; private set; }
	public Component Source { get; private set; }

	public void Deliver( Component target, SWPin input, float value, bool pressed, Component source )
	{
		Changed = _input != input || Value != value || (_releasing && _written);
		_input = input;
		_pressed = pressed;
		Value = value;
		Source = source;
		var device = target as SWDevice;
		if ( device is SW2Chip chip ) chip.Receive( input.Name, value, pressed, source );
		else if ( device != null ) device.Route( this );
		else Native( target, this );
		Source = null;
	}

	// A cable controls one setting. Remember only that channel, so releasing
	// e.g. Red cannot roll back someone else's change to Green.
	bool _releasing;
	bool _written;
	float _before;
	float _applied;
	CameraFeed _oldFeed;
	CameraFeed _feed;

	public bool Releasing => _releasing;
	float Setting( float current, float next )
	{
		if ( _releasing ) return _written && current == _applied ? _before : current;
		if ( !_written || current != _applied ) _before = current;
		_written = true;
		_applied = next;
		return next;
	}
	bool Switch( bool current ) => Setting( current ? 1f : 0f, Value > 0f ? 1f : 0f ) > 0f;

	void Display( TVEntity tv )
	{
		if ( _releasing )
		{
			if ( !_written || tv.Display != _feed ) return;
			tv.Display = _oldFeed.IsValid() ? _oldFeed : null;
			// A deleted source has no tool request to refresh the TV.
			if ( !_feed.IsValid() ) tv.GameObject.Network.Refresh();
		}
		else
		{
			_oldFeed = tv.Display;
			_feed = Source as CameraFeed;
			_written = true;
			tv.Display = _feed;
		}
	}

	// Drive signals and S&Wire inputs still receive their neutral level.
	public void Release( Component target, SWPin input )
	{
		if ( _input == null ) return;
		_releasing = true;
		Deliver( target, input, 0f, false, null );
		_releasing = false;
		_input = null;
		_written = false;
		_oldFeed = null;
		_feed = null;
	}

	public bool Number( string name ) => Link( name, SWLink.Number );
	public bool Pulse( string name ) => Number( name ) && _pressed;
	public bool Link( string name, SWLink kind, bool beaconInput = false, bool acceptVector = false, bool acceptArray = false )
	{
		if ( _input != null ) return _input.Name == name && _input.Kind == kind;
		var pin = Add( Inputs, name );
		pin.Kind = kind;
		pin.BeaconInput = beaconInput;
		pin.AcceptVector = acceptVector;
		pin.AcceptArray = acceptArray;
		return false;
	}
	public void Output( string name, SWOutput port, int slot = 0 )
	{
		if ( _input != null ) return;
		var pin = Add( Outputs, name );
		pin.Port = port;
		pin.Slot = slot;
	}
	public void Reference( string name, SWLink kind = SWLink.Number, int slot = 0 )
	{
		if ( _input != null ) return;
		var pin = Add( Outputs, name );
		pin.Reference = true;
		pin.Slot = slot;
		pin.Kind = kind;
	}

	public static SWPin Find( Component chip, string name, bool output )
	{
		if ( !chip.IsValid() ) return null;
		var pins = For( chip );
		if ( pins == null ) return null;
		var list = output ? pins.Outputs : pins.Inputs;
		foreach ( var pin in list ) if ( pin.Name == name ) return pin;
		return null;
	}

	// Adapt the eight built-in Sandbox devices directly to Wire inputs and outputs.
	public static SWPorts For( Component chip )
	{
		var device = chip as SWDevice;
		if ( device != null ) return device.Pins();
		return Native( chip, new SWPorts() );
	}

	// Use the same absolute settings and disconnect behavior before and
	// after the Wire Wheel tool adds a controller to a Sandbox wheel.
	public void WheelSettings( WheelEntity wheel )
	{
		if ( Number( "Speed" ) && Changed && wheel.IsValid() ) wheel.Speed = Setting( wheel.Speed, SWMath.Limit( Value, 0f, 1f ) );
		if ( Number( "Torque" ) && Changed && wheel.IsValid() ) wheel.Power = Setting( wheel.Power, SWMath.Limit( Value, 0f, 1f ) );
	}

	static SWPorts Native( Component chip, SWPorts p )
	{
		var bulb = chip as PointLightEntity;
		var spot = chip as SpotLightEntity;
		var wheel = chip as WheelEntity;
		var jet = chip as ThrusterEntity;
		var ball = chip as HoverballEntity;
		var tv = chip as TVEntity;
		if ( chip is ButtonEntity ) p.Output( "Pressed", null );
		else if ( chip is CameraFeed ) p.Reference( "Video" );
		else if ( tv != null )
		{
			if ( p.Link( "Display", SWLink.Video ) ) p.Display( tv );
			if ( p.Number( "On" ) && p.Changed ) tv.On = p.Switch( tv.On );
		}
		else if ( bulb != null )
		{
			if ( p.Number( "On" ) && p.Changed ) bulb.On = p.Switch( bulb.On );
			if ( p.Number( "Red" ) && p.Changed ) bulb.Color = bulb.Color.WithRed( p.Setting( bulb.Color.r, SWMath.Limit( p.Value / 255f, 0f, 1f ) ) );
			if ( p.Number( "Green" ) && p.Changed ) bulb.Color = bulb.Color.WithGreen( p.Setting( bulb.Color.g, SWMath.Limit( p.Value / 255f, 0f, 1f ) ) );
			if ( p.Number( "Blue" ) && p.Changed ) bulb.Color = bulb.Color.WithBlue( p.Setting( bulb.Color.b, SWMath.Limit( p.Value / 255f, 0f, 1f ) ) );
			if ( p.Number( "Brightness" ) && p.Changed ) bulb.Brightness = p.Setting( bulb.Brightness, SWMath.Limit( p.Value, 0f, 50f ) );
			if ( p.Number( "Distance" ) && p.Changed ) bulb.Radius = p.Setting( bulb.Radius, SWMath.Limit( p.Value, 0f, 10000f ) );
			if ( p.Number( "Trigger" ) ) bulb.ToggleSignal( p.Value > 0f );
			if ( p.Pulse( "TurnOn" ) ) bulb.TurnOnSignal();
			if ( p.Pulse( "TurnOff" ) ) bulb.TurnOffSignal();
		}
		else if ( spot != null )
		{
			if ( p.Number( "On" ) && p.Changed ) spot.On = p.Switch( spot.On );
			if ( p.Number( "Red" ) && p.Changed ) spot.Color = spot.Color.WithRed( p.Setting( spot.Color.r, SWMath.Limit( p.Value / 255f, 0f, 1f ) ) );
			if ( p.Number( "Green" ) && p.Changed ) spot.Color = spot.Color.WithGreen( p.Setting( spot.Color.g, SWMath.Limit( p.Value / 255f, 0f, 1f ) ) );
			if ( p.Number( "Blue" ) && p.Changed ) spot.Color = spot.Color.WithBlue( p.Setting( spot.Color.b, SWMath.Limit( p.Value / 255f, 0f, 1f ) ) );
			if ( p.Number( "Brightness" ) && p.Changed ) spot.Brightness = p.Setting( spot.Brightness, SWMath.Limit( p.Value, 0f, 50f ) );
			if ( p.Number( "Distance" ) && p.Changed ) spot.Radius = p.Setting( spot.Radius, SWMath.Limit( p.Value, 0f, 10000f ) );
			if ( p.Number( "Angle" ) && p.Changed ) spot.Angle = p.Setting( spot.Angle, SWMath.Limit( p.Value, 0f, 90f ) );
			if ( p.Pulse( "Toggle" ) ) spot.ToggleSignal();
			if ( p.Pulse( "TurnOn" ) ) spot.TurnOnSignal();
			if ( p.Pulse( "TurnOff" ) ) spot.TurnOffSignal();
		}
		else if ( jet != null )
		{
			if ( p.Number( "Power" ) && p.Changed ) jet.Power = p.Setting( jet.Power, SWMath.Limit( p.Value, 0f, 4f ) );
			if ( p.Number( "Mul" ) ) jet.ActivateSignal( SWMath.Limit( p.Value, -1f, 1f ) );
			if ( p.Number( "Activate" ) ) jet.ActivateSignal( p.Value );
			if ( p.Number( "Reverse" ) ) jet.ReverseSignal( p.Value );
		}
		else if ( ball != null )
		{
			if ( p.Number( "On" ) && p.Changed && ball.IsEnabled != p.Switch( ball.IsEnabled ) ) ball.ToggleSignal();
			if ( p.Number( "Speed" ) && p.Changed ) ball.Speed = p.Setting( ball.Speed, SWMath.Limit( p.Value, 0f, 20f ) );
			if ( p.Number( "Resistance" ) && p.Changed ) ball.AirResistance = p.Setting( ball.AirResistance, SWMath.Limit( p.Value, 0f, 10f ) );
			if ( p.Number( "TargetZ" ) && !p._releasing )
			{
				// Move through Sandbox's speed-limited control instead of writing its private target.
				float step = Time.Delta * Time.Delta * 5000f * ball.Speed;
				if ( step > 0f ) ball.UpSignal( SWMath.Limit( (p.Value - ball.TargetZ) / step, -1f, 1f ) );
			}
			p.Output( "Z", null );
			p.Output( "TargetZ", null );
			p.Output( "Error", null );
			if ( p.Number( "Up" ) ) ball.UpSignal( p.Value );
			if ( p.Number( "Down" ) ) ball.DownSignal( p.Value );
			if ( p.Pulse( "Toggle" ) ) ball.ToggleSignal();
		}
		else if ( wheel != null )
		{
			p.WheelSettings( wheel );
			if ( p.Number( "Forward" ) ) wheel.ForwardSignal( p.Value );
			if ( p.Number( "Reverse" ) ) wheel.ReverseSignal( p.Value );
			if ( p.Number( "Brake" ) ) wheel.BrakeSignal( p.Value > 0f );
			if ( p.Number( "TurnLeft" ) ) wheel.TurnLeftSignal( p.Value );
			if ( p.Number( "TurnRight" ) ) wheel.TurnRightSignal( p.Value );
		}
		else return null;
		return p;
	}
}
