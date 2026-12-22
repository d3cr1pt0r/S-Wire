// An event cannot reenter a running script. Host deliveries are latched,
// and every event in a fixed step spends from the same counter.
public class SW2Host
{
	public string Title = "Expression 2";
	public string Overlay = "";
	public virtual SW2Value Invoke( SW2Signature sig, SW2Value[] args, SW2Runtime vm ) => null;
	public virtual bool Connected( string input ) => false;
}

public sealed class SW2Timer
{
	public string Name;
	public float Delay;
	public float Left;
	public int Repetitions;
	public int Remaining;
	public bool Paused;
}

public sealed class SW2Runtime
{
	public SW2Compiler Program;
	public SW2Host Host;
	public SW2Value[] Fields;
	public SW2Value[] Previous;
	public string Error = "";
	public int Line;
	public int Spent;
	public int Budget = 16384;
	public bool First = true;
	public bool Restart;
	public bool Stopping;
	public string ConsoleText = "";
	public string JsonError = "";
	public float Delta;
	public float Elapsed;
	public string Event = "";
	public string EventName = "";
	public GameObject Sender;
	SW2Value _used = SW2Value.Entity(null);
	SW2Value _joined = SW2Value.Entity(null);
	SW2Value _left = SW2Value.Entity(null);
	int _tick;
	public bool Ticking = true;
	public List<SW2Timer> Timers = new List<SW2Timer>();
	public HashSet<string> Rises = new HashSet<string>();
	public HashSet<string> Falls = new HashSet<string>();
	public HashSet<string> Changes = new HashSet<string>();
	float _interval;
	float _until;
	bool _exit;
	public const int StackLimit = 256;
	public const int CallLimit = 24;
	public const int LocalLimit = 384;
	public SW2Value[] EventArgs = new SW2Value[3];
	public SW2Value[] Args = new SW2Value[12];
	SW2Value _zero = SW2Value.Number( 0f );

