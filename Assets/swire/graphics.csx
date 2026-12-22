// Retained graphics are authored and resolved on the host. Clients receive a
// complete ordered frame, so late joins never depend on past E2 commands.
public class SWEgpCanvas : SWCanvas
{
	public const int Limit = 128;
	[Property, ClientEditable, Title( "Freeze on placement" )] public bool Freeze { get; set; } = true;
	protected override int TextureWidth => 512;
	protected override int TextureHeight => 512;
	public List<int> Order = new List<int>();
	SWFigure[] _items = new SWFigure[Limit+1];
	public Vector2 Min;
	public Vector2 Max = new Vector2(512,512);
	public bool TopLeft;
	// Wiremod defaults to anisotropic filtering on the physical display.
	int _filter=-1;
	[Sync( SyncFlags.FromHost )]
	public int Filter
	{
		get => _filter<0 ? (this is SWGraphics ? 3 : 0) : _filter;
		set => _filter=value;
	}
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
		if ( this is SWGraphicsHud hud ) return hud.ProjectHud(target);
		var eye=viewer.EyeTransform.Position;
		return Intersect(eye,target-eye,direction,false,Min,Max);
	}
	public virtual Vector2 Intersect( Vector3 eye, Vector3 ray, int direction, bool cursor, Vector2 min, Vector2 max )
	{
		var miss=cursor ? min-Vector2.One : new Vector2(-8191,-8191);
		if ( ScreenFace==null ) return miss;
		var origin=WorldTransform.PointToLocal(eye);
		var delta=(WorldRotation.Inverse*ray)/WorldScale;
		if ( MathF.Abs(delta.z)<0.00001f || cursor && delta.z>=0 ) return miss;
		float t=(ScreenFace.Center.z-origin.z)/delta.z;
		if ( t<0 || !cursor && (t-1)*direction<0 ) return miss;
		var point=origin+delta*t-ScreenFace.Center;
		var uv=new Vector2(0.5f-point.y/ScreenFace.Face.y,0.5f-point.x/ScreenFace.Face.x);
		if ( cursor && (uv.x<0 || uv.x>1 || uv.y<0 || uv.y>1) ) return miss;
		return min+(max-min)*uv;
	}
	public Vector2 Cursor( Player player )
	{
		if ( !player.IsValid() || this is SWGraphicsHud ) return Min-Vector2.One;
		return Intersect(player.EyeTransform.Position,player.EyeTransform.Forward,0,true,Min,Max);
	}

	public Vector2 Position( SWFigure f )
	{
		if ( f.Kind!=15 ) return f.Pos;
		var target=f.Target.IsValid()?f.Target.WorldTransform.PointToWorld(f.Point):f.Point;
		return Project(Viewer(),target,f.Direction);
	}
	public Vector3 Pose( SWFigure item ) => ResolvePose(item,false);
	// A projected child travels relative to its tracker. The host still resolves
	// parenting and E2 queries, but each viewer supplies their own eye ray.
	public Vector3 ResolvePose( SWFigure item, bool projected )
	{
		if ( projected ) item.Anchor=0;
		var pos=Position(item);
		float angle=item.Angle;
		int parent=item.Parent;
		for ( int depth=0; depth<Limit && HasObject(parent); depth++ )
		{
			var f=Item(parent);
			if ( projected && f.Kind==15 )
			{
				item.Anchor=f.Id;
				pos=SWFigure.Rotate(pos,f.Angle);
			}
			else pos=Position(f)+SWFigure.Rotate(pos,f.Angle);
			angle+=f.Angle;
			parent=f.Parent;
		}
		if ( parent==-1 && projected ) item.Anchor=-1;
		else if ( parent==-1 ) pos+=Cursor(Viewer());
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
	GameObject _pendingUser, _user;
	public override GameObject EntityAt( int slot ) => slot==1 && _user.IsValid() ? _user : null;
	protected override Component CreateAdapter()
	{
		var use = GameObject.AddComponent<SWHudUse>( false );
		use.Device = this;
		return use;
	}
	[Rpc.Host]
	public void RequestUse( Player player )
	{
		if ( Rpc.Caller==null || !Active || !player.IsValid() || player.Network.Owner != Rpc.Caller || player.Scene != Scene ) return;
		var eye = player.EyeTransform;
		// The edge of a large panel can be in reach even when its center is not.
		if ( !(this is SWGraphics) && (WorldPosition-eye.Position).Length>192f ) return;
		var hit = Scene.Trace.FromTo(eye.Position,eye.Position+eye.Forward*192f).IgnoreGameObjectHierarchy(player.GameObject).Run();
		if ( hit.GameObject == GameObject ) Used(player);
	}
	protected virtual void Used( Player player ) { _pendingUser = player.GameObject; }
	protected override void ReleaseOutputs() { _pendingUser = _user = null; }

	protected override void Step( float dt )
	{
		_user = _pendingUser;
		_pendingUser = null;
		// Moving a target changes only its world point. Each client projects it
		// against its own camera without publishing a new drawing.
		if ( !(this is SWGraphicsEmitter) )
		{
			_next-=dt;
			if ( this is SWGraphics && !Dirty && Frame!="" )
			{
				if ( _used.Count>0 ) UpdateTargets();
				return;
			}
			if ( _next>0 ) return;
			_next=0.1f;
		}
		if ( !Dirty && Frame!="" ) { UpdateTargets(); return; }
		var parts=new List<string>();
		parts.Add(SWGraphicPaint.Header(Min,Max));
		foreach ( int id in Order )
		{
			var f=Item(id);
			if ( f.Kind!=15 && !f.Hidden ) parts.Add(f.Encode(ResolvePose(f,true)));
		}
		PublishView();
		// The startup art is client-only and never counts as chip objects.
		string frame=!(this is SWGraphicsHud) && !Dirty && Revision==0 && Order.Count==0 ? "home" : string.Join("",parts);
		if ( frame!=Frame ) Submit(frame);
		_writer=null;
		if ( Dirty ) { _published=Snapshot(); Revision++; }
		Dirty=false;
	}
	protected override void Paint( Bitmap bitmap, string previous ) { _paint.Draw(this,bitmap); }
	string _painted;
	bool _transparent;
	int _sampling=-1;
	public void ReloadDrawing()
	{
		_paint.Release();
		_painted = null;
		ReleaseSurface();
	}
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
		var screen=this as SWGraphics;
		if ( screen==null )
		{
			if ( this is SWGraphicsEmitter && !SWEmitterOptions.Current().DrawEmitters )
			{
				if ( _paint.Projecting ) ReloadDrawing();
				return;
			}
			bool created = _paint.Projection(this);
			if ( _paint.Projecting && UpdateView() ) refresh=true;
			if ( _paint.Projecting && (created || _painted != Frame || refresh) )
			{
				_paint.Draw( this, null );
				_painted = Frame;
			}
			return;
		}
		if ( UpdateView() || _transparent!=screen.Transparent ) Invalidate();
		_transparent=screen.Transparent;
		if ( Lens.IsValid() && _sampling!=Filter )
		{
			_sampling=Filter;
			Lens.Attributes.Set("PointSampling",Filter<=1 ? 1f : 0f);
		}
		_paint.UpdateHud(this);
		base.OnUpdate();
	}
	protected override void OnDisabled()
	{
		_paint.Release();
		base.OnDisabled();
	}
	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts(p);
		if ( !(this is SWGraphicsHud) ) p.Reference("User",SWLink.Entity,1);
		if ( !ExposeWirelink ) p.Reference("Wirelink",SWLink.Wire);
		p.Reference("EGP");
		if ( p.Pulse("Clear") ) { BeginWrite(null); Clear(); }
	}

	[Sync( SyncFlags.FromHost )] public NetDictionary<int,Vector4> Targets { get; set; } = new NetDictionary<int,Vector4>();
	Dictionary<int,Vector2> _projected = new Dictionary<int,Vector2>();
	HashSet<int> _used = new HashSet<int>();
	public void PublishView()
	{
		_used.Clear();
		foreach ( int id in Order )
		{
			var child = Item(id);
			if ( !child.Hidden && child.Kind!=15 && child.Anchor!=0 ) _used.Add(child.Anchor);
		}
		UpdateTargets();
		if ( Targets.Count>_used.Count )
			foreach ( int key in Targets.Keys.ToList() ) if ( !_used.Contains(key) ) Targets.Remove(key);
	}

	public void UpdateTargets()
	{
		foreach ( int key in _used )
		{
			var data = Vector4.Zero;
			if ( key>0 )
			{
				var f = Item(key);
				if ( f==null ) continue;
				var point = f.Target.IsValid() ? f.Target.WorldTransform.PointToWorld(f.Point) : f.Point;
				data = new Vector4(point.x,point.y,point.z,f.Direction);
			}
			if ( !Targets.ContainsKey(key) || Targets[key]!=data ) Targets[key]=data;
		}
	}

	public bool UpdateView()
	{
		bool changed = _projected.Count!=Targets.Count;
		if ( changed ) _projected.Clear();
		if ( Targets.Count==0 || Frame.Length<4 ) return changed;
		var min = new Vector2(Frame[0]-10000,Frame[1]-10000);
		var max = new Vector2(Frame[2]-10000,Frame[3]-10000);
		var camera = Scene.Camera;
		foreach ( var pair in Targets )
		{
			var pos = new Vector2(-8191,-8191);
			if ( camera.IsValid() )
			{
				var target = pair.Value;
				var eye = camera.WorldPosition;
				var point = new Vector3(target.x,target.y,target.z);
				if ( this is SWGraphicsHud hud )
					pos = pair.Key<0 ? new Vector2(-1,-1) : hud.ProjectHud(point);
				else
				{
					var ray = pair.Key<0 ? camera.WorldRotation.Forward : point-eye;
					// Cursor parents follow the local player's aim, including in third person.
					if ( pair.Key<0 && this is SWGraphics && Connection.Local!=null )
					{
						var viewer=Player.FindForConnection(Connection.Local);
						if ( viewer.IsValid() && viewer.Scene==Scene )
						{
							eye=viewer.EyeTransform.Position;
							ray=viewer.EyeTransform.Forward;
						}
					}
					pos = Intersect(eye,ray,(int)target.w,pair.Key<0,min,max);
				}
			}
			if ( !_projected.ContainsKey(pair.Key) || (_projected[pair.Key]-pos).LengthSquared>=0.0625f )
			{
				_projected[pair.Key]=pos;
				changed=true;
			}
		}
		return changed;
	}

	public bool ProjectChild( SWFigure child )
	{
		if ( child.Anchor==0 ) return true;
		if ( !Targets.ContainsKey(child.Anchor) || !_projected.ContainsKey(child.Anchor) ) return false;
		var pos = _projected[child.Anchor];
		if ( pos.x==-8191 && pos.y==-8191 ) return false;
		child.Pos+=pos;
		return true;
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
[Icon( "draw" ), Title( "Wire Graphics Screen" )]
public sealed class SWGraphics : SWEgpCanvas
{
	public override string DeviceName => "Graphics";
	[Property, ClientEditable, Title( "Create flat to surface" )] public bool CreateFlat { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Transparent background" )] public bool Transparent { get; set; }
}

// A single viewport report per client covers all chips and HUDs in this scene.
public sealed class SWEgpViews : GameObjectSystem
{
	public SWEgpViews( Scene scene ) : base(scene) {}
	Dictionary<Connection,Vector2> _sizes = new Dictionary<Connection,Vector2>();
	Dictionary<Connection,float> _next = new Dictionary<Connection,float>();
	Dictionary<Connection,float> _nextUse = new Dictionary<Connection,float>();
	Vector2 _sent;
	float _report, _clean;

	public static Vector2 Viewport() => new Vector2(Screen.Width,Screen.Height);
	public void Update( SWDevice device )
	{
		if ( !Game.IsPlaying || Scene!=Game.ActiveScene || Time.Now<_report || !device.GameObject.Network.Active ) return;
		_report=Time.Now+0.25f;
		if ( Networking.IsHost )
		{
			if ( Time.Now<_clean ) return;
			_clean=Time.Now+2;
			foreach ( var c in _sizes.Keys.ToList() ) if ( !Connection.All.Contains(c) ) _sizes.Remove(c);
			foreach ( var c in _next.Keys.ToList() ) if ( !Connection.All.Contains(c) ) _next.Remove(c);
			foreach ( var c in _nextUse.Keys.ToList() ) if ( !Connection.All.Contains(c) ) _nextUse.Remove(c);
			return;
		}
		var size=Viewport();
		if ( size==_sent || size.x<=0 || size.y<=0 ) return;
		_sent=size;
		device.ReportEgpSize((int)size.x,(int)size.y);
	}
	public void Report( Connection caller, int width, int height )
	{
		if ( caller!=null && width>0 && height>0 && width<=16384 && height<=16384 )
			_sizes[caller]=new Vector2(width,height);
	}
	public Vector2 Size( Connection player )
	{
		if ( player!=null && player==Connection.Local && !Networking.IsDedicatedServer ) return Viewport();
		return player!=null && _sizes.ContainsKey(player) ? _sizes[player] : new Vector2(-1,-1);
	}
	// An E2 loop must never consume the player's own Use cooldown.
	public bool Admit( Connection player, bool use=false )
	{
		var times=use ? _nextUse : _next;
		if ( player==null || times.ContainsKey(player) && Time.Now<times[player] ) return false;
		times[player]=Time.Now+0.1f;
		return true;
	}
}

[Title( "Wire EGP HUD" ), Icon( "dashboard" )]
public sealed class SWGraphicsHud : SWEgpCanvas
{
	public override string DeviceName => "EGP HUD";
	[Property, ClientEditable, Title( "Show owner on placement" )] public bool ShowOwner { get; set; }
	[Property, ClientEditable, Title( "Allow guests to use" )] public bool AllowGuests { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public bool Scaled { get; set; }
	[Sync( SyncFlags.FromHost )] public string Viewers { get; set; } = "";
	public HashSet<Connection> Users = new HashSet<Connection>();
	HashSet<Connection> _drivers = new HashSet<Connection>();
	HashSet<Connection> _sample = new HashSet<Connection>();
	// Only the owner can issue an E2 write. Never transfer a pending
	// request to a new owner if the HUD changes hands between ticks.
	Connection _requester;
	bool _enable;
	List<Connection> _expired=new List<Connection>();
	SWViewers _legacy = new SWViewers();
	SWDevice _vehicles;
	bool _show, _visible;
	Connection _owner;
	float _poll;

	public bool Visible() => SWViewers.Local(Viewers);
	public void SetViewer( Connection user, bool state )
	{
		if ( !Networking.IsHost || user==null || !Active && state ) return;
		if ( state ? !Users.Add(user) : !Users.Remove(user) ) return;
		Viewers=Users.Count==0 ? "" : "|" + string.Join("|",Users.Select(x=>x.Id.ToString())) + "|";
		if ( !SWLimits.On("ext_Graphics") ) return;
		var player=Player.FindForConnection(user);
		foreach ( var chip in Scene.GetAllComponents<SW2Chip>() )
			if ( chip.Active && chip.Machine!=null && chip.Problem=="" && chip.Machine.Program.Methods.ContainsKey("OnEgpHudConnect") )
				chip.World.Links.Graphics.HudChanged(this,player.IsValid()?player.GameObject:null,state);
	}
	// Defer chip requests to a host step so a handler cannot reenter the VM.
	public void RequestFromChip( Connection user, bool toggle, bool enabled )
	{
		if ( !Networking.IsHost || user==null || user!=SpawnOwner() || !Scene.GetSystem<SWEgpViews>().Admit(user) ) return;
		_requester=user;
		_enable=toggle ? !Users.Contains(user) : enabled;
	}
	[Rpc.Host]
	public void Disconnect()
	{
		if ( Rpc.Caller==null ) return;
		if ( Rpc.Caller==_requester ) _requester=null;
		SetViewer(Rpc.Caller,false);
	}
	protected override void Used( Player player )
	{
		var user=player.Network.Owner;
		if ( !AllowGuests && user!=SpawnOwner() && !Users.Contains(user) ) return;
		if ( !Scene.GetSystem<SWEgpViews>().Admit(user,true) ) return;
		if ( user==_requester ) _requester=null;
		SetViewer(user,!Users.Contains(user));
	}
	protected override void OnUpdate()
	{
		Scene.GetSystem<SWEgpViews>().Update(this);
		bool visible=Visible();
		if ( visible!=_visible && Game.IsPlaying && Scene==Game.ActiveScene && SWEgpHudOptions.Current().Notifications )
			Notices.AddNotice("info",visible?"EGP HUD connected. Disconnect all in the EGP HUD tool.":"EGP HUD disconnected.",3f);
		_visible=visible;
		base.OnUpdate();
	}
	public Vector2 CanvasSize => Scaled ? new Vector2(512,512) : SWEgpViews.Viewport();
	public Vector2 ProjectHud( Vector3 target )
	{
		var camera=Scene.Camera;
		if ( !camera.IsValid() || camera.WorldRotation.Forward.Dot(target-camera.WorldPosition)<=0 ) return new Vector2(-8191,-8191);
		return camera.PointToScreenNormal(target)*CanvasSize;
	}

	// Direct chairs win. For a body in a contraption, choose the accessible
	// seat nearest the HUD. Bound the walk and never cross a map attachment.
	public GameObject Chair( GameObject obj )
	{
		if ( !CanChange(obj) ) return null;
		var chair=obj.GetComponentInParent<BaseChair>();
		if ( chair.IsValid() ) return CanChange(chair.GameObject) ? chair.GameObject : null;
		var body=obj.GetComponentInParent<Rigidbody>();
		var start=body.IsValid() ? body.GameObject : obj;
		var pending=new List<GameObject> { start };
		GameObject best=null;
		float distance=float.MaxValue;
		int remaining=256;
		for ( int i=0; i<pending.Count; i++ )
		{
			var current=pending[i];
			foreach ( var candidate in current.GetComponentsInChildren<BaseChair>() )
			{
				float d=(candidate.WorldPosition-WorldPosition).LengthSquared;
				if ( d>=distance || !CanChange(candidate.GameObject) ) continue;
				distance=d;
				best=candidate.GameObject;
			}
			var rb=current.GetComponent<Rigidbody>();
			if ( !rb.IsValid() || remaining<=0 ) continue;
			foreach ( var joint in rb.Joints )
			{
				if ( --remaining<0 || pending.Count>=64 ) break;
				if ( !joint.IsValid() || !joint.Active || joint.IsBroken ) continue;
				foreach ( var end in new GameObject[] { joint.Object1,joint.Object2 } )
				{
					if ( !end.IsValid() ) continue;
					var other=end.GetComponentInParent<Rigidbody>();
					if ( other.IsValid() && !pending.Contains(other.GameObject) && CanChange(other.GameObject) )
						pending.Add(other.GameObject);
				}
			}
		}
		return best;
	}

	public bool LinkVehicle( GameObject obj )
	{
		if ( !Networking.IsHost || DirectLinks!=null && DirectLinks.Count>=128 ) return false;
		var chair=Chair(obj);
		if ( !chair.IsValid() ) return false;
		if ( DirectLinks==null ) DirectLinks=new List<GameObject>();
		if ( DirectLinks.Contains(chair) ) return false;
		DirectLinks.Add(chair);
		return true;
	}

	// Reference cables deliver the provider once. Sample its contents and
	// apply additions on changes so an unchanged array cannot undo an unlink.
	List<GameObject> _lastVehicles=new List<GameObject>();
	List<GameObject> _incoming=new List<GameObject>();
	void SampleVehicles()
	{
		if ( !_vehicles.IsValid() || !_vehicles.Active ) { _lastVehicles.Clear(); return; }
		_incoming.Clear();
		if ( _vehicles is SWArray array )
		{
			if ( array.ArrayValue!=null )
				foreach ( var item in array.ArrayValue.Items.Values )
					if ( item.Kind=="e" && item.Object.IsValid() && _incoming.Count<128 ) _incoming.Add(item.Object);
		}
		else
		{
			var list=_vehicles.Entities;
			for ( int i=0; list!=null && i<list.Count && i<128; i++ )
				if ( list[i].IsValid() ) _incoming.Add(list[i]);
		}
		if ( _lastVehicles.SequenceEqual(_incoming) ) return;
		bool added=false;
		foreach ( var obj in _incoming ) if ( LinkVehicle(obj) ) added=true;
		var old=_lastVehicles;
		_lastVehicles=_incoming;
		_incoming=old;
		if ( added && GameObject.Network.Active ) GameObject.Network.Refresh();
	}
	void SampleUsers()
	{
		var owner=SpawnOwner();
		if ( _owner!=owner || _show!=ShowOwner )
		{
			if ( _show && _owner!=owner ) SetViewer(_owner,false);
			if ( ShowOwner || _owner==owner ) SetViewer(owner,ShowOwner);
			_owner=owner;
			_show=ShowOwner;
		}
		SampleVehicles();
		_sample.Clear();
		_legacy.Collect(this,_sample);
		foreach ( var old in _drivers ) if ( !_sample.Contains(old) ) SetViewer(old,false);
		foreach ( var next in _sample ) if ( !_drivers.Contains(next) ) SetViewer(next,true);
		var swap=_drivers;
		_drivers=_sample;
		_sample=swap;
		foreach ( var user in Users )
			if ( !Connection.All.Contains(user) || !AllowGuests && user!=owner && !_drivers.Contains(user) ) _expired.Add(user);
		foreach ( var user in _expired ) SetViewer(user,false);
		_expired.Clear();
	}
	protected override void Step( float dt )
	{
		_poll-=dt;
		if ( _poll<=0 ) { _poll=0.1f; SampleUsers(); }
		if ( _requester!=null )
		{
			if ( _requester==SpawnOwner() && Connection.All.Contains(_requester) && SWLimits.On("ext_Graphics") ) SetViewer(_requester,_enable);
			_requester=null;
		}
		base.Step(dt);
	}
	protected override void ReleaseOutputs()
	{
		foreach ( var user in Users.ToList() ) SetViewer(user,false);
		_requester=null;
		_drivers.Clear();
		_sample.Clear();
		_owner=null;
		_visible=false;
		_show=false;
		_poll=0;
	}
	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Number("0 to 512") ) Scaled=p.Value!=0;
		if ( p.Link("Vehicles",SWLink.EntityList,false,false,true) )
		{
			_vehicles=p.Source as SWDevice;
			_lastVehicles.Clear();
			_incoming.Clear();
		}
		base.DefinePorts(p);
		_legacy.Ports(p);
	}
}

[Title( "Wire EGP Emitter" ), Icon( "cast" )]
public sealed class SWGraphicsEmitter : SWEgpCanvas
{
	public override string DeviceName => "EGP Emitter";
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Use render target" )] public bool UseRenderTarget { get; set; } = true;
	public SWVectorSource Position, Angle;
	float _scale = 1f;
	[Sync( SyncFlags.FromHost )] public Vector3 Offset { get; set; } = Vector3.Up * 71f;
	[Sync( SyncFlags.FromHost )] public Rotation Orientation { get; set; } = Rotation.From(0,0,90);
	[Sync( SyncFlags.FromHost )] public float Width { get; set; } = 128f;
	// Source draws along +X and -Y. SWWorldImage uses +X for up and -Y for right.
	public Rotation Plane => WorldRotation * Orientation * Rotation.FromYaw(90);
	public Vector3 Center
	{
		get
		{
			var origin = WorldTransform.PointToWorld( Offset );
			if ( UseRenderTarget ) return origin;
			// Direct 3D2D keeps a fixed top-left offset, even when rescaled.
			return origin + WorldRotation * new Vector3(-64,0,64) + (Plane.Right - Plane.Forward) * (Width * 0.5f);
		}
	}

	public override Vector2 Intersect( Vector3 eye, Vector3 ray, int direction, bool cursor, Vector2 min, Vector2 max )
	{
		var plane = Plane;
		float dot = plane.Up.Dot(ray);
		if ( MathF.Abs(dot)<0.00001f || cursor && dot>=0 ) return new Vector2(-8191,-8191);
		var relative = eye-Center;
		float t = -plane.Up.Dot(relative)/dot;
		if ( t<0 || !cursor && (t-1)*direction<0 ) return new Vector2(-8191,-8191);
		var hit = plane.Inverse * (relative + ray*t);
		return min + (max-min)*new Vector2(0.5f-hit.y/Width,0.5f-hit.x/Width);
	}

	protected override void Step( float dt )
	{
		if ( Wired("Position") ) Offset = SWAngleGate.ClampAxes( SWVectorSource.Read(Position), -Vector3.One * 150f, Vector3.One * 150f );
		if ( Wired("Angle") )
		{
			var a = SWVectorSource.Read( Angle );
			Orientation = Rotation.From( a.x, a.y, a.z );
		}
		Width = 128f * SWMath.Limit( _scale, 0.04f, 2f );
		base.Step( dt );
	}
	protected override void DefinePorts( SWPorts p )
	{
		if ( p.Number( "Scale" ) ) _scale = p.Value;
		if ( p.Link( "Position", SWLink.Vector ) )
		{
			Position = p.Source as SWVectorSource;
			if ( p.Releasing ) Offset = Vector3.Zero;
		}
		// Existing Vector and E2 angle cables use the vector transport.
		if ( p.Link( "Angle", SWLink.Angle, false, true ) )
		{
			Angle = p.Source as SWVectorSource;
			if ( p.Releasing ) Orientation = Rotation.Identity;
		}
		base.DefinePorts( p );
	}
}
