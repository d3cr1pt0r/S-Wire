// Use coordinates are computed from the player's eye ray and the oriented chip face.
public class SWInteractive : SWTextSource
{
	protected override Component CreateAdapter()
	{
		var adapter = GameObject.AddComponent<SWInteractiveAdapter>( false );
		adapter.Device = this;
		return adapter;
	}

	public bool Held { get; private set; }
	public bool Looking => _look > 0f;
	public float CursorX { get; private set; }
	public float CursorY { get; private set; }
	protected virtual Vector2 Surface => new Vector2( 18.5f, 10.4f );
	protected virtual float CenterX => 0.6f;
	void Locate( Vector3 point )
	{
		var surface = Projector.IsValid() && Projector.Target.IsValid() ? Projector.Face : null;
		var local = surface == null ? WorldTransform.PointToLocal( point ) : surface.Frame.PointToLocal(point);
		var size = ScreenFace==null ? Surface : new Vector2(ScreenFace.Face.y,ScreenFace.Face.x);
		float center = ScreenFace==null ? CenterX : ScreenFace.Center.x;
		if ( surface != null ) { size = new Vector2(surface.Size.y,surface.Size.x); center = 0; }
		CursorX = 0.5f - local.y / size.x;
		CursorY = 0.5f - (local.x - center) / size.y;
		if ( this is SWKeySurface )
		{
			var box = GetComponent<BoxCollider>();
			if ( box.IsValid() && local.z < box.Center.z + box.Scale.z * 0.5f - 0.01f ) CursorX = -1f;
			return;
		}
		CursorX = SWMath.Limit( CursorX, 0f, 1f );
		CursorY = SWMath.Limit( CursorY, 0f, 1f );
	}
	Player _user;
	protected GameObject CurrentUser => _user.IsValid() ? _user.GameObject : null;
	protected GameObject Operator => Held && _user.IsValid() ? _user.GameObject : null;
	protected override void ReleaseOutputs()
	{
		Held = false;
		_user = null;
		base.ReleaseOutputs();
	}
	float _look;
	float _timeout;
	float _next;
	public virtual void Touch( float x, float y, bool down ) {}
	public void Contact( Vector3 point, bool down )
	{
		Locate( point );
		Touch( CursorX, CursorY, down );
		Held = down;
		_timeout = 0.35f;
	}

