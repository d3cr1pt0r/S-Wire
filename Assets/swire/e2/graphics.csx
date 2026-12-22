// Each chip owns its snapshots and subscriptions. A stored wirelink never
// grants write permission by itself, even after an ownership transfer.
public sealed class SW2Graphics
{
	Dictionary<string,SWDrawing> _frames=new Dictionary<string,SWDrawing>();
	Dictionary<SWEgpCanvas,int> _subscriptions=new Dictionary<SWEgpCanvas,int>();
	HashSet<SWEgpCanvas> _pending=new HashSet<SWEgpCanvas>();
	SWEgpCanvas _clock;
	int Rate => SWLimits.Get("egp_bytes");
	float _bytes=262144;
	static Vector2 XY( Vector3 v ) => new Vector2(v.x,v.y);
	static SW2Value V( Vector2 v ) => SW2Value.Vector(new Vector3(v.x,v.y,0),"2");
	static SW2Value N( float n ) => SW2Value.Number(n);
	static int ByteValue( float n ) => Math.Clamp((int)n,0,255);
	static SW2Value Handle( SWEgpCanvas screen, int id )
	{
		var value=SW2Value.Zero("o");
		if ( screen.HasObject(id) ) { value.Link=screen; value.N=id; }
		return value;
	}
	static void Append( SW2Value array, SW2Value value )
	{
		array.Items.Store(array.Items.Keys.Count.ToString(),value,true);
	}

	// Keep connection callbacks inside the listener's ordinary execution budget.
	List<SW2HudEvent> _changes = new List<SW2HudEvent>();
	public void HudChanged( SWGraphicsHud hud, GameObject player, bool state )
	{
		if ( _changes.Count<32 ) _changes.Add(new SW2HudEvent { Screen=hud, Player=player, Connected=state });
	}

	public void Events( SW2Runtime vm )
	{
		int rate=Rate;
		_bytes=Math.Min(rate,_bytes+rate*vm.Delta);
		if ( !SWLimits.On("ext_Graphics") ) { _changes.Clear(); return; }
		foreach ( var change in _changes )
		{
			var link=SW2Value.Zero("w");
			link.Link=change.Screen;
			vm.Fire("OnEgpHudConnect","",link,change.Connected?1:0,SW2Value.Entity(change.Player));
		}
		_changes.Clear();
		if ( _pending.Count>0 ) _pending.RemoveWhere(s=>!s.IsValid() || !s.Dirty);
		if ( _subscriptions.Count==0 ) return;
		var screens=new List<SWEgpCanvas>(_subscriptions.Keys);
		foreach ( var s in screens )
		{
			if ( !s.IsValid() ) { _subscriptions.Remove(s); continue; }
			if ( s.Revision==_subscriptions[s] ) continue;
			_subscriptions[s]=s.Revision;
			_clock=s;
			vm.Fire("OnEgpQueue");
			_clock=null;
		}
	}

	SW2Value Queue( SW2World world, string name, SW2Value a )
	{
		bool clock=_clock.IsValid();
		if ( name=="egpQueue" ) return N(_pending.Count);
		if ( name=="egpQueueClk" ) return SW2Math.B(clock && (a==null || a.Link==_clock || a.Object==_clock.GameObject));
		if ( name=="egpQueueScreen" ) return SW2Value.Entity(clock?_clock.GameObject:null);
		if ( name=="egpQueueScreenWirelink" )
		{
			var result=SW2Value.Zero("w");
			result.Link=_clock;
			return result;
		}
		var user=clock?world.OwnedBy(world.Chip.GameObject):null;
		if ( name=="egpQueuePlayer" ) return SW2Value.Entity(user);
		if ( name=="egpQueueClkPly" ) return SW2Math.B(user.IsValid() && a.Object==user);
		int count=_pending.Count;
		foreach ( var screen in _pending )
			if ( screen.IsValid() && screen.Dirty && world.Writable(screen.GameObject) && screen.AcceptsWriteFrom(world.Chip) ) screen.Cancel(world.Chip);
		_pending.Clear();
		return N(count>0?1:0);
	}

