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
	public int Budget = 2048;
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
	SW2Value[] _stack = new SW2Value[StackLimit];
	SW2Value[] _args = new SW2Value[12];
	SW2Value[] _locals = new SW2Value[384];
	int[] _returns = new int[24];
	int[] _bases = new int[24];
	SW2Value _zero = SW2Value.Number( 0f );

	public void Init( SW2Compiler program, SW2Host host )
	{
		Program = program;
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
	public bool Charge( int n )
	{
		Spent += n;
		if ( Spent > Budget ) Fail( "Instruction limit" );
		return Error == "";
	}
	public void Print( string text )
	{
		ConsoleText += SWText.Clip( text, 240 ) + "\n";
		if ( ConsoleText.Length > 1024 ) ConsoleText = ConsoleText.Substring( ConsoleText.Length-1024 );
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
	public void Fire( string name, string detail = "", SW2Value arg = null, float data = 0f )
	{
		if ( _exit || Error != "" || !Program.Methods.ContainsKey( name ) ) return;
		if ( name == "OnUse" ) _used = arg;
		if ( name == "OnPlayerConnect" ) _joined = arg;
		if ( name == "OnPlayerDisconnect" ) _left = arg;
		Event = name;
		EventName = detail;
		var method = Program.Methods[name];
		if ( method.Args.Length > 0 ) _locals[0] = arg ?? SW2Value.Text( detail );
		if ( method.Args.Length > 1 ) _locals[1] = SW2Value.Number( data );
		Pc = method.Entry;
		_frame = 0;
		_depth = 0;
		_top = 0;
		_localCount = method.Size;
		var script = Program.Executable;
		script.SetArgument( "e",this );
		if ( !script.RunAndReturn<bool>() && Error=="" )
			Fail("Breen execution failed "+script.LastError);
	}

	public int Pc;
	int _frame;
	int _depth;
	int _top;
	int _localCount;

	public bool Running() => Pc>=0 && !_exit && Error=="";
	public bool Block( int start, int end )
	{
		Line = Program.Code[start].Line;
		// In a structured loop Pc can still point past the previous jump.
		if ( !Charge(end-start) ) { Pc = start; return false; }
		if ( _top+end-start>_stack.Length ) { Fail("Stack limit"); return false; }
		Pc = end;
		return true;
	}
	int _temporary;
	public void Allocate( int at )
	{
		var ins = Program.Code[at];
		_temporary += ins.Index;
		if ( _temporary>65536 ) { Fail("Temporary buffer limit"); return; }
		if ( Charge(1+ins.Index/128) ) _stack[_top++] = SW2Value.Buffer(ins.Literal.Kind,ins.Index);
	}
	public void Literal( int at ) { _stack[_top++] = Program.Code[at].Literal; }
	public void Zero( int at ) { _stack[_top++] = SW2Value.Zero(Program.Code[at].Literal.Kind); }
	public void Load( int at )
	{
		int i = Program.Code[at].Index;
		_stack[_top++] = i>=0 ? Fields[i] : _locals[_frame-1-i];
	}
	public void Store( int at )
	{
		int i = Program.Code[at].Index;
		if ( i>=0 ) Fields[i] = _stack[--_top];
		else _locals[_frame-1-i] = _stack[--_top];
	}
	public void Pop() { _top--; }
	// Numeric events keep intermediate values in Breen locals. Cross into
	// the ordinary host stack only for the arguments of a native call.
	public void PushValue( SW2Value value ) { _stack[_top++] = value; }
	public void PushNumber( float value ) { PushValue(SW2Math.N(value)); }
	public float PopNumber() => _stack[--_top].N;
	public void StoreNumber( int slot, float value ) { Fields[slot] = SW2Math.N(value); }
	public float ReadNumber( int at, SW2Value target, float index )
	{
		Line = Program.Code[at].Line;
		return SW2Data.Index(this,target,SW2Math.N(index),null).N;
	}
	public bool WriteNumber( int at, SW2Value target, float index, float value )
	{
		Line = Program.Code[at].Line;
		SW2Data.Index(this,target,SW2Math.N(index),SW2Math.N(value));
		return Error=="";
	}
	public void Unary( int at )
	{
		var a = _stack[_top-1];
		switch ( Program.Code[at].Op )
		{
			case "neg": a = SW2Math.Binary("*",SW2Value.Number(-1),a); break;
			case "!": a = SW2Math.B(a.N==0); break;
			case "~": a = SW2Math.N(~(int)a.N); break;
			case "int": a = SW2Math.N((int)a.N); break;
			case "bool": a = SW2Math.B(a.N!=0); break;
		}
		_stack[_top-1] = a;
	}
	public void Binary( int at )
	{
		_top--;
		_stack[_top-1] = SW2Math.Binary(Program.Code[at].Op,_stack[_top-1],_stack[_top]);
	}
	public void Branch( int at )
	{
		var ins = Program.Code[at];
		if ( ins.Op=="jmp" ) { Pc = ins.Index; return; }
		bool yes = _stack[--_top].N!=0;
		if ( ins.Op=="if" ) { if ( !yes ) Pc=ins.Index; return; }
		if ( yes==(ins.Op=="||") ) { _stack[_top++] = SW2Math.B(yes); Pc=ins.Index; }
	}
	public void Index( int at )
	{
		Line = Program.Code[at].Line;
		bool write = Program.Code[at].Op=="write";
		_top -= write ? 3 : 2;
		var value = SW2Data.Index(this,_stack[_top],_stack[_top+1],write ? _stack[_top+2] : null);
		if ( !write ) _stack[_top++] = value;
	}
	public bool ChargeNative( int at )
	{
		var ins = Program.Code[at];
		Line = ins.Line;
		return Charge(ins.Native.Cost);
	}
	public void Native( int at )
	{
		if ( !ChargeNative(at) ) return;
		var ins = Program.Code[at];
		int count = ins.Index;
		_top -= count;
		for ( int j=0; j<count; j++ ) _args[j] = _stack[_top+j];
		for ( int j=count; j<5; j++ ) _args[j] = _zero;
		var result = Invoke(ins.Native,count);
		if ( ins.Native.Result=="-" ) return;
		if ( result==null || result.Kind!=ins.Native.Result ) { Fail("Invalid result from "+ins.Native.Name); return; }
		_stack[_top++] = result;
	}
	public void Enter( int at )
	{
		var ins = Program.Code[at];
		if ( _depth>=24 || _localCount+ins.Function.Size>_locals.Length ) { Fail("Call depth limit"); return; }
		_bases[_depth] = _frame;
		_returns[_depth++] = Pc;
		_frame = _localCount;
		_localCount += ins.Function.Size;
		_top -= ins.Index;
		for ( int j=0; j<ins.Index; j++ ) _locals[_frame+j] = _stack[_top+j];
		Pc = ins.Function.Entry;
	}
	public void Leave()
	{
		if ( _depth==0 ) { Pc = -1; return; }
		_localCount = _frame;
		_frame = _bases[--_depth];
		Pc = _returns[_depth];
	}
	SW2Value Invoke( SW2Signature sig, int count )
	{
		string op = sig.Name.ToLower();
		var a = _args[0];
		string s = a.S;
		switch ( sig.Group )
		{
			case "Math": case "Bits": return SW2Math.Scalar( op,_args,count );
			case "Algebra": case "Vector": return SW2Math.Vector( op,_args,count,sig.Result );
			case "Buffers":
				if ( op=="length" ) return SW2Math.N(a.Length);
				if ( a.Integers==null || !Charge(a.Length/512) ) return _zero;
				int low = Math.Clamp((int)_args[1].N,0,16777215);
				int high = Math.Clamp((int)_args[2].N,low,16777215);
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
			case "Collections": case "Text": return SW2Data.Apply( this,op,_args,count,sig.Result );
			case "Time": return TimeCall( op,count );
			case "Core": break;
			default: return Host.Invoke( sig,_args,this );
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
			case "softquota": return SW2Math.N( Budget*0.8f );
			case "minquota": return SW2Math.N( Budget-Spent );
			case "perf": return SW2Math.B( Spent < Budget*(count==0 ? 0.8f : Math.Clamp(a.N,0,100)*0.01f) );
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
			case "assert": if ( a.N == 0 ) Fail( count==1 ? "Assertion failed" : _args[1].S ); break;
			case "assertsoft": if ( a.N == 0 ) Print( count==1 ? "Assertion failed" : _args[1].S ); break;
			case "error": Fail( s ); break;
			case "reset": Restart = true; _exit = true; break;
			case "exit": _exit = true; break;
		}
		return _zero;
	}
	SW2Value TimeCall( string op, int count )
	{
		var a = _args[0];
		float delay = Math.Clamp( _args[1].N * 0.001f,0.001f,86400f );
		SW2Timer timer = null;
		foreach ( var item in Timers ) if ( item.Name == a.S ) timer = item;
		switch ( op )
		{
			case "interval": _interval = Math.Clamp( a.N*0.001f,0f,86400f ); _until = _interval; break;
			case "runontick": Ticking = a.N != 0; break;
			case "timeradjust": case "timer":
				if ( timer == null )
				{
					if ( Timers.Count >= 32 ) { Fail( "Timer limit" ); return _zero; }
					timer = new SW2Timer();
					timer.Name = a.S;
					Timers.Add( timer );
				}
				timer.Delay = delay;
				timer.Left = delay;
				timer.Repetitions = count == 2 ? 1 : Math.Clamp( (int)_args[2].N,0,100000 );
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
			case "timersetreps": timer.Repetitions = Math.Clamp( (int)_args[1].N,0,100000 ); timer.Remaining = timer.Repetitions; break;
			case "timergetreps": return SW2Math.N( timer.Repetitions );
			case "timergetdelay": return SW2Math.N( timer.Delay*1000f );
			case "timertimeleft": return SW2Math.N( timer.Left*1000f );
			case "timerrepsleft": return SW2Math.N( timer.Remaining );
		}
		return _zero;
	}
}
