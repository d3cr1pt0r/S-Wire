// Only bits driving geometry need animation state. Shapes in a Union share it.
public sealed class SWGlassChannel
{
	public List<SWGlassShape> Shapes;
	public bool On, Moving;
	public float Level=0.125f, Last;
	public int Painted=-1;
}

// One immutable mesh and one point-sampled palette per panel. The mesh contains
// the face, then each shape's rear impression and front, in document order.
public sealed class SWGlassView
{
	public GameObject Root;
	SWGlassPlan _plan;
	SWLcdCase _case;
	SWDisplayTexture _surface=new SWDisplayTexture();
	Bitmap _pixels;
	int _width,_height;
	float _sx,_sy;
	public int Uploads;
	SWGlassChannel[] _channels;
	List<SWGlassChannel> _moving=new List<SWGlassChannel>();
	bool _dirty;

	public void Dispose()
	{
		_surface.Release();
		if ( Root.IsValid() ) { Root.Enabled=false; Root.Destroy(); }
		Root=null;
	}
	GameObject Part( GameObject parent, string name )
	{
		var obj=new GameObject(true,name);
		obj.NetworkMode=NetworkMode.Never;
		obj.Flags=GameObjectFlags.Hidden|GameObjectFlags.NotSaved;
		if ( parent.IsValid() ) obj.Parent=parent;
		obj.LocalPosition=Vector3.Zero; obj.LocalRotation=Rotation.Identity; obj.LocalScale=Vector3.One;
		return obj;
	}
	public void Create( SWGlassPlan plan, SWLcdCase body, float scale, GameObject parent )
	{
		CreateHousing(body,scale,parent);
		AddGlass(plan);
	}
	public bool HasGlass => _plan!=null;
	public void CreateHousing( SWLcdCase body, float scale, GameObject parent )
	{
		_case=body;
		Root=Part(parent,"Multi-segment LCD housing");
		Root.LocalScale=Vector3.One*scale;
		Root.AddComponent<ModelRenderer>().Model=Model.Load(body.Path);
	}
	public void AddGlass( SWGlassPlan plan )
	{
		_plan=plan;
		var body=_case;
		var lens=Part(Root,"LCD glass").AddComponent<ModelRenderer>();
		var mat=Material.Load("swire/lcd/glass.vmat");
		var d=plan.Document;
		_sx=body.Width/(d.MaxX-d.MinX); _sy=body.Height/(d.MaxY-d.MinY);
		if ( d.Fit ) _sx=_sy=MathF.Min(_sx,_sy);
		_width=128;
		_height=1+2*plan.Shapes.Count/_width;
		var list=new List<Vertex>();
		var a=new Vector2(-body.Width/2,-body.Height/2);
		var b=new Vector2(body.Width/2,-body.Height/2);
		Tri(list,a,b,-a,0,0);
		Tri(list,-a,-b,a,0,0);
		foreach ( var s in plan.Shapes )
		{
			for ( int i=0;i<s.Triangles.Count;i+=3 )
			{
				var p=s.Points[s.Triangles[i]]; var q=s.Points[s.Triangles[i+1]]; var r=s.Points[s.Triangles[i+2]];
				if ( SWGlassShape.Cross(p,q,r)<0 ) { var tmp=q; q=r; r=tmp; }
				if ( Inside(p) && Inside(q) && Inside(r) ) Layers(list,p,q,r,s.Slot);
				else
				{
					var poly=new List<Vector2>{p,q,r};
					for ( int edge=0;edge<4 && poly.Count>0;edge++ ) poly=Clip(poly,edge);
					for ( int j=2;j<poly.Count;j++ ) Layers(list,poly[0],poly[j-1],poly[j],s.Slot);
				}
			}
		}
		var mesh=new Mesh(mat);
		mesh.CreateVertexBuffer<Vertex>(list.Count,Vertex.Layout,list);
		lens.Model=Model.Builder.AddMesh(mesh).Create();
		lens.MaterialOverride=mat;
		_pixels=_surface.Get(lens,_width,_height);
		_pixels.SetPixel(0,0,plan.Background);
		_channels=new SWGlassChannel[8*plan.Cells];
		foreach ( var pair in plan.Driven )
		{
			var channel=new SWGlassChannel { Shapes=pair.Value };
			_channels[pair.Key]=channel;
			Paint(channel);
		}
		_dirty=true;
	}
	bool Inside( Vector2 p )
	{
		var d=_plan.Document;
		return p.x>=d.MinX && p.x<=d.MaxX && p.y>=d.MinY && p.y<=d.MaxY;
	}
	float Side( Vector2 p, int edge )
	{
		var d=_plan.Document;
		return edge==0?p.x-d.MinX:edge==1?d.MaxX-p.x:edge==2?p.y-d.MinY:d.MaxY-p.y;
	}
	List<Vector2> Clip( List<Vector2> poly, int edge )
	{
		var result=new List<Vector2>();
		var a=poly[poly.Count-1];
		foreach ( var b in poly )
		{
			float x=Side(a,edge),y=Side(b,edge);
			if ( (x>=0)!=(y>=0) ) result.Add(a+(b-a)*(x/(x-y)));
			if ( y>=0 ) result.Add(b);
			a=b;
		}
		return result;
	}
	Vector2 Project( Vector2 p )
	{
		var d=_plan.Document;
		return new Vector2((p.x-(d.MinX+d.MaxX)*0.5f)*_sx,(p.y-(d.MinY+d.MaxY)*0.5f)*_sy);
	}
	void Layers( List<Vertex> list, Vector2 a, Vector2 b, Vector2 c, int slot )
	{
		a=Project(a); b=Project(b); c=Project(c);
		Tri(list,a,b,c,slot*2-1,0.002f);
		Tri(list,a,b,c,slot*2,0.002f+MathF.Min(_sy,_case.Height*0.004f));
	}
	Vertex Point( Vector2 p, Vector2 uv, float z ) => new Vertex(_case.Center+new Vector3(-p.y,-p.x,z),Vector3.Up,Vector3.Forward,uv);
	void Tri( List<Vertex> list, Vector2 a, Vector2 b, Vector2 c, int slot, float z )
	{
		var uv=new Vector2((slot%_width+0.5f)/_width,(slot/_width+0.5f)/_height);
		list.Add(Point(a,uv,z)); list.Add(Point(c,uv,z)); list.Add(Point(b,uv,z));
	}
	// Adjacent matrix elements often have identical ink and intensity.
	int _shade=-1;
	Color _ink,_front,_rear;
	void Paint( SWGlassChannel channel )
	{
		float f=channel.Level;
		int shade=(int)(f*1024f);
		if ( channel.Painted==shade ) return;
		channel.Painted=shade;
		foreach ( var s in channel.Shapes )
		{
			if ( shade!=_shade || s.Ink!=_ink )
			{
				_ink=s.Ink; _shade=shade;
				var bg=_plan.Background;
				var c=_ink*f+bg*(1f-f);
				float alpha=_ink.a*f+bg.a*(1f-f)*0.15f;
				_front=c.WithAlpha(alpha);
				_rear=c.WithAlpha(alpha*0.498f);
			}
			int slot=2*s.Slot;
			_pixels.SetPixel(slot%_width,slot/_width,_front);
			slot--;
			_pixels.SetPixel(slot%_width,slot/_width,_rear);
		}
		_dirty=true;
	}
	public void SetByte( int address, int value, float now, bool instant=false )
	{
		for ( int i=0;i<8;i++ )
		{
			var channel=_channels[address*8+i];
			bool on=(value&(1<<i))!=0;
			if ( channel==null || channel.On==on ) continue;
			// Integrate to the transition time without painting intermediate frames.
			if ( channel.Moving ) Advance(channel,now);
			else if ( !instant ) { channel.Moving=true; _moving.Add(channel); }
			channel.On=on; channel.Last=now;
			if ( instant ) { channel.Level=on?1f:0.125f; Paint(channel); }
		}
	}
	float _elapsed=-1,_decay;
	void Advance( SWGlassChannel channel, float now )
	{
		float dt=now-channel.Last;
		if ( dt<=0 ) return;
		if ( dt!=_elapsed ) { _decay=SWGlass.Decay(dt); _elapsed=dt; }
		float goal=channel.On?1f:0.125f;
		channel.Level=goal+(channel.Level-goal)*_decay;
		channel.Last=now;
	}
	public void Draw( float now )
	{
		for ( int i=_moving.Count-1;i>=0;i-- )
		{
			var channel=_moving[i];
			if ( channel.Last!=now ) Advance(channel,now);
			float goal=channel.On?1f:0.125f;
			if ( MathF.Abs(channel.Level-goal)<0.001f )
			{
				channel.Level=goal; channel.Moving=false;
				_moving[i]=_moving[_moving.Count-1]; _moving.RemoveAt(_moving.Count-1);
			}
			Paint(channel);
		}
		if ( !_dirty ) return;
		_surface.Upload(); _dirty=false; Uploads++;
	}
}