	SW2Value Query( SWEgpCanvas s, string name, SW2Value[] args, SW2Value zero )
	{
		var b=args[1];
		int id=(int)b.N;
		var f=s.Item(id);
		if ( name=="egpNumObjects" ) return N(s.Order.Count);
		if ( name=="egpToWorld" ) return SW2Math.V(s.ToWorld(XY(b.V)));
		if ( name=="egpCursor" ) return V(s.Cursor(b.Object.IsValid()?b.Object.GetComponent<Player>():null));
		if ( name=="egpOrigin" ) return V((s.Min+s.Max)*0.5f);
		if ( name=="egpSize" && f==null ) return V(new Vector2(MathF.Abs(s.Max.x-s.Min.x),MathF.Abs(s.Max.y-s.Min.y)));
		if ( name=="egpConnectedUsers" )
		{
			if ( s is SWGraphicsHud hud )
			{
				foreach ( var user in hud.Users )
				{
					var player=Player.FindForConnection(user);
					if ( player.IsValid() ) Append(zero,SW2Value.Entity(player.GameObject));
				}
				return zero;
			}
			var viewer=s.Viewer();
			if ( s.Overlay && viewer.IsValid() ) Append(zero,SW2Value.Entity(viewer.GameObject));
			return zero;
		}
		if ( name=="egpObjectIndexes" || name=="egpObjectTypes" )
		{
			foreach ( int slot in s.Order ) Append(zero,name=="egpObjectIndexes"?N(slot):SW2Value.Text(s.Item(slot).Type));
			return zero;
		}
		if ( f==null || (b.Kind=="o" && b.Link!=s) ) return zero;
		if ( name=="egpVisible" ) return SW2Math.B(!f.Hidden);
		if ( name=="egpParentObject" ) return Handle(s,f.Parent);
		if ( name=="egpPosAng" ) return SW2Math.V(new Vector3(f.Pos.x,f.Pos.y,f.Angle));
		if ( name=="egpString" ) return SW2Value.Text(f.Type+"["+id+"]");
		if ( name=="egpHasObject" ) return N(1);
		if ( name=="egpObject" ) return Handle(s,id);
		if ( name=="egpObjectType" ) return SW2Value.Text(f.Type);
		if ( name=="egpSize" ) return V(f.Size);
		if ( name=="egpPos" ) return V(f.Pos);
		if ( name=="egpAngle" ) return N(f.Angle);
		if ( name=="egpTrackerParent" ) return SW2Value.Entity(f.Target);
		if ( name=="egpColor" ) return SW2Math.V(f.Color);
		if ( name=="egpColor4" ) return SW2Value.Vector(f.Color,"4",f.Alpha);
		if ( name=="egpMaterial" ) return SW2Value.Text(f.Material>0?SWGraphicPaint.Materials[f.Material]:"");
		if ( name=="egpGlobalPos" ) return SW2Math.V(s.Pose(f));
		if ( name=="egpObjectContainsPoint" )
		{
			var pose=s.Pose(f);
			return SW2Math.B(f.Contains(SWFigure.Rotate(XY(args[2].V)-XY(pose),-pose.z)));
		}
		if ( name=="egpVertices" || name=="egpGlobalVertices" )
		{
			var pose=name=="egpGlobalVertices"?s.Pose(f):new Vector3(f.Pos.x,f.Pos.y,f.Angle);
			foreach ( var point in f.Vertices ) Append(zero,V(XY(pose)+SWFigure.Rotate(point,pose.z)));
			return zero;
		}
		return N(s.Option(id,name));
	}

	List<Vector2> Vertices( SW2Value[] args, string types )
	{
		var points=new List<Vector2>();
		int max=SWLimits.Get("egp_vertices");
		if ( types=="wnr" )
		{
			foreach ( var p in args[2].Items.Values )
			{
				if ( points.Count>=max ) break;
				if ( p.Kind=="2" || p.Kind=="4" ) points.Add(XY(p.V));
			}
		}
		else for ( int i=2; i<types.Length && points.Count<max; i++ ) points.Add(XY(args[i].V));
		return points;
	}

