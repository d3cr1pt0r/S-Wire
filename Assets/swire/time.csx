public enum SWTimeMode { Timer, Accumulator, Smoother, Derivative, Delta, Delta360 }

[Icon( "timer" ), Title( "Wire Timer" )]
public sealed class SWTimer : SWNumber
{
	[Property, ClientEditable] public SWTimeMode Mode { get; set; }
	public float A { get; set; }
	public float Run { get; set; }
	public float Hold { get; set; }
	public float Rate { get; set; }
	[Property, ClientEditable] public float DefaultRate { get; set; } = 1f;
	float _state;
	float _previous;
	bool _reset;

	public void Reset( float value )
	{
		_reset = value > 0f;
		if ( _reset ) { _state = 0f; _previous = A; }
	}

	public override string DeviceName => Mode.ToString();
	public override float Evaluate( float dt )
	{
		if ( _reset ) return 0f;
		if ( Hold > 0f ) return _state;
		float delta = A - _previous;
		_previous = A;
		switch ( Mode )
		{
			case SWTimeMode.Timer: if ( Run > 0f ) _state += dt; break;
			case SWTimeMode.Accumulator: _state += A * dt; break;
			case SWTimeMode.Smoother:
				float step = MathF.Abs( Rate == 0f ? DefaultRate : Rate ) * dt;
				_state += SWMath.Limit( A - _state, -step, step );
				break;
			case SWTimeMode.Derivative: _state = SWMath.Divide( delta, dt ); break;
			case SWTimeMode.Delta: _state = delta; break;
			case SWTimeMode.Delta360: _state = SWMath.Wrap( delta, 360f ); break;
		}
		_state = SWMath.Clean( _state );
		return _state;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
		if ( p.Number( "Run" ) ) Run = p.Value;
		if ( p.Number( "Hold" ) ) Hold = p.Value;
		if ( p.Number( "Rate" ) ) Rate = p.Value;
		if ( p.Number( "Reset" ) ) Reset( p.Value );
	}
}

public enum SWWave { Square, Pulse, Saw, Triangle, Sine }

[Icon( "waves" ), Title( "Wire Clock" )]
public sealed class SWClock : SWNumber
{
	[Property, ClientEditable] public SWWave Wave { get; set; }
	[Property, ClientEditable] public bool FreeRunning { get; set; } = true;
	[Property, ClientEditable] public float Seconds { get; set; } = 1f;
	[Property, ClientEditable, Range( 0, 1 )] public float Duty { get; set; } = 0.5f;
	[Property, ClientEditable] public float Min { get; set; }
	[Property, ClientEditable] public float Max { get; set; } = 1f;
	public float Run { get; set; }
	public float Period { get; set; }
	float _phase;
	bool _reset;
	public void Reset( float value )
	{
		_reset = value > 0f;
		if ( _reset ) _phase = 0f;
	}
	public override string DeviceName => Wave.ToString();
	public override float Evaluate( float dt )
	{
		if ( _reset || (!FreeRunning && Run <= 0f) ) return Min;
		float seconds = SWMath.Limit( Period > 0f ? Period : Seconds, dt * 2f, 86400f );
		_phase += dt / seconds;
		bool pulse = _phase >= 1f;
		if ( pulse ) _phase -= 1f;
		float n = 0f;
		switch ( Wave )
		{
			case SWWave.Square: n = _phase < Duty ? 1f : 0f; break;
			case SWWave.Pulse: n = pulse ? 1f : 0f; break;
			case SWWave.Saw: n = _phase; break;
			case SWWave.Triangle: n = 1f - MathF.Abs( _phase * 2f - 1f ); break;
			case SWWave.Sine: n = 0.5f + 0.5f * MathF.Sin( 2f * MathF.PI * _phase ); break;
		}
		return Min + (Max - Min) * n;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Run" ) ) Run = p.Value;
		if ( p.Number( "Period" ) ) Period = p.Value;
		if ( p.Number( "Reset" ) ) Reset( p.Value );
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
	bool _reset;
	float _elapsed;
	float _wait;
	float _duration;

	public void Clk()
	{
		if ( _running || _reset ) return;
		_wait = MathF.Max( 0f, Delay > 0f ? Delay : DelaySeconds );
		_duration = MathF.Max( 0f, Hold > 0f ? Hold : HoldSeconds );
		_running = true;
		_elapsed = 0f;
	}

	public void Reset( float value )
	{
		_reset = value > 0f;
		if ( _reset ) _running = false;
	}

	public override string DeviceName => "Delay";
	public override float Evaluate( float dt )
	{
		if ( !_running ) return 0f;
		bool on = _elapsed >= _wait;
		_elapsed += dt;
		if ( on && _elapsed >= _wait + _duration ) _running = false;
		return on ? 1f : 0f;
	}

	protected override void Step( float dt )
	{
		base.Step( dt );
		Send( TimeElapsed, _running ? _elapsed : 0f );
		Send( Remaining, _running ? MathF.Max( 0f, _wait - _elapsed ) : 0f );
	}

	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		_running = false;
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
		if ( p.Pulse( "Clk" ) ) Clk();
		if ( p.Number( "Reset" ) ) Reset( p.Value );
	}
}
