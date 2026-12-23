// The host leases a player's view to one controller at a time. Clients also
// serialize handover so a late disable cannot restore tags over a new view.
public sealed class SWCameraViews : GameObjectSystem
{
	public SWCameraViews( Scene scene ) : base(scene) {}
	Dictionary<Connection,SWCameraControl> _active = new Dictionary<Connection,SWCameraControl>();
	public SWCameraControl Local;

	// E2 can write the same numeric parent ID many times per tick. Resolve
	// at most one scene snapshot per tick, shared across controllers.
	float _handleTime=-1;
	Dictionary<int,GameObject> _handles=new Dictionary<int,GameObject>();
	public GameObject ResolveHandle( int id )
	{
		if ( _handleTime!=Time.Now )
		{
			_handleTime=Time.Now;
			_handles.Clear();
			foreach ( var item in Scene.GetAllObjects(false) )
			{
				if ( !SW2Connections.Visible(item) ) continue;
				int key=SWDevice.EntityNumber(item);
				// Reject ambiguous handles instead of silently choosing a parent.
				_handles[key]=_handles.ContainsKey(key) ? null : item;
			}
		}
		return _handles.ContainsKey(id) ? _handles[id] : null;
	}

	public bool Acquire( Connection user, SWCameraControl camera )
	{
		if ( _active.ContainsKey(user) && _active[user].IsValid() && _active[user].Active ) return _active[user]==camera;
		_active[user]=camera;
		return true;
	}
	public void Release( Connection user, SWCameraControl camera )
	{
		if ( _active.ContainsKey(user) && _active[user]==camera ) _active.Remove(user);
	}
}

public sealed class SWCameraOptions
{
	const string Path = "swire-camera.json";
	static readonly SWCameraOptions[] Local = new SWCameraOptions[1];
	float _speed=18;
	public static SWCameraOptions Current()
	{
		if ( Local[0]!=null ) return Local[0];
		var o=new SWCameraOptions();
		try { o._speed=Math.Clamp(FileSystem.Data.ReadJsonOrDefault<float>(Path,18f),4f,30f); }
		catch ( Exception ) { Log.Warning("Could not load camera smoothing."); }
		Local[0]=o;
		return o;
	}
	[Property, Title("Smooth speed for all my cameras"), Range(4,30), Step(0.1f)]
	public float Speed
	{
		get => _speed;
		set
		{
			_speed=SWMath.Limit(value,4,30);
			try { FileSystem.Data.WriteJson(Path,_speed); }
			catch ( Exception ) { Log.Warning("Camera smoothing changed for this session only."); }
		}
	}
}

public sealed class SWLeaveCamera : Sandbox.UI.Label
{
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		var camera=Game.ActiveScene.GetSystem<SWCameraViews>().Local;
		if ( camera.IsValid() ) camera.LeaveView();
	}
}