	[Rpc.Host]
	public void UseRequest( Player player, int action )
	{
		if ( !player.IsValid() || player.Network.Owner != Rpc.Caller || player.Scene != Scene || !Active ) return;
		if ( this is SWWheel )
		{
			var ownership = GetComponentInParent<Ownable>();
			if ( ownership.IsValid() && ownership.Owner != null && ownership.Owner != Rpc.Caller ) return;
		}
		if ( Held && _user.IsValid() && _user != player ) return;
		if ( action == 0 )
		{
			if ( Held ) Touch( CursorX, CursorY, false );
			Held = false; _user = null;
			return;
		}
		var eye = player.EyeTransform;
		var destination = Projector.IsValid() && Projector.Target.IsValid() ? Projector.Target : GameObject;
		if ( (destination.WorldPosition - eye.Position).Length > 192f ) return;
		var trace = Scene.Trace.FromTo( eye.Position, eye.Position + eye.Forward * 192f ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
		if ( this is SWLever && action == 1 && Held && _user == player )
		{
			// A dragged handle can move out from under the pointer. Project onto its travel plane.
			var origin = WorldTransform.PointToLocal( eye.Position );
			var ray = WorldTransform.PointToLocal( eye.Position + eye.Forward ) - origin;
			if ( MathF.Abs( ray.z ) > 0.001f )
			{
				float t = (9f - origin.z) / ray.z;
				if ( t >= 0f && t <= 192f ) Contact( eye.Position + eye.Forward * t, true );
			}
			return;
		}
		if ( !trace.GameObject.IsValid() ) return;
		if ( destination == GameObject ? trace.GameObject.GetComponentInParent<SWInteractive>() != this : trace.GameObject != destination ) return;
		_look = 0.2f;
		if ( action == 2 )
		{
			if ( Held ) return;
			Locate( trace.EndPosition );
			return;
		}
		_user = player;
		Contact( trace.EndPosition, true );
	}

	public virtual bool Press( Component.IPressable.Event e ) { UseRequest( e.Source.GetComponentInParent<Player>(), 1 ); return true; }
	public bool Pressing( Component.IPressable.Event e )
	{
		if ( this is SWInteractiveProp panel && panel.OpenPanel ) return true;
		if ( Time.Now >= _next ) { _next = Time.Now + 0.05f; UseRequest( e.Source.GetComponentInParent<Player>(), 1 ); }
		return true;
	}
	public void Look( Component.IPressable.Event e )
	{
		if ( this is SWTablet && Time.Now >= _next ) { _next = Time.Now + 0.05f; UseRequest( e.Source.GetComponentInParent<Player>(), 2 ); }
	}
	public void Release( Component.IPressable.Event e ) { UseRequest( e.Source.GetComponentInParent<Player>(), 0 ); }
	public bool CanPress( Component.IPressable.Event e ) => Active;
	protected override void Step( float dt )
	{
		_look -= dt;
		_timeout -= dt;
		if ( Held && _timeout <= 0f ) { Touch( CursorX, CursorY, false ); Held = false; _user = null; }
		base.Step( dt );
	}
}

public class SWButtonBase : SWInteractive
{
	GameObject _activator;
	public override GameObject EntityAt( int slot ) => OutputEntity && Pushed && _activator.IsValid() ? _activator : null;
	public override string DeviceName => "Button";
	SWOutput _entId = new SWOutput();
	bool _toggle;
	bool _entity;
	protected override int Layout => (Toggle ? 1 : 0) + (OutputEntity ? 2 : 0);
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool Toggle
	{
		get => _toggle;
		set
		{
			if ( _toggle == value ) return;
			var old = BeforePortEdit();
			_toggle = value;
			if ( old != null ) InputsChanged( old );
			if ( !value ) { Pushed = Held; _activator = Held ? CurrentUser : null; }
		}
	}
	[Property, ClientEditable] public float OnValue { get; set; } = 1f;
	[Property, ClientEditable] public float OffValue { get; set; }

	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Output Entity" )] public bool OutputEntity
	{
		get => _entity;
		set
		{
			if ( _entity == value ) return;
			var old = BeforePortEdit();
			_entity = value;
			if ( !value ) _activator = null;
			if ( old != null ) OutputsChanged( old );
			if ( !value ) _entId.Emit( this, 0 );
		}
	}
	[Sync( SyncFlags.FromHost )] public bool Pushed { get; private set; }
	protected virtual Color CapColor => Pushed ? new Color(0.68f,0.95f,0.68f) : Color.White;
	protected override void AnimateBody( SWModel model, float dt ) => model.Animate( Display, Pushed, CapColor, dt );
	protected override void OnEnabled()
	{
		base.OnEnabled();
		RefreshLabel();
	}
	protected override void OnUpdate() => RefreshLabel();
	void RefreshLabel()
	{
		if ( !Display.IsValid() ) return;
		bool visible = !string.IsNullOrWhiteSpace( Caption );
		if ( visible ) Show( SignalDisplayName, 0.045f );
		if ( Display.Enabled != visible ) Display.Enabled = visible;
	}
	protected override void ReleaseOutputs()
	{
		Pushed = false;
		_activator = null;
		Send( _entId, 0f );
		base.ReleaseOutputs();
	}
	public void SetState( float n ) { Pushed = this is SWButton button && button.PositiveSetOnly ? n > 0 : n != 0; _activator = null; }
	public void Flip() { Pushed = !Pushed; _activator = null; }
	public override void Touch( float x, float y, bool down )
	{
		if ( !Toggle ) Pushed = down;
		else if ( down && !Held ) Flip();
		if ( !Pushed ) _activator = null;
		else if ( down && !Held && OutputEntity ) _activator = CurrentUser;
	}
	public override float Evaluate( float dt )
	{
		Send( _entId, EntityNumber( EntityAt( 1 ) ) );
		return Pushed ? OnValue : OffValue;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( OutputEntity ) p.Output( "EntID", _entId );
		if ( OutputEntity ) p.Reference( "Entity", SWLink.Entity, 1 );
		if ( !Toggle && !p.Releasing ) return;
		if ( p.Number( "Set" ) && (p.Changed || this is SWButton button && button.PositiveSetOnly) ) SetState( p.Value );
		if ( p.Pulse( "Toggle" ) ) Flip();
	}
}

[Icon( "memory" ), Title( "Wire Button" )]
public sealed class SWButton : SWButtonBase
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Start on (Toggle)" )] public bool StartOn { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Positive Set only (Toggle)" )] public bool PositiveSetOnly { get; set; }
	protected override void OnStart()
	{
		base.OnStart();
		if ( Networking.IsHost && Toggle && StartOn && !Wired( "Set" ) && !Wired( "Toggle" ) ) SetState( 1 );
	}
	public SWOutput Pressed { get; set; } = new SWOutput();
	protected override void Step( float dt )
	{
		base.Step( dt );
		Send( Pressed, Pushed ? 1f : 0f );
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Pressed, 0 );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "Pressed", Pressed );
	}
}

[Icon( "memory" ), Title( "Wire Dynamic Button" )]
public sealed class SWDynamicButton : SWButtonBase
{
	public override string DeviceName => "Dynamic Button";
	protected override Color CapColor => Pushed ? OnColor : OffColor;
	[Property, ClientEditable] public Color OnColor { get; set; } = Color.Green;
	[Property, ClientEditable] public Color OffColor { get; set; } = Color.Red;
}

[Icon( "memory" ), Title( "Wire Lever" )]
public sealed class SWLever : SWInteractive
{
	public override GameObject EntityAt( int slot ) => Operator;
	public override string DeviceName => "Lever";
	[Property, ClientEditable] public float Minimum { get; set; }
	[Property, ClientEditable] public float Maximum { get; set; } = 1f;
	public SWOutput Position { get; set; } = new SWOutput();

