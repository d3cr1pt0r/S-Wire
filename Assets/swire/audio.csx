[Icon( "volume_up" ), Title( "Wire Sound Emitter" )]
public sealed class SWSound : SWMemoryEndpoint
{
	[Property, ClientEditable, Range( 0, 1 )] public float Gain { get; set; } = 0.5f;
	[Property, ClientEditable] public bool RelativeInputs { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool Repeat { get; set; }
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "sound", Popup = true ), Title( "Sound" ), Description( "Select a sound to preview it. Clear to silence the emitter." )] public string SelectedSound { get; set; } = "swire/tones/square.sound";
	[Property, ClientEditable, Range(0.25f,4f)] public float Pitch { get; set; } = 1f;
	[Sync( SyncFlags.FromHost )] public string EventPath { get; set; } = "";
	SWTextSource _sampleName;
	static readonly string[] Tones = "square saw triangle sine".Split(' ');
	int _tone = -1;
	[Sync( SyncFlags.FromHost )] public float SoundLevel { get; set; } = 80f;
	SWOutput _duration = new SWOutput(), _property = new SWOutput();
	string _metadata;
	SoundEvent _event;
	List<float> _properties = new List<float>();
	public override List<float> NumericArray => _properties;
	void SelectTone( float value )
	{
		int index = (int)value - 1;
		_tone = index >= 0 && index < Tones.Length ? index : 0;
	}
	public override float Read( float address )
	{
		if ( address < 0f ) return 0f;
		switch ( (int)address )
		{
			case 0: return Playing ? 1f : 0f;
			case 1: return Volume * 0.01f;
			case 2: return PitchRelative * 0.01f;
			case 3: return _duration.Value;
			case 6: return SoundLevel;
		}
		return 0f;
	}
	public override bool WriteCell( float address, float value )
	{
		if ( !(address >= 0f && address < 7f) || !float.IsFinite(value) ) return false;
		switch ( (int)address )
		{
			case 0: A(value); break;
			case 1: Volume = value * 100f; break;
			case 2: PitchRelative = value * 100f; break;
			case 3: SelectTone(value); break;
			case 4: if ( value != 0f ) Play(); break;
			case 5: if ( value != 0f ) Stop(); break;
			case 6: SoundLevel = SWMath.Limit(value,0f,140f); break;
		}
		return true;
	}
	string _lastPath;
	public float Volume { get; set; } = 100f;
	public float PitchRelative { get; set; } = 100f;
	[Sync( SyncFlags.FromHost )] public int Sequence { get; private set; }
	[Sync( SyncFlags.FromHost )] public bool Playing { get; private set; }
	[Sync( SyncFlags.FromHost )] public float Level { get; private set; }
	[Sync( SyncFlags.FromHost )] public float Speed { get; private set; }
	public override string DeviceName => "Sound";
	int _seen;
	float _cooldown;
	bool _active;
	SoundHandle _sound;

	public void Play() { Playing = true; Sequence++; }
	public void Stop() { Playing = false; }
	public void Toggle() { if ( Playing ) Stop(); else Play(); }
	public void A( float value )
	{
		bool active = value > 0f;
		if ( active && !_active ) Play();
		if ( !active && _active ) Stop();
		_active = active;
	}

	protected override void Step( float dt )
	{
		string path = _sampleName.IsValid() ? _sampleName.Text : _tone < 0 ? SelectedSound : "swire/tones/" + Tones[_tone] + ".sound";
		EventPath = SWMedia.SoundPath( path );
		int max = SWLimits.Get("sound_level");
		if ( SoundLevel > max ) SoundLevel = max;
		Level = max == 0 ? 0f : SWMath.Limit( SWMath.Clean( Gain * Volume * 0.01f ), 0f, 1f );
		Speed = SWMath.Limit( SWMath.Clean( Pitch * PitchRelative * 0.01f ), 0.25f, 4f );
		if ( _metadata != EventPath )
		{
			_metadata = EventPath;
			_event = EventPath.Length == 0 ? null : GameResource.Load<SoundEvent>( EventPath );
		}
		float seconds = 0f;
		_properties.Clear();
		if ( _event != null )
		{
			if ( EventPath.StartsWith("swire/tones/") ) seconds = 1f;
			else if ( _event.Sounds != null && _event.Sounds.Count > 0 )
			{
				var file = _event.Sounds[0];
				if ( file != null && file.IsLoaded ) seconds = file.Duration;
			}
			_properties.Add( Level );
			_properties.Add( Speed );
			_properties.Add( SoundLevel );
			_properties.Add( seconds );
		}
		Send( _duration, seconds );
		Send( _property, _event != null ? 1f : 0f );
	}

	protected override void OnUpdate()
	{
		_cooldown -= Time.Delta;
		if ( !Playing || string.IsNullOrEmpty(EventPath) )
		{
			Quiet();
			return;
		}
		if ( _cooldown <= 0f && (_seen != Sequence || _lastPath != EventPath || (Repeat && !_sound.IsValid())) )
		{
			Quiet();
			_lastPath = EventPath;
			_sound = Sound.Play(EventPath,WorldPosition);
			_seen = Sequence;
			_cooldown = 0.1f;
		}
		if ( !_sound.IsValid() ) return;
		_sound.Position = WorldPosition;
		_sound.Volume = Level;
		_sound.Pitch = Speed;
		_sound.Distance = SWMath.Limit( 1500f * MathF.Pow( 2f, (SoundLevel - 80f) / 10f ), 1f, 32768f );
	}

	void Quiet()
	{
		if ( _sound.IsValid() ) _sound.Stop();
		_sound = null;
	}

	protected override void ReleaseOutputs()
	{
		Send( _duration, 0f );
		Send( _property, 0f );
		_properties.Clear();
	}
	protected override void OnDisabled()
	{
		Quiet();
		if ( Networking.IsHost ) Stop();
		_active = false;
		base.OnDisabled();
	}

	protected override void DefinePorts( SWPorts p )
	{
		p.Reference( "Memory" );
		p.Reference( "Properties", SWLink.Array, 1 );
		p.Output( "Duration", _duration );
		p.Output( "Property Sound", _property );
		if ( p.Number( "Sample" ) )
		{
			if ( Wired("Sample") ) SelectTone( p.Value );
			else _tone = -1;
		}
		if ( p.Number( "Level" ) ) SoundLevel = Wired("Level") ? SWMath.Limit(p.Value,0f,140f) : 80f;
		if ( p.Link("SampleName",SWLink.Text) ) _sampleName = p.Source as SWTextSource;
		if ( p.Number( "Repeat" ) ) Repeat = p.Value > 0f;
		if ( p.Number( "Volume" ) ) Volume = Wired("Volume") ? p.Value * (RelativeInputs ? 100f : 1f) : 100f;
		if ( p.Number( "PitchRelative" ) ) PitchRelative = Wired("PitchRelative") ? p.Value * (RelativeInputs ? 100f : 1f) : 100f;
		if ( p.Pulse( "Play" ) ) Play();
		if ( p.Pulse( "Stop" ) ) Stop();
		if ( p.Pulse( "Toggle" ) ) Toggle();
		if ( p.Number( "A" ) ) A( p.Value );
	}
}

public static class SWMedia
{
	public static string SoundPath( string path )
	{
		path = (path ?? "").Trim();
		return path.Length < 200 && !path.Contains("..") && path.EndsWith(".sound", StringComparison.OrdinalIgnoreCase) ? path : "";
	}
}
