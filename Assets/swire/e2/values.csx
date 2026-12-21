// E2 values never expose CLR members. The only way to use an entity or a
// device reference is a typed operation in the chip API.
public sealed class SW2Value
{
	public string Kind = "n";
	public float N;
	public Vector3 V;
	public string S = "";
	public GameObject Object;
	public SWDevice Link;
	public SW2Collection Items;
	public float[] Matrix;
	public int[] Integers;
	public int NoiseSeed;
	public bool Packed;
	public HashSet<int> Edited;
	public void MarkEdited( int i )
	{
		if ( Edited==null ) Edited=new HashSet<int>();
		Edited.Add(i);
		NoiseSeed=0;
	}
	public int IntegerAt( int i ) => Packed && (Edited==null || !Edited.Contains(i)) ? Integers[i] & 16777215 : Integers[i];
	public float[] Numbers;
	public int Length => Integers!=null ? Integers.Length : (Numbers!=null ? Numbers.Length : 0);

	public static SW2Value Buffer( string kind, int size )
	{
		var value = Zero(kind);
		if ( kind=="i" ) value.Integers = new int[size];
		else value.Numbers = new float[size];
		return value;
	}
	public SceneTraceResult Trace;

	public static SW2Value Number( float n )
	{
		var r = new SW2Value();
		r.N = SWMath.Clean( n );
		return r;
	}
	public static SW2Value Text( string text )
	{
		var r = Number( 0 );
		r.Kind = "s";
		r.S = SWText.Clip( text, 1024 );
		return r;
	}
	public static SW2Value Vector( Vector3 v, string kind = "v", float w = 0f )
	{
		var r = Number( kind=="4" || kind=="q" ? w : 0f );
		r.Kind = kind;
		r.V = new Vector3( SWMath.Clean( v.x ), SWMath.Clean( v.y ), kind=="2" || kind=="c" ? 0f : SWMath.Clean( v.z ) );
		return r;
	}
	public static SW2Value Entity( GameObject obj )
	{
		var r = Number( 0 );
		r.Kind = "e";
		r.Object = obj;
		return r;
	}
	public static SW2Value Zero( string kind )
	{
		var r = Number( 0 );
		r.Kind = kind;
		if ( kind == "r" || kind == "t" ) r.Items = new SW2Collection();
		if ( kind == "m" ) r.Matrix = new float[9];
		return r;
	}
	public string Display()
	{
		if ( Kind=="i" || Kind=="f" ) return SW2Api.TypeName(Kind)+" ("+Length+")";
		if ( Kind == "s" ) return S;
		if ( Kind == "e" ) return Object.IsValid() ? Object.Name : "null";
		if ( Kind == "w" ) return Link.IsValid() ? Link.SignalDisplayName : "unlinked";
		if ( Items != null ) return "[" + Items.Keys.Count + "]";
		if ( Kind == "v" || Kind == "a" || Kind == "2" || Kind == "q" || Kind == "4" || Kind == "c" )
		{
			string tail = Kind == "2" || Kind == "c" ? "" : ", " + SWMath.Format( V.z );
			if ( Kind == "q" || Kind == "4" ) tail += ", " + SWMath.Format( N );
			return "(" + SWMath.Format( V.x ) + ", " + SWMath.Format( V.y ) + tail + ")";
		}
		if ( Kind == "m" ) return "matrix";
		if ( Kind == "h" ) return Trace.Hit ? "hit" : "miss";
		return SWMath.Format( N );
	}
	// Flat collections have mutable key/value lists. Scalar values and
	// matrices are immutable after construction and can safely be shared.
	public SW2Value Snapshot()
	{
		if ( Items == null ) return this;
		var copy = Zero(Kind);
		copy.Items.Keys.AddRange(Items.Keys);
		copy.Items.Values.AddRange(Items.Values);
		return copy;
	}
	public bool EqualContents( SW2Value other )
	{
		if ( other == null || Kind != other.Kind ) return false;
		if ( Items == null ) return Same(other);
		if ( Items.Values.Count != other.Items.Values.Count ) return false;
		for ( int i=0; i<Items.Values.Count; i++ )
			if ( Items.Keys[i]!=other.Items.Keys[i] || !Items.Values[i].Same(other.Items.Values[i]) ) return false;
		return true;
	}
	public bool Same( SW2Value other )
	{
		if ( other != null && Kind == "h" && other.Kind == "h" )
			return Trace.Hit == other.Trace.Hit && Trace.GameObject == other.Trace.GameObject && Trace.EndPosition == other.Trace.EndPosition && Trace.Normal == other.Trace.Normal;
		if ( other != null && Kind == "m" && other.Kind == "m" )
		{
			for ( int j=0; j<9; j++ ) if ( Matrix[j]!=other.Matrix[j] ) return false;
			return true;
		}
		return other != null && Kind == other.Kind && N == other.N && V == other.V && S == other.S && Object == other.Object && Link == other.Link && Integers == other.Integers && Numbers == other.Numbers && Items == other.Items && Matrix == other.Matrix;
	}
}

// Flat collections bound retained memory even when programs keep references
// across ticks. Numeric indexes are zero based in the C# subset.
public sealed class SW2Collection
{
	public List<string> Keys = new List<string>();
	public List<SW2Value> Values = new List<SW2Value>();
	public bool Store( string key, SW2Value value, bool array )
	{
		if ( value.Items != null || key.Length > 64 ) return false;
		int i = array ? (int)valueIndex( key ) : Keys.IndexOf( key );
		if ( array && (i < 0 || i > Keys.Count) ) return false;
		if ( i >= 0 && i < Keys.Count ) { Values[i] = value; return true; }
		if ( Keys.Count >= 128 ) return false;
		Keys.Add( key );
		Values.Add( value );
		return true;
	}
	int valueIndex( string key )
	{
		int i;
		return int.TryParse( key, out i ) ? i : -1;
	}
	public void Remove( int i )
	{
		if ( i < 0 || i >= Keys.Count ) return;
		Keys.RemoveAt( i );
		Values.RemoveAt( i );
	}
}

public sealed class SW2Symbol
{
	public string Name;
	public string Kind;
	public string Mode;
	public int Slot;
	public int Capacity;
	public SW2Value Initial;
}
public sealed class SW2Function
{
	public string Name;
	public string Args = "";
	public string Kind;
	public int Body;
	public int Entry;
	public int End;
	public int Size;
	public string Locals = "";
	public List<string> Names = new List<string>();
}
public sealed class SW2Op
{
	// Maximum number of nearby instructions to price at the full host rate.
	public int FullPrice;
	public string Op;
	public string Kind;
	public int Index;
	public int Line;
	public int ElseJump = -1;
	public SW2Value Literal;
	public SW2Function Function;
	public SW2Signature Native;
}
public sealed class SW2Token
{
	public string Text;
	public int Line;
	public int Start;
}
