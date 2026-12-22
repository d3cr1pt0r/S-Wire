// Source-space coordinates are persistent. Linear addresses are a view of the current layout.
public sealed class SWDiskLayout
{
	public const int Stride = 512;
	const double Pi = 3.1415926;
	public readonly int Spacing, Tracks, First, Stacks, Sectors;
	public readonly float Radius, StartHeight;
	readonly int[] _prefix;
	public int Capacity => Sectors * Stacks * Stride;
	public string Summary => "Tracks " + Tracks + "  ·  First track " + First + "  ·  Stacks " + Stacks +
		"\nPer stack   " + Sectors + " sectors   " + Sectors * Stride + " bytes" +
		(Sectors == 0 ? "\nNo usable tracks. Reduce spacing or inner radius." : "");

	public SWDiskLayout( BBox bounds, int spacing, float radius )
	{
		Spacing = Math.Clamp( spacing, 1, 64 );
		Radius = Math.Max( 0f, SWMath.Clean( radius ) );
		StartHeight = -bounds.Mins.z;
		var size = bounds.Size;
		Tracks = (int)(Math.Min( size.x, size.y ) / (2 * Spacing));
		First = (int)Math.Min( int.MaxValue, (double)Radius / Spacing );
		Stacks = Math.Max( 1, (int)(size.z / Spacing) + 1 );
		_prefix = new int[Tracks + 1];
		for ( int i = First; i < Tracks; i++ )
		{
			_prefix[i] = Sectors;
			Sectors += Count( i );
		}
		_prefix[Tracks] = Sectors;
	}

	public static int Count( int track ) => (int)(2 * Pi * track) + 1;
	public int Sector( int stack, int track, int local )
	{
		if ( stack < 0 || stack >= Stacks || track < First || track >= Tracks || local < 0 || local >= Count(track) ) return -1;
		return stack * Sectors + _prefix[track] + local;
	}

	public int AddressAt( Vector3 point ) => AddressAt( point, out _, out _, out _ );
	public int AddressAt( Vector3 point, out float angle, out float radius, out float height )
	{
		double r = Math.Sqrt( point.x * point.x + point.y * point.y );
		double a = (Pi + Math.Atan2( point.x, point.y )) % (2 * Pi);
		angle = (float)a;
		radius = (float)r;
		height = point.z - StartHeight;
		int track = (int)(r / Spacing);
		int stack = Stacks == 1 ? 0 : (int)Math.Floor( height / Spacing );
		int sector = Sector( stack, track, (int)Math.Floor( a * track ) );
		return sector < 0 ? -1 : sector * Stride;
	}

	// 11 bits per local sector and 9 per track cover the largest accepted prop at spacing 1.
	public static int Key( int stack, int track, int local ) => (stack * 512 + track) * 2048 + local;
	public static int StackOf( int key ) => key >> 20;
	public static int TrackOf( int key ) => (key >> 11) & 511;
	public static int LocalOf( int key ) => key & 2047;
	public bool Contains( int key ) => key >= 0 && Sector( StackOf(key), TrackOf(key), LocalOf(key) ) >= 0;
	public int Block( int address )
	{
		if ( address < 0 || address >= Capacity ) return -1;
		int sector = address / Stride;
		int within = sector % Sectors;
		int low = First, high = Tracks;
		while ( low + 1 < high )
		{
			int mid = (low + high) / 2;
			if ( _prefix[mid] <= within ) low = mid;
			else high = mid;
		}
		return Key( sector / Sectors, low, within - _prefix[low] );
	}
}

// A host-only component lets Sandbox serialize a disk for duplication without
// sending its contents to every viewer on spawn or an unrelated settings edit.
public sealed class SWDiskContents : Component
{
	Dictionary<int, Dictionary<int,float>> _blocks = new Dictionary<int, Dictionary<int,float>>();
	public int Used { get; private set; }
	public int BlockCount => _blocks.Count;
	public bool Invalid { get; private set; }
	public const int CopyLimit = 4096;