	[Property, Hide] public Rigidbody Handle { get; set; }
	[Property, ClientEditable, Range( -80, 80 )] public float MinAngle { get; set; } = -50f;
	[Property, ClientEditable, Range( -80, 80 )] public float MaxAngle { get; set; } = 50f;
	public SWOutput Angle { get; set; } = new SWOutput();
	HingeJoint _hinge;
	bool _drive;
	float _value;
	protected override Vector2 Surface => new Vector2( 14f, 6f );
	public void From( float n ) { Minimum = n; }
	public void To( float n ) { Maximum = n; }
	public void SetValue( float n ) { _value = n; _drive = true; }
	float MoveHandle()
	{
		if ( !_hinge.IsValid() )
		{
			_hinge = GameObject.AddComponent<HingeJoint>();
			_hinge.Attachment = Joint.AttachmentMode.LocalFrames;
			var axis = Rotation.LookAt( Vector3.Up, Vector3.Forward );
			_hinge.LocalFrame1 = new Transform( Vector3.Up * 3f, axis );
			_hinge.LocalFrame2 = new Transform( Vector3.Zero, axis );
			_hinge.Body = Handle.GameObject;
			_hinge.EnableCollision = false;
			_hinge.Friction = 100f;
			_hinge.MaxTorque = 5000f;
			_drive = true;
		}
		float lo = SWMath.Limit( MathF.Min( MinAngle, MaxAngle ), -80f, 79f );
		float hi = SWMath.Limit( MathF.Max( MinAngle, MaxAngle ), lo + 1f, 80f );
		_hinge.MinAngle = lo;
		_hinge.MaxAngle = hi;
		float angle = SWMath.Limit( _hinge.Angle, lo, hi );
		bool grabbed = Player.IsHeld( Handle.GameObject.Root );
		if ( grabbed ) _drive = false;
		// Free the hinge for the physics gun. At rest a zero-speed motor brakes
		// relative motion without pinning the lever's base to the world.
		_hinge.Motor = grabbed ? HingeJoint.MotorMode.Disabled : HingeJoint.MotorMode.TargetVelocity;
		if ( _drive )
		{
			float target = lo + (hi - lo) * SWMath.Divide( _value - Minimum, Maximum - Minimum );
			float error = target - angle;
			_hinge.TargetVelocity = SWMath.Limit( error * 14f, -360f, 360f );
			if ( !Held && MathF.Abs( error ) < 0.12f ) _drive = false;
		}
		else
		{
			_hinge.TargetVelocity = 0f;
		}
		// Avoid tiny nonzero signals from the solver when resting at the stops.
		if ( angle - lo < 0.12f ) angle = lo;
		if ( hi - angle < 0.12f ) angle = hi;
		Send( Angle, angle );
		return Minimum + (Maximum - Minimum) * (angle - lo) / (hi - lo);
	}
	public override void Touch( float x, float y, bool down ) { if ( down ) SetValue( Minimum + (Maximum - Minimum) * x ); }
	public override float Evaluate( float dt )
	{
		_value = SWMath.Limit( _value, MathF.Min( Minimum, Maximum ), MathF.Max( Minimum, Maximum ) );
		float position = Handle.IsValid() ? MoveHandle() : _value;
		Send( Position, position );
		return position;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		if ( _hinge.IsValid() ) _hinge.Destroy();
		Send( Angle, 0f );
		Send( Position, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Min" ) ) From( p.Value );
		if ( p.Number( "Max" ) ) To( p.Value );
		p.Reference( "User", SWLink.Entity, 1 );
		if ( p.Number( "SetValue" ) ) SetValue( p.Value );
		p.Output( "Value", Position );
		p.Output( "Angle", Angle );
	}
}

[Icon( "memory" ), Title( "Wire Graphics Tablet" )]
public sealed class SWTablet : SWInteractive
{
	public override string DeviceName => "Graphics Tablet";
	[Property, ClientEditable] public bool CentredOutput { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool DrawBackground { get; set; } = true;
	[Property, Hide] public ModelRenderer Case { get; set; }
	[Property, Hide] public ModelRenderer Stripe { get; set; }
	[Property, Hide] public ModelRenderer Glass { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 6, 256 )] public float Width { get; set; } = 20f;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 6, 256 )] public float Height { get; set; } = 14f;
	public static Vector2 Size( float width, float height ) => new Vector2(
		SWMath.Limit( SWMath.Clean( height ), 6f, 256f ), SWMath.Limit( SWMath.Clean( width ), 6f, 256f ) );
	protected override Vector2 Surface => new Vector2( Size( Width, Height ).y - 1.5f, Size( Width, Height ).x - 3.6f );
	Vector2 _size;
	int _caseId;
	public void ResizeCase()
	{
		var size=Size(Width,Height);
		if ( _size==size && _caseId==BodyId || !Glass.IsValid() || !Case.IsValid() ) return;
		_size=size;
		_caseId=BodyId;
		FitScreen(SWScreenFit.Panel(BodyId,size));
	}
	protected override void OnUpdate()
	{
		if ( Glass.IsValid() ) Glass.Enabled=DrawBackground;
		ResizeCase();
	}
	public SWOutput X { get; set; } = new SWOutput();
	public SWOutput Y { get; set; } = new SWOutput();
	public SWOutput Use { get; set; } = new SWOutput();
	public SWOutput OnScreen { get; set; } = new SWOutput();

	public override float Evaluate( float dt )
	{
		Send( X, CentredOutput ? CursorX*2f-1 : CursorX ); Send( Y, CentredOutput ? 1-CursorY*2f : CursorY );
		Send( Use, Held ? 1f : 0f ); Send( OnScreen, Looking ? 1f : 0f );
		return Held ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( X, 0f );
		Send( Y, 0f );
		Send( Use, 0f );
		Send( OnScreen, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "X", X );
		p.Output( "Y", Y );
		p.Output( "Use", Use );
		p.Output( "OnScreen", OnScreen );
	}
}

