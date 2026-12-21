public enum SWTimeMode { Timer, Accumulator, Smoother, Derivative, Delta, Delta360, Monostable }

[Icon( "timer" ), Title( "Wire Timer" )]
public sealed class SWTimer : SWNumber
{
	SWTimeMode _mode;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWTimeMode Mode
	{
		get => _mode;
		set
		{
			if ( _mode == value ) return;
			_mode = value;
			_state = 0f;
			_previous = 0f;
			_trigger = false;
			DisconnectRemovedInputs();
		}
	}
	protected override int Layout => (int)Mode;
	public float A { get; set; }
	public float Run { get; set; }
	public float Hold { get; set; }
	public float Rate { get; set; }
	[Property, ClientEditable, Title( "Smoother Default Rate" )] public float DefaultRate { get; set; } = 1f;
	float _state;
	float _previous;
	bool _reset;
	bool _trigger;
	float _time;
	[Property, ClientEditable, Title( "Monostable Duration (seconds)" )] public float Duration { get; set; } = 1f;

	public void Reset( float value ) => _reset = value > 0f;

	void DisconnectRemovedInputs()
	{
		if ( !Networking.IsHost || !GameObject.IsValid() ) return;
		bool changed = false;
		// Unlink destroys components. Keep the original cable and signal on every shared input.
		foreach ( var cable in GameObject.GetComponents<SWCable>().ToList() )
		{
			if ( cable.Target != this || !cable.Enabled ) continue;
			if ( SWPorts.Find( this, cable.InputName, false ) == null )
				changed |= SWCable.Unlink( this, cable.InputName );
		}
		if ( changed && GameObject.Network.Active ) GameObject.Network.Refresh();
	}

	public override string DeviceName => Mode.ToString();
	public override float Evaluate( float dt )
	{
		if ( _reset && (Mode == SWTimeMode.Timer || Mode == SWTimeMode.Accumulator || Mode == SWTimeMode.Monostable) )
		{
			_state = 0f;
			_trigger = false;
			return 0f;
		}
		float delta = A - _previous;
		_previous = A;
		switch ( Mode )
		{
			case SWTimeMode.Monostable:
				if ( Run > 0f || _state > 0f || _trigger )
				{
					_state += dt;
					if ( _state > (Wired( "Time" ) ? _time : Duration) ) _state = 0f;
				}
				_trigger = false;
				return _state > 0f ? 1f : 0f;
			case SWTimeMode.Timer: if ( Run > 0f ) _state += dt; break;
			case SWTimeMode.Accumulator: if ( Hold <= 0f ) _state += A * dt; break;
			case SWTimeMode.Smoother:
				float step = MathF.Abs( Rate == 0f && !Wired( "Rate" ) ? DefaultRate : Rate ) * dt;
				_state += SWMath.Limit( A - _state, -step, step );
				break;
			case SWTimeMode.Derivative: _state = SWMath.Divide( delta, dt ); break;
			case SWTimeMode.Delta: _state = delta; break;
			case SWTimeMode.Delta360: _state = SWMath.Wrap( delta, 360f ); if ( _state == 180f ) _state = -180f; break;
		}
		_state = SWMath.Clean( _state );
		return _state;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		// Removed inputs still need the neutral level sent by Unlink.
		bool run = Mode == SWTimeMode.Timer || Mode == SWTimeMode.Monostable;
		if ( (p.Releasing || !run) && p.Number( "A" ) ) A = p.Value;
		if ( (p.Releasing || run) && p.Number( "Run" ) )
		{
			if ( Mode == SWTimeMode.Monostable && !_reset && _state <= 0f && Run <= 0f && p.Value > 0f ) _trigger = true;
			Run = p.Value;
		}
		if ( (p.Releasing || Mode == SWTimeMode.Monostable) && p.Number( "Time" ) ) _time = p.Value;
		if ( (p.Releasing || Mode == SWTimeMode.Accumulator) && p.Number( "Hold" ) ) Hold = p.Value;
		if ( (p.Releasing || Mode == SWTimeMode.Smoother) && p.Number( "Rate" ) ) Rate = p.Value;
		if ( (p.Releasing || run || Mode == SWTimeMode.Accumulator) && p.Number( "Reset" ) ) Reset( p.Value );
	}
}

public enum SWWave { Square, Pulse, Saw, Triangle, Sine }

