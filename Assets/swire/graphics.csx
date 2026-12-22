// Retained graphics are authored and resolved on the host. Clients receive a
// complete ordered frame, so late joins never depend on past E2 commands.
[Icon( "draw" ), Title( "Wire Graphics Screen" )]
public class SWGraphics : SWCanvas
{
	public const int Limit = 128;
	public override string DeviceName => "Graphics";
	protected override int TextureWidth => 512;
	protected override int TextureHeight => 512;
	public List<int> Order = new List<int>();
	SWFigure[] _items = new SWFigure[Limit+1];
	public Vector2 Min;
	public Vector2 Max = new Vector2(512,512);
	public bool TopLeft;
	public int Filter;
	public bool Dirty;
	public int Revision;
	float _sourceRefresh;
	bool _hadSources;
	SW2Chip _writer;
	bool _mixed;

	// Cancelling one chip's batch must never roll back a second writer.
	public void BeginWrite( SW2Chip writer )
	{
		if ( !Dirty ) { _writer=writer; _mixed=false; }
		else if ( _writer!=writer ) _mixed=true;
	}
	float _next;
	bool _tracking;
	[Sync( SyncFlags.FromHost )] public bool Overlay { get; set; }
	[Sync( SyncFlags.FromHost )] public NetDictionary<int,GameObject> Sources { get; set; } = new NetDictionary<int,GameObject>();
	SWGraphicPaint _paint = new SWGraphicPaint();
	public SWFigure Item( int id ) => id>0 && id<=Limit ? _items[id] : null;
	public bool HasObject( int id ) => Item(id)!=null;

	public void Clear()
	{
		foreach ( int id in Order ) _items[id]=null;
		Order.Clear();
		Sources.Clear();
		Dirty=true;
	}

	public void Remove( int id )
	{
		if ( !HasObject(id) ) return;
		foreach ( int child in Order ) if ( _items[child].Parent==id ) Unparent(_items[child]);
		_items[id]=null;
		Order.Remove(id);
		Sources.Remove(id);
		Dirty=true;
	}
	public SWFigure Make( int id, int kind )
	{
		if ( id<1 || id>SWLimits.Get("egp_objects") ) return null;
		Dirty=true;
		var old=_items[id];
		if ( old!=null && old.Kind==kind ) return old;
		if ( old==null ) Order.Add(id);
		else Sources.Remove(id);
		var item=new SWFigure();
		item.Kind=kind;
		item.Id=id;
		item.Filter=Filter;
		if ( item.IsText ) item.Stroke=24;
		if ( kind==11 || kind==12 ) item.Stroke=45;
		_items[id]=item;
		return item;
	}
	public void Copy( int id, int from )
	{
		if ( id==from || id<1 || id>SWLimits.Get("egp_objects") || !HasObject(from) || Item(from).Vertices.Count>SWLimits.Get("egp_vertices") ) return;
		var copy=Item(from).Copy();
		copy.Id=id;
		if ( !HasObject(id) ) Order.Add(id);
		_items[id]=copy;
		if ( copy.Source.IsValid() ) Sources[id]=copy.Source;
		else Sources.Remove(id);
		if ( !CanParent(id,copy.Parent) ) copy.Parent=0;
		Dirty=true;
	}
	public void Reorder( int id, string name, int other )
	{
		if ( !HasObject(id) ) return;
		int at=Math.Clamp(other,1,Order.Count)-1;
		if ( name!="egpOrder" )
		{
			if ( id==other || !HasObject(other) ) return;
			Order.Remove(id);
			at=Order.IndexOf(other)+(name=="egpOrderAbove"?1:0);
		}
		else Order.Remove(id);
		Order.Insert(at,id);
		Dirty=true;
	}
	public int Option( int id, string name )
	{
		var f=Item(id);
		if ( f==null ) return 0;
		switch ( name )
		{
			case "egpOrder": return Order.IndexOf(id)+1;
			case "egpAlpha": return f.Alpha;
			case "egpRadius": return f.Radius;
			case "egpFidelity": return f.Fidelity;
			case "egpParent": return f.Parent;
			default: return f.Stroke;
		}
	}
	public bool CanParent( int id, int parent )
	{
		for ( int i=0; i<Limit && parent>0; i++ )
		{
			if ( parent==id || !HasObject(parent) ) return false;
			parent=Item(parent).Parent;
		}
		return parent<=0;
	}
	public Player Viewer()
	{
		var owner=GetComponentInParent<Ownable>();
		return owner.IsValid() && owner.Owner!=null ? Player.FindForConnection(owner.Owner) : null;
	}
	public Vector3 ToWorld( Vector2 pos )
	{
		var relative=(pos-Min)/(Max-Min);
		if ( this is SWGraphicsEmitter e )
			return e.Center + e.Plane * new Vector3( (0.5f-relative.y)*e.Width, (0.5f-relative.x)*e.Width, 0f );
		if ( ScreenFace==null ) return WorldPosition;
		var face=ScreenFace.Face;
		return WorldTransform.PointToWorld(ScreenFace.Center+new Vector3((0.5f-relative.y)*face.x,(0.5f-relative.x)*face.y,0));
	}
	public Vector2 Project( Player viewer, Vector3 target, int direction )
	{
		if ( !viewer.IsValid() ) return new Vector2(-1,-1);
		if ( this is SWGraphicsEmitter e )
		{
			var from = e.Plane.Inverse * (viewer.EyeTransform.Position - e.Center);
			var delta = e.Plane.Inverse * (target - viewer.EyeTransform.Position);
			if ( MathF.Abs(delta.z) < 0.00001f || direction * from.z / delta.z > 0f ) return new Vector2(-8191,-8191);
			var hit = from - delta * (from.z/delta.z);
			return Min + (Max-Min) * new Vector2(0.5f-hit.y/e.Width,0.5f-hit.x/e.Width);
		}
		var eye=WorldTransform.PointToLocal(viewer.EyeTransform.Position);
		var ray=WorldTransform.PointToLocal(target)-eye;
		if ( MathF.Abs(ray.z)<0.00001f ) return new Vector2(-8191,-8191);
		if ( ScreenFace==null ) return new Vector2(-8191,-8191);
		float t=(ScreenFace.Center.z-eye.z)/ray.z;
		if ( direction!=0 && t*direction<0 ) return new Vector2(-8191,-8191);
		var point=eye+ray*t-ScreenFace.Center;
		return Min+(Max-Min)*new Vector2(0.5f-point.y/ScreenFace.Face.y,0.5f-point.x/ScreenFace.Face.x);
	}
	public Vector2 Cursor( Player player )
	{
		if ( !player.IsValid() ) return new Vector2(-1,-1);
		return Project(player,player.EyeTransform.Position+player.EyeTransform.Forward*4096f,1);
	}

