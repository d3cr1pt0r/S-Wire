[Icon( "volume_up" ), Title( "Wire Sound Emitter" )]
public sealed class SWSound : SWDevice
{
	// Migrate the old sample and optional path into a single picker. Never
	// restore an old fallback after the player clears the selected sound.
	[Property, Hide] public SoundEvent Sample
	{
		get => null;
		set { if ( value != null && string.IsNullOrEmpty(_legacyPath) ) SelectedSound = value.ResourcePath; }
	}
	string _legacyPath;
	[Property, Hide] public string SoundPath
	{
		get => null;
		set { if ( !string.IsNullOrWhiteSpace(value) ) SelectedSound = _legacyPath = value; }
	}
	[Property, ClientEditable, Range( 0, 1 )] public float Gain { get; set; } = 0.5f;
	[Property, ClientEditable] public bool RelativeInputs { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool Repeat { get; set; }
	[Property, ClientEditable, Sandbox.UI.ResourceSelect( Extension = "sound", Popup = true ), Title( "Sound" ), Description( "Select a sound to preview it. Clear to silence the emitter." )] public string SelectedSound { get; set; } = "sounds/flashlight/flashlight-on.sound";
	[Property, ClientEditable, Range(0.25f,4f)] public float Pitch { get; set; } = 1f;
	[Sync( SyncFlags.FromHost )] public string EventPath { get; set; } = "";
	SWTextSource _sampleName;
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
		EventPath = SWMedia.SoundPath( _sampleName.IsValid() ? _sampleName.Text : SelectedSound );
		Level = SWMath.Limit( SWMath.Clean( Gain * Volume * (RelativeInputs && Wired( "Volume" ) ? 1f : 0.01f) ), 0f, 1f );
		Speed = SWMath.Limit( SWMath.Clean( Pitch * PitchRelative * (RelativeInputs && Wired( "PitchRelative" ) ? 1f : 0.01f) ), 0.25f, 4f );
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
	}

	void Quiet()
	{
		if ( _sound.IsValid() ) _sound.Stop();
		_sound = null;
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
		base.DefinePorts( p );
		if ( p.Link("SampleName",SWLink.Text) ) _sampleName = p.Source as SWTextSource;
		if ( p.Number( "Repeat" ) ) Repeat = p.Value > 0f;
		if ( p.Number( "Volume" ) ) Volume = p.Value;
		if ( p.Number( "PitchRelative" ) ) PitchRelative = p.Value;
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
