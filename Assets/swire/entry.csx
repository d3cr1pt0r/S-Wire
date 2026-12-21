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
	[Sync( SyncFlags.FromHost )] public bool Blocked { get; set; }
	[Sync( SyncFlags.FromHost )] public int PromptId { get; set; }
	[Sync( SyncFlags.FromHost )] public Player User { get; set; }
	public SWOutput InUse = new SWOutput();
	public override GameObject Marked => User.IsValid() ? User.GameObject : null;
	int _seen;
	float _timeout, _heartbeat;
	[Sync( SyncFlags.FromHost )] public Player PromptUser { get; set; }
	Player LinkedDriver()
	{
		var obj = LinkedObject;
		if ( !obj.IsValid() ) return null;
		var seat = obj.GetComponentInParent<BaseChair>() ?? obj.GetComponentInChildren<BaseChair>();
		if ( !seat.IsValid() || !seat.IsOccupied ) return null;
		return seat.GetOccupant()?.GetComponentInParent<Player>();
	}
	bool WithinReach( Player player )
	{
		if ( !player.IsValid() || player.Scene != Scene ) return false;
		bool close = (player.EyeTransform.Position - WorldPosition).Length <= 192f;
		if ( PromptUser == player )
		{
			if ( !Networking.IsHost ) return true;
			return LinkedObject.IsValid() ? LinkedDriver() == player : close;
		}
		return close && !(this is SWTextEntry entry && entry.DisableUse);
	}
	[Rpc.Host]
	public void Editing( Player player, bool typing )
	{
		if ( !player.IsValid() || player.Network.Owner != Rpc.Caller || (User.IsValid() && User != player) ) return;
		if ( typing && (Blocked || !Active || !WithinReach(player)) ) return;
		if ( !typing && PromptUser == player ) PromptUser = null;
		User = typing ? player : null;
		_timeout = 3f;
	}
	protected override void OnEnabled() { base.OnEnabled(); _seen = PromptId; }
	public bool CanPress( Component.IPressable.Event e ) => Active && !Blocked && !User.IsValid() && !(this is SWTextEntry entry && entry.DisableUse);
	public bool Press( Component.IPressable.Event e )
	{
		return Open( e.Source.GetComponentInParent<Player>() );
	}
	bool Open( Player player )
	{
		if ( Blocked || User.IsValid() || !WithinReach(player) ) return false;
		if ( !player.IsValid() || player.IsProxy || _window.IsValid() || SpawnMenuHost.IsOpen ) return false;
		_author = player;
		Editing( player, true );
		_heartbeat = 1f;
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
		if ( _author.IsValid() && Active ) Editing( _author, false );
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
		if ( Blocked || !Active || !WithinReach(author) || author.Network.Owner != Rpc.Caller || User != author ) return;
		if ( message == null || message.Length > 256 || (!submit && !Live) ) return;
		Publish( message, submit );
	}
	public void Publish( string message, bool submit )
	{
		Text = SWText.Clip( message, 256 );
		_lastKey = Text.Length == 0 ? 0 : (int)Text[Text.Length - 1];
		_hold = this is SWTextEntry entry ? entry.HoldSeconds : 0f;
		if ( !submit ) return;
		_send = true;
		foreach ( var receiver in Scene.GetAllComponents<SWTextReceiver>() )
			if ( receiver.Channel == Channel && SharesOwner( receiver.GameObject ) ) receiver.ReceiveFrom( Text, Marked );
	}
	protected override void OnUpdate()
	{
		base.OnUpdate();
		if ( _seen != PromptId )
		{
			_seen = PromptId;
			if ( PromptUser.IsValid() && PromptUser.Network.Owner == Connection.Local ) Open( PromptUser );
		}
		if ( !_window.IsValid() ) return;
		if ( Blocked || (User.IsValid() && _author != User) ) { Close(); return; }
		_heartbeat -= Time.Delta;
		if ( _heartbeat <= 0f ) { _heartbeat = 1f; Editing( _author, true ); }
		if ( !_author.IsValid() || !_field.IsValid() || !WithinReach(_author) ) { Close(); return; }
		// Focus and submit are queued by the UI. Allow the first layout and one
		// event pass on blur before destroying the panel.
		if ( !_field.HasFocus )
		{
			_focusWait -= Time.Delta;
			if ( _focusWait <= 0f ) Close();
			return;
		}
		_focusWait = 0.1f;
		if ( this is SWKeyboard keyboard ) keyboard.UpdateKeys( _author );
		if ( Live && _field.Text != _previous ) { _previous = _field.Text; Enter( _author, _previous, false ); }
	}
	public override float Evaluate( float dt )
	{
		_timeout -= dt;
		if ( Blocked || _timeout <= 0f || (PromptUser.IsValid() && !WithinReach(PromptUser)) ) PromptUser = null;
		if ( Blocked || _timeout <= 0f || !WithinReach(User) ) User = null;
		Send( InUse, User.IsValid() ? 1f : 0f );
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
		User = null;
		PromptUser = null;
		Send( InUse, 0f );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "User", SWLink.Entity );
		if ( Live )
		{
			p.Reference( "Output", SWLink.Text );
			p.Reference( "OutputChar", SWLink.Text, 1 );
			p.Output( "Memory", Key );
			p.Output( "InUse", InUse );
			p.Output( "Clk", Clk );
			if ( p.Number( "Kick" ) ) Blocked = p.Value != 0f;
			if ( p.Pulse( "Reset Output String" ) ) Text = "";
		}
		else
		{
			p.Reference( "Text", SWLink.Text );
			p.Output( "Entered", Clk );
			p.Output( "Key", Key );
			p.Output( "In Use", InUse );
			if ( p.Number( "Block Input" ) ) Blocked = p.Value != 0f;
			if ( p.Pulse( "Reset" ) ) Text = "";
		}
		if ( p.Pulse( "Prompt" ) && !Blocked && !User.IsValid() )
		{
			var owner = SpawnOwner();
			PromptUser = LinkedObject.IsValid() ? LinkedDriver() : owner == null ? null : Player.FindForConnection(owner);
			if ( !LinkedObject.IsValid() && PromptUser.IsValid() && (PromptUser.EyeTransform.Position-WorldPosition).Length>192f ) PromptUser = null;
			_timeout = 3f;
			PromptId++;
		}
	}
}