public sealed class SWPanelControl : Sandbox.UI.Label
{
	public SWInteractiveProp Device;
	public int Slot;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		if ( !Device.IsValid() ) return;
		if ( Slot < 0 ) Device.ClosePanel();
		else if ( Slot < 16 ) Device.Adjust( Slot, 1f );
	}
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		if ( Slot >= 32 && Device.IsValid() ) { SetMouseCapture( true ); Device.Adjust( Slot, 1f ); }
	}
	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		if ( Slot >= 32 && Device.IsValid() ) { SetMouseCapture( false ); Device.Adjust( Slot, 0f ); }
	}
}

[Icon( "memory" ), Title( "Wire Interactive Panel" )]
public sealed class SWInteractiveProp : SWInteractive
{
	public override string DeviceName => "Interactive Panel";
	[Property, ClientEditable] public bool OpenPanel { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	protected override void CommitPorts( SWPorts previous )
	{
		OutputsChanged( previous );
		for ( int i = 0; i < 48; i++ )
		{
			if ( Valid( i ) ) continue;
			State.Remove( i );
			Send( _pins[i], 0f );
			if ( i < 32 ) continue;
			_holding[i-32] = null;
			_expires[i-32] = 0;
			if ( _down == i ) _down = -1;
		}
	}
	int _switchCount = 2;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 0, 16 )] public int SwitchCount
	{
		get => _switchCount;
		set
		{
			value = Math.Clamp( value, 0, 16 );
			if ( _switchCount == value ) return;
			var old = BeforePortEdit();
			_switchCount = value;
			if ( old != null ) CommitPorts( old );
		}
	}
	int _knobCount = 1;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 0, 16 )] public int KnobCount
	{
		get => _knobCount;
		set
		{
			value = Math.Clamp( value, 0, 16 );
			if ( _knobCount == value ) return;
			var old = BeforePortEdit();
			_knobCount = value;
			if ( old != null ) CommitPorts( old );
		}
	}
	int _buttonCount = 1;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Range( 0, 16 )] public int ButtonCount
	{
		get => _buttonCount;
		set
		{
			value = Math.Clamp( value, 0, 16 );
			if ( _buttonCount == value ) return;
			var old = BeforePortEdit();
			_buttonCount = value;
			if ( old != null ) CommitPorts( old );
		}
	}
	[Sync( SyncFlags.FromHost )] public NetDictionary<int,float> State { get; set; } = new NetDictionary<int,float>();
	SWOutput[] _pins = new SWOutput[48];
	Player[] _holding = new Player[16];
	float[] _expires = new float[16];
	public SWOutput Switch1 => Pin( 0 );
	public SWOutput Switch2 => Pin( 1 );
	public SWOutput Knob => Pin( 16 );
	protected override int Layout => Count(0) + Count(16)*32 + Count(32)*1024;
	int Count( int slot ) => Math.Clamp( slot < 16 ? SwitchCount : slot < 32 ? KnobCount : ButtonCount, 0, 16 );
	bool Valid( int slot ) => slot >= 0 && slot < 48 && slot % 16 < Count(slot);
	string NameFor( int slot ) => slot < 16 ? "Switch" + (slot+1) : slot == 16 ? "Knob" : slot < 32 ? "Knob" + (slot-15) : "Button" + (slot-31);
	SWOutput Pin( int slot )
	{
		if ( _pins[slot] == null ) _pins[slot] = new SWOutput();
		return _pins[slot];
	}
	float Value( int slot ) => State.ContainsKey(slot) ? State[slot] : 0f;
	public override void Touch( float x, float y, bool down )
	{
		if ( !down ) return;
		int slot = x < 0.5f ? 0 : 1;
		if ( y > 0.5f ) { if ( Valid(16) ) State[16] = SWMath.Limit(x,0f,1f); }
		else if ( !Held && Valid(slot) ) State[slot] = 1f - Value(slot);
	}
	bool Near( Player player ) => player.IsValid() && player.Scene == Scene && (player.EyeTransform.Position - WorldPosition).Length <= 192f;
	[Rpc.Host]
	public void SetControl( Player player, int slot, float value )
	{
		if ( !Active || !OpenPanel || !Valid(slot) || !float.IsFinite(value) || !Near(player) || player.Network.Owner != Rpc.Caller ) return;
		if ( slot < 16 ) State[slot] = 1f - Value(slot);
		else if ( slot < 32 ) State[slot] = SWMath.Limit( value, 0f, 1f );
		else
		{
			int i = slot-32;
			if ( _holding[i].IsValid() && _holding[i] != player ) return;
			_holding[i] = value > 0 ? player : null;
			_expires[i] = 0.6f;
			State[slot] = value > 0 ? 1f : 0f;
		}
	}
	public override float Evaluate( float dt )
	{
		for ( int i = 0; i < 16; i++ )
		{
			if ( Value(32+i) == 0f ) continue;
			_expires[i] -= dt;
			if ( _expires[i] <= 0f || !Near(_holding[i]) || !Valid(32+i) )
			{
				State[32+i] = 0f;
				_holding[i] = null;
			}
		}
		for ( int i = 0; i < 48; i++ )
			if ( Valid(i) ) Send( Pin(i), Value(i) );
			else if ( _pins[i] != null ) Send( _pins[i], 0f );
		return Valid(16) ? Value(16) : 0f;
	}

	GameObject _window;
	Player _viewer;
	SWPanelControl[] _labels = new SWPanelControl[48];
	Sandbox.UI.SliderControl[] _knobs = new Sandbox.UI.SliderControl[16];
	float[] _last = new float[16];
	int _down = -1;
	float _refresh;
	int _opened;
	public void Adjust( int slot, float value )
	{
		if ( !_viewer.IsValid() || !Valid( slot ) ) return;
		if ( slot < 16 ) Sound.Play( "sounds/ui/ui.weapon.switch.sound", WorldPosition );
		if ( slot >= 32 ) _down = value > 0 ? slot : -1;
		SetControl( _viewer, slot, value );
	}
	public void ClosePanel()
	{
		if ( _down >= 0 && Active ) Adjust( _down, 0f );
		_down = -1;
		if ( _window.IsValid() ) _window.Destroy();
		_window = null;
		_viewer = null;
	}
	public override bool Press( Component.IPressable.Event e )
	{
		if ( !OpenPanel ) return base.Press(e);
		var player = e.Source.GetComponentInParent<Player>();
		if ( !Near(player) || player.IsProxy || SpawnMenuHost.IsOpen ) return false;
		if ( _window.IsValid() ) { ClosePanel(); return true; }
		_viewer = player;
		_opened = Layout;
		_window = new GameObject( true, "Wire interactive panel" );
		_window.NetworkMode = NetworkMode.Never;
		_window.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
		var screen = _window.AddComponent<ScreenPanel>();
		screen.ZIndex = 20;
		var root = screen.GetPanel();
		root.Style.Set( "align-items:center; justify-content:center; pointer-events:all;" );
		var card = root.AddChild<Sandbox.UI.Panel>();
		card.Style.Set( "width:480px; max-height:80%; padding:20px; border-radius:12px; background-color:#101a25; flex-direction:column; color:white; font-size:20px;" );
		var header = card.AddChild<Sandbox.UI.Panel>();
		header.Style.Set( "justify-content:space-between; align-items:center; flex-shrink:0; margin-bottom:8px;" );
		var title = header.AddChild<Sandbox.UI.Label>();
		title.Text = SWText.Clip( SignalDisplayName, 22 );
		title.Style.Set( "font-weight:bold; font-size:22px;" );
		var close = header.AddChild<SWPanelControl>();
		close.Slot = -1;
		close.Device = this;
		close.Text = "Close ×";
		close.Style.Set( "cursor:pointer; pointer-events:all; padding:8px 14px; background-color:#255275; border-radius:6px; flex-shrink:0;" );
		var scroll = card.AddChild<Sandbox.UI.Panel>();
		scroll.Style.Set( "overflow-y:scroll; flex-direction:column; width:100%;" );
		for ( int i = 0; i < 48; i++ )
		{
			if ( !Valid(i) ) continue;
			var row = scroll.AddChild<Sandbox.UI.Panel>();
			row.Style.Set( "height:46px; flex-shrink:0; align-items:center; background-color:#1b3042; margin-top:5px;" );
			var label = row.AddChild<SWPanelControl>();
			label.Device = this;
			label.Slot = i;
			label.Style.Set( "padding:10px; cursor:pointer; pointer-events:all; flex-grow:1;" );
			_labels[i] = label;
			if ( i < 16 || i >= 32 ) continue;
			var slider = row.AddChild<Sandbox.UI.SliderControl>();
			slider.Style.Set( "width:240px; height:36px;" );
			slider.Min = 0f; slider.Max = 1f; slider.Step = 0.01f;
			slider.Value = Value(i);
			_last[i-16] = slider.Value;
			_knobs[i-16] = slider;
		}
		return true;
	}
	protected override void OnUpdate()
	{
		Show( OpenPanel ? "USE TO OPEN\n" + Count(0) + " SW    " + Count(16) + " KN    " + Count(32) + " BTN" : (Valid(0) ? "SW1" : "") + (Valid(1) ? "     SW2" : "") + (Valid(16) ? "\n< " + SWMath.Format( Reading * 100f ) + " >" : "") );
		if ( !_window.IsValid() ) return;
		if ( !Near(_viewer) || SpawnMenuHost.IsOpen || !OpenPanel || Layout != _opened || Input.EscapePressed ) { ClosePanel(); return; }
		_refresh -= Time.Delta;
		if ( _refresh > 0f ) return;
		_refresh = 0.05f;
		if ( _down >= 0 ) Adjust( _down, 1f );
		for ( int i = 0; i < 48; i++ )
		{
			if ( !Valid(i) || !_labels[i].IsValid() ) continue;
			float value = Value(i);
			bool knob = i >= 16 && i < 32;
			if ( knob )
			{
				var slider = _knobs[i-16];
				if ( slider.Value != _last[i-16] ) Adjust( i, slider.Value );
				else if ( !slider.HasHovered ) slider.Value = value;
				_last[i-16] = slider.Value;
			}
			string kind = knob ? "Knob" : i < 16 ? "Switch" : "Button";
			string status = knob ? SWMath.Format(value) : value > 0 ? "ON" : "OFF";
			_labels[i].Text = kind + " " + (i % 16 + 1) + "  ·  " + status;
			_labels[i].Style.FontColor = value > 0 ? new Color(0.35f,1f,0.8f) : Color.White;
		}
	}
	protected override void OnDisabled() { ClosePanel(); base.OnDisabled(); }
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		for ( int i = 0; i < 48; i++ ) Send( _pins[i], 0f );
		for ( int i = 0; i < 16; i++ ) { State.Remove(32+i); _holding[i] = null; }
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Registering ) for ( int i = 0; i < 48; i++ ) if ( Valid(i) ) p.Output( NameFor(i), Pin(i) );
	}
}

