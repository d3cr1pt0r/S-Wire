// Canonical coordinates are in the EGP drawing space. Vertices are offsets
// from the object's pivot. All angles use EGP's counterclockwise convention.
public sealed class SWFigure
{
	public static readonly string[] Types = "None Box BoxOutline Circle CircleOutline RoundedBox RoundedBoxOutline Line Poly PolyOutline LineStrip Wedge WedgeOutline Text TextLayout 3DTracker".Split(' ');
	public const int MaxVertices = 64;
	public int Id;
	public int Kind;
	public string Type => Types[Kind];
	public Vector2 Pos;
	public Vector2 Size;
	public Vector3 Color = new Vector3(255,255,255);
	public int Alpha = 255;
	public float Angle;
	public int Stroke = 2;
	public int Radius = 8;
	public int Fidelity = 32;
	public int Parent;
	public int Anchor;
	public bool Hidden;
	public string Text = "";
	public int Font;
	public int H = 1;
	public int V = 1;
	public int Filter;
	public int Material;
	public GameObject Source;
	public GameObject Target;
	public Vector3 Point;
	public int Direction;
	public List<Vector2> Vertices = new List<Vector2>();
	public bool IsText => Kind==13 || Kind==14;
	public bool Polygon => Kind>=8 && Kind<=10;
	public bool Ellipse => Kind==3 || Kind==4 || Kind==11 || Kind==12;

	public SWFigure Copy()
	{
		var f = new SWFigure();
		f.Id=Id; f.Kind=Kind; f.Pos=Pos; f.Size=Size; f.Color=Color; f.Alpha=Alpha;
		f.Angle=Angle; f.Stroke=Stroke; f.Radius=Radius; f.Fidelity=Fidelity;
		f.Parent=Parent; f.Hidden=Hidden; f.Text=Text; f.Font=Font; f.H=H; f.V=V; f.Filter=Filter;
		f.Material=Material; f.Source=Source; f.Target=Target; f.Point=Point; f.Direction=Direction;
		f.Vertices.AddRange(Vertices);
		return f;
	}

	public static Vector2 Rotate( Vector2 p, float angle )
	{
		float r = angle*MathF.PI/180;
		float c=MathF.Cos(r), s=MathF.Sin(r);
		return new Vector2(p.x*c+p.y*s,p.y*c-p.x*s);
	}

	public void Points( List<Vector2> points )
	{
		if ( points.Count==0 ) return;
		Pos = Vector2.Zero;
		foreach ( var p in points ) Pos += p;
		Pos /= points.Count;
		Vertices.Clear();
		foreach ( var p in points ) Vertices.Add(p-Pos);
	}

	public bool Contains( Vector2 p )
	{
		if ( Polygon || Kind==7 )
		{
			bool inside = false;
			int n = Kind==7 ? 2 : Vertices.Count;
			for ( int i=0; i<n; i++ )
			{
				if ( i==n-1 && (Kind==7 || Kind==10) ) break;
				var a = Kind==7 ? Vector2.Zero : Vertices[i];
				var b = Kind==7 ? Size-Pos : Vertices[(i+1)%n];
				var edge=b-a;
				float t=Math.Clamp((p-a).Dot(edge)/Math.Max(edge.LengthSquared,0.00001f),0f,1f);
				if ( (p-a-edge*t).Length<=Stroke*0.5f ) return true;
				if ( (a.y>p.y)!=(b.y>p.y) && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x ) inside=!inside;
			}
			return Kind==8 && inside;
		}
		float w=MathF.Abs(Size.x), h=MathF.Abs(Size.y);
		if ( Ellipse )
		{
			if ( w<=0 || h<=0 ) return false;
			float x=p.x/w, y=p.y/h;
			if ( x*x+y*y>1 ) return false;
			float angle=MathF.Atan2(y,x)*180/MathF.PI;
			if ( Kind>=11 && (angle+360)%360>360-Stroke ) return false;
			return true;
		}
		if ( IsText )
		{
			if ( Kind==13 ) { w=Stroke*Text.Length*0.6f; h=Stroke; }
			p -= new Vector2((1-H)*w/2,(1-V)*h/2);
		}
		return MathF.Abs(p.x)<=w/2 && MathF.Abs(p.y)<=h/2;
	}

	// Bias coordinates into non-surrogate characters. A fixed header bounds
	// variable-length payloads and contains no player-supplied markup.
	static int Coord( float v ) => 20000+(int)MathF.Round(Math.Clamp(v,-8191f,8191f)*2);
	static float Read( char c ) => (c-20000)*0.5f;
	public string Encode( Vector3 pose )
	{
		var data = new char[22+2*Vertices.Count];
		data[0]=(char)(65+Kind); data[1]=(char)(65+Id);
		data[2]=(char)Coord(pose.x); data[3]=(char)Coord(pose.y); data[4]=(char)Coord(pose.z%360);
		var extent = Kind==7 ? Size-Pos : Size;
		data[5]=(char)Coord(extent.x); data[6]=(char)Coord(extent.y);
		data[7]=(char)(65+(int)Color.x); data[8]=(char)(65+(int)Color.y); data[9]=(char)(65+(int)Color.z);
		data[10]=(char)(65+Alpha); data[11]=(char)(65+Stroke); data[12]=(char)(65+Radius);
		data[13]=(char)(65+Fidelity); data[14]=(char)(65+Font); data[15]=(char)(65+H); data[16]=(char)(65+V);
		data[17]=(char)(65+Filter); data[18]=(char)(65+Material);
		data[19]=(char)(65+Vertices.Count); data[20]=(char)(65+Text.Length);
		data[21]=(char)(66+Anchor);
		int i=22;
		foreach ( var p in Vertices ) { data[i++]=(char)Coord(p.x); data[i++]=(char)Coord(p.y); }
		return new string(data)+Text;
	}
	public int Decode( string data, int i )
	{
		if ( i+22>data.Length ) return -1;
		Kind=data[i++]-65; Id=data[i++]-65;
		if ( Kind<=0 || Kind>=Types.Length || Id<1 || Id>SWEgpCanvas.Limit ) return -1;
		Pos=new Vector2(Read(data[i]),Read(data[i+1])); i+=2;
		Angle=Read(data[i++]); Size=new Vector2(Read(data[i]),Read(data[i+1])); i+=2;
		Color=new Vector3(data[i]-65,data[i+1]-65,data[i+2]-65); i+=3;
		Alpha=data[i++]-65; Stroke=data[i++]-65; Radius=data[i++]-65;
		Fidelity=data[i++]-65; Font=data[i++]-65; H=data[i++]-65; V=data[i++]-65;
		Filter=data[i++]-65; Material=data[i++]-65;
		int count=data[i++]-65;
		int length=data[i++]-65;
		Anchor=data[i++]-66;
		if ( count<0 || count>MaxVertices || length<0 || length>256 || i+2*count+length>data.Length ) return -1;
		for ( int j=0; j<count; j++ ) { Vertices.Add(new Vector2(Read(data[i]),Read(data[i+1]))); i+=2; }
		Text=data.Substring(i,length);
		return i+length;
	}
}
