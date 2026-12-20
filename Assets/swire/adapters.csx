// Breen can fail to load a combined addon batch when a subclass of an
// updating script component introduces an engine interface. Keep the interfaces
// on direct Component subclasses and the saved state and RPCs on the devices.
public sealed class SWInteractiveAdapter : Component, Component.IPressable
{
	public SWInteractive Device;
	bool Ready => Device.IsValid() && Device.Active;
	public bool CanPress( Component.IPressable.Event e ) => Ready && Device.CanPress( e );
	public bool Press( Component.IPressable.Event e ) => Ready && Device.Press( e );
	public bool Pressing( Component.IPressable.Event e ) => Ready && Device.Pressing( e );
	public void Look( Component.IPressable.Event e ) { if ( Ready ) Device.Look( e ); }
	public void Release( Component.IPressable.Event e ) { if ( Ready ) Device.Release( e ); }
}

public sealed class SWTypingAdapter : Component, Component.IPressable
{
	public SWTyping Device;
	bool Ready => Device.IsValid() && Device.Active;
	public bool CanPress( Component.IPressable.Event e ) => Ready && Device.CanPress( e );
	public bool Press( Component.IPressable.Event e ) => Ready && Device.Press( e );
}

public sealed class SWDamageAdapter : Component, Component.IDamageable.IEvents
{
	public SWDamage Device;
	bool Ready => Device.IsValid() && Device.Active;
	public void OnDamaged( Component.IDamageable.DamageEvent e ) { if ( Ready ) Device.OnDamaged( e ); }
}

public sealed class SWInputAdapter : Component, IPlayerControllable
{
	public SWInput Device;
	bool Ready => Device.IsValid() && Device.Active;
	public bool HasCreatorInput => Ready && Device.HasCreatorInput;
	public void OnControl() { if ( Ready ) Device.OnControl(); }
}

public sealed class SWRelayAdapter : Component, IPlayerControllable
{
	public SWRelay Device;
	bool Ready => Device.IsValid() && Device.Active;
	public bool HasCreatorInput => Ready && Device.HasCreatorInput;
	public void OnControl() { if ( Ready ) Device.OnControl(); }
}

public sealed class SW2ChipAdapter : Component, Component.IPressable, IPlayerControllable
{
	public SW2Chip Device;
	bool Ready => Device.IsValid() && Device.Active;
	public bool CanPress( Component.IPressable.Event e ) => Ready && Device.CanPress( e );
	public bool Press( Component.IPressable.Event e ) => Ready && Device.Press( e );
	public bool HasCreatorInput => Ready && Device.HasCreatorInput;
	public void OnControl() { if ( Ready ) Device.OnControl(); }
}