[Icon( "memory" ), Title( "Wire Keypad" )]
public sealed class SWKeypad : SWKeySurface
{
	public override string DeviceName => "Keypad";
	[Property, ClientEditable, Range(0.1f,30)] public float ResultTime { get; set; } = 2f;
	[Property, ClientEditable] public string Combination { get; set; } = "1234";
	[Property, ClientEditable] public bool SecureMode { get; set; }
	public SWOutput Valid { get; set; } = new SWOutput();
	public SWOutput Invalid { get; set; } = new SWOutput();

	protected override Vector2 Surface => new Vector2( 12f, 14f );
	protected override float CenterX => -2f;
	GameObject[] _tops = new GameObject[12];
	ModelRenderer[] _faces = new ModelRenderer[12];
	int _shown = -1;
	string _previous;
	protected override string Labels => "123456789*0#";

	public override string KeyAt( float x, float y )
	{
		if ( !(x >= 0 && x < 1 && y >= 0 && y < 1) ) return "";
		float col = x * 3;
		float row = y * 4;
		if ( MathF.Abs( col - (int)col - 0.5f ) > 0.44f || MathF.Abs( row - (int)row - 0.5f ) > 0.44f ) return "";
		return Labels.Substring( (int)row * 3 + (int)col, 1 );
	}
	protected override void OnUpdate()
	{
		if ( !Display.IsValid() ) return;
		if ( _previous != Readout )
		{
			_previous = Readout;
			Display.Text = string.IsNullOrEmpty( Readout ) ? "ENTER CODE" : Readout;
			Display.Scale = MathF.Min( 0.043f, 0.31f / Display.Text.Length );
		}
		int mask = Lit | Flash;
		if ( mask == _shown ) return;
		for ( int i = 0; i < Labels.Length; i++ )
		{
			if ( !_tops[i].IsValid() )
			{
				_tops[i] = GameObject.Children.FirstOrDefault( c => c.Name == "Key" + i );
				if ( !_tops[i].IsValid() ) continue;
				_faces[i] = _tops[i].GetComponentInChildren<ModelRenderer>();
			}
			bool down = (mask & (1 << i)) != 0;
			_tops[i].LocalPosition = new Vector3( CenterX + (1.5f - i / 3) * 3.5f, (1 - i % 3) * 4f, down ? 2.58f : 2.8f );
			_faces[i].Tint = down ? new Color(0.01f,0.72f,0.56f) : Labels[i] == '*' ? new Color(0.65f,0.14f,0.05f)
				: Labels[i] == '#' ? new Color(0.02f,0.36f,0.20f) : new Color(0.12f,0.17f,0.23f);
		}
		_shown = mask;
	}