[Icon( "memory" ), Title( "Wire Text Entry" )]
public sealed class SWTextEntry : SWTyping
{
	public override string DeviceName => "Text Entry";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool DisableUse { get; set; } = true;
	[Property, ClientEditable] public float HoldSeconds { get; set; } = 1f;
}

[Icon( "memory" ), Title( "Wire Keyboard" )]
public sealed class SWKeyboard : SWTyping
{
	public override string DeviceName => "Keyboard";

	public override bool Live => true;
	// Only sample printable controls while this keyboard owns a focused field.
	const string Printable = "abcdefghijklmnopqrstuvwxyz0123456789";
	List<float> _heldKeys = new List<float>();
	string _sentKeys = "";
	public override List<float> NumericArray => _heldKeys;

	public void UpdateKeys( Player author )
	{
		string keys = "";
		bool shift = Input.Keyboard.Down("lshift") || Input.Keyboard.Down("rshift");
		for ( int i=0; i<Printable.Length; i++ )
		{
			string key = Printable.Substring( i, 1 );
			if ( Input.Keyboard.Down( key ) ) keys += shift ? key.ToUpper() : key;
		}
		if ( Input.Keyboard.Down("space") ) keys += " ";
		if ( Input.Keyboard.Down("backspace") ) keys += "\b";
		if ( Input.Keyboard.Down("enter") ) keys += "\n";
		if ( _sentKeys == keys ) return;
		_sentKeys = keys;
		HeldKeys( author, keys );
	}

	[Rpc.Host]
	public void HeldKeys( Player author, string keys )
	{
		if ( !Active || Blocked || !author.IsValid() || author != User || author.Network.Owner != Rpc.Caller || keys == null || keys.Length > 40 ) return;
		_heldKeys.Clear();
		for ( int i=0; i<keys.Length; i++ ) _heldKeys.Add( (int)keys[i] );
	}
	public override float Evaluate( float dt )
	{
		float count = base.Evaluate( dt );
		if ( !User.IsValid() ) _heldKeys.Clear();
		return count;
	}
	protected override void ReleaseOutputs()
	{
		_heldKeys.Clear();
		_sentKeys = "";
		base.ReleaseOutputs();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Reference( "ActiveKeys", SWLink.Array, 1 );
	}
}

