// A signal delivery only writes an input. Emission is owned by the host fixed step,
// so a feedback wire can never recurse through the circuit on the call stack.
public class SWDevice : Component
{
	[Property, Hide] public TextRenderer Display { get; set; }
	[Property, Hide] public GameObject Support { get; set; }
	[Property, ClientEditable, Title( "Label" )] public string Caption { get; set; } = "";

	SWPorts _pins;
	public virtual SWPorts Pins()
	{
		if ( _pins == null )
		{
			_pins = new SWPorts();
			DefinePorts( _pins );
		}
		return _pins;
	}

	public void Route( SWPorts ports ) { DefinePorts( ports ); }
	protected virtual void DefinePorts( SWPorts p ) {}
	public virtual string DeviceName => "Wire";
	public virtual GameObject Marked => Support;
	bool _resolving;
	public static GameObject Resolve( SWDevice source ) => source.IsValid() && source.Active ? source.ResolveMarked() : null;
	public GameObject ResolveMarked()
	{
		// Seat and vehicle references can form a loop while the player is rewiring.
		if ( _resolving ) return null;
		_resolving = true;
		try
		{
			var obj = Marked;
			return obj.IsValid() ? obj : null;
		}
		finally { _resolving = false; }
	}

	public bool CanChange( GameObject obj )
	{
		if ( !obj.IsValid() || obj.Scene != Scene || obj.GetComponentInParent<Player>() != null || ToolMode.IsWorldObject( obj ) ) return false;
		var own = GetComponentInParent<Ownable>();
		if ( own == null ) return obj.GetComponentInParent<Ownable>() == null;
		return own.Owner != null && OwnableExtensions.HasAccess( obj, own.Owner );
	}

	public bool SharesOwner( GameObject obj )
	{
		if ( !obj.IsValid() ) return false;
		var a = GetComponentInParent<Ownable>();
		var b = obj.GetComponentInParent<Ownable>();
		if ( a == null || b == null ) return a == null && b == null;
		return a.Owner != null && a.Owner == b.Owner;
	}

	public Rigidbody ControlledBody( SWDevice marker )
	{
		var obj = marker.IsValid() ? Resolve( marker ) : Support;
		if ( !CanChange( obj ) ) return null;
		var body = obj.GetComponentInParent<Rigidbody>();
		return body.IsValid() && !body.IsProxy && CanChange( body.GameObject ) ? body : null;
	}

	public SceneTraceResult TraceUp( float length )
	{
		return Scene.Trace.FromTo( WorldPosition, WorldPosition + WorldRotation.Up * SWMath.Limit( length, 0f, 8192f ) )
			.IgnoreGameObjectHierarchy( GameObject ).Run();
	}

	protected void SpawnOwned( GameObject obj )
	{
		obj.Tags.Add( "removable" );
		var own = GetComponentInParent<Ownable>();
		if ( own != null && own.Owner != null ) Ownable.Set( obj, own.Owner );
		obj.NetworkSpawn( true, null );
	}
	public string SignalDisplayName => SWText.Clip( string.IsNullOrWhiteSpace( Caption ) ? DeviceName : Caption, 40 );

	protected override void OnFixedUpdate()
	{
		if ( Networking.IsHost ) Step( Time.Delta );
	}

	protected override void OnDisabled()
	{
		if ( Networking.IsHost ) ReleaseOutputs();
	}

	protected virtual void Step( float dt ) {}
	protected virtual void ReleaseOutputs() {}

	public bool AcceptsWriteFrom( SWDevice writer )
	{
		var ownable = writer.GetComponentInParent<Ownable>();
		if ( ownable == null ) return GetComponentInParent<Ownable>() == null;
		return ownable.Owner != null && OwnableExtensions.HasAccess( GameObject, ownable.Owner );
	}

	protected void Send( SWOutput port, float value )
	{
		if ( port != null ) port.Emit( this, SWMath.Clean( value ) );
	}

	protected void Show( string text, float scale = 0.035f )
	{
		if ( Display == null || Display.Text == text ) return;
		int rows = 1;
		int width = 1;
		int column = 0;
		for ( int i = 0; i < text.Length; i++ )
		{
			if ( text[i] == '\n' ) { rows++; column = 0; }
			else width = Math.Max( width, ++column );
		}
		Display.Scale = MathF.Min( scale, MathF.Min( 0.45f / width, 0.15f / rows ) );
		Display.Text = text;
	}
}

public class SWNumber : SWDevice
{
	public SWOutput Out { get; set; } = new SWOutput();

	[Sync( SyncFlags.FromHost )] public float Reading { get; private set; }

	float _sampleIn;
	protected override void Step( float dt )
	{
		float value = SWMath.Clean( Evaluate( dt ) );
		Send( Out, value );
		_sampleIn -= dt;
		if ( _sampleIn <= 0f )
		{
			_sampleIn = 0.1f;
			Reading = value;
		}
	}

	protected override void ReleaseOutputs()
	{
		Send( Out, 0f );
		Reading = 0f;
	}

	public virtual float Evaluate( float dt ) => 0f;

	float _refreshIn;
	protected override void OnUpdate()
	{
		_refreshIn -= Time.Delta;
		if ( _refreshIn > 0f ) return;
		_refreshIn = 0.1f;
		Show( SignalDisplayName + "\n" + SWMath.Format( Reading ) );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		p.Output( "Out", Out );
	}
}

public class SWMath
{
	public static float Clean( float n ) => float.IsFinite( n ) ? n : 0f;
	public static float Divide( float a, float b ) => MathF.Abs( b ) < 0.0001f ? 0f : a / b;
	public static string Format( float n ) => n.ToString( "G5" );
	public static float Limit( float n, float lo, float hi ) => MathF.Max( lo, MathF.Min( n, hi ) );
	public static float Wrap( float n, float period )
	{
		float half = period * 0.5f;
		float x = n % period;
		if ( x > half ) return x - period;
		if ( x < -half ) return x + period;
		return x;
	}
}

[Icon( "pin" ), Title( "Wire Value" )]
public sealed class SWValue : SWNumber
{
	[Property, ClientEditable] public float Value { get; set; } = 1f;
	public override string DeviceName => "Value";
	public override float Evaluate( float dt ) => Value;
}

[Icon( "toggle_on" ), Title( "Wire Switch" )]
public sealed class SWSwitch : SWNumber
{
	[Property, ClientEditable] public bool On { get; set; }
	[Property, ClientEditable] public float OnValue { get; set; } = 1f;
	[Property, ClientEditable] public float OffValue { get; set; }
	public void Toggle() { On = !On; }
	public void Set( float value ) { On = value > 0f; }
	public override string DeviceName => "Switch";
	public override float Evaluate( float dt ) => On ? OnValue : OffValue;

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Pulse( "Toggle" ) ) Toggle();
		if ( p.Number( "Set" ) ) Set( p.Value );
	}
}