	SW2Value Create( SWEgpCanvas s, string name, SW2Value[] args, string types, int id )
	{
		if ( name=="egpCopy" ) { s.Copy(id,(int)args[2].N); return Handle(s,id); }
		string type=name.Substring(3);
		if ( type=="Triangle" ) type="Poly";
		if ( type=="TriangleOutline" ) type="PolyOutline";
		int kind=Array.IndexOf(SWFigure.Types,type);
		if ( kind<1 ) return SW2Value.Zero("o");
		List<Vector2> points=null;
		if ( kind>=8 && kind<=10 )
		{
			points=Vertices(args,types);
			if ( points.Count<(kind==10?2:3) ) return SW2Value.Zero("o");
		}
		var f=s.Make(id,kind);
		if ( f==null ) return SW2Value.Zero("o");
		if ( points!=null ) f.Points(points);
		else if ( f.IsText )
		{
			f.Text=SWText.Clip(args[2].S,256);
			f.Pos=XY(args[3].V);
			if ( kind==14 ) f.Size=XY(args[4].V);
		}
		else if ( kind==15 )
		{
			f.Point=args[2].V;
			f.Direction=Math.Sign(args[3].N);
		}
		else
		{
			f.Pos=XY(args[2].V);
			f.Size=XY(args[3].V);
			if ( s.TopLeft && (kind==1 || kind==2 || kind==5 || kind==6) ) f.Pos+=f.Size*0.5f;
		}
		return Handle(s,id);
	}

	static void Modify( SWEgpCanvas screen, SWFigure f, SW2Collection changes )
	{
		if ( f==null || changes==null ) return;
		screen.Dirty=true;
		for ( int i=0; i<changes.Keys.Count; i++ )
		{
			string key=changes.Keys[i];
			var value=changes.Values[i];
			if ( value.Kind=="s" )
			{
				if ( key=="text" && f.IsText ) f.Text=SWText.Clip(value.S,256);
				if ( key=="font" ) f.Font=Math.Max(0,Array.IndexOf(SWGraphicPaint.Fonts,value.S));
				if ( key=="material" )
				{
					f.Material=Math.Max(0,Array.IndexOf(SWGraphicPaint.Materials,value.S));
					f.Source=null; screen.Sources.Remove(f.Id);
				}
			}
			if ( value.Kind!="n" ) continue;
			float n=value.N;
			switch ( key )
			{
				case "x": if ( f.Kind==15 ) f.Point.x=n; else f.Pos.x=n; break;
				case "y": if ( f.Kind==15 ) f.Point.y=n; else f.Pos.y=n; break;
				case "z": f.Point.z=n; break;
				case "x2": case "w": f.Size.x=n; break;
				case "y2": case "h": f.Size.y=n; break;
				case "r": f.Color.x=ByteValue(n); break;
				case "g": f.Color.y=ByteValue(n); break;
				case "b": f.Color.z=ByteValue(n); break;
				case "a": f.Alpha=ByteValue(n); break;
				case "size": f.Stroke=Math.Clamp((int)n,1,f.Kind==11 || f.Kind==12?360:128); break;
				case "angle": f.Angle=n%360; break;
				case "fidelity": f.Fidelity=Math.Clamp((int)n,3,180); break;
				case "radius": f.Radius=ByteValue(n); break;
				case "valign": f.V=Math.Clamp((int)n,0,2); break;
				case "halign": f.H=Math.Clamp((int)n,0,2); break;
			}
		}
	}