[Icon( "videocam" ), Title( "Wire Camera Controller" )]
public sealed class SWCameraControl : SWVectorSource
{
	public override string DeviceName => "Camera Controller";
	[Property, ClientEditable, Title( "Show owner when no seat is linked" )] public bool PlayerView { get; set; } = true;
	[Property, ClientEditable, Title( "Use parent-local coordinates" )] public bool ParentLocal { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Client movement" )] public bool ClientMovement { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Free movement (360°)" ), EnabledIf( "ClientMovement", true )] public bool FreeMove { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Move relative to parent" ), EnabledIf( "ClientMovement", true )] public bool LocalMove { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Mouse wheel zoom" ), EnabledIf( "ClientMovement", true )] public bool ClientZoom { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Auto unclip" )] public bool AutoUnclip { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable, Title( "Ignore water when unclipping" ), EnabledIf( "AutoUnclip", true )] public bool IgnoreWater { get; set; }
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool DrawPlayer { get; set; } = true;
	[Sync( SyncFlags.FromHost )]
	[Property, ClientEditable] public bool DrawParent { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public string Viewers { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public Vector3 ViewPosition { get; set; }
	[Sync( SyncFlags.FromHost )] public Rotation ViewRotation { get; set; } = Rotation.Identity;
	[Sync( SyncFlags.FromHost )] public GameObject ViewParent { get; set; }
	[Sync( SyncFlags.FromHost )] public float ViewFov { get; set; }
	[Sync( SyncFlags.FromHost )] public float Distance { get; set; }
	[Sync( SyncFlags.FromHost )] public float MaxDistance { get; set; } = 16000f;
	[Sync( SyncFlags.FromHost )] public bool UnRoll { get; set; }
	[Sync( SyncFlags.FromHost )] public int LinkState { get; set; }
	SWVectorSource _direction;
	SWDevice _parent, _filter, _vehicles;
	SWViewers _seats = new SWViewers();

	[Sync( SyncFlags.FromHost )] public bool Infrared { get; set; }
	ColorAdjustments _thermal;
	HighlightOutline _heat;
	List<GameObject> _warm = new List<GameObject>();
	float _rescan;

	// Only the current viewer gets the post effect. Own our components so
	// switching cameras never overwrites a map's colour grading.
	void ClearInfrared()
	{
		if ( _thermal.IsValid() ) _thermal.Destroy();
		if ( _heat.IsValid() ) _heat.Destroy();
		_thermal = null;
		_heat = null;
		_warm.Clear();
	}
	void UpdateInfrared( CameraComponent camera )
	{
		if ( !Infrared || !camera.IsValid() ) { ClearInfrared(); return; }
		if ( !_thermal.IsValid() || _thermal.GameObject != camera.GameObject || !_heat.IsValid() )
		{
			ClearInfrared();
			_thermal = camera.GameObject.AddComponent<ColorAdjustments>(false);
			_thermal.Flags |= ComponentFlags.NotNetworked | ComponentFlags.Hidden | ComponentFlags.NotSaved;
			_thermal.Saturation = 0f;
			_thermal.Contrast = 1.25f;
			_thermal.Enabled = true;
			_heat = ObjectHighlight.Create( GameObject );
			_rescan = 0f;
		}
		if ( Time.Now < _rescan ) return;
		_rescan = Time.Now + 0.25f;
		_warm.Clear();
		foreach ( var player in Scene.GetAllComponents<Player>() )
			if ( player.Active ) _warm.Add( player.GameObject );
		foreach ( var npc in Scene.GetAllComponents<BaseNpc>() )
			if ( npc.Active ) _warm.Add( npc.GameObject );
		foreach ( var prop in Scene.GetAllComponents<Prop>() )
		{
			if ( _warm.Count >= 128 ) break;
			if ( prop.Active && !prop.IsStatic ) _warm.Add( prop.GameObject );
		}
		ObjectHighlight.Show( _heat, _warm, new HighlightStyle( Color.White, Color.Transparent ) );
		_heat.InsideColor = new Color( 1f, 1f, 1f, 0.7f );
		_heat.InsideObscuredColor = Color.Transparent;
	}
	CameraComponent _camera;
	GameObject _hidden;
	List<SceneObject> _models=new List<SceneObject>();
	float _nextModels;
	bool _viewer, _first, _weapon, _moving;
	Rotation _smoothRot=Rotation.Identity, _orbit=Rotation.Identity;
	Vector3 _smoothPos;
	float _smoothDist, _zoom, _report;
	GameObject _smoothParent;
	void ShowParent()
	{
		foreach ( var model in _models )
			if ( model.IsValid() ) model.RenderingEnabled=true;
		_models.Clear();
		_hidden=null;
	}
	void Restore()
	{
		if ( _views!=null && _views.Local==this ) _views.Local=null;
		if ( _camera.IsValid() )
		{
			_camera.RenderExcludeTags.Set("viewer",_viewer);
			_camera.RenderExcludeTags.Set("firstperson",_first);
			_camera.RenderExcludeTags.Set("viewmodel",_weapon);
		}
		ShowParent();
		_camera=null;
		_moving=false;
		_zoom=0;
		ClearInfrared();
	}
	protected override void OnDisabled()
	{
		Restore();
		base.OnDisabled();
	}
	void DrawView( CameraComponent camera )
	{
		camera.RenderExcludeTags.Set("viewer",!DrawPlayer);
		camera.RenderExcludeTags.Add("firstperson");
		camera.RenderExcludeTags.Add("viewmodel");
		// SceneObjectTags is unavailable in Breen. Hide local render objects,
		// leaving the networked components and their physics untouched.
		var hide=!DrawParent && ViewParent.IsValid() ? ViewParent : null;
		if ( hide!=_hidden || !_hidden.IsValid() && _models.Count>0 )
		{
			ShowParent();
			_hidden=hide;
			_nextModels=0;
		}
		if ( hide.IsValid() && Time.Now>=_nextModels )
		{
			_nextModels=Time.Now+0.25f;
			foreach ( var model in hide.GetComponentsInChildren<ModelRenderer>() )
			{
				var obj=model.SceneObject;
				if ( !obj.IsValid() || !obj.RenderingEnabled || _models.Contains(obj) ) continue;
				_models.Add(obj);
			}
		}
		foreach ( var obj in _models ) if ( obj.IsValid() ) obj.RenderingEnabled=false;
		UpdateInfrared(camera);
	}
	public static Rotation FreeLook( Rotation look, Angles delta, Rotation horizon, bool unroll, float dt )
	{
		var diff=(look.Inverse*horizon).Angles();
		float roll=unroll ? diff.roll*(MathF.Abs(diff.yaw)>90 ? -1 : 1)*Math.Clamp(dt*4,0f,1f) : 0f;
		return look*Rotation.From(delta.pitch,delta.yaw,roll);
	}
	void Orbit( bool reset, float dt )
	{
		var player=Player.FindLocalPlayer();
		var eyes=player.IsValid() && player.Controller.IsValid() ? Rotation.From(player.Controller.EyeAngles) : Rotation.Identity;
		if ( reset ) { _orbit=eyes; _report=0; }
		bool seated=player.IsValid() && player.IsSeated;
		if ( FreeMove ) _orbit=FreeLook(_orbit,Input.AnalogLook,ViewParent.IsValid() && !LocalMove ? ViewParent.WorldRotation : Rotation.Identity,UnRoll,dt);
		else if ( seated )
		{
			var angle=_orbit.Angles();
			_orbit=Rotation.From(Math.Clamp(angle.pitch+Input.AnalogLook.pitch,-89f,89f),angle.yaw+Input.AnalogLook.yaw,0);
		}
		else _orbit=eyes;
		if ( Time.Now>=_report && GameObject.Network.Active && Viewers.StartsWith("|"+Connection.Local.Id.ToString()+"|") )
		{
			_report=Time.Now+0.05f;
			var a=_orbit.Angles();
			ReportLook(new Vector3(a.pitch,a.yaw,a.roll));
		}
		if ( !ClientZoom ) { _zoom=0; return; }
		float wheel=Input.MouseWheel.y;
		if ( wheel!=0 ) Sandbox.Inventory.ConsumeMouseWheel();
		float step=dt*100f*MathF.Max((MathF.Abs(Distance)+_zoom)/10f,10f);
		_zoom=Math.Clamp(_zoom-wheel*step,0f,MathF.Max(0f,MathF.Min(16000f-Distance,MaxDistance)));
	}
	protected override void OnPreRender()
	{
		if ( HousingRenderer.IsValid() ) HousingRenderer.Tint=LinkState==2 ? Color.Green : LinkState==1 ? new Color(1f,0.647f,0f) : Color.Red;
		if ( Scene!=Game.ActiveScene || !SWViewers.Local(Viewers) || !Scene.Camera.IsValid() )
		{
			if ( _moving || _camera!=null || _views!=null && _views.Local==this ) Restore();
			return;
		}
		if ( _views==null ) _views=Scene.GetSystem<SWCameraViews>();
		if ( _views.Local.IsValid() && _views.Local!=this ) return;
		var camera=Scene.Camera;
		bool reset=_camera!=camera;
		if ( reset )
		{
			Restore();
			_views.Local=this;
			_camera=camera;
			_viewer=camera.RenderExcludeTags.Has("viewer");
			_first=camera.RenderExcludeTags.Has("firstperson");
			_weapon=camera.RenderExcludeTags.Has("viewmodel");
		}
		if ( Input.Keyboard.Pressed("backspace") && !Mouse.Visible ) LeaveView();
		DrawView(camera);
		float dt=Time.Delta;
		float speed=SWCameraOptions.Current().Speed;
		float blend=Math.Clamp(dt*speed,0f,1f);
		float distance=Math.Clamp(Distance,-16000f,16000f);
		if ( reset || _smoothParent!=ViewParent || _moving!=ClientMovement )
		{
			_smoothParent=ViewParent;
			_smoothPos=ViewPosition;
			_smoothRot=ViewRotation;
			_smoothDist=distance;
		}
		Transform view;
		if ( ClientMovement )
		{
			Orbit(reset || !_moving,dt);
			_smoothDist+=(distance+_zoom-_smoothDist)*blend;
			view=Lens(ViewParent,ViewPosition,ViewRotation,_orbit,_smoothDist);
		}
		else
		{
			_zoom=0;
			var target=!ViewParent.IsValid() && AutoUnclip ? Unclip(WorldPosition,ViewPosition,null) : ViewPosition;
			_smoothPos+=(target-_smoothPos)*blend;
			_smoothRot=Rotation.Slerp(_smoothRot,ViewRotation,Math.Clamp(dt*(speed-2),0f,1f));
			view=ViewParent.IsValid() ? Lens(ViewParent,_smoothPos,_smoothRot,_orbit,distance) : new Transform(_smoothPos,_smoothRot);
		}
		_moving=ClientMovement;
		camera.WorldPosition=view.Position;
		camera.WorldRotation=view.Rotation;
		// Sandbox rebuilds the player's view and preference FOV each frame.
		if ( ViewFov>0 ) camera.FieldOfView=Screen.CreateVerticalFieldOfView(ViewFov,9f/16f);
	}

	public float Activated { get; set; }
	public float PosX { get; set; }
	public float PosY { get; set; }
	public float PosZ { get; set; }
	public float Pitch { get; set; }
	public float Yaw { get; set; }
	public float Roll { get; set; }
	public float FOV { get; set; }
	public CameraFeed Camera { get; set; }
	public SWVectorSource Position { get; set; }
	public SWVectorSource Angle { get; set; }
	public SWOutput On { get; set; } = new SWOutput();

	Vector3 _camPosition, _camDirection, _camAngles;
	public override Vector3 PositionAt( int slot ) => slot == 1 ? _camPosition : slot == 2 ? _camDirection : _camAngles;

	List<GameObject> _lastVehicles=new List<GameObject>(), _incoming=new List<GameObject>();
	bool _replace;
	void UpdateLinks()
	{
		if ( !_replace && !_vehicles.IsValid() ) return;
		SWChairLinks.EntitiesFrom(_vehicles,_incoming);
		if ( !_replace && _incoming.SequenceEqual(_lastVehicles) ) return;
		_replace=false;
		var old=_lastVehicles;
		_lastVehicles=_incoming;
		_incoming=old;
		DirectLinks=new List<GameObject>();
		foreach ( var item in _lastVehicles ) LinkVehicle(item);
		if ( GameObject.Network.Active ) GameObject.Network.Refresh();
	}
	HashSet<Connection> _candidates=new HashSet<Connection>(), _left=new HashSet<Connection>();
	List<Connection> _users=new List<Connection>();
	SWCameraViews _views;
	Rotation _look=Rotation.Identity;
	float _nextLook;
	bool _hasLook;
	void SyncUsers()
	{
		Viewers=_users.Count==0 ? "" : "|" + string.Join("|",_users.Select(x=>x.Id.ToString())) + "|";
		_hasLook=false;
		_nextLook=0;
		_nextOutput=0;
	}
	void UpdateUsers( bool linked )
	{
		_candidates.Clear();
		if ( Activated!=0 )
		{
			if ( linked ) _seats.Collect(this,_candidates);
			else if ( PlayerView )
			{
				var owner=SpawnOwner();
				if ( owner!=null ) _candidates.Add(owner);
			}
		}
		_left.IntersectWith(_candidates);
		if ( _candidates.Count==0 && _users.Count==0 ) return;
		if ( _views==null ) _views=Scene.GetSystem<SWCameraViews>();
		bool changed=false;
		for ( int i=_users.Count-1; i>=0; i-- )
		{
			var user=_users[i];
			if ( _candidates.Contains(user) && !_left.Contains(user) && Connection.All.Contains(user) ) continue;
			_views.Release(user,this);
			_users.RemoveAt(i);
			changed=true;
		}
		foreach ( var user in _candidates )
		{
			if ( _users.Contains(user) || _left.Contains(user) || !Connection.All.Contains(user) || !_views.Acquire(user,this) ) continue;
			_users.Add(user);
			changed=true;
		}
		if ( changed ) SyncUsers();
	}
	[Rpc.Host]
	public void LeaveView()
	{
		if ( !Networking.IsHost || Rpc.Caller==null || !_users.Contains(Rpc.Caller) ) return;
		_left.Add(Rpc.Caller);
	}
	// Only the first viewer supplies aim. The host derives position and does
	// all collision queries. Private zoom never changes a wire output.
	[Rpc.Host( NetFlags.Unreliable )]
	public void ReportLook( Vector3 angles )
	{
		if ( !Networking.IsHost || !ClientMovement || _users.Count==0 || Rpc.Caller!=_users[0] ||
			Time.Now<_nextLook || !(angles.Length<1000f) ) return;
		_nextLook=Time.Now+0.035f;
		_look=Rotation.From(angles.x,angles.y,angles.z);
		_hasLook=true;
	}

	// Capture world inputs in the parent's frame only when they change.
	// Re-localizing unchanged inputs every tick pins the view to the world.
	GameObject _cellParent, _frame;
	Vector3 _inputPos, _inputAngle, _inputDir, _localPos;
	Rotation _localRot=Rotation.Identity;
	bool _readyPose, _localMode, _directionWins;
	void UpdatePose()
	{
		var parent=_parent.IsValid() ? Resolve(_parent) : _cellParent;
		if ( !parent.IsValid() || parent.Scene!=Scene || parent==Scene || SW2World.IsWorld(parent) ) parent=null;
		var pos=Position.IsValid() ? Read(Position) : new Vector3(PosX,PosY,PosZ);
		var angle=Angle.IsValid() ? Read(Angle) : new Vector3(Pitch,Yaw,Roll);
		var dir=Read(_direction);
		bool reset=!_readyPose || _localMode!=ParentLocal;
		bool move=reset || pos!=_inputPos;
		bool turn=reset || angle!=_inputAngle || dir!=_inputDir;
		if ( reset || angle!=_inputAngle ) _directionWins=false;
		if ( reset || dir!=_inputDir ) _directionWins=dir.Length>0.001f;
		bool reframe=!ParentLocal && _frame!=parent;
		if ( reframe && _frame.IsValid() )
		{
			_localPos=_frame.WorldTransform.PointToWorld(_localPos);
			_localRot=_frame.WorldRotation*_localRot;
		}
		if ( move ) _localPos=pos;
		if ( turn ) _localRot=_directionWins ? Rotation.LookAt(dir) : Rotation.From(angle.x,angle.y,angle.z);
		if ( !ParentLocal && parent.IsValid() )
		{
			if ( move || reframe ) _localPos=parent.WorldTransform.PointToLocal(_localPos);
			if ( turn || reframe ) _localRot=parent.WorldRotation.Inverse*_localRot;
		}
		_frame=parent;
		_inputPos=pos;
		_inputAngle=angle;
		_inputDir=dir;
		_readyPose=true;
		_localMode=ParentLocal;
	}
	public Transform Lens( GameObject parent, Vector3 position, Rotation facing, Rotation look, float distance )
	{
		bool attached=parent.IsValid();
		var center=attached ? parent.WorldTransform.PointToWorld(position) : position;
		var rotation=ClientMovement ? look : facing;
		if ( attached && (!ClientMovement || LocalMove) ) rotation=parent.WorldRotation*rotation;
		var lens=center;
		if ( attached || ClientMovement ) lens-=rotation.Forward*distance;
		if ( AutoUnclip )
		{
			var start=ClientMovement ? center : attached ? parent.WorldPosition : WorldPosition;
			lens=Unclip(start,lens,parent);
		}
		return new Transform(lens,rotation);
	}
	Vector3 Unclip( Vector3 start, Vector3 goal, GameObject parent )
	{
		if ( start==goal ) return goal;
		var hull=Scene.Trace.FromTo(start,goal).Size(new Vector3(16f)).IgnoreGameObjectHierarchy(GameObject);
		if ( parent.IsValid() ) hull=hull.IgnoreGameObjectHierarchy(parent);
		var hit=hull.WithoutTags("water").Run();
		if ( !IgnoreWater )
		{
			var water=hull.WithTag("water").HitTriggers().Run();
			if ( water.Hit && (!hit.Hit || water.Distance<hit.Distance) ) hit=water;
		}
		return hit.Hit ? hit.EndPosition : goal;
	}

	GameObject _filterRoot;
	float _nextFilter, _nextOutput;
	List<GameObject> _assembly=new List<GameObject>(), _ignored=new List<GameObject>();
	Vector3 Aim( Transform view, CameraEntity camera )
	{
		var root=_frame.IsValid() ? _frame : GameObject;
		if ( root!=_filterRoot || Time.Now>=_nextFilter )
		{
			_filterRoot=root;
			_nextFilter=Time.Now+5;
			SWChairLinks.Assembly(root,_assembly,null);
		}
		var ray=Scene.Trace.FromTo(view.Position,view.Position+view.Forward*1000000f);
		foreach ( var obj in _assembly ) if ( obj.IsValid() ) ray=ray.IgnoreGameObjectHierarchy(obj);
		if ( camera.IsValid() ) ray=ray.IgnoreGameObjectHierarchy(camera.GameObject);
		SWChairLinks.EntitiesFrom(_filter,_ignored);
		foreach ( var item in _ignored ) ray=ray.IgnoreGameObjectHierarchy(item);
		var trace=ray.Run();
		SetTrace(trace.Hit ? trace.GameObject : null,trace.EndPosition,trace.Normal,trace.Distance);
		return trace.EndPosition;
	}
	void ClearView()
	{
		if ( ViewParent!=null ) ViewParent=null;
		if ( _views!=null ) foreach ( var user in _users ) _views.Release(user,this);
		_users.Clear();
		if ( Viewers!="" ) SyncUsers();
		_camPosition=_camDirection=_camAngles=Vector3.Zero;
		SetTrace(null,Vector3.Zero,Vector3.Zero,0f);
		_nextOutput=0;
		if ( On.Value!=0 ) { Send(On,0); _sampled=true; }
	}
	bool _sampled;
	protected override void Step( float dt )
	{
		_sampled=false;
		var hit=Calculate(dt);
		if ( _sampled || On.Value==0 && Sample!=Vector3.Zero ) Publish(hit);
	}
	public override Vector3 Calculate( float dt )
	{
		UpdateLinks();
		UpdatePose();
		bool linked=_seats.Linked || LinkedObject.IsValid();
		UpdateUsers(linked);
		var camera=Activated!=0 && Camera.IsValid() && CanChange(Camera.GameObject) ? Camera.GetComponent<CameraEntity>() : null;
		if ( _users.Count==0 && !camera.IsValid() )
		{
			LinkState=linked ? 1 : 0;
			ClearView();
			return Vector3.Zero;
		}
		if ( !ClientMovement ) _hasLook=false;
		if ( _users.Count==0 ) _look=_localRot;
		if ( ClientMovement && !_hasLook && _users.Count>0 )
		{
			var player=Player.FindForConnection(_users[0]);
			_look=player.IsValid() && player.Scene==Scene && player.Controller.IsValid() ? Rotation.From(player.Controller.EyeAngles) : Rotation.Identity;
		}
		var center=_frame.IsValid() ? _frame.WorldTransform.PointToWorld(_localPos) : _localPos;
		if ( !(center.Length<100000f) )
		{
			LinkState=linked ? 1 : 0;
			ClearView();
			return Vector3.Zero;
		}
		LinkState=2;
		ViewParent=_frame;
		ViewPosition=_localPos;
		ViewRotation=_localRot;
		ViewFov=SWMath.Limit(FOV,0,90);
		if ( On.Value==0 ) Send(On,1);
		_nextOutput-=dt;
		if ( !camera.IsValid() && _nextOutput>0.00001f ) return TracePosition;
		var view=Lens(_frame,_localPos,_localRot,_look,Math.Clamp(Distance,-16000f,16000f));
		if ( camera.IsValid() )
		{
			camera.Fov=FOV>0 ? SWMath.Limit(FOV,1,150) : 75f;
			camera.AlignView(view);
		}
		if ( _nextOutput>0.00001f ) return TracePosition;
		_nextOutput=0.1f;
		_sampled=true;
		_camPosition=view.Position;
		_camDirection=view.Forward;
		var angles=view.Rotation.Angles();
		_camAngles=new Vector3(angles.pitch,angles.yaw,angles.roll);
		return Aim(view,camera);
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
		ClearView();
		_left.Clear();
		_readyPose=false;
		_filterRoot=null;
		LinkState=0;
	}

	// Wiremod's write-only high speed ports. Use the same numeric ID
	// as Entity Probe. A wired Parent takes precedence over cell 2.
	public bool WriteCell( float address, float value )
	{
		if ( !Networking.IsHost || !float.IsFinite(value) || address<1 || address>22 || address!=(int)address ) return false;
		bool flag=value!=0;
		switch ( (int)address )
		{
			case 1: Activated=value; break;
			case 2:
				if ( value==0 ) { _cellParent=null; break; }
				if ( value<1 || value>16777216 || value!=(int)value ) return false;
				if ( _cellParent.IsValid() && EntityNumber(_cellParent)==value ) break;
				var candidate=Scene.GetSystem<SWCameraViews>().ResolveHandle((int)value);
				if ( !candidate.IsValid() ) return false;
				_cellParent=candidate;
				break;
			case 3: case 4: FOV=SWMath.Limit(value,0,90); break;
			case 5: Infrared=flag; break;
			case 6: PosX=value; break;
			case 7: PosY=value; break;
			case 8: PosZ=value; break;
			case 9: Distance=SWMath.Limit(value,-16000,16000); break;
			case 10: Pitch=value; break;
			case 11: Yaw=value; break;
			case 12: Roll=value; break;
			case 13: UnRoll=flag; break;
			case 14: if ( ParentLocal==flag ) return false; ParentLocal=flag; break;
			case 15: if ( ClientMovement==flag ) return false; ClientMovement=flag; break;
			case 16: if ( FreeMove==flag ) return false; FreeMove=flag; break;
			case 17: if ( LocalMove==flag ) return false; LocalMove=flag; break;
			case 18: if ( ClientZoom==flag ) return false; ClientZoom=flag; break;
			case 19: if ( AutoUnclip==flag ) return false; AutoUnclip=flag; break;
			case 20: if ( IgnoreWater==flag ) return false; IgnoreWater=flag; break;
			case 21: if ( DrawPlayer==flag ) return false; DrawPlayer=flag; break;
			case 22: if ( DrawParent==flag ) return false; DrawParent=flag; break;
		}
		return true;
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Link( "Seat", SWLink.Entity ) ) _seats.Seat=p.Source as SWDevice;
		if ( p.Link( "Vehicles", SWLink.EntityList, false, false, true ) ) { _vehicles=p.Source as SWDevice; _replace=true; }
		if ( p.Number( "Distance" ) ) Distance = SWMath.Limit( p.Value, -16000f, 16000f );
		if ( p.Number( "MaxDistance" ) ) MaxDistance = SWMath.Limit( p.Value, 0f, 32000f );
		if ( p.Number( "FLIR" ) ) Infrared = p.Value != 0f;
		if ( p.Number( "UnRoll" ) ) UnRoll = p.Value != 0f;
		if ( p.Link( "Direction", SWLink.Vector ) ) _direction = p.Source as SWVectorSource;
		if ( p.Link( "Parent", SWLink.Entity ) ) { _parent = p.Source as SWDevice; _cellParent=null; }
		if ( p.Link( "FilterEntities", SWLink.EntityList, false, false, true ) ) _filter = p.Source as SWDevice;
		if ( p.Number( "Activated" ) ) Activated = p.Value;
		if ( p.Number( "X" ) ) PosX = p.Value;
		if ( p.Number( "Y" ) ) PosY = p.Value;
		if ( p.Number( "Z" ) ) PosZ = p.Value;
		if ( p.Number( "Pitch" ) ) Pitch = p.Value;
		if ( p.Number( "Yaw" ) ) Yaw = p.Value;
		if ( p.Number( "Roll" ) ) Roll = p.Value;
		if ( p.Number( "FOV" ) ) FOV = p.Value;
		if ( p.Link( "Camera", SWLink.Video ) ) Camera = p.Source as CameraFeed;
		if ( p.Link( "Position", SWLink.Vector ) ) Position = p.Source as SWVectorSource;
		if ( p.Link( "Angle", SWLink.Angle, false, true ) ) Angle = p.Source as SWVectorSource;
		p.Output( "On", On );
		p.Reference( "HitPos", SWLink.Vector );
		p.Reference( "CamPos", SWLink.Vector, 1 );
		p.Reference( "CamDir", SWLink.Vector, 2 );
		p.Reference( "CamAng", SWLink.Angle, 3 );
		p.Reference( "Trace", SWLink.Ranger );
	}
}
