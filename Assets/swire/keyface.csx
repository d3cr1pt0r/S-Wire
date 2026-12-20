// Local +X is the top edge of the panel and local -Y points to the right.
public class SWKeySurface : SWInteractive
{
	[Sync( SyncFlags.FromHost )] public string Readout { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public int Lit { get; set; }
	[Sync( SyncFlags.FromHost )] public int Flash { get; set; }

	float _until;
	protected virtual string Labels => "";
	public virtual string KeyAt( float x, float y ) => "";

	protected string PressKey( float x, float y )
	{
		string key = KeyAt( x, y );
		if ( key != "" )
		{
			Flash = 1 << Labels.IndexOf( key );
			_until = Time.Now + 0.14f;
		}
		return key;
	}
	protected override void Step( float dt )
	{
		base.Step( dt );
		if ( !Held && Time.Now >= _until ) Flash = 0;
	}
}