	public SW2Value Run( SW2World world, SW2Signature sig, SW2Value[] args, SW2Runtime vm )
	{
		var a=args[0];
		string name=sig.Name;
		string types=sig.Args;
		if ( sig.GraphicsOp!=null )
		{
			// Expand object.method(x) to screen.operation(index,x) in the
			// transient argument scratchpad. Never mutate the caller's values.
			for ( int i=types.Length; i>0; i-- ) args[i]=args[i-1];
			if ( types.Length==1 ) args[2]=N(0);
			name=sig.GraphicsOp;
			types="wn"+types.Substring(1);
		}
		var b=args[1];
		var c=args[2];
		var zero=SW2Value.Zero(sig.Result);
		if ( name=="egpScrSize" || name=="egpScrW" || name=="egpScrH" )
		{
			var player=types!="" && a.Object.IsValid() ? a.Object.GetComponent<Player>() : null;
			var user=types=="" ? world.Creator() : player.IsValid() && player.Scene==world.Chip.Scene ? player.Network.Owner : null;
			var size=world.Chip.Scene.GetSystem<SWEgpViews>().Size(user);
			return name=="egpScrSize" ? V(size) : N(name=="egpScrW"?size.x:size.y);
		}
		_bytes=Math.Min(_bytes,Rate);
		if ( name=="egpMaxObjects" ) return N(SWLimits.Get("egp_objects"));
		if ( name=="egpMaxUmsgPerSecond" ) return N(Rate);
		if ( name=="egpBytesLeft" ) return N(_bytes);
		if ( name=="egpCanSendUmsg" ) return SW2Math.B(_bytes>=64);
		if ( name.StartsWith("egpQueue") || name=="egpClearQueue" ) return Queue(world,name,types==""?null:a);
		var s=a.Link as SWEgpCanvas;
		if ( !s.IsValid() || !s.Active || s.Scene!=world.Chip.Scene ) return zero;
		if ( b.Kind=="o" && (b.Link!=s || !s.HasObject((int)b.N)) ) return zero;
		if ( c.Kind=="o" && (c.Link!=s || !s.HasObject((int)c.N)) ) return zero;
		if ( name=="egpSize" && types=="wn" && !s.HasObject((int)b.N) ) return V(new Vector2(-1,-1));
		if ( sig.Result!="-" && (sig.Result!="o" || name=="egpObject" || name=="egpParentObject") ) return Query(s,name,args,zero);
		if ( !world.Writable(s.GameObject) || !s.AcceptsWriteFrom(world.Chip) ) return zero;
		if ( s is SWGraphicsHud hud && (name=="egpHudEnable" || name=="egpHudToggle") )
		{
			hud.RequestFromChip(world.Creator(),name=="egpHudToggle",b.N!=0);
			return zero;
		}
		if ( name=="egpRunOnQueue" )
		{
			if ( b.N==0 ) _subscriptions.Remove(s);
			else if ( _subscriptions.Count<16 ) _subscriptions[s]=s.Revision;
			return zero;
		}
		int cost=32+c.S.Length*2+types.Length*4;
		if ( c.Items!=null ) cost+=4*c.Items.Values.Count;
		if ( _bytes<cost || (_pending.Count>=16 && !_pending.Contains(s)) ) return zero;
		_bytes-=cost;
		_pending.Add(s);
		s.BeginWrite(world.Chip);
		int id=(int)b.N;
		int n=(int)c.N;
		if ( name=="egpModify" )
		{
			Modify(s,s.Item(id),c.Items);
			return a;
		}
		if ( name=="egpCopy" && sig.Result=="-" ) { s.Copy(id,n); return zero; }
		if ( sig.Result=="o" ) return Create(s,name,args,types,id);
		if ( name=="egpClear" ) s.Clear();
		else if ( name=="egpRemove" ) s.Remove(id);
		else if ( name=="egpSaveFrame" || name=="egpLoadFrame" )
		{
			string key=SWText.Clip(b.Kind=="s"?b.S:b.N.ToString(),64);
			if ( name=="egpSaveFrame" )
			{
				if ( _frames.Count<8 || _frames.ContainsKey(key) ) _frames[key]=s.Snapshot();
			}
			else if ( _frames.ContainsKey(key) ) s.Restore(_frames[key],true);
		}
		else if ( name=="egpGlobalFiltering" )
		{
			s.Filter=Math.Clamp(id,0,3);
			foreach ( int slot in s.Order ) s.Item(slot).Filter=s.Filter;
			s.Dirty=true;
		}
		else if ( name=="egpDrawTopLeft" ) s.TopLeft=b.N!=0;
		else if ( name=="egpHudToggle" || name=="egpHudEnable" ) s.Overlay=name=="egpHudToggle"?!s.Overlay:b.N!=0;
		else if ( name=="egpResolution" || name=="egpScale" )
		{
			var min=name=="egpScale"?new Vector2(b.V.x,c.V.x):XY(b.V);
			var max=name=="egpScale"?new Vector2(b.V.y,c.V.y):XY(c.V);
			if ( MathF.Abs(min.x)<=8191 && MathF.Abs(min.y)<=8191 && MathF.Abs(max.x)<=8191 && MathF.Abs(max.y)<=8191 && MathF.Abs(max.x-min.x)>=1 && MathF.Abs(max.y-min.y)>=1 )
			{
				s.Min=min; s.Max=max; s.Dirty=true;
			}
		}
		else
		{
			var f=s.Item(id);
			if ( f==null ) return zero;
			s.Dirty=true;
			switch ( name )
			{
				case "egpHide": f.Hidden=true; break;
				case "egpDraw": f.Hidden=false; break;
				case "egpSetVertices":
					if ( f.Polygon )
					{
						var points=Vertices(args,types);
						if ( points.Count>=(f.Kind==10?2:3) ) f.Points(points);
					}
					break;
				case "egpPos":
					if ( c.Kind=="n" )
					{
						f.Pos=new Vector2(c.N,args[3].N);
						if ( types.Length==5 ) f.Angle=args[4].N%360;
						if ( types.Length==6 ) f.Size=new Vector2(args[4].N,args[5].N);
					}
					else if ( f.Kind==15 ) f.Point=c.V;
					else f.Pos=XY(c.V);
					break;
				case "egpSize":
					if ( types=="wnnn" ) f.Size=new Vector2(c.N,args[3].N);
					else if ( c.Kind=="2" ) f.Size=XY(c.V);
					else f.Stroke=Math.Clamp(n,1,f.Kind==11 || f.Kind==12?360:128);
					break;
				case "egpAngle":
					if ( types=="wn22n" ) { f.Angle=args[4].N%360; f.Pos=XY(c.V)+SWFigure.Rotate(XY(args[3].V),f.Angle); }
					else f.Angle=c.N%360;
					break;
				case "egpColor":
					var v=c.Kind=="n"?new Vector3(c.N,args[3].N,args[4].N):c.V;
					f.Color=new Vector3(ByteValue(v.x),ByteValue(v.y),ByteValue(v.z));
					if ( c.Kind=="4" || types.Length==6 ) f.Alpha=ByteValue(c.Kind=="4"?c.N:args[5].N);
					break;
				case "egpAlpha": f.Alpha=ByteValue(c.N); break;
				case "egpRadius": f.Radius=ByteValue(c.N); break;
				case "egpFidelity": f.Fidelity=Math.Clamp(n,3,180); break;
				case "egpSetText":
					if ( f.IsText ) f.Text=SWText.Clip(c.S,256);
					if ( types=="wnssn" )
					{
						f.Font=Math.Max(0,Array.IndexOf(SWGraphicPaint.Fonts,args[3].S));
						f.Stroke=Math.Clamp((int)args[4].N,1,128);
					}
					break;
				case "egpFont":
					f.Font=Math.Max(0,Array.IndexOf(SWGraphicPaint.Fonts,c.S));
					if ( types.Length==4 ) f.Stroke=Math.Clamp((int)args[3].N,1,128);
					break;
				case "egpAlign":
					f.H=Math.Clamp(n,0,2);
					if ( types.Length==4 ) f.V=Math.Clamp((int)args[3].N,0,2);
					break;
				case "egpFiltering": f.Filter=Math.Clamp(n,0,3); break;
				case "egpMaterial":
					f.Material=Math.Max(0,Array.IndexOf(SWGraphicPaint.Materials,c.S));
					f.Source=null; s.Sources.Remove(id);
					break;
				case "egpMaterialFromScreen":
					if ( c.Object.IsValid() && c.Object!=s.GameObject && s.SharesOwner(c.Object) && world.Writable(c.Object) &&
						(c.Object.GetComponent<SWCanvas>().IsValid() || c.Object.GetComponent<SWDigital>().IsValid() || c.Object.GetComponent<SWConsole>().IsValid()) )
					{
						f.Material=0; f.Source=c.Object; s.Sources[id]=c.Object;
					}
					break;
				case "egpOrder": case "egpOrderAbove": case "egpOrderBelow": s.Reorder(id,name,n); break;
				case "egpParent":
					if ( types=="wne" ) { if ( f.Kind==15 && c.Object.IsValid() && c.Object.Scene==s.Scene ) f.Target=c.Object; }
					else if ( (types!="woo" || (b.Link==s && c.Link==s)) && n>0 && s.CanParent(id,n) ) f.Parent=n;
					break;
				case "egpParentToCursor": f.Parent=-1; break;
				case "egpUnParent": s.Unparent(f); f.Target=null; break;
				case "egpAddVertices":
					if ( f.Polygon ) foreach ( var p in Vertices(args,types) )
						if ( f.Vertices.Count<SWLimits.Get("egp_vertices") ) f.Vertices.Add(p-f.Pos);
					break;
			}
		}
		return zero;
	}
}

public sealed class SW2HudEvent
{
	public SWGraphicsHud Screen;
	public GameObject Player;
	public bool Connected;
}