[Icon( "memory" ), Title( "Wire Text Receiver" )]
public sealed class SWTextReceiver : SWTextSource
{
	public override string DeviceName => "Text Receiver";
	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable] public string Prefix { get; set; } = "";
	public SWOutput Clk { get; set; } = new SWOutput();

	[Property, ClientEditable] public bool ListenToChat { get; set; }
	[Property, ClientEditable] public bool IgnoreCase { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public override NetDictionary<string, int> RetiredOutputs { get; set; } = new NetDictionary<string, int>();
	bool _luaPatterns;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool LuaPatterns
	{
		get => _luaPatterns;
		set
		{
			if ( _luaPatterns == value ) return;
			var old = BeforePortEdit();
			_luaPatterns = value;
			if ( old != null ) CommitPorts( old );
			if ( Networking.IsHost && GameObject.IsValid() && Active ) Clear();
		}
	}
	string _matches = "Hello World";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, TextArea, Description( "Enter one match per line, up to 24 lines." )] public string Matches
	{
		get => _matches;
		set
		{
			value = value ?? "";
			if ( value == _matches ) return;
			var old = BeforePortEdit();
			_matches = value;
			if ( old != null ) CommitPorts( old );
			if ( Networking.IsHost && GameObject.IsValid() && Active ) Clear();
		}
	}
	bool _changed;
	GameObject _sender;
	public override GameObject Marked => _sender.IsValid() ? _sender : null;
	string _previous, _errors = "";
	string[] _rules = new string[0];
	string[] _captures = new string[24];
	SWOutput[] _results = new SWOutput[24];
	public string TextAt( int slot ) => slot == 25 ? _errors : slot > 0 && slot <= 24 ? _captures[slot-1] ?? "" : Text;
	protected override int Layout => Count + (LuaPatterns ? 32 : 0);
	int Count
	{
		get
		{
			if ( _previous != Matches )
			{
				_previous = Matches;
				_rules = (Matches ?? "").Replace( "\r", "" ).Split( '\n', StringSplitOptions.RemoveEmptyEntries );
			}
			return Math.Min( 24, _rules.Length );
		}
	}
	SWOutput Result( int i )
	{
		if ( _results[i] == null ) _results[i] = new SWOutput();
		return _results[i];
	}
	public void Clear()
	{
		Text = "";
		_sender = null;
		_changed = false;
		_errors = "";
		for ( int i = 0; i < 24; i++ ) { _captures[i] = ""; Send( _results[i], 0f ); }
	}
	public void Receive( string message ) => ReceiveFrom( message, null );
	public void ReceiveFrom( string message, GameObject sender )
	{
		if ( message == null || (!string.IsNullOrEmpty( Prefix ) && !message.StartsWith( Prefix )) ) return;
		Text = SWText.Clip( message, 256 );
		_changed = true;
		_sender = sender;
		_errors = "";
		var search = new SWPattern();
		for ( int i = 0; i < Count; i++ )
		{
			bool found = LuaPatterns ? search.Find( Text, _rules[i], IgnoreCase )
				: Text.Contains( _rules[i], IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal );
			_captures[i] = SWText.Clip( search.Captures, 256 );
			if ( search.Error.Length > 0 ) _errors += (i+1).ToString() + " " + search.Error + "\n";
			Send( Result(i), found ? 1f : 0f );
		}
	}
	public override float Evaluate( float dt )
	{
		if ( _changed ) Clk.Emit( this );
		_changed = false;
		return Text.Length;
	}
	protected override void ReleaseOutputs() { Clear(); base.ReleaseOutputs(); Send( Clk, 0f ); }
	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Pulse( "Clear" ) ) Clear();
		if ( !p.Registering ) return;
		p.Reference( "Message", SWLink.Text );
		p.Reference( "Player", SWLink.Entity );
		p.Output( "Clk", Clk );
		if ( LuaPatterns ) p.Reference( "PatternError", SWLink.Text, 25 );
		for ( int i = 0; i < Count; i++ )
		{
			p.Output( "Match " + (i+1), Result(i) );
			if ( LuaPatterns ) p.Reference( "Matches " + (i+1), SWLink.Text, i+1 );
		}
		base.DefinePorts( p );
	}
}