	string _digits = "";
	int _result;
	float _remaining;
	public void Clear()
	{
		_digits = "";
		Readout = "";
		_result = 0;
		_remaining = 0f;
	}
	public override void Touch( float x, float y, bool down )
	{
		if ( !down || Held || _result != 0 ) return;
		string key = PressKey( x, y );
		if ( key == "" ) return;
		if ( key == "#" )
		{
			_result = _digits == Combination ? 1 : -1;
			_digits = "";
			_remaining = SWMath.Limit(ResultTime,0.1f,30);
			Readout = _result > 0 ? "ACCEPTED" : "DENIED";
		}
		else if ( key == "*" ) Clear();
		else if ( _digits.Length < 16 ) { _digits += key; Readout = SecureMode ? new string( '*', _digits.Length ) : _digits; }
	}
	public override float Evaluate( float dt )
	{
		if ( _result != 0 && (_remaining -= dt) <= 0f ) Clear();
		Send( Valid, _result > 0 ? 1f : 0f );
		Send( Invalid, _result < 0 ? 1f : 0f );
		return _result;
	}

	protected override void ReleaseOutputs()
	{
		Clear();
		base.ReleaseOutputs();
		Send( Valid, 0f );
		Send( Invalid, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Clear" ) ) Clear();
		p.Output( "Valid", Valid );
		p.Output( "Invalid", Invalid );
	}
}

[Icon( "memory" ), Title( "Wire Numpad" )]
public sealed class SWNumpad : SWKeySurface
{
	public override string DeviceName => "Numpad";
	[Property, ClientEditable] public int Channel { get; set; }

	[Property, ClientEditable] public bool Toggle { get; set; }
	[Property, ClientEditable] public float OnValue { get; set; } = 1f;
	[Property, ClientEditable] public float OffValue { get; set; }