	public void Init( SW2Compiler program, SW2Host host )
	{
		Program = program;
		RefreshQuota();
		Host = host;
		Fields = new SW2Value[program.Fields.Count];
		Previous = new SW2Value[program.Fields.Count];
		foreach ( var f in program.Fields )
		{
			var value = f.Initial.Items == null ? f.Initial : SW2Value.Zero( f.Kind );
			if ( f.Capacity>0 ) value = SW2Value.Buffer(f.Kind,f.Capacity);
			Fields[f.Slot] = value;
			Previous[f.Slot] = value;
		}
	}
	public int Find( string name )
	{
		foreach ( var f in Program.Fields ) if ( f.Name == name ) return f.Slot;
		return -1;
	}
	public void InputValue( int slot, SW2Value value )
	{
		var old = Fields[slot];
		if ( old.EqualContents( value ) ) return;
		var name = Program.Fields[slot].Name;
		Changes.Add( name );
		if ( value.N > 0.5f && old.N <= 0.5f ) Rises.Add( name );
		if ( value.N <= 0.5f && old.N > 0.5f ) Falls.Add( name );
		Fields[slot] = value;
	}
	public void Fail( string reason )
	{
		if ( Error == "" ) Error = "Line " + Line + "  " + SWText.Clip( reason, 160 );
	}
	public bool Charge( int n ) => Spend(n*SW2Compiler.PriceScale);
	public bool Spend( int n )
	{
		Spent += n;
		if ( Spent > Budget ) Fail( "Instruction limit" );
		return Error == "";
	}
	public void Print( string text )
	{
		ConsoleText += SWText.Clip( text, SWLimits.Get("print_chars") ) + "\n";
		if ( ConsoleText.Length > 1024 ) ConsoleText = ConsoleText.Substring( ConsoleText.Length-1024 );
	}
	// Reuse the host's rule table through the step, including every cell
	// in a Wirelink loop. No settings lookup crosses into the engine per call.
	public Dictionary<string,SWLimitRule> Policy;
	float _softFraction = 0.8f;
	public void RefreshQuota()
	{
		Policy = SWLimits.Current().Rules;
		Budget = Policy["ops"].Value;
		_softFraction = Policy["soft_percent"].Value / 100f;
	}
	public void Begin( float dt )
	{
		_temporary = 0;
		Delta = dt;
		Elapsed += dt;
		_tick++;
		Spent = 0;
		_exit = false;
		if ( First ) Fire( "OnStart" );
		if ( Program.Methods.ContainsKey( "OnInput" ) )
		{
			foreach ( var f in Program.Fields )
				if ( f.Mode == "Input" && Changes.Contains( f.Name ) ) Fire( "OnInput",f.Name );
		}
		if ( _interval > 0f )
		{
			_until -= dt;
			if ( _until <= 0f ) { _until = _interval; Fire( "OnInterval" ); }
		}
		if ( Timers.Count == 0 ) return;
		// A handler may remove or restart any timer.
		var due = new List<string>();
		for ( int i = Timers.Count-1; i >= 0; i-- )
		{
			var timer = Timers[i];
			if ( timer.Paused ) continue;
			timer.Left -= dt;
			if ( timer.Left > 0f ) continue;
			due.Add( timer.Name );
			timer.Left = timer.Delay;
			if ( timer.Remaining > 0 && --timer.Remaining == 0 ) Timers.RemoveAt( i );
		}
		foreach ( var name in due ) Fire( "OnTimer", name );
	}
	public void End()
	{
		if ( Ticking ) Fire( "OnTick" );
		foreach ( var f in Program.Fields )
			if ( f.Mode == "Input" ) Previous[f.Slot] = Fields[f.Slot];
		Changes.Clear();
		Rises.Clear();
		Falls.Clear();
		First = false;
	}
	public void Fire( string name, string detail = "", SW2Value arg = null, float data = 0f, SW2Value second = null )
	{
		if ( _exit || Error != "" || !Program.Methods.ContainsKey( name ) ) return;
		if ( name == "OnUse" ) _used = arg;
		if ( name == "OnPlayerConnect" ) _joined = arg;
		if ( name == "OnPlayerDisconnect" ) _left = arg;
		Event = name;
		EventName = detail;
		var method = Program.Methods[name];
		if ( method.Args.Length > 0 ) EventArgs[0] = arg ?? SW2Value.Text( detail );
		if ( method.Args.Length > 1 ) EventArgs[1] = second ?? SW2Value.Number( data );
		if ( method.Args.Length > 2 ) EventArgs[2] = SW2Value.Number( data );
		Pc = method.Entry;
		var script = Program.Executable;
		script.SetArgument( "e",this );
		if ( !script.RunAndReturn<bool>() && Error=="" )
			Fail("Breen execution failed "+script.LastError);
	}

	public int Pc;
	int _temporary;

