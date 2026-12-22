// A layout is a bounded preorder stream. IDs are local editor identities,
// independent of both tree order and the physical addresses of driven bits.
public sealed class SWGlassFrame
{
	public Vector2 P, U = new Vector2(1,0), V = new Vector2(0,1);
	public Vector2 Map( Vector2 v ) => P + U*v.x + V*v.y;
	public float Det => U.x*V.y-U.y*V.x;
	public Vector2 Local( Vector2 v )
	{
		var d=v-P;
		return new Vector2(d.x*V.y-d.y*V.x,U.x*d.y-U.y*d.x)/Det;
	}
}

public sealed class SWGlassNode
{
	public string Id=Guid.NewGuid().ToString("N"), Kind="Group", Name="Glass", Ink="";
	public float X,Y,Rotation,ShearX,ShearY,PitchX=8,PitchY=8,Width=7,Height=7;
	public int Columns=4, Rows=4, Bits=8;
	public List<Vector2> Points=new List<Vector2>();
	public List<SWGlassNode> Children=new List<SWGlassNode>();
	public bool Branch => Kind=="Group" || Kind=="Union";
	// Keep an exact change of basis when reparenting a rotated or sheared node.
	public Vector2 U=new Vector2(1,0), V=new Vector2(0,1);
	public SWGlassFrame Frame( SWGlassFrame parent )
	{
		var p=parent.Map(new Vector2(X,Y));
		float r=Rotation*MathF.PI/180f, c=MathF.Cos(r), s=MathF.Sin(r);
		var h=U*c-V*s;
		var v=U*s+V*c;
		var u=h+v*ShearY;
		v-=h*ShearX;
		return new SWGlassFrame { P=p,U=parent.U*u.x+parent.V*u.y,V=parent.U*v.x+parent.V*v.y };
	}
	public SWGlassNode Add( string kind )
	{
		var n=new SWGlassNode { Kind=kind,Name=kind };
		if ( kind=="Polygon" ) n.Points.AddRange(new Vector2[]{new Vector2(-2,-2),new Vector2(2,0),new Vector2(0,2)});
		Children.Add(n);
		return n;
	}
	public void Write( List<string> lines, int depth )
	{
		if ( depth>16 || lines.Count>512 ) throw new Exception("Too many nested shapes");
		string line=depth+"|"+Id+"|"+Kind+"|"+Name+"|"+Ink+"|"+X+"|"+Y+"|"+Rotation+"|"+ShearX+"|"+ShearY;
		if ( U!=new Vector2(1,0) || V!=new Vector2(0,1) ) line+="|basis|"+U.x+"|"+U.y+"|"+V.x+"|"+V.y;
		if ( Kind=="Matrix" ) line+="|"+Columns+"|"+Rows+"|"+PitchX+"|"+PitchY+"|"+Width+"|"+Height;
		if ( Kind=="Align" || Kind=="Offset" ) line+="|"+Bits;
		foreach ( var p in Points ) line+="|"+p.x+"|"+p.y;
		lines.Add(line);
		foreach ( var child in Children ) child.Write(lines,depth+1);
	}
}

public sealed class SWGlass
{
	public SWGlassNode Root=new SWGlassNode();
	public float MinX=-256,MinY=-256,MaxX=256,MaxY=256;
	public int Xor;
	public bool Fit;
	public string Face="#94b20fff",Ink="#2d5b2dff";
	public static float Decay( float dt ) => MathF.Pow(0.92f,60f*dt);
	public static float Fade( float previous, bool on, float dt )
	{
		float goal=on ? 1f : 0.125f;
		return goal+(previous-goal)*Decay(dt);
	}
	public string Save()
	{
		var lines=new List<string>();
		lines.Add("SWLCD1|"+MinX+"|"+MinY+"|"+MaxX+"|"+MaxY+"|"+Xor+"|"+Face+"|"+Ink+"|"+(Fit?1:0));
		Root.Write(lines,0);
		return string.Join("\n",lines);
	}
	public static List<string> Chunks( string data )
	{
		var chunks=new List<string>();
		int offset=0;
		while ( offset<data.Length )
		{
			int size=Math.Min(4000,data.Length-offset);
			if ( size>1 && char.IsHighSurrogate(data[offset+size-1]) ) size--;
			chunks.Add(data.Substring(offset,size));
			offset+=size;
		}
		return chunks;
	}
	public static int Bytes( string s )
	{
		if ( s==null || s.Length>65536 ) return 65537;
		int bytes=0;
		foreach ( char c in s ) bytes+=c<128 ? 1 : c<2048 || char.IsSurrogate(c) ? 2 : 3;
		return bytes;
	}
	public static SWGlass Read( string data )
	{
		if ( Bytes(data)>65536 ) return null;
		try
		{
			var lines=data.Split('\n');
			if ( lines.Length<2 || lines.Length>513 ) return null;
			var h=lines[0].Split('|');
			if ( h.Length!=9 || h[0]!="SWLCD1" || (h[8]!="0" && h[8]!="1") ) return null;
			var d=new SWGlass { MinX=float.Parse(h[1]),MinY=float.Parse(h[2]),MaxX=float.Parse(h[3]),MaxY=float.Parse(h[4]),
				Xor=int.Parse(h[5]),Face=h[6],Ink=h[7],Fit=h[8]=="1" };
			var parents=new SWGlassNode[17];
			int last=-1;
			for ( int i=1;i<lines.Length;i++ )
			{
				var f=lines[i].Split('|');
				if ( f.Length<10 || f.Length>271 ) return null;
				int depth=int.Parse(f[0]);
				if ( depth<0 || depth>16 || depth>last+1 || depth==0 && i!=1 ) return null;
				var n=new SWGlassNode { Id=f[1],Kind=f[2],Name=f[3],Ink=f[4],X=float.Parse(f[5]),Y=float.Parse(f[6]),
					Rotation=float.Parse(f[7]),ShearX=float.Parse(f[8]),ShearY=float.Parse(f[9]) };
				if ( depth==0 ) d.Root=n;
				else parents[depth-1].Children.Add(n);
				last=depth;
				parents[depth]=n;
				int j=10;
				if ( f.Length>10 && f[10]=="basis" )
				{
					n.U=new Vector2(float.Parse(f[11]),float.Parse(f[12]));
					n.V=new Vector2(float.Parse(f[13]),float.Parse(f[14]));
					j=15;
				}
				if ( n.Kind=="Matrix" )
				{
					n.Columns=int.Parse(f[j]); n.Rows=int.Parse(f[j+1]);
					n.PitchX=float.Parse(f[j+2]); n.PitchY=float.Parse(f[j+3]);
					n.Width=float.Parse(f[j+4]); n.Height=float.Parse(f[j+5]); j+=6;
				}
				if ( n.Kind=="Polygon" )
					for ( ;j<f.Length;j+=2 ) n.Points.Add(new Vector2(float.Parse(f[j]),float.Parse(f[j+1])));
				if ( n.Kind=="Align" || n.Kind=="Offset" ) { n.Bits=int.Parse(f[j]); j++; }
				if ( j!=f.Length ) return null;
			}
			return d;
		}
		catch ( Exception ) { return null; }
	}
	public SWGlassPlan Compile( bool host=false )
	{
		var plan=new SWGlassPlan();
		plan.Build(this,host);
		return plan;
	}
	public static string[] Examples() => new string[]{"Elevator","Clock","Battery","RGB matrix","Blank"};
	public static SWGlass Preset( string name ) => SWGlassExamples.Make(name);
}