	const string Symbols = "0123456789.E+-*/";
	protected override string Labels => Symbols;
	// The Wiremod model has one printed face. Rectangles follow the wire IDs
	// in a four-column, five-row grid, including the double-sized 0, Enter and +.
	static readonly Rect[] Keys = new Rect[] {
		new Rect( 0, 4, 2, 1 ),
		new Rect( 0, 3, 1, 1 ), new Rect( 1, 3, 1, 1 ), new Rect( 2, 3, 1, 1 ),
		new Rect( 0, 2, 1, 1 ), new Rect( 1, 2, 1, 1 ), new Rect( 2, 2, 1, 1 ),
		new Rect( 0, 1, 1, 1 ), new Rect( 1, 1, 1, 1 ), new Rect( 2, 1, 1, 1 ),
		new Rect( 2, 4, 1, 1 ), new Rect( 3, 3, 1, 2 ), new Rect( 3, 1, 1, 2 ),
		new Rect( 3, 0, 1, 1 ), new Rect( 2, 0, 1, 1 ), new Rect( 1, 0, 1, 1 )
	};
	// Fit the printed grid inside the rim and keep it aligned after housing changes.
	Vector3 _size;
	protected override Vector2 Surface => new Vector2( _size.y * 0.84f, _size.x * 0.87f );
	protected override float CenterX => _size.x * 0.012f;
	protected override void OnHousingChanged( BoxCollider box )
	{
		_size = box.Scale;
		ClearLights();
	}

	protected override void OnEnabled()
	{
		// Replace only the generated pieces of the old chip and keypad-style saves.
		if ( DefaultHousing == 0 )
		{
			DefaultHousing = 313;
			if ( Display.IsValid() )
			{
				foreach ( var child in GameObject.Children )
				{
					if ( child == Display.GameObject || child.Name == "Shell" || child.Name == "Rim" || child.Name == "LCD" ||
						child.Name == "Case" || child.Name == "Stripe" || child.Name == "Glass" ||
						child.Name.StartsWith( "Key" ) && child.Children.Any( x => x.Name == "Cap" ) ) child.Enabled = false;
				}
				Display = null;
			}
		}
		base.OnEnabled();
	}

	public override string KeyAt( float x, float y )
	{
		var point = new Vector2( x * 4f, y * 5f );
		for ( int i = 0; i < Keys.Length; i++ )
			if ( Keys[i].Shrink( 0.06f ).IsInside( point ) ) return Symbols.Substring( i, 1 );
		return "";
	}

	SWLine[] _lights = new SWLine[16];
	List<GameObject> _anchors;
	List<Vector3> _corners = new List<Vector3>();
	Transform _drawnAt;
	int _shown;
	protected override void OnUpdate()
	{
		int mask = Lit | Flash;
		if ( _size.z <= 0f || (_shown == mask && (mask == 0 || _drawnAt == WorldTransform)) ) return;
		_drawnAt = WorldTransform;
		if ( _anchors == null ) _anchors = new List<GameObject> { GameObject, GameObject, GameObject };
		var size = Surface;
		for ( int i = 0; i < Keys.Length; i++ )
		{
			if ( (mask & (1 << i)) == 0 )
			{
				if ( (_shown & (1 << i)) != 0 ) _lights[i].Clear();
				continue;
			}
			if ( _lights[i] == null ) _lights[i] = new SWLine();
			var key = Keys[i].Shrink( 0.06f );
			float top = CenterX + (0.5f - key.Top / 5f) * size.y;
			float bottom = CenterX + (0.5f - key.Bottom / 5f) * size.y;
			float left = (0.5f - key.Left / 4f) * size.x;
			float right = (0.5f - key.Right / 4f) * size.x;
			float z = _size.z + 0.04f;
			var start = _drawnAt.PointToWorld( new Vector3( top, left, z ) );
			_corners.Clear();
			_corners.Add( new Vector3( top, right, z ) );
			_corners.Add( new Vector3( bottom, right, z ) );
			_corners.Add( new Vector3( bottom, left, z ) );
			_lights[i].Draw( start, start, _anchors, _corners, new Color( 0.06f, 0.96f, 0.67f ), 0.065f );
		}
		_shown = mask;
	}
	void ClearLights()
	{
		foreach ( var light in _lights ) if ( light != null ) light.Clear();
		_shown = 0;
	}
	protected override void OnDisabled()
	{
		ClearLights();
		base.OnDisabled();
	}