	public float Read( int key, int slot )
	{
		return _blocks.TryGetValue( key, out var block ) && block.TryGetValue( slot, out var number ) ? number : 0f;
	}
	public bool Store( int key, int slot, float value )
	{
		if ( !Networking.IsHost || Invalid || key < 0 || slot < 0 || slot >= SWDiskLayout.Stride || !float.IsFinite(value) ) return false;
		if ( value == 0 )
		{
			if ( _blocks.TryGetValue( key, out var old ) && old.Remove( slot ) )
			{
				Used--;
				if ( old.Count == 0 ) _blocks.Remove( key );
			}
			return true;
		}
		if ( !_blocks.TryGetValue( key, out var block ) ) _blocks[key] = block = new Dictionary<int,float>();
		if ( !block.ContainsKey( slot ) ) Used++;
		block[slot] = value;
		return true;
	}
	// Reuse the two independently owned dictionaries during continuous transfers.
	public Dictionary<int,float> CopyBlock( int key, Dictionary<int,float> buffer = null )
	{
		if ( buffer == null ) buffer = new Dictionary<int,float>();
		buffer.Clear();
		if ( _blocks.TryGetValue( key, out var block ) )
			foreach ( var pair in block ) buffer[pair.Key] = pair.Value;
		return buffer;
	}
	public bool Replace( int key, Dictionary<int,float> source )
	{
		if ( !Networking.IsHost || Invalid || key < 0 || source == null || source.Count > SWDiskLayout.Stride ) return false;
		foreach ( var pair in source )
			if ( pair.Key < 0 || pair.Key >= SWDiskLayout.Stride || !float.IsFinite(pair.Value) ) return false;
		if ( _blocks.TryGetValue( key, out var block ) )
		{
			Used -= block.Count;
			block.Clear();
		}
		foreach ( var pair in source )
		{
			if ( pair.Value == 0 ) continue;
			if ( block == null ) _blocks[key] = block = new Dictionary<int,float>();
			block[pair.Key] = pair.Value;
			Used++;
		}
		if ( block != null && block.Count == 0 ) _blocks.Remove( key );
		return true;
	}

	// Validate against the densest possible layout. Previously written tracks
	// can be hidden by the current exclusion radius or spacing.
	public bool Fits( SWDiskLayout largest )
	{
		if ( Invalid || Used > CopyLimit ) return false;
		foreach ( var key in _blocks.Keys ) if ( !largest.Contains( key ) ) return false;
		return true;
	}
	// Each nonzero slot is one 12-byte record. Never silently paste a prefix.
	[Property, Hide] public string Saved
	{
		get
		{
			if ( Invalid || Used > CopyLimit ) return "!";
			var bytes = new byte[Used*12];
			int i = 0;
			foreach ( var block in _blocks )
			foreach ( var slot in block.Value )
			{
				System.Buffer.BlockCopy( System.BitConverter.GetBytes(block.Key), 0, bytes, i, 4 );
				System.Buffer.BlockCopy( System.BitConverter.GetBytes(slot.Key), 0, bytes, i+4, 4 );
				System.Buffer.BlockCopy( System.BitConverter.GetBytes(slot.Value), 0, bytes, i+8, 4 );
				i += 12;
			}
			return System.Convert.ToBase64String( bytes );
		}
		set
		{
			if ( !Networking.IsHost ) return;
			Invalid = true;
			if ( value == null || value.Length > CopyLimit*16 || value.Length % 16 != 0 ) return;
			byte[] bytes;
			try { bytes = System.Convert.FromBase64String( value ); }
			catch ( Exception ) { return; }
			if ( bytes.Length != value.Length / 16 * 12 ) return;
			var blocks = new Dictionary<int, Dictionary<int,float>>();
			for ( int i = 0; i < bytes.Length; i += 12 )
			{
				int key = System.BitConverter.ToInt32( bytes, i );
				int slot = System.BitConverter.ToInt32( bytes, i+4 );
				float number = System.BitConverter.ToSingle( bytes, i+8 );
				if ( key < 0 || slot < 0 || slot >= SWDiskLayout.Stride || number == 0 || !float.IsFinite(number) ) return;
				if ( !blocks.TryGetValue( key, out var block ) ) blocks[key] = block = new Dictionary<int,float>();
				if ( block.ContainsKey( slot ) ) return;
				block[slot] = number;
			}
			_blocks = blocks;
			Used = bytes.Length / 12;
			Invalid = false;
		}
	}
}
