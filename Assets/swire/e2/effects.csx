// Owned resources only. Destroying or replacing a chip must never remove
// a placement weld, external object or another chip's constraint.
public sealed class SW2Effects
{
	public SW2World World;
	SW2Chip Chip => World.Chip;
	GameObject[] _holo = new GameObject[32];
	Connection[] _holoOwners = new Connection[32];
	List<GameObject> _props = new List<GameObject>();
	List<Joint> _joints = new List<Joint>();
	Dictionary<GameObject,Vector3> _moves = new Dictionary<GameObject,Vector3>();
	HashSet<GameObject> _looks = new HashSet<GameObject>();
	float[] _playing = new float[4];
	public void Update( float dt )
	{
		Chip.CreateDelay -= dt;
		Chip.AudioDelay -= dt;
		for ( int i = 0; i < 4; i++ )
			if ( _playing[i] > 0 && (_playing[i] -= dt) <= 0 ) Chip.Audio( i,"stop","",0f );
	}
	void Delete( GameObject obj )
	{
		if ( obj.IsValid() && Chip.SharesOwner( obj ) ) obj.Destroy();
	}
	void DeleteHolo( int index )
	{
		var obj = _holo[index];
		var creator = _holoOwners[index];
		_holo[index] = null;
		_holoOwners[index] = null;
		if ( !obj.IsValid() ) return;
		if ( !Chip.GameObject.IsDestroyed ) { Delete( obj ); return; }

		// During despawn the chip's Ownable is no longer discoverable.
		// Only remove a tracked hologram that still has its original owner.
		var owner = obj.GetComponentInParent<Ownable>();
		if ( creator == null ? owner == null : owner.IsValid() && owner.Owner == creator ) obj.Destroy();
	}
	void ClearObjects( bool holograms )
	{
		if ( holograms )
		{
			for ( int i = 0; i < _holo.Length; i++ ) DeleteHolo( i );
		}
		else
		{
			foreach ( var obj in _props ) Delete(obj);
			_props.Clear();
		}
	}
	void ClearSounds()
	{
		for ( int i = 0; i < 4; i++ )
		{
			if ( _playing[i] > 0 && Chip.IsValid() ) Chip.Audio( i,"stop","",0f );
			_playing[i] = 0f;
		}
	}
	public void Clear()
	{
		ClearSounds();
		foreach ( var obj in _moves.Keys )
		{
			if ( !World.Writable(obj) ) continue;
			var npc = obj.GetComponent<BaseNpc>();
			if ( npc.IsValid() && npc.Movement!=null && npc.Movement.MoveTarget==_moves[obj] ) npc.Movement.Stop();
		}
		_moves.Clear();
		foreach ( var obj in _looks )
		{
			if ( !World.Writable(obj) ) continue;
			var npc = obj.GetComponent<BaseNpc>();
			if ( npc.IsValid() && npc.Animation!=null ) npc.Animation.ClearLookTarget();
		}
		_looks.Clear();
		foreach ( var joint in _joints ) if ( joint.IsValid() ) RemoveJoint(joint);
		_joints.Clear();
		ClearObjects( true );
		ClearObjects( false );
	}
	public SW2Value Run( SW2Signature sig, SW2Value[] args, SW2Runtime vm )
	{
		string op = sig.Name.ToLower();
		if ( sig.Group == "Sound" ) return Audio( op,args,vm );
		if ( sig.Group == "Spawn" ) return Spawn( op,sig,args,vm );
		bool self = sig.Args[0]!='e';
		int count = sig.Args.Length;
		if ( self )
		{
			for ( int j=count; j>0; j-- ) args[j]=args[j-1];
			args[0]=SW2Value.Entity(Chip.GameObject);
			count++;
		}
		var obj = args[0].Object;
		var b = args[1];
		if ( op=="setcolor" )
		{
			if ( b.Kind=="n" ) b=SW2Value.Vector(new Vector3(b.N,args[2].N,args[3].N),count==5 ? "4" : "v",args[4].N);
			else if ( count==3 ) b=SW2Value.Vector(b.V,"4",args[2].N);
		}
		if ( !World.Writable(obj) ) return SW2Math.B(false);
		if ( sig.Group == "NPC" )
		{
			var npc = obj.GetComponent<BaseNpc>();
			if ( !npc.IsValid() || npc.IsProxy || vm.Stopping ) return SW2Math.B(false);
			if ( op=="npcstop" )
			{
				if ( npc.Movement!=null ) npc.Movement.Stop();
				if ( _looks.Remove(obj) && npc.Animation!=null ) npc.Animation.ClearLookTarget();
				_moves.Remove(obj);
				return SW2Math.B(true);
			}
			if ( !World.Nearby(b.V) ) return SW2Math.B(false);
			if ( op=="npcface" )
			{
				if ( npc.Animation==null || (_looks.Count>=16 && !_looks.Contains(obj)) ) return SW2Math.B(false);
				_looks.Add(obj);
				npc.Animation.SetLookTarget(b.V);
				return SW2Math.B(true);
			}
			if ( npc.Movement==null || (_moves.Count>=16 && !_moves.ContainsKey(obj)) ) return SW2Math.B(false);
			var mover = npc.Movement;
			mover.MoveTo(b.V,op=="npcgorun" ? mover.RunSpeed : mover.WalkSpeed);
			_moves[obj] = b.V;
			return SW2Math.B(true);
		}
		if ( b.Kind == "e" ) return SW2Math.B( JointAction( op,obj,b.Object,vm ) );
		if ( op == "setcolor" || op == "setalpha" || op == "propdraw" )
		{
			var model = obj.GetComponentInChildren<ModelRenderer>();
			if ( !model.IsValid() || !World.Writable(model.GameObject) ) return SW2Math.B(false);
			if ( op == "propdraw" ) model.Enabled = b.N != 0f;
			else if ( op == "setcolor" ) model.Tint = Tint( b.V,b.Kind == "4" ? Math.Clamp(b.N/255,0,1) : model.Tint.a );
			else model.Tint = model.Tint.WithAlpha( Math.Clamp(b.N/255f,0f,1f) );
			return SW2Math.B(true);
		}
		var body = obj.GetComponentInParent<Rigidbody>();
		if ( !body.IsValid() || body.IsProxy || !World.Writable(body.GameObject) ) return SW2Math.B(false);
		Vector3 safe = b.V.Clamp( -100000,100000 );
		switch ( op )
		{
			case "applyforce": body.ApplyForce( safe.ClampLength(100000f) ); break;
			case "applyoffsetforce":
				if ( !World.Nearby(args[2].V) ) return SW2Math.B(false);
				body.ApplyForceAt( args[2].V,safe.ClampLength(100000f) ); break;
			case "applyangforce": case "applytorque": body.ApplyTorque( safe.ClampLength(100000f) ); break;
			case "setmass": body.MassOverride = Math.Clamp(b.N,0.1f,10000f); break;
			case "propfreeze": body.MotionEnabled = b.N == 0f; break;
			case "propsleep": body.Sleeping = b.N != 0; break;
			case "setdrag": case "propdrag": body.LinearDamping = Math.Clamp(b.N,0,100); break;
			case "setlocalpos":
				if ( !World.Nearby(body.GameObject.Parent.IsValid() ? body.GameObject.Parent.WorldTransform.PointToWorld(b.V) : b.V) ) return SW2Math.B(false);
				body.LocalPosition = b.V; break;
			case "setlocalang": body.LocalRotation = SW2Math.Rot(b); break;
			case "propgravity": body.Gravity = b.N != 0f; break;
			case "setvelocityinstant": case "propsetvelocityinstant": case "setvelocity": case "propsetvelocity": body.Velocity = safe.ClampLength(2000f); break;
			case "setangvelocityinstant": case "propsetangvelocityinstant": case "setangvelocity": case "propsetangvelocity": body.AngularVelocity = safe.ClampLength(1800f)*(MathF.PI/180f); break;
			case "setpos":
				if ( !World.Nearby(b.V) ) return SW2Math.B(false);
				body.WorldPosition = b.V; break;
			case "setang": body.WorldRotation = SW2Math.Rot(b); break;
			default: return SW2Math.B(false);
		}
		return SW2Math.B(true);
	}
	// Only the chip's own transient welds use a disposable child. Older
	// hotloaded joints may still be on the physical object itself.
	bool WeldHost( Joint joint ) => joint is FixedJoint && joint.GameObject.Tags.Has("constraint") &&
		!joint.GameObject.GetComponent<Rigidbody>().IsValid();