	string[] _names = new string[] { "Key0", "Key1", "Key2", "Key3", "Key4", "Key5", "Key6", "Key7", "Key8", "Key9", "Decimal", "Enter", "Plus", "Minus", "Multiply", "Divide" };
	List<SWKeyOutput> _sources = new List<SWKeyOutput>();
	SWOutput[] _outputs = new SWOutput[16];
	int _key = -1;
	int _inputs;
	int _previous;
	int _latched;
	public void PressFrom( SWKeyOutput source )
	{
		if ( !_sources.Contains( source ) ) _sources.Add( source );
	}
	public override void Touch( float x, float y, bool down )
	{
		string symbol = down ? PressKey( x, y ) : "";
		_key = symbol == "" ? -1 : Symbols.IndexOf( symbol );
	}
	public override float Evaluate( float dt )
	{
		int down = _inputs | (_key >= 0 ? 1 << _key : 0);
		for ( int i = _sources.Count-1; i >= 0; i-- )
		{
			var source = _sources[i];
			if ( !source.IsValid() || !source.Active || source.A <= 0f || source.Channel != Channel || !SharesOwner( source.GameObject ) )
				_sources.RemoveAt( i );
			else if ( source.Key >= 0 && source.Key < 16 ) down |= 1 << source.Key;
		}
		_latched = Toggle ? _latched ^ (down & ~_previous) : down;
		_previous = down;
		string digits = "";
		for ( int i = 0; i < 16; i++ )
		{
			bool pressed = (_latched & (1 << i)) != 0;
			if ( pressed ) digits += Symbols[i];
			Send( _outputs[i], pressed ? OnValue : OffValue );
		}
		Lit = _latched;
		Readout = digits;
		return _key;
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_key = -1;
		_sources.Clear();
		_previous = _latched = Lit = Flash = 0;
		Readout = "";
		foreach ( var output in _outputs ) Send( output, 0f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( !p.Registering )
		{
			int bit = 1 << p.Index;
			_inputs = p.Value > 0f ? _inputs | bit : _inputs & ~bit;
			return;
		}
		for ( int i = 0; i < 16; i++ )
		{
			p.Indexed( _names[i], i );
			if ( _outputs[i] == null ) _outputs[i] = new SWOutput();
			p.Output( _names[i], _outputs[i] );
		}
	}
}

public enum SWPadKey
{
	[Title( "0" )] Zero,
	[Title( "1" )] One,
	[Title( "2" )] Two,
	[Title( "3" )] Three,
	[Title( "4" )] Four,
	[Title( "5" )] Five,
	[Title( "6" )] Six,
	[Title( "7" )] Seven,
	[Title( "8" )] Eight,
	[Title( "9" )] Nine,
	[Title( "Decimal (.)" )] Decimal,
	[Title( "Enter" )] Enter,
	[Title( "Plus (+)" )] Plus,
	[Title( "Minus (-)" )] Minus,
	[Title( "Multiply (*)" )] Multiply,
	[Title( "Divide (/)" )] Divide,
}

[Icon( "memory" ), Title( "Wire Numpad Output" )]
public sealed class SWKeyOutput : SWNumber
{
	public override string DeviceName => "Numpad Output";
	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable, Title( "Key" )] public SWPadKey PadKey { get; set; } = SWPadKey.One;
	[Property, Hide] public int Key
	{
		get => (int)PadKey;
		set => PadKey = (SWPadKey)value;
	}
	public float A { get; set; }

	float _poll;
	public override float Evaluate( float dt )
	{
		if ( A <= 0f ) { _poll = 0f; return 0f; }
		_poll -= dt;
		if ( _poll <= 0f )
		{
			_poll = 0.25f;
			foreach ( var pad in Scene.GetAllComponents<SWNumpad>() )
				if ( pad.Channel == Channel && SharesOwner( pad.GameObject ) ) pad.PressFrom( this );
		}
		return 1f;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
	}
}

[Icon( "memory" ), Title( "Wire User" )]
public sealed class SWUser : SWNumber
{
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Show laser" )] public bool ShowLaser { get; set; } = true;
	protected override bool LaserEnabled => ShowLaser;
	protected override float AimRange => Range;

	public override string DeviceName => "User";
	[Property, ClientEditable] public float Range { get; set; } = 200f;

	bool _fire;
	bool _held;
	float _wait;
	SWInteractive _pressed;
	Vector3 _point;
	public void Fire() { _fire = true; }
	void LetGo()
	{
		if ( _pressed.IsValid() && _pressed.Active && _pressed.Held ) _pressed.Contact( _pressed.WorldTransform.PointToWorld(_point), false );
		_pressed = null;
	}
	public override float Evaluate( float dt )
	{
		_wait -= dt;
		bool pulse = _fire;
		_fire = false;
		if ( !_held && !pulse ) { LetGo(); return 0f; }
		// Hold the original control through motion. Never transfer an
		// outstanding press to the next device that crosses the ray.
		if ( _held && _pressed.IsValid() )
		{
			if ( !_pressed.Active || !_pressed.AcceptsWriteFrom(this) ) { LetGo(); return 0f; }
			_pressed.Contact( _pressed.WorldTransform.PointToWorld(_point), true );
			return 1f;
		}
		if ( !pulse || (!_held && _wait > 0f) ) return 0f;
		_wait = 0.1f;
		var tr = TraceUp( Range );
		var target = tr.GameObject.IsValid() ? tr.GameObject.GetComponentInParent<SWInteractive>() : null;
		if ( target != _pressed ) LetGo();
		if ( !target.IsValid() || !target.Active || !target.AcceptsWriteFrom( this ) ) { LetGo(); return 0f; }
		if ( target.Held && target != _pressed ) return 0f;
		target.Contact( tr.EndPosition, true );
		_point = target.WorldTransform.PointToLocal( tr.EndPosition );
		// Isolated pulses use the control's normal contact timeout.
		_pressed = _held ? target : null;
		return 1f;
	}
	protected override void ReleaseOutputs() { LetGo(); _fire = false; base.ReleaseOutputs(); }
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Fire" ) )
		{
			if ( !_held && p.Value != 0f ) Fire();
			_held = p.Value != 0f;
		}
	}
}