	Vector2 Position( SWFigure f )
	{
		if ( f.Kind!=15 ) return f.Pos;
		var target=f.Target.IsValid()?f.Target.WorldTransform.PointToWorld(f.Point):f.Point;
		return Project(Viewer(),target,f.Direction);
	}
	public Vector3 Pose( SWFigure item )
	{
		var pos=Position(item);
		float angle=item.Angle;
		int parent=item.Parent;
		for ( int depth=0; depth<Limit && HasObject(parent); depth++ )
		{
			var f=Item(parent);
			pos=Position(f)+SWFigure.Rotate(pos,f.Angle);
			angle+=f.Angle;
			parent=f.Parent;
		}
		if ( parent==-1 ) pos+=Cursor(Viewer());
		return new Vector3(pos.x,pos.y,angle);
	}
	public void Unparent( SWFigure f )
	{
		var pose=Pose(f);
		var pos=new Vector2(pose.x,pose.y);
		if ( f.Kind==7 ) f.Size+=pos-f.Pos;
		f.Pos=pos;
		f.Angle=pose.z;
		f.Parent=0;
		Dirty=true;
	}

	public SWDrawing Snapshot()
	{
		var copy=new SWDrawing();
		copy.Min=Min; copy.Max=Max; copy.TopLeft=TopLeft; copy.Filter=Filter;
		foreach ( int id in Order ) copy.Items.Add(Item(id).Copy());
		return copy;
	}
	public void Restore( SWDrawing copy, bool checkLimits = false )
	{
		// Reject an entire saved frame before clearing. Cancellation can always
		// roll back to the last publication, even after the host lowers limits.
		if ( checkLimits )
		{
			int max = SWLimits.Get("egp_objects");
			int vertices = SWLimits.Get("egp_vertices");
			foreach ( var item in copy.Items )
				if ( item.Id>max || item.Vertices.Count>vertices ) return;
		}
		Clear();
		Min=copy.Min; Max=copy.Max; TopLeft=copy.TopLeft; Filter=copy.Filter;
		foreach ( var original in copy.Items )
		{
			var f=original.Copy();
			_items[f.Id]=f;
			Order.Add(f.Id);
			if ( f.Source.IsValid() && SharesOwner(f.Source) && f.Source!=GameObject ) Sources[f.Id]=f.Source;
			else f.Source=null;
		}
	}
	SWDrawing _published;
	public void Cancel( SW2Chip writer )
	{
		if ( _mixed || _writer!=writer ) return;
		if ( _published==null ) Clear();
		else Restore(_published);
		Dirty=false;
	}
	protected override void Step( float dt )
	{
		_next-=dt;
		if ( _next>0 || (!Dirty && !_tracking && Frame!="") ) return;
		_next=0.1f;
		_tracking=false;
		var parts=new List<string>();
		parts.Add(SWGraphicPaint.Header(Min,Max));
		foreach ( int id in Order )
		{
			var f=Item(id);
			if ( f.Parent==-1 || f.Kind==15 ) _tracking=true;
			if ( f.Kind!=15 && !f.Hidden ) parts.Add(f.Encode(Pose(f)));
		}
		string frame=string.Join("",parts);
		if ( frame!=Frame ) Submit(frame);
		_writer=null;
		if ( Dirty ) { _published=Snapshot(); Revision++; }
		Dirty=false;
	}
	protected override void Paint( Bitmap bitmap, string previous ) { _paint.Draw(this,bitmap); }
	string _painted;
	protected override void OnUpdate()
	{
		// Source pixels can change without changes to the receiving geometry.
		// Read the most recent bitmap, never recurse into another screen's Paint.
		_sourceRefresh-=Time.Delta;
		bool linked=Sources.Count>0;
		bool refresh = linked!=_hadSources || (linked && _sourceRefresh<=0);
		if ( refresh )
		{
			_hadSources=linked;
			_sourceRefresh=0.1f;
			Invalidate();
		}
		if ( this is SWGraphicsHud || this is SWGraphicsEmitter )
		{
			bool created = _paint.Projection(this);
			if ( _paint.Projecting && (created || _painted != Frame || refresh) )
			{
				_paint.Draw( this, null );
				_painted = Frame;
			}
			return;
		}
		base.OnUpdate();
		_paint.UpdateHud(this);
	}
	protected override void OnDisabled()
	{
		_paint.Release();
		base.OnDisabled();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts(p);
		p.Reference("EGP");
		if ( p.Pulse("Clear") ) { BeginWrite(null); Clear(); }
	}
}