	void RemoveJoint( Joint joint )
	{
		if ( WeldHost(joint) ) joint.GameObject.Destroy();
		else joint.Destroy();
	}

	bool JointAction( string op, GameObject a, GameObject b, SW2Runtime vm )
	{
		if ( a == b || !World.Writable(b) || !a.GetComponent<Rigidbody>().IsValid() || !b.GetComponent<Rigidbody>().IsValid() ) return false;
		for ( int i = _joints.Count-1; i >= 0; i-- )
		{
			var joint = _joints[i];
			if ( !joint.IsValid() ) { _joints.RemoveAt(i); continue; }
			var first = WeldHost(joint) ? joint.GameObject.Parent : joint.GameObject;
			if ( !(first == a && joint.Body == b || first == b && joint.Body == a) ) continue;
			if ( op == "constraintbreak" ) { RemoveJoint(joint); _joints.RemoveAt(i); }
			return true;
		}
		if ( vm.Stopping || op == "constraintbreak" || _joints.Count >= SWLimits.Get("constraints") || Chip.CreateDelay > 0f ) return false;
		Chip.CreateDelay = 0.1f;
		Joint link;
		if ( op == "axis" ) link = a.AddComponent<HingeJoint>();
		else if ( op == "ballsocket" ) link = a.AddComponent<BallJoint>();
		else if ( op == "rope" )
		{
			var spring = a.AddComponent<SpringJoint>();
			spring.MaxLength = (a.WorldPosition-b.WorldPosition).Length;
			link = spring;
		}
		else
		{
			// Sandbox Weld reload destroys the object hosting the joint.
			var anchor = new GameObject( true, "E2 weld" );
			anchor.Parent = a;
			anchor.LocalTransform = new Transform( Vector3.Zero, Rotation.Identity );
			anchor.Flags = GameObjectFlags.NotSaved;
			anchor.Tags.Add( "constraint" );
			link = anchor.AddComponent<FixedJoint>();
		}
		_joints.Add(link);
		link.Flags |= ComponentFlags.NotSaved;
		link.Attachment = Joint.AttachmentMode.LocalFrames;
		link.LocalFrame1 = new Transform( Vector3.Zero,Rotation.Identity );
		link.LocalFrame2 = Joint.GetBodyLocalFrame( b,op == "rope" ? b.WorldTransform : a.WorldTransform );
		link.Body = b;
		return true;
	}
	Color Tint( Vector3 rgb, float alpha )
	{
		var v = rgb.Clamp(0,255)/255f;
		return new Color( v.x,v.y,v.z,alpha );
	}
	string ModelPath( string name )
	{
		switch ( name.ToLower() )
		{
			case "sphere": case "models/dev/sphere.vmdl": return "models/dev/sphere.vmdl";
			case "cube": case "box": case "models/dev/box.vmdl": return "models/dev/box.vmdl";
		}
		return "";
	}
	SW2Value Spawn( string op, SW2Signature sig, SW2Value[] args, SW2Runtime vm )
	{
		var a = args[0];
		var b = args[1];
		int i = (int)a.N-1;
		bool index = i >= 0 && i < _holo.Length;
		var obj = index ? _holo[i] : null;
		bool ready = !vm.Stopping && Chip.CreateDelay <= 0f;
		switch ( op )
		{
			case "holomodellist":
				var models = SW2Value.Zero("r");
				models.Items.Store("0",SW2Value.Text("cube"),true);
				models.Items.Store("1",SW2Value.Text("sphere"),true);
				return models;
			case "holomaxamount": return SW2Math.N(SWLimits.Get("holos"));
			case "holoamount": case "holocancreate": case "holoremainingspawns":
				int used = Holograms();
				if ( op == "holoamount" ) return SW2Math.N(used);
				int left = Math.Max(0,SWLimits.Get("holos")-used);
				return SW2Math.N( op == "holocancreate" ? (ready && left > 0 ? 1 : 0) : left );
			case "propdeleteall": ClearObjects(false); return a;
			case "holodeleteall": ClearObjects(true); return a;
			case "holodelete": if ( index ) DeleteHolo(i); return a;
			case "propdelete": if ( !_props.Remove(a.Object) ) return SW2Math.B(false); Delete(a.Object); return SW2Math.B(true);
			case "propcancreate": PruneProps(); return SW2Math.B( ready && _props.Count < SWLimits.Get("props") );
		}
		if ( op == "holocreate" || op == "propspawn" )
		{
			bool prop = op == "propspawn";
			var pos = sig.Args.Length > 1 ? b.V : Chip.WorldPosition;
			string path = ModelPath( prop ? a.S : (sig.Args.Length == 6 ? args[5].S : "cube") );
			if ( prop ) PruneProps();
			if ( !ready || !World.Nearby(pos) || path == "" || (prop ? _props.Count >= SWLimits.Get("props") : !index) ) return SW2Value.Entity(null);
			if ( !prop && obj.IsValid() ) return SW2Value.Entity(obj);
			if ( !prop && Holograms() >= SWLimits.Get("holos") ) return SW2Value.Entity(null);
			Chip.CreateDelay = SWLimits.Get(prop ? "prop_ms" : "holo_ms") / 1000f;
			var made = new GameObject( false,prop ? "Wire prop" : "Wire hologram" );
			made.Flags = GameObjectFlags.NotSaved;
			made.WorldPosition = pos;
			var mesh = Model.Load(path);
			if ( prop )
			{
				// Sandbox counts props by component, including on the pre-spawn
				// candidate. The two allowed dev meshes have no physics hull.
				made.AddComponent<Prop>().Model = mesh;
				made.WorldRotation = SW2Math.Rot(args[2]);
				made.AddComponent<BoxCollider>().Scale = mesh.Bounds.Size;
				var body = made.AddComponent<Rigidbody>();
				body.MotionEnabled = args[3].N == 0f;
				body.EnableImpactDamage = false;
				body.MassOverride = 5f;
			}
			else
			{
				var model = made.AddComponent<ModelRenderer>();
				model.Model = mesh;
				if ( sig.Args.Length >= 3 ) made.WorldScale = args[2].V.Clamp(0.01f,SWLimits.Get("holo_scale"));
				if ( sig.Args.Length >= 4 ) made.WorldRotation = SW2Math.Rot(args[3]);
				if ( sig.Args.Length >= 5 ) model.Tint = Tint(args[4].V,args[4].Kind=="4" ? Math.Clamp(args[4].N/255f,0f,1f) : 1f);
			}
			var creator = World.Creator();
			if ( !SWSpawn.PublishGenerated( made, creator, path ) ) return SW2Value.Entity(null);
			if ( prop ) _props.Add(made);
			else
			{
				_holo[i] = made;
				_holoOwners[i] = creator;
			}
			return SW2Value.Entity(made);
		}
		if ( !obj.IsValid() || !World.Writable(obj) ) return SW2Value.Zero( sig.Result );
		var render = obj.GetComponent<ModelRenderer>();
		if ( !render.IsValid() ) return SW2Value.Zero( sig.Result );
		if ( sig.Args.Length == 1 )
		{
			if ( op == "hololocalpos" ) return SW2Math.V(obj.LocalPosition);
			if ( op == "hololocalang" ) return SW2Value.Vector(SW2Math.Ang(obj.LocalRotation),"a");
			if ( op == "holoscaleunits" ) return SW2Math.V(obj.WorldScale*render.Model.Bounds.Size);
			if ( op == "holopos" ) return SW2Math.V(obj.WorldPosition);
			if ( op == "holoscale" ) return SW2Math.V(obj.WorldScale);
			if ( op == "holoang" ) return SW2Value.Vector( SW2Math.Ang(obj.WorldRotation),"a" );
			if ( op == "holomodel" ) return SW2Value.Text(render.Model.Name);
			if ( op == "holocolor" ) return SW2Math.V( new Vector3(render.Tint.r,render.Tint.g,render.Tint.b)*255 );
			if ( op == "holoentity" ) return SW2Value.Entity(obj);
		}
		switch ( op )
		{
			case "holoreset":
				obj.Parent = null;
				obj.WorldTransform = new Transform(Chip.WorldPosition,Rotation.Identity);
				render.Model = Model.Load(ModelPath("cube"));
				render.Enabled = true;
				render.Tint = Color.White;
				break;
			case "hololocalang": obj.LocalRotation = SW2Math.Rot(b); break;
			case "hololocalpos": if ( World.Nearby(obj.Parent.IsValid() ? obj.Parent.WorldTransform.PointToWorld(b.V) : b.V) ) obj.LocalPosition = b.V; break;
			case "holoscaleunits": obj.WorldScale = (b.V/render.Model.Bounds.Size.Clamp(0.01f,10000f)).Clamp(0.01f,SWLimits.Get("holo_scale")); break;
			case "holopos": if ( World.Nearby(b.V) ) obj.WorldPosition = b.V; break;
			case "holoscale": obj.WorldScale = b.V.Clamp(0.01f,SWLimits.Get("holo_scale")); break;
			case "holoang": obj.WorldRotation = SW2Math.Rot(b); break;
			case "holocolor":
				float alpha = sig.Args.Length==3 ? args[2].N : (b.Kind=="4" ? b.N : render.Tint.a*255);
				render.Tint = Tint(b.V,Math.Clamp(alpha/255f,0,1)); break;
			case "holoalpha": render.Tint = render.Tint.WithAlpha(Math.Clamp(b.N/255,0,1)); break;
			case "holovisible": render.Enabled = b.N != 0; break;
			case "holomodel": if ( ModelPath(b.S) != "" ) render.Model = Model.Load(ModelPath(b.S)); break;
			case "holoparent":
				var parent = b.Kind=="e" ? b.Object : (b.N>=1 && b.N<=32 ? _holo[(int)b.N-1] : null);
				if ( World.Writable(parent) && parent.Root != obj.Root && (parent.Parent == null || parent.Parent == parent.Scene) ) obj.Parent = parent;
				break;
			case "holounparent": obj.Parent = null; break;
		}
		return a;
	}
	int Holograms()
	{
		int used = 0;
		foreach ( var h in _holo ) if ( h.IsValid() ) used++;
		return used;
	}
	void PruneProps()
	{
		for ( int i = _props.Count-1; i >= 0; i-- ) if ( !_props[i].IsValid() ) _props.RemoveAt(i);
	}
	SW2Value Audio( string op, SW2Value[] args, SW2Runtime vm )
	{
		int i = (int)args[0].N;
		if ( op == "soundpurge" ) ClearSounds();
		if ( i < 0 || i >= 4 ) return SW2Math.N(0);
		if ( op == "soundplaying" ) return SW2Math.B( _playing[i] > 0 );
		if ( op == "soundplay" && i < SWLimits.Get("sounds") && !vm.Stopping && Chip.AudioDelay <= 0f )
		{
			string path = args[2].S;
			if ( path != "sounds/flashlight/flashlight-on.sound" && path != "sounds/ui/ui.hover.sound" && path != "sounds/ui/ui.undo.sound" && path != "weapons/toolgun/sounds/shoot.sound" ) return args[0];
			Chip.AudioDelay = SWLimits.Get("sound_ms") / 1000f;
			_playing[i] = Math.Clamp( args[1].N <= 0f ? 5f : args[1].N,0.1f,30f );
			Chip.Audio( i,"play",path,0f );
		}
		else if ( _playing[i] > 0 && op != "soundplay" )
		{
			if ( op == "soundstop" ) _playing[i] = 0;
			Chip.Audio( i,op,"",args[1].N );
		}
		return args[0];
	}
}
