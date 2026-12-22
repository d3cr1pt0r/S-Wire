public sealed class SWGlassCanvas : Sandbox.UI.Panel
{
	public SWGlassEdit Edit;
	public Action<SWGlassNode,Vector2> Context;
	public Sandbox.UI.Label Status;
	public SWLcdCase Body;
	Sandbox.UI.Image _image;
	Texture _texture,_floating;
	Sandbox.UI.Image _layer;
	SWGlassTab Tab => Edit.Tab;
	SWGlass Doc => Tab.Doc;
	SWGlassPlan Plan => Tab.Plan;
	Vector2 _size,_start,_last;
	string _drag="";
	int _corner;
	public bool Dirty=true;
	public bool Grid=true;
	public Vector2 Center => Tab.Pan;
	Vector2 Scale
	{
		get
		{
			if ( Edit.Mode=="Design" ) return new Vector2(Tab.Zoom,Tab.Zoom);
			float f=MathF.Min((_size.x-32)/Body.Width,(_size.y-32)/Body.Height);
			float x=f*Body.Width/(Doc.MaxX-Doc.MinX),y=f*Body.Height/(Doc.MaxY-Doc.MinY);
			if ( Doc.Fit ) x=y=MathF.Min(x,y);
			return new Vector2(x,y);
		}
	}
	Vector2 Middle => new Vector2((Doc.MinX+Doc.MaxX)/2,(Doc.MinY+Doc.MaxY)/2);
	Vector2 Origin => Edit.Mode=="Design"?Center:Middle;
	Vector2 Project( Vector2 p ) => (p-Origin)*Scale+_size/2;
	Vector2 World( Vector2 p ) => (p-_size/2)/Scale+Origin;
	Vector2 MouseAt => MousePosition*ScaleFromScreen;
	public override void OnDeleted()
	{
		if ( _texture!=null ) _texture.Dispose();
		if ( _floating!=null ) _floating.Dispose();
		base.OnDeleted();
	}
	public void Fit( bool selected )
	{
		float x=Doc.MinX,y=Doc.MinY,w=Doc.MaxX,h=Doc.MaxY;
		if ( selected && Plan.End[Edit.Selected.Id]>Plan.First[Edit.Selected.Id] )
		{
			x=y=1000000; w=h=-1000000;
			for ( int i=Plan.First[Edit.Selected.Id];i<Plan.End[Edit.Selected.Id];i++ )
				foreach ( var p in Plan.Shapes[i].Points )
				{ x=MathF.Min(x,p.x); w=MathF.Max(w,p.x); y=MathF.Min(y,p.y); h=MathF.Max(h,p.y); }
		}
		Tab.Pan=new Vector2((x+w)/2,(y+h)/2);
		Tab.Zoom=Math.Clamp(MathF.Min((_size.x-70)/(w-x),(_size.y-70)/(h-y)),0.0001f,500);
		Dirty=true;
	}
	public void Zoom( Vector2 p, float amount )
	{
		var before=World(p);
		Tab.Zoom=Math.Clamp(Tab.Zoom*amount,0.0001f,500);
		Tab.Pan+=before-World(p); Dirty=true;
	}
	public override void OnMouseWheel( Vector2 delta )
	{
		if ( Edit.Mode=="Design" && _drag=="" ) Zoom(MouseAt,MathF.Pow(1.15f,-delta.y));
	}
	SWGlassShape Hit( Vector2 p )
	{
		for ( int i=Plan.Shapes.Count-1;i>=0;i-- ) if ( Plan.Shapes[i].Contains(p) ) return Plan.Shapes[i];
		return null;
	}
	int VertexAt( Vector2 screen )
	{
		var n=Edit.Selected;
		for ( int i=0;i<n.Points.Count;i++ ) if ( (Project(Plan.Frames[n.Id].Map(n.Points[i]))-screen).Length<8 ) return i;
		return -1;
	}
	int Edge( Vector2 p )
	{
		var n=Edit.Selected; var frame=Plan.Frames[n.Id];
		for ( int i=0;i<n.Points.Count;i++ )
		{
			var a=Project(frame.Map(n.Points[i])); var d=Project(frame.Map(n.Points[(i+1)%n.Points.Count]))-a;
			float t=((p.x-a.x)*d.x+(p.y-a.y)*d.y)/(d.x*d.x+d.y*d.y);
			if ( t>0 && t<1 && (p-a-d*t).Length<6 ) return i;
		}
		return -1;
	}
	public void RemoveAtCursor()
	{
		Edit.Vertex=VertexAt(MouseAt);
		if ( Edit.Vertex<0 )
		{
			var s=Hit(World(MouseAt));
			if ( s==null ) return;
			Edit.Select(s.Node);
		}
		Edit.Delete(true);
	}
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		if ( Edit.Mode!="Design" || _drag!="" ) return;
		var p=World(MouseAt);
		if ( e.HasCtrl && e.Button=="c" ) Edit.Copy(p);
		else if ( e.HasCtrl && e.Button=="v" ) Edit.Paste(p);
		else if ( e.HasCtrl && (e.Button=="z" || e.Button=="y") ) Edit.History(e.HasShift || e.Button=="y");
		else if ( e.Button=="c" ) Edit.Add(Edit.Kind,p);
		else if ( e.Button=="x" ) RemoveAtCursor();
		else { base.OnButtonTyped(e); return; }
		e.StopPropagation=true;
	}
	Vector2 Corner( int i ) => new Vector2((i&1)==0?Doc.MinX:Doc.MaxX,(i&2)==0?Doc.MinY:Doc.MaxY);
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		Focus();
		BeginGesture(MouseAt,e.Button,e.HasCtrl);
	}
	public void BeginGesture( Vector2 p, string button, bool ctrl )
	{
		if ( _drag!="" ) return;
		var world=World(p);
		var s=Hit(world);
		if ( Edit.Mode!="Design" )
		{
			if ( s!=null && button=="mouseleft" ) Edit.Toggle(s.Bit);
			return;
		}
		_start=_last=p;
		if ( button=="mouseright" ) { _drag="Context"; return; }
		if ( button!="mouseleft" ) return;
		if ( ctrl ) { RemoveAtCursor(); return; }
		for ( int i=0;i<4;i++ ) if ( (p-Project(Corner(i))).Length<9 ) { _corner=i; _drag="Bounds"; return; }
		int vertex=VertexAt(p);
		if ( vertex>=0 ) { Edit.Vertex=vertex; _drag="Vertex"; return; }
		int edge=Edge(p);
		if ( edge>=0 )
		{
			var n=Edit.Selected;
			n.Points.Insert(edge+1,Edit.Snap(Plan.Frames[n.Id].Local(world)));
			Edit.Vertex=edge+1; _drag="Vertex"; return;
		}
		if ( s==null ) { _drag="Selection"; return; }
		if ( !Edit.Selection.Contains(s.Node) && (Edit.Selected==Doc.Root || Edit.Find(Edit.Selected,s.Node.Id)==null) ) Edit.Select(s.Node);
		Edit.Bit=s.Bit; Edit.Cell=s.Bit>>3;
		_drag="Move"; Dirty=true;
	}
	Vector2 Delta( SWGlassNode n )
	{
		var parent=Plan.Frames[Edit.Parent(n).Id];
		return Edit.Snap(parent.Local(World(_last)))-Edit.Snap(parent.Local(World(_start)));
	}
	public void TrackPointer( Vector2 p )
	{
		if ( _drag=="" || p==_last ) return;
		if ( _drag=="Context" )
		{
			if ( (p-_start).Length<4 ) return;
			_drag="Pan";
		}
		if ( _drag=="Pan" ) Tab.Pan-=(p-_last)/Tab.Zoom;
		_last=p; Dirty=true;
		if ( _drag=="Vertex" )
		{
			var n=Edit.Selected;
			n.Points[Edit.Vertex]=Edit.Snap(Plan.Frames[n.Id].Local(World(p)));
		}
		if ( _drag=="Bounds" )
		{
			var q=Edit.Snap(World(p));
			if ( (_corner&1)==0 ) Doc.MinX=MathF.Min(q.x,Doc.MaxX-0.01f); else Doc.MaxX=MathF.Max(q.x,Doc.MinX+0.01f);
			if ( (_corner&2)==0 ) Doc.MinY=MathF.Min(q.y,Doc.MaxY-0.01f); else Doc.MaxY=MathF.Max(q.y,Doc.MinY+0.01f);
		}
	}
	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		EndGesture(MouseAt,e.Button);
	}
	public void EndGesture( Vector2 end, string button )
	{
		if ( _drag=="" || button!=(_drag=="Pan" || _drag=="Context"?"mouseright":"mouseleft") ) return;
		TrackPointer(end);
		string action=_drag; _drag=""; Dirty=true;
		if ( action=="Pan" ) return;
		if ( action=="Context" )
		{
			var at=World(_start);
			var hit=Hit(at);
			var node=VertexAt(_start)>=0?Edit.Selected:hit==null?Doc.Root:hit.Node;
			if ( Context!=null ) Context(node,at);
			return;
		}
		if ( action=="Selection" )
		{
			Edit.Selection.Clear();
			foreach ( var s in Plan.Shapes )
			{
				if ( Edit.Selection.Contains(s.Node) ) continue;
				foreach ( var v in s.Points )
				{
					var p=Project(v);
					if ( (p.x-_start.x)*(p.x-_last.x)<=0 && (p.y-_start.y)*(p.y-_last.y)<=0 ) { Edit.Selection.Add(s.Node); break; }
				}
			}
			if ( Edit.Selection.Count==0 ) Edit.Select(Doc.Root);
			else { Edit.Selected=Edit.Selection[0]; Edit.Vertex=Edit.Bit=-1; }
			Edit.Changed(""); return;
		}
		if ( action=="Move" )
		{
			if ( _start==_last ) { Edit.Changed(""); return; }
			foreach ( var n in Edit.Selection )
			{
				var delta=Delta(n); n.X+=delta.x; n.Y+=delta.y;
			}
		}
		Edit.Commit();
	}
	string RectSvg( Vector2 a, Vector2 b, string color ) => "<rect x='"+MathF.Min(a.x,b.x)+"' y='"+MathF.Min(a.y,b.y)+
		"' width='"+MathF.Abs(b.x-a.x)+"' height='"+MathF.Abs(b.y-a.y)+"' fill='"+color+"'/>";
	string Handle( Vector2 p, bool active ) => "<circle cx='"+p.x+"' cy='"+p.y+"' r='5' stroke='#102138' fill='"+(active?"#ffbd50":"#ffffff")+"'/>";
	Vector2 Movement( SWGlassNode n )
	{
		var basis=Plan.Frames[Edit.Parent(n).Id];
		return basis.Map(Delta(n))-basis.P;
	}
	// Cache a fully visible single selection on its own layer. Offscreen
	// geometry and separately snapped selections need fresh clipping.
	bool CanLift()
	{
		if ( _drag!="Move" || Edit.Selection.Count!=1 ) return false;
		string id=Edit.Selected.Id;
		for ( int i=Plan.First[id];i<Plan.End[id];i++ )
			foreach ( var v in Plan.Shapes[i].Points )
			{
				var p=Project(v);
				if ( p.x<2 || p.y<2 || p.x>_size.x-2 || p.y>_size.y-2 ) return false;
			}
		return true;
	}
	void ClearLayer()
	{
		if ( _floating==null ) return;
		_layer.Delete(true); _layer=null; _floating.Dispose(); _floating=null;
	}
	void Render()
	{
		int w=(int)_size.x,h=(int)_size.y;
		bool lift=CanLift();
		if ( !lift ) ClearLayer();
		var svg=new List<string>();
		svg.Add("<svg xmlns='http://www.w3.org/2000/svg' width='"+w+"' height='"+h+"'>");
		var lifted=new List<string>();
		if ( lift ) lifted.Add(svg[0]);
		bool design=Edit.Mode=="Design";
		var a=Project(Corner(0)); var b=Project(Corner(3));
		var size=new Vector2(Body.Width,Body.Height);
		var half=size*MathF.Min((_size.x-32)/size.x,(_size.y-32)/size.y)*0.5f;
		svg.Add(RectSvg(design?a:_size/2-half,design?b:_size/2+half,Doc.Face.Substring(0,7)));
		if ( !design ) svg.Add("<defs><clipPath id='glass'>"+RectSvg(a,b,"white")+"</clipPath></defs><g clip-path='url(#glass)'>");
		if ( design && Grid )
		{
			float pitch=(Tab.Snap>0?Tab.Snap:16)*Tab.Zoom;
			var zero=Project(Vector2.Zero);
			if ( pitch>=6 )
			{
				for ( float x=zero.x%pitch;x<w;x+=pitch ) svg.Add(RectSvg(new Vector2(x,0),new Vector2(x+0.6f,h),"#627986"));
				for ( float y=zero.y%pitch;y<h;y+=pitch ) svg.Add(RectSvg(new Vector2(0,y),new Vector2(w,y+0.6f),"#627986"));
			}
		}
		foreach ( var s in Plan.Shapes )
		{
			bool selected=Edit.Selected!=Doc.Root && (Edit.Selection.Contains(s.Node) || s.Slot>Plan.First[Edit.Selected.Id] && s.Slot<=Plan.End[Edit.Selected.Id]);
			var offset=Vector2.Zero;
			if ( selected && !lift && _drag=="Move" )
			{
				var n=Edit.Selection.Contains(s.Node)?s.Node:Edit.Selected;
				offset=Movement(n);
			}
			string path="";
			bool moving=_drag=="Vertex" && s.Node==Edit.Selected;
			foreach ( var v in moving?s.Node.Points:s.Points )
			{
				var p=Project((moving?Plan.Frames[s.Node.Id].Map(v):v)+offset);
				path+=(int)p.x+","+(int)p.y+" ";
			}
			var c=s.Ink;
			int val=Edit.Mode=="Live" && Tab.Target.IsValid()?Tab.Target.Live(s.Bit>>3):Tab.Value(s.Bit>>3);
			float opacity=design?0.86f:(val&s.Mask)!=0?c.a:0.07f;
			string outline=design && (selected || s.Bit==Edit.Bit)?" stroke='"+(selected?"#ffffff":"#ffba30")+"' stroke-width='2'":"";
			var target=selected && lift?lifted:svg;
			target.Add("<polygon points='"+path+"' fill='rgb("+(int)(255*c.r)+","+(int)(255*c.g)+","+(int)(255*c.b)+")' fill-opacity='"+opacity+"'"+outline+"/>");
		}
		if ( !design ) svg.Add("</g>");
		else
		{
			for ( int i=0;i<4;i++ ) svg.Add(Handle(Project(Corner(i)),false));
			var n=Edit.Selected;
			if ( _drag!="Move" ) for ( int i=0;i<n.Points.Count;i++ ) svg.Add(Handle(Project(Plan.Frames[n.Id].Map(n.Points[i])),i==Edit.Vertex));
			if ( _drag=="Selection" ) svg.Add("<g opacity='0.35'>"+RectSvg(_start,_last,"#64ccff")+"</g>");
		}
		svg.Add("</svg>");
		using ( var image=Bitmap.CreateFromSvgString(string.Join("",svg),w,h,null,null,null) )
		{
			if ( !_image.IsValid() ) { _image=AddChild<Sandbox.UI.Image>(); _image.Style.Set("width:100%; height:100%; pointer-events:none;"); }
			var old=_texture;
			_texture=image.ToTexture(false); _image.Texture=_texture;
			if ( old!=null ) old.Dispose();
		}
		if ( lift )
		{
			lifted.Add("</svg>");
			using ( var image=Bitmap.CreateFromSvgString(string.Join("",lifted),w,h,null,null,null) )
			{
				_layer=AddChild<Sandbox.UI.Image>();
				_layer.Style.Set("position:absolute; width:100%; height:100%; pointer-events:none;");
				_floating=image.ToTexture(false); _layer.Texture=_floating;
			}
		}
	}
	Vector2 _hover;
	public override void Tick()
	{
		base.Tick();
		if ( Edit==null || !Status.IsValid() || Tab==null ) return;
		var size=new Vector2((int)(Box.Rect.Width*ScaleFromScreen),(int)(Box.Rect.Height*ScaleFromScreen));
		if ( size.x<80 || size.y<80 ) return;
		if ( _drag!="" ) TrackPointer(MouseAt);
		if ( _size!=size ) { ClearLayer(); _size=size; Dirty=true; }
		if ( Tab.Zoom<=0 ) Fit(false);
		if ( _drag=="" && HasHovered && (_hover!=MouseAt || Dirty) )
		{
			_hover=MouseAt;
			var p=World(_hover);
			var s=Hit(p);
			Status.Text=s==null?p.x.ToString("0.0")+" , "+p.y.ToString("0.0"):s.Node.Name+
				(s.Node.Kind=="Matrix"?" ["+s.Index%s.Node.Columns+", "+s.Index/s.Node.Columns+"]":"")+"    "+s.Address;
		}
		if ( !Dirty ) return;
		Dirty=false;
		if ( _drag!="Move" || _floating==null ) Render();
		if ( _floating!=null )
		{
			var shift=Movement(Edit.Selected)*Scale;
			_layer.Style.Left=shift.x; _layer.Style.Top=shift.y;
		}
	}
}