public sealed class SWDrawing
{
	public Vector2 Min;
	public Vector2 Max;
	public bool TopLeft;
	public int Filter;
	public List<SWFigure> Items = new List<SWFigure>();
}

// Keep specializations together with the canvas base during script loading.
[Title( "Wire EGP HUD" ), Icon( "dashboard" )]
public sealed class SWGraphicsHud : SWGraphics
{
	public override string DeviceName => "EGP HUD";
	[Property, ClientEditable] public bool ShowOwner { get; set; } = true;
	[Property, ClientEditable] public bool AllowGuests { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public string Occupants { get; set; } = "";
	SWViewers _viewers = new SWViewers();
	bool _toggle;
	float _poll;
	public void Toggle() { _toggle = !_toggle; }
	public bool Visible()
	{
		bool owner = SpawnOwner() != null && SpawnOwner() == Connection.Local;
		return SWViewers.Local( Occupants ) || (owner ? ShowOwner != _toggle : AllowGuests && _toggle);
	}
	protected override Component CreateAdapter()
	{
		var use = GameObject.AddComponent<SWHudUse>( false );
		use.Device = this;
		return use;
	}
	protected override void Step( float dt )
	{
		_poll -= dt;
		if ( _poll <= 0f ) { _poll = 0.1f; Occupants = _viewers.Occupants( this ); }
		base.Step( dt );
	}
	protected override void DefinePorts( SWPorts p ) { base.DefinePorts( p ); _viewers.Ports( p ); }
}

[Title( "Wire EGP Emitter" ), Icon( "cast" )]
public sealed class SWGraphicsEmitter : SWGraphics
{
	public override string DeviceName => "EGP Emitter";
	public SWVectorSource Position, Angle;
	float _scale = 1f;
	[Sync( SyncFlags.FromHost )] public Vector3 Offset { get; set; }
	[Sync( SyncFlags.FromHost )] public Rotation Orientation { get; set; } = Rotation.Identity;
	[Sync( SyncFlags.FromHost )] public float Width { get; set; } = 128f;
	public Vector3 Center => WorldTransform.PointToWorld( Offset + Vector3.Up * 4f );
	public Rotation Plane => WorldRotation * Orientation;
	protected override void Step( float dt )
	{
		Offset = SWAngleGate.ClampAxes( SWVectorSource.Read(Position), -Vector3.One * 150f, Vector3.One * 150f );
		var a = SWVectorSource.Read( Angle );
		Orientation = Rotation.From( a.x, a.y, a.z );
		Width = Wired("Scale") ? 128f * SWMath.Limit( _scale, 0.04f, 2f ) : 128f;
		base.Step( dt );
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "Scale" ) ) _scale = p.Value;
		if ( p.Link( "Position", SWLink.Vector ) ) Position = p.Source as SWVectorSource;
		if ( p.Link( "Angle", SWLink.Vector ) ) Angle = p.Source as SWVectorSource;
	}
}