[Icon( "waves" ), Title( "Wire Clock" )]
public sealed class SWClock : SWNumber
{
	public static bool ValidSettings( string settings )
	{
		try
		{
			var values = Json.ParseToJsonObject( settings );
			foreach ( var pair in values )
			{
				if ( pair.Value == null ) return false;
				switch ( pair.Key )
				{
					case "Wave":
						string name = pair.Value.GetValue<string>();
						if ( name != "Square" && name != "Pulse" && name != "Saw" && name != "Triangle" && name != "Sine" ) return false;
						break;
					case "FreeRunning": pair.Value.GetValue<bool>(); break;
					case "Caption": pair.Value.GetValue<string>(); break;
					case "Housing": pair.Value.GetValue<int>(); break;
					case "Seconds": case "Duty": case "Min": case "Max":
						if ( !float.IsFinite( pair.Value.GetValue<float>() ) ) return false;
						break;
				}
			}
			return true;
		}
		catch ( Exception ) { return false; }
	}

	SWWave _wave;
	[Sync( SyncFlags.FromHost )] public NetDictionary<string, int> RetiredInputs { get; set; } = new NetDictionary<string, int>();
	public override int InputRevision( string name ) => RetiredInputs.ContainsKey( name ) ? RetiredInputs[name] : 0;

	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public SWWave Wave
	{
		get => _wave;
		set
		{
			if ( _wave == value || (int)value < 0 || (int)value > (int)SWWave.Sine ) return;
			var previous = Networking.IsHost && GameObject.IsValid() && Active ? Pins() : null;
			_wave = value;
			_phase = _elapsed = 0f;
			if ( previous != null ) SWCable.ReconcileInputs( this, previous, RetiredInputs );
			// A direct E2 write has no cable to release.
			if ( !Continuous ) Period = 0f;
			if ( Wave != SWWave.Pulse ) _tick = null;
			else _low = _high = null;
			if ( Wave != SWWave.Saw ) _rise = _fall = null;
			if ( !Staged ) _pulse = _gap = null;
		}
	}
	protected override int Layout => (int)Wave;
	bool Continuous => Wave == SWWave.Triangle || Wave == SWWave.Sine;
	bool Staged => Wave == SWWave.Square || Wave == SWWave.Saw;

	[Property, ClientEditable] public bool FreeRunning { get; set; } = true;
	[Property, ClientEditable, Title( "Seconds per cycle" )] public float Seconds { get; set; } = 1f;
	[Property, ClientEditable, Range( 0, 1 ), Title( "Square duty" ), Description( "Fraction of the Square cycle spent high without timing wires." )] public float Duty { get; set; } = 0.5f;
	[Property, ClientEditable] public float Min { get; set; }
	[Property, ClientEditable] public float Max { get; set; } = 1f;
	public float Run { get; set; }
	public float Period { get; set; }
	bool _runDriven;
	// Sum in double, then compare at the precision of the supplied intervals.
	// Fifty 20 ms steps otherwise leave a one-second cycle one step short.
	double _phase;
	double _elapsed;
	// Unset and driven zero have different meanings, including for Wirelink.
	float? _low;
	float? _high;
	float? _pulse;
	float? _gap;
	float? _rise;
	float? _fall;
	float? _tick;
	bool _reset;
	public void Reset( float value )
	{
		_reset = value > 0f;
		if ( _reset ) _phase = _elapsed = 0f;
	}
	public override string DeviceName => Wave.ToString();
	public override float Evaluate( float dt )
	{
		float low = _low ?? Min;
		float high = _high ?? Max;
		if ( _reset || ((!FreeRunning || _runDriven) && Run <= 0f) ) return low;
		if ( Wave == SWWave.Pulse && _tick.HasValue )
		{
			float tick = _tick.Value;
			if ( tick <= 0f ) return high;
			_elapsed += dt;
			if ( (float)_elapsed < tick ) return low;
			_elapsed = Math.Max( 0.0, _elapsed - tick );
			return high;
		}
		if ( Staged && (_pulse.HasValue || _gap.HasValue || _rise.HasValue || _fall.HasValue) )
		{
			float rise = _rise ?? 0f;
			float fall = _fall ?? 0f;
			float hold = _pulse ?? 0f;
			float length = rise + hold + fall + (_gap ?? 0f);
			if ( length <= 0f ) return low;
			_elapsed += dt;
			if ( Wave == SWWave.Square )
			{
				if ( (float)_elapsed <= hold ) return high;
				if ( (float)_elapsed >= length ) _elapsed = 0f;
				return low;
			}
			if ( (float)_elapsed >= length ) _elapsed = _elapsed < length ? 0.0 : _elapsed % length;
			float t = (float)_elapsed;
			if ( t < rise ) return low + (high - low) * t / rise;
			t -= rise;
			if ( t < hold ) return high;
			t -= hold;
			return t < fall ? high + (low - high) * t / fall : low;
		}
		float seconds = SWMath.Limit( Continuous && Period > 0f ? Period : Seconds, dt * 2f, 86400f );
		_phase += (double)dt / seconds;
		bool pulse = (float)_phase >= 1f;
		if ( pulse ) _phase = Math.Max( 0.0, _phase - 1.0 );
		float phase = (float)_phase;
		float n = 0f;
		switch ( Wave )
		{
			case SWWave.Square: n = phase < Duty ? 1f : 0f; break;
			case SWWave.Pulse: n = pulse ? 1f : 0f; break;
			case SWWave.Saw: n = phase; break;
			case SWWave.Triangle: n = 1f - MathF.Abs( phase * 2f - 1f ); break;
			case SWWave.Sine: n = 0.5f + 0.5f * MathF.Sin( 2f * MathF.PI * phase ); break;
		}
		return low + (high - low) * n;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Run" ) ) { Run = p.Value; _runDriven = !p.Releasing; }
		if ( p.Number( "Reset" ) ) Reset( p.Value );
		if ( (p.Releasing || Wave == SWWave.Pulse) && p.Number( "TickTime" ) ) _tick = p.Releasing ? null : p.Value;
		if ( (p.Releasing || Continuous) && p.Number( "Period" ) ) Period = p.Value;
		if ( p.Releasing || Staged )
		{
			if ( (p.Releasing || Wave == SWWave.Saw) && p.Number( "SlopeRaiseTime" ) ) _rise = p.Releasing ? null : MathF.Max( 0f, p.Value );
			if ( p.Number( "PulseTime" ) ) _pulse = p.Releasing ? null : MathF.Max( 0f, p.Value );
			if ( (p.Releasing || Wave == SWWave.Saw) && p.Number( "SlopeDescendTime" ) ) _fall = p.Releasing ? null : MathF.Max( 0f, p.Value );
			if ( p.Number( "GapTime" ) ) _gap = p.Releasing ? null : MathF.Max( 0f, p.Value );
		}
		if ( p.Releasing || Wave != SWWave.Pulse )
		{
			if ( p.Number( "Min" ) ) _low = p.Releasing ? null : p.Value;
			if ( p.Number( "Max" ) ) _high = p.Releasing ? null : p.Value;
		}
	}
}