	// Breen keeps the running cost local between calls. Publish it at each
	// host boundary, fault and event return so ops() and diagnostics agree.
	public void Position( int at, int pc, int spent )
	{
		Spent = spent;
		Line = Program.Code[at].Line;
		Pc = pc;
	}
	public void BlockLimit( int start, int spent )
	{
		Position(start,start,spent);
		Fail(spent>Budget ? "Instruction limit" : "Stack limit");
	}
	public bool Running() => Pc>=0 && !_exit && Error=="";
	public SW2Value Allocate( int start, int at, int spent )
	{
		Position(start,at+1,spent);
		var ins = Program.Code[at];
		_temporary += ins.Index;
		if ( _temporary>65536 ) { Fail("Temporary buffer limit"); return null; }
		return Charge(1+ins.Index/128) ? SW2Value.Buffer(ins.Literal.Kind,ins.Index) : null;
	}
	public SW2Value Index( int at, int spent, SW2Value target, SW2Value index, SW2Value write )
	{
		Position(at,at+1,spent);
		return SW2Data.Index(this,target,index,write);
	}
	public SW2Value Native( int at, int spent )
	{
		Position(at,at+1,spent);
		var ins = Program.Code[at];
		if ( !Spend(ins.Native.BaseCost) ) return _zero;
		for ( int j=ins.Index; j<5; j++ ) Args[j] = _zero;
		var result = Invoke(ins.Native,ins.Index);
		if ( ins.Native.Result=="-" ) return _zero;
		if ( result==null || result.Kind!=ins.Native.Result ) { Fail("Invalid result from "+ins.Native.Name); return _zero; }
		return result;
	}
	SW2Value Invoke( SW2Signature sig, int count )
	{
		string op = sig.Name.ToLower();
		var a = Args[0];
		string s = a.S;
		switch ( sig.Group )
		{
			case "Math": case "Bits": return SW2Math.Scalar( op,Args,count );
			case "Algebra": case "Vector": return SW2Math.Vector( op,Args,count,sig.Result );
			case "Buffers":
				if ( op=="length" ) return SW2Math.N(a.Length);
				if ( a.Integers==null || !Charge(a.Length/512) ) return _zero;
				int low = Math.Clamp((int)Args[1].N,0,16777215);
				int high = Math.Clamp((int)Args[2].N,low,16777215);
				if ( low==0 && high==16777215 )
				{
					a.NoiseSeed = Game.Random.Next(1,2147483647);
					a.Packed = true;
					a.Edited = null;
					var raw = SWDigital.Noise(a.Length,a.NoiseSeed);
					System.Buffer.BlockCopy(raw,0,a.Integers,0,raw.Length);
				}
				else
				{
					if ( !Charge(a.Length/8) ) return _zero;
					a.NoiseSeed = 0;
					a.Packed = false;
					var rng = Game.Random;
					for ( int j=0; j<a.Integers.Length; j++ ) a.Integers[j] = rng.Next(low,high+1);
				}
				return _zero;
			case "Collections": case "Text": return SW2Data.Apply( this,op,Args,count,sig.Result );
			case "Time": return TimeCall( op,count );
			case "Core": break;
			default: return Host.Invoke( sig,Args,this );
		}
		switch ( op )
		{
			case "time": return SW2Math.N( (float)DateTimeOffset.UtcNow.ToUnixTimeSeconds() );
			case "date": case "dateutc":
				var stamp = count==0 ? DateTime.UtcNow : DateTime.UnixEpoch.AddSeconds(Math.Clamp(a.N,-62135590000f,253402280000f));
				var now = op == "date" ? stamp.ToLocalTime() : stamp;
				var parts = SW2Value.Zero("t");
				parts.Items.Store("year",SW2Math.N(now.Year),false);
				parts.Items.Store("month",SW2Math.N(now.Month),false);
				parts.Items.Store("day",SW2Math.N(now.Day),false);
				parts.Items.Store("hour",SW2Math.N(now.Hour),false);
				parts.Items.Store("min",SW2Math.N(now.Minute),false);
				parts.Items.Store("sec",SW2Math.N(now.Second),false);
				parts.Items.Store("wday",SW2Math.N((int)now.DayOfWeek+1),false);
				parts.Items.Store("yday",SW2Math.N(now.DayOfYear),false);
				return parts;
			case "tick": return SW2Math.N(_tick);
			case "useclk": return SW2Math.B(Event=="OnUse");
			case "keyclk": case "keyclkpressed": return SW2Math.B(Event=="OnKey");
			case "keyclkpressedbind": return SW2Value.Text(Event=="OnKey" ? EventName : "");
			case "chipused": return _used;
			case "playerconnectclk": return SW2Math.B(Event=="OnPlayerConnect");
			case "playerdisconnectclk": return SW2Math.B(Event=="OnPlayerDisconnect");
			case "lastconnectedplayer": return _joined;
			case "lastdisconnectedplayer": return _left;
			case "first": return SW2Math.B( First );
			case "tickclk": return SW2Math.B( Event == "OnTick" );
			case "tickinterval": case "tickrealinterval": return SW2Math.N( Delta );
			case "curtime": return SW2Math.N( Time.Now );
			case "realtime": case "systime": return SW2Math.N( RealTime.Now );
			case "ops": case "opcounter": return SW2Math.N( Spent );
			case "maxquota": case "hardquota": return SW2Math.N( Budget );
			case "softquota": return SW2Math.N( Budget*_softFraction );
			case "minquota": return SW2Math.N( Budget-Spent );
			case "perf": return SW2Math.B( Spent < Budget*(count==0 ? _softFraction : Math.Clamp(a.N,0,100)*0.01f) );
			case "isstrict": return SW2Math.B( true );
			case "last": case "removing": return SW2Math.B( Stopping );
			case "inputclkname": return SW2Value.Text( Event == "OnInput" ? EventName : "" );
			case "inputclk": return SW2Math.B( Event == "OnInput" && (count==0 || EventName == s) );
			case "changed": return SW2Math.B( Changes.Contains( s ) );
			case "rising": return SW2Math.B( Rises.Contains( s ) );
			case "falling": return SW2Math.B( Falls.Contains( s ) );
			case "connected": return SW2Math.B( Host.Connected( s ) );
			case "delta":
				int i = Find( s );
				return SW2Math.N( i < 0 ? 0f : Fields[i].N-Previous[i].N );
			case "print": case "hint": Print( a.Display() ); break;
			case "setoverlaytext": Host.Overlay = SWText.Clip( a.Display(),80 ); break;
			case "setname": Host.Title = SWText.Clip( s,40 ); break;
			case "getname": return SW2Value.Text( Host.Title );
			case "assert": if ( a.N == 0 ) Fail( count==1 ? "Assertion failed" : Args[1].S ); break;
			case "assertsoft": if ( a.N == 0 ) Print( count==1 ? "Assertion failed" : Args[1].S ); break;
			case "error": Fail( s ); break;
			case "reset": Restart = true; _exit = true; break;
			case "exit": _exit = true; break;
		}
		return _zero;
	}
	SW2Value TimeCall( string op, int count )
	{
		var a = Args[0];
		float delay = Math.Clamp( Args[1].N * 0.001f,0.001f,86400f );
		SW2Timer timer = null;
		foreach ( var item in Timers ) if ( item.Name == a.S ) timer = item;
		switch ( op )
		{
			case "interval": _interval = Math.Clamp( a.N*0.001f,0f,86400f ); _until = _interval; break;
			case "runontick": Ticking = a.N != 0; break;
			case "timeradjust": case "timer":
				if ( timer == null )
				{
					if ( Timers.Count >= SWLimits.Get("timers") ) { Fail( "Timer limit" ); return _zero; }
					timer = new SW2Timer();
					timer.Name = a.S;
					Timers.Add( timer );
				}
				timer.Delay = delay;
				timer.Left = delay;
				timer.Repetitions = count == 2 ? 1 : Math.Clamp( (int)Args[2].N,0,100000 );
				timer.Remaining = timer.Repetitions;
				timer.Paused = false;
				break;
			case "clk": return SW2Math.B( Event == "OnTimer" && (count == 0 || EventName == a.S) );
			case "clkname": return SW2Value.Text( Event == "OnTimer" ? EventName : "" );
			case "gettimers":
				var names = SW2Value.Zero( "r" );
				foreach ( var t in Timers ) names.Items.Store( names.Items.Keys.Count.ToString(),SW2Value.Text( t.Name ),true );
				return names;
			case "stopalltimers": Timers.Clear(); break;
			case "timerexists": return SW2Math.B( timer != null );
		}
		if ( timer == null ) return _zero;
		switch ( op )
		{
			case "timerstop": case "stoptimer": case "timerremove": Timers.Remove( timer ); break;
			case "timerpause": timer.Paused = true; break;
			case "timerresume": timer.Paused = false; break;
			case "timertoggle": timer.Paused = !timer.Paused; break;
			case "timerrestart": timer.Paused = false; timer.Left = timer.Delay; timer.Remaining = timer.Repetitions; break;
			case "timersetdelay": timer.Delay = delay; timer.Left = delay; break;
			case "timersetreps": timer.Repetitions = Math.Clamp( (int)Args[1].N,0,100000 ); timer.Remaining = timer.Repetitions; break;
			case "timergetreps": return SW2Math.N( timer.Repetitions );
			case "timergetdelay": return SW2Math.N( timer.Delay*1000f );
			case "timertimeleft": return SW2Math.N( timer.Left*1000f );
			case "timerrepsleft": return SW2Math.N( timer.Remaining );
		}
		return _zero;
	}
}
