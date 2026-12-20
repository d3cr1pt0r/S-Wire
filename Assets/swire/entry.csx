// A focused entry accepts only text deliberately entered at this device.
public class SWTyping : SWTextSource
{
	protected override Component CreateAdapter()
	{
		var adapter = GameObject.AddComponent<SWTypingAdapter>( false );
		adapter.Device = this;
		return adapter;
	}

	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable] public float HoldSeconds { get; set; }
	public SWOutput Clk = new SWOutput();
	public SWOutput Key = new SWOutput();
	public virtual bool Live => false;
	GameObject _window;
	Sandbox.UI.TextEntry _field;
	Player _author;
	string _previous;
	float _focusWait;
	float _hold;
	bool _send;
	int _lastKey;
	public bool CanPress( Component.IPressable.Event e ) => Active;
	public bool Press( Component.IPressable.Event e )
	{
		var player = e.Source.GetComponentInParent<Player>();
		if ( !player.IsValid() || player.IsProxy || _window.IsValid() || SpawnMenuHost.IsOpen ) return false;
		_author = player;
		_window = new GameObject( true, "Wire text field" );
		_window.NetworkMode = NetworkMode.Never;
		_window.Flags = GameObjectFlags.Hidden | GameObjectFlags.NotSaved;
		var screen = _window.AddComponent<ScreenPanel>();
		screen.ZIndex = 20;
		var root = screen.GetPanel();
		root.Style.Set( "align-items:center; justify-content:center;" );
		_field = root.AddChild<Sandbox.UI.TextEntry>();
		_field.Style.Set( "width:520px; padding:16px; background-color:#101a25; color:white; font-size:24px; border-radius:8px;" );
		_field.MaxLength = 256;
		_field.Placeholder = "Wire channel " + Channel + "    Enter to send";
		_field.Multiline = false;
		_field.AddEventListener( "onsubmit", () => Submit() );
		_field.AcceptsFocus = true;
		// Request focus once, on explicit use. Detached editor scenes have no
		// UI event pump and must leave the application's focus alone.
		_focusWait = 0.5f;
		if ( Game.IsPlaying ) _field.Focus();
		_previous = "";
		return true;
	}
	void Close()
	{
		if ( _field.IsValid() ) _field.Blur();
		if ( _window.IsValid() ) _window.Destroy();
		_window = null;
		_field = null;
		_author = null;
	}
	public void Submit()
	{
		if ( !_field.IsValid() ) return;
		Enter( _author, _field.Text, true );
		Close();
	}
	[Rpc.Host]
	public void Enter( Player author, string message, bool submit )
	{
		if ( !Active || !author.IsValid() || author.Network.Owner != Rpc.Caller || author.Scene != Scene || (author.EyeTransform.Position - WorldPosition).Length > 192f ) return;
		if ( message == null || message.Length > 256 || (!submit && !Live) ) return;
		Publish( message, submit );
	}
	public void Publish( string message, bool submit )
	{
		Text = SWText.Clip( message, 256 );
		_lastKey = Text.Length == 0 ? 0 : (int)Text[Text.Length - 1];
		_hold = HoldSeconds;
		if ( !submit ) return;
		_send = true;
		foreach ( var receiver in Scene.GetAllComponents<SWTextReceiver>() )
			if ( receiver.Channel == Channel && SharesOwner( receiver.GameObject ) ) receiver.Receive( Text );
	}
	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( !_window.IsValid() ) return;
		if ( !_author.IsValid() || !_field.IsValid() || (_author.EyeTransform.Position - WorldPosition).Length > 192f ) { Close(); return; }
		// Focus and submit are queued by the UI. Allow the first layout and one
		// event pass on blur before destroying the panel.
		if ( !_field.HasFocus )
		{
			_focusWait -= Time.Delta;
			if ( _focusWait <= 0f ) Close();
			return;
		}
		_focusWait = 0.1f;
		if ( Live && _field.Text != _previous ) { _previous = _field.Text; Enter( _author, _previous, false ); }
	}
	public override float Evaluate( float dt )
	{
		if ( _send ) { Clk.Emit( this ); _send = false; }
		Send( Key, _lastKey );
		_lastKey = 0;
		if ( _hold > 0f ) { _hold -= dt; if ( _hold <= 0f ) Text = ""; }
		return Text.Length;
	}
	protected override void OnDisabled() { Close(); base.OnDisabled(); }
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Clk, 0f );
		Send( Key, 0f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "String" );
		p.Output( "Clk", Clk );
		p.Output( "Key", Key );
		if ( p.Pulse( "Reset" ) ) Text = "";
	}
}

[Icon( "memory" ), Title( "Wire Text Entry" )]
public sealed class SWTextEntry : SWTyping
{
	public override string DeviceName => "Text Entry";
}

[Icon( "memory" ), Title( "Wire Keyboard" )]
public sealed class SWKeyboard : SWTyping
{
	public override string DeviceName => "Keyboard";

	public override bool Live => true;
}

[Icon( "memory" ), Title( "Wire Text Receiver" )]
public sealed class SWTextReceiver : SWTextSource
{
	public override string DeviceName => "Text Receiver";
	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable] public string Prefix { get; set; } = "";
	public SWOutput Clk { get; set; } = new SWOutput();

	bool _changed;
	public void Clear() { Text = ""; }
	public void Receive( string message )
	{
		if ( !string.IsNullOrEmpty( Prefix ) && !message.StartsWith( Prefix ) ) return;
		Text = SWText.Clip( message, 256 );
		_changed = true;
	}
	public override float Evaluate( float dt )
	{
		if ( _changed ) Clk.Emit( this );
		_changed = false;
		return Text.Length;
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		Send( Clk, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Clear" ) ) Clear();
		p.Output( "Clk", Clk );
		p.Reference( "Message" );
	}
}
