// Breen discards delegates at script reload. Keep only the port description on a
// chip and dispatch through the current device code, even for an existing cable.
public enum SWLink { Number, Vector, Text, Memory, Bank, Graphics, Waypoint, Transfer, Ranger, Video, Entity, Grid, Array, Wire, Table, Matrix, Quaternion, Complex, Vector4, Trace }

public sealed class SWPin
{
	public string Name;
	public SWLink Kind;
	public SWOutput Port;
	public bool Reference;
	public Component Provider;

	public bool Compatible( SWPin output, Component source )
	{
		if ( output == null || !source.IsValid() ) return false;
		if ( Kind == SWLink.Number ) return !output.Reference;
		if ( !output.Reference ) return false;
		if ( Kind == SWLink.Wire ) return source is SWMemory || source is SWGraphics || output.Kind == SWLink.Wire;
		if ( output.Kind != SWLink.Number ) return Kind == output.Kind;
		switch ( Kind )
		{
			case SWLink.Vector: return source is SWVectorSource;
			case SWLink.Text: return source is SWTextSource;
			case SWLink.Memory: return source is SWMemory;
			case SWLink.Bank: return source is SWMemoryEndpoint;
			case SWLink.Graphics: return source is SWGraphics;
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
	public bool Changed { get; private set; }
	public float Value { get; private set; }
	public Component Source { get; private set; }

	public void Deliver( Component target, SWPin input, float value, bool pressed, Component source )
	{
		Changed = _input != input || Value != value;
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

	public bool Number( string name ) => Link( name, SWLink.Number );
	public bool Pulse( string name ) => Number( name ) && _pressed;
	public bool Link( string name, SWLink kind )
	{
		if ( _input != null ) return _input.Name == name && _input.Kind == kind;
		Add( Inputs, name ).Kind = kind;
		return false;
	}
	public void Output( string name, SWOutput port )
	{
		if ( _input == null ) Add( Outputs, name ).Port = port;
	}
	public void Reference( string name, SWLink kind = SWLink.Number )
	{
		if ( _input != null ) return;
		var pin = Add( Outputs, name );
		pin.Reference = true;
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
			if ( p.Link( "Display", SWLink.Video ) ) tv.Display = p.Source as CameraFeed;
			if ( p.Number( "On" ) ) tv.On = p.Value > 0f;
		}
		else if ( bulb != null )
		{
			if ( p.Number( "On" ) ) bulb.On = p.Value > 0f;
			if ( p.Number( "Trigger" ) ) bulb.ToggleSignal( p.Value > 0f );
			if ( p.Pulse( "TurnOn" ) ) bulb.TurnOnSignal();
			if ( p.Pulse( "TurnOff" ) ) bulb.TurnOffSignal();
		}
		else if ( spot != null )
		{
			if ( p.Number( "On" ) ) spot.On = p.Value > 0f;
			if ( p.Pulse( "Toggle" ) ) spot.ToggleSignal();
			if ( p.Pulse( "TurnOn" ) ) spot.TurnOnSignal();
			if ( p.Pulse( "TurnOff" ) ) spot.TurnOffSignal();
		}
		else if ( jet != null )
		{
			if ( p.Number( "Activate" ) ) jet.ActivateSignal( p.Value );
			if ( p.Number( "Reverse" ) ) jet.ReverseSignal( p.Value );
		}
		else if ( ball != null )
		{
			if ( p.Number( "Up" ) ) ball.UpSignal( p.Value );
			if ( p.Number( "Down" ) ) ball.DownSignal( p.Value );
			if ( p.Pulse( "Toggle" ) ) ball.ToggleSignal();
		}
		else if ( wheel != null )
		{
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