[Icon( "hourglass_top" ), Title( "Wire Delay" )]
public sealed class SWDelay : SWNumber
{
	[Property, ClientEditable] public float DelaySeconds { get; set; } = 1f;
	[Property, ClientEditable] public float HoldSeconds { get; set; } = 0.5f;
	public float Delay { get; set; }
	public float Hold { get; set; }
	public SWOutput TimeElapsed { get; set; } = new SWOutput();
	public SWOutput Remaining { get; set; } = new SWOutput();
	bool _running;
	bool _holding;
	bool _reset;
	float _elapsed;
	bool _high;
	float Wait => MathF.Max( 0f, Wired( "Delay" ) || Delay > 0f ? Delay : DelaySeconds );
	float Duration => MathF.Max( 0f, Wired( "Hold" ) || Hold > 0f ? Hold : HoldSeconds );

	public void Clk()
	{
		if ( _running || _reset ) return;
		_running = true;
		_holding = false;
		_elapsed = 0f;
	}

	public void Reset( float value )
	{
		_reset = value > 0f;
		if ( _reset ) { _running = _holding = false; _elapsed = 0f; }
	}

	public override string DeviceName => "Delay";
	public override float Evaluate( float dt )
	{
		if ( !_running )
		{
			if ( _high ) Clk();
			return 0f;
		}
		if ( !_holding )
		{
			if ( _elapsed < Wait ) { _elapsed += dt; return 0f; }
			_holding = true;
			_elapsed = 0f;
			// A zero-duration hold still publishes one high tick.
			if ( Duration <= 0f ) _running = false;
		}
		else if ( _elapsed >= Duration )
		{
			_running = _holding = false;
			_elapsed = 0f;
			return 0f;
		}
		_elapsed += dt;
		return 1f;
	}

	protected override void Step( float dt )
	{
		base.Step( dt );
		Send( TimeElapsed, _running ? _elapsed : 0f );
		Send( Remaining, _running && !_holding ? MathF.Max( 0f, Wait - _elapsed ) : 0f );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_running = _holding = _high = false;
		_elapsed = 0f;
		Send( TimeElapsed, 0f );
		Send( Remaining, 0f );
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Delay" ) ) Delay = p.Value;
		if ( p.Number( "Hold" ) ) Hold = p.Value;
		p.Output( "TimeElapsed", TimeElapsed );
		p.Output( "Remaining", Remaining );
		if ( p.Number( "Clk" ) )
		{
			if ( p.Value > 0f && !_high ) Clk();
			_high = p.Value > 0f;
		}
		if ( p.Number( "Reset" ) ) Reset( p.Value );
	}
}
