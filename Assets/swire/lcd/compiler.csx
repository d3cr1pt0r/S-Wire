public sealed class SWGlassShape
{
	public SWGlassNode Node;
	public Color Ink;
	public int Bit,Index,Slot;
	public int Mask => 1<<(Bit&7);
	public List<Vector2> Points=new List<Vector2>();
	public List<int> Triangles=new List<int>();
	public string Address => "Cell "+(Bit>>3)+"  ·  bit "+(Bit&7)+"  ·  mask "+Mask;
	public static float Cross( Vector2 a, Vector2 b, Vector2 c ) => (b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
	static bool Between( float a, float b, float c, float d ) => MathF.Max(a,b)>=MathF.Min(c,d) && MathF.Max(c,d)>=MathF.Min(a,b);
	public bool Contains( Vector2 p )
	{
		bool inside=false;
		for ( int i=0;i<Points.Count;i++ )
		{
			var a=Points[i]; var b=Points[(i+1)%Points.Count];
			if ( (a.y>p.y)!=(b.y>p.y) && p.x<a.x+(b.x-a.x)*(p.y-a.y)/(b.y-a.y) ) inside=!inside;
		}
		return inside;
	}
	// Reject non-adjacent touches as well as crossings. Ear clipping uses
	// positive winding regardless of the order retained in the editor.
	public bool Triangulate()
	{
		int count=Points.Count;
		float area=0;
		var ids=new List<int>();
		for ( int i=0;i<count;i++ )
		{
			int next=(i+1)%count;
			var a=Points[i]; var b=Points[next];
			if ( a==b ) return false;
			area+=Cross(Points[0],a,b);
			for ( int j=i+2;j<count;j++ )
			{
				if ( i==0 && j==count-1 ) continue;
				var c=Points[j]; var d=Points[(j+1)%count];
				if ( Between(a.x,b.x,c.x,d.x) && Between(a.y,b.y,c.y,d.y) &&
					Cross(a,b,c)*Cross(a,b,d)<=0 && Cross(c,d,a)*Cross(c,d,b)<=0 ) return false;
			}
			ids.Add(i);
		}
		if ( MathF.Abs(area)<0.000001f ) return false;
		if ( area<0 ) ids.Reverse();
		int cursor=0,miss=0;
		while ( ids.Count>2 )
		{
			int n=ids.Count;
			if ( miss>=n ) return false;
			cursor%=n;
			int a=ids[(cursor+n-1)%n],b=ids[cursor],c=ids[(cursor+1)%n];
			bool ear=Cross(Points[a],Points[b],Points[c])>0;
			if ( ear ) foreach ( int k in ids )
			{
				if ( k==a || k==b || k==c ) continue;
				var p=Points[k];
				if ( Cross(Points[a],Points[b],p)>=0 && Cross(Points[b],Points[c],p)>=0 && Cross(Points[c],Points[a],p)>=0 )
				{ ear=false; break; }
			}
			if ( !ear ) { miss++; cursor++; continue; }
			Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
			ids.RemoveAt(cursor); miss=0;
		}
		return true;
	}
}

public sealed class SWGlassPlan
{
	public SWGlass Document;
	public string Error="";
	public SWGlassNode Invalid;
	public int Cells,Triangles;
	public List<SWGlassShape> Shapes=new List<SWGlassShape>();
	public Dictionary<int,List<SWGlassShape>> Driven=new Dictionary<int,List<SWGlassShape>>();
	public Dictionary<string,SWGlassFrame> Frames=new Dictionary<string,SWGlassFrame>();
	public Dictionary<string,SWGlassNode> Parents=new Dictionary<string,SWGlassNode>();
	public Dictionary<string,int> First=new Dictionary<string,int>(), End=new Dictionary<string,int>();
	int _nodes=512,_depth=16,_vertices=128,_shapes=8192,_bits=32768,_triangles=32768,_coverage=64;
	float _work;
	static bool Valid( float x ) => MathF.Abs(x)<=1000000;
	static bool ValidPoint( Vector2 v ) => Valid(v.x) && Valid(v.y);
	static Color ParseInk( string value )
	{
		if ( value==null || value.Length!=9 || value[0]!='#' ) throw new Exception("Choose an RGBA color");
		for ( int i=1;i<9;i++ ) if ( !"0123456789abcdefABCDEF".Contains(value[i]) ) throw new Exception("Invalid color");
		return Color.Parse(value).Value;
	}
	public Color Background;
	public void Build( SWGlass d, bool host )
	{
		Document=d;
		try
		{
			if ( host )
			{
				_nodes=SWLimits.Get("lcd_nodes"); _depth=SWLimits.Get("lcd_depth"); _vertices=SWLimits.Get("lcd_vertices");
				_shapes=SWLimits.Get("lcd_shapes"); _bits=SWLimits.Get("lcd_bits"); _triangles=SWLimits.Get("lcd_triangles");
				_coverage=SWLimits.Get("lcd_overlap");
			}
			if ( !Valid(d.MinX) || !Valid(d.MinY) || !Valid(d.MaxX) || !Valid(d.MaxY) ||
				d.MaxX-d.MinX<0.001f || d.MaxY-d.MinY<0.001f || d.Xor<0 || d.Xor>255 || d.Root.Kind!="Group" )
				throw new Exception("Check glass bounds, root group and bit order");
			Background=ParseInk(d.Face);
			Walk(d.Root,null,new SWGlassFrame(),ParseInk(d.Ink),0,0);
			Invalid=null;
			if ( SWGlass.Bytes(d.Save())>(host?SWLimits.Get("lcd_bytes"):65536) ) throw new Exception("Layout file too large");
		}
		catch ( Exception e ) { Error=(Invalid==null?"":Invalid.Name+" · ")+e.Message; }
	}
	int Walk( SWGlassNode n, SWGlassNode parent, SWGlassFrame basis, Color ink, int bit, int depth )
	{
		Invalid=n;
		if ( depth>_depth || Frames.Count>=_nodes || n.Id.Length!=32 || Frames.ContainsKey(n.Id) ||
			n.Name.Length>64 || n.Name.Contains('|') || n.Name.Contains('\n') || !n.Branch && n.Children.Count!=0 ||
			n.Kind!="Polygon" && n.Points.Count!=0 ) throw new Exception("Invalid or oversized tree");
		var frame=n.Frame(basis);
		if ( !ValidPoint(frame.P) || !ValidPoint(frame.U) || !ValidPoint(frame.V) || MathF.Abs(frame.Det)<0.000001f ||
			!Valid(n.X) || !Valid(n.Y) || !Valid(n.ShearX) || !Valid(n.ShearY) || !Valid(n.Rotation) || !ValidPoint(n.U) || !ValidPoint(n.V) )
			throw new Exception("Invalid transform");
		Frames[n.Id]=frame; Parents[n.Id]=parent;
		First[n.Id]=Shapes.Count;
		if ( n.Ink!="" ) ink=ParseInk(n.Ink);
		int start=bit;
		if ( n.Branch )
		{
			foreach ( var child in n.Children )
				bit=Math.Max(bit,Walk(child,n,frame,ink,n.Kind=="Union"?start:bit,depth+1));
		}
		else if ( n.Kind=="Align" || n.Kind=="Offset" )
		{
			if ( n.Bits<0 || n.Bits>_bits || n.Kind=="Align" && n.Bits==0 ) throw new Exception("Invalid padding");
			bit=n.Kind=="Align" ? (bit+n.Bits-1)/n.Bits*n.Bits : bit+n.Bits;
			if ( bit>_bits ) throw new Exception("Too many bits");
		}
		else if ( n.Kind=="Polygon" )
		{
			if ( n.Points.Count<3 || n.Points.Count>_vertices ) throw new Exception("Check vertex count");
			var shape=new SWGlassShape();
			foreach ( var p in n.Points )
			{
				if ( !ValidPoint(p) ) throw new Exception("Invalid vertex");
				shape.Points.Add(frame.Map(p));
			}
			if ( !shape.Triangulate() ) throw new Exception("Polygon crosses itself or has no area");
			Emit(shape,n,ink,bit,0); bit++;
		}
		else if ( n.Kind=="Matrix" )
		{
			if ( n.Columns<1 || n.Rows<1 || n.Columns>1024 || n.Rows>1024 || n.Columns*n.Rows>Math.Min(_shapes-Shapes.Count,_bits-bit) ||
				!Valid(n.Width) || !Valid(n.Height) || !Valid(n.PitchX) || !Valid(n.PitchY) || n.Width<=0 || n.Height<=0 )
				throw new Exception("Check matrix size and available bits");
			for ( int i=0;i<n.Rows*n.Columns;i++ )
			{
				var s=new SWGlassShape();
				float x=i%n.Columns*n.PitchX,y=i/n.Columns*n.PitchY;
				s.Points.Add(frame.Map(new Vector2(x,y)));
				s.Points.Add(frame.Map(new Vector2(x+n.Width,y)));
				s.Points.Add(frame.Map(new Vector2(x+n.Width,y+n.Height)));
				s.Points.Add(frame.Map(new Vector2(x,y+n.Height)));
				s.Triangles.AddRange(new int[]{0,1,2,0,2,3});
				Emit(s,n,ink,bit,i); bit++;
			}
		}
		else throw new Exception("Unknown shape");
		End[n.Id]=Shapes.Count;
		return bit;
	}
	void Emit( SWGlassShape s, SWGlassNode node, Color ink, int bit, int index )
	{
		s.Node=node; s.Ink=ink; s.Bit=bit^Document.Xor; s.Index=index; s.Slot=Shapes.Count+1;
		Triangles+=s.Triangles.Count/3;
		if ( bit>=_bits || s.Bit>=_bits || s.Slot>_shapes || Triangles>_triangles ) throw new Exception("Layout exceeds display limits");
		var d=Document;
		float x0=d.MaxX,y0=d.MaxY,x1=d.MinX,y1=d.MinY;
		foreach ( var p in s.Points )
		{
			if ( !ValidPoint(p) ) throw new Exception("Coordinates too large");
			x0=MathF.Min(x0,p.x); x1=MathF.Max(x1,p.x); y0=MathF.Min(y0,p.y); y1=MathF.Max(y1,p.y);
		}
		_work+=MathF.Max(0,MathF.Min(x1,d.MaxX)-MathF.Max(x0,d.MinX))*MathF.Max(0,MathF.Min(y1,d.MaxY)-MathF.Max(y0,d.MinY))/((d.MaxX-d.MinX)*(d.MaxY-d.MinY));
		if ( _work>_coverage ) throw new Exception("Too much overlapping glass");
		Cells=Math.Max(Cells,1+(s.Bit>>3));
		Shapes.Add(s);
		if ( !Driven.ContainsKey(s.Bit) ) Driven[s.Bit]=new List<SWGlassShape>();
		Driven[s.Bit].Add(s);
	}
}
