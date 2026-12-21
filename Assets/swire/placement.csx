// All placement modes share the same controls. The base mode places the sample board.
// Device-specific settings and prefab paths live in the generated tool catalog.
[HiddenToolMode]
[Title( "Wire Counting Board" ), Group( "Wire / Other" ), Icon( "memory" )]
public class SWPlacement : ToolMode, ICustomSettingsSheet
{
	public virtual string AssetPath => "swire/examples/demo.prefab";
	bool _attach;
	bool _configured;
	[Property, Title( "Attach to surface" )] public bool Attach
	{
		get => _configured ? _attach : !(this is SWPlacePlug || this is SWPlaceDataplug);
		set { _configured = true; _attach = value; }
	}
	// Use a fresh cookie so the former opt-in default cannot leave every tool loose.
	[Property, Title( "Attach to world" )] public bool MountToWorld { get; set; } = true;
	public virtual string ToolId => "SWPlacement";
	public virtual bool IsGate => false;
	public virtual int GateIndex { get; set; }
	public virtual string Settings() => "";
	public virtual SWDevice Match( GameObject obj ) => null;
	public virtual void Copy( SWDevice device )
	{
		if ( device.IsValid() ) CopyConfiguration( device );
	}
	public virtual int DefaultHousing => 0;
	public virtual float Depth => 28f;
	public virtual float Span => 40f;
	public override string Description => "A clock flashes an indicator and increments a counter. The screen mirrors its output.";
	public override string PrimaryAction => _updating ? "Update settings" : "Place";
	public override string SecondaryAction => _linking.IsValid() ? (_linking is SWClutch ? (_pairStart.IsValid() ? "Select second prop or map" : "Select first prop") : "Link or unlink target") :
		_canCopy ? (CanLink ? "Link target  ·  Shift + right-click copies" : "Copy settings") : null;
	public override string ReloadAction => _linking.IsValid() ? "Cancel or unlink" : CanLink && _canCopy ? "Clear links" + ModelHint : "Rotate 45°  ·  " + Angle + "°" + ModelHint;
	public override bool UseSnapGrid => true;
	[Property, Title( "Spawn angle" ), Range( -180, 180 ), Step( 15 )] public int Angle { get; set; }
	bool _updating;
	bool _canCopy;
	SWLine _ghost = new SWLine();
	[Property, Hide] public int Housing { get; set; }
	public int ModelId => SWModel.Select( Housing, DefaultHousing );
	protected string ModelHint => DefaultHousing == 0 ? "" : "   ·   Shift + R apply model";
	SWModel _preview;
	int _previewId;
	GameObject _digit;
	ModelRenderer[] _bars;
	public void BuildSettingsSheet( Sandbox.UI.Panel body )
	{
		if ( DefaultHousing != 0 )
		{
			var picker = body.AddChild<SWModelPicker>();
			picker.Bind(this);
		}
		// Pass serialized properties to avoid recursively rebuilding this custom sheet.
		var sheet = body.AddChild<UISheet>();
		sheet.Target = Game.TypeLibrary.GetSerializedObject(this).Where(x => UISheet.PropertiesAndButtons(x)).ToList();
		sheet.Rebuild();
	}
	protected void ClearPreview()
	{
		_ghost.Clear();
		if ( _preview != null ) _preview.Destroy();
		_preview = null;
		if ( _digit.IsValid() ) _digit.Destroy();
		_digit = null;
		_bars = null;
	}
	protected bool ApplySelectedModel()
	{
		if ( DefaultHousing == 0 || !Input.Down("run") || !Input.Pressed("reload") ) return false;
		var hit = TraceSelect();
		var device = hit.IsValid() && !hit.IsPlayer ? Match(hit.GameObject) : null;
		if ( !device.IsValid() ) return false;
		ClearPreview();
		ChangeModel(device,ModelId);
		return true;
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void ChangeModel( SWDevice device, int id )
	{
		if ( !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller || !device.IsValid() || device.Scene != Scene ) return;
		if ( DefaultHousing == 0 || Match(device.GameObject) != device || !CanTarget(device.GameObject) ) return;
		if ( (device.WorldPosition-Player.EyeTransform.Position).Length > 4096f || id != SWModel.Select( id, DefaultHousing ) ) return;
		if ( !FireToolAction(ToolInput.Primary,true) ) return;
		if ( device is SWTurret turret && (id != device.BodyId || !string.IsNullOrEmpty(device.CustomModel)) )
			turret.ShootSound = "";
		device.Housing = id;
		device.CustomModel = "";
		device.RefreshBody();
		FirePostToolAction(ToolInput.Primary);
	}
	List<GameObject> _corners = new List<GameObject>();
	List<Vector3> _positions = new List<Vector3>();

	public static Transform Placement( Vector3 point, Vector3 normal, Vector3 view, int angle )
	{
		var forward = MathF.Abs( normal.z ) < 0.75f ? Vector3.Up : view;
		forward -= normal * forward.Dot( normal );
		if ( forward.Length < 0.001f ) forward = Vector3.Forward - normal * normal.x;
		var rotation = Rotation.LookAt( forward.Normal, normal ) * Rotation.FromYaw( angle );
		return new Transform( point + normal * 0.05f, rotation );
	}

	void Corner( GameObject hit, Transform tx, float x, float y )
	{
		_corners.Add( hit );
		_positions.Add( hit.WorldTransform.PointToLocal( tx.PointToWorld( new Vector3( x, y, 0.2f ) ) ) );
	}

	public void Preview( GameObject hit, Transform tx )
	{
		if ( this is SWPlaceDecoder decoder )
		{
			if ( !_digit.IsValid() )
			{
				var template = Sandbox.GameObject.GetPrefab( AssetPath )?.GetComponent<SWDecoder>( true );
				if ( !template.IsValid() || template.Bars == null ) return;
				_digit = new GameObject( true, "Wire segment preview" );
				_digit.NetworkMode = NetworkMode.Never;
				_digit.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
				_bars = SWDecoder.CopyBars( template, _digit );
			}
			_digit.WorldTransform = tx;
			SWDecoder.Paint( _bars, decoder.Manual ? 0 : SWDecoder.ZeroDigit, decoder.Ink, decoder.OffColor );
			return;
		}
		if ( ModelId != 0 )
		{
			if ( _preview == null || _previewId != ModelId )
			{
				ClearPreview();
				_preview = new SWModel();
				_previewId = ModelId;
				_preview.Create(null,_previewId);
			}
			tx = SeatModel( tx, _previewId, _preview.Center, _preview.Dimensions );
			if ( this is SWPlaceTrigger trigger && trigger.ZonePreview != SWZoneMode.Off )
				SWZonePreview.Placement( trigger, tx );
			if ( this is SWPlaceButton button )
				_preview.PreviewButton(button.Caption,Color.White);
			else if ( this is SWPlaceDynamicButton variable )
				_preview.PreviewButton(variable.Caption,variable.OffColor);
			_preview.Root.WorldTransform = tx;
			return;
		}
		_corners.Clear();
		_positions.Clear();
		float x = Depth * 0.5f;
		float y = Span * 0.5f;
		Corner( hit, tx, -x, -y );
		Corner( hit, tx, x, -y );
		Corner( hit, tx, x, y );
		Corner( hit, tx, -x, y );
		Corner( hit, tx, -x, 0f );
		Corner( hit, tx, -x + 2f, 0f );
		var start = tx.PointToWorld( new Vector3( -x, 0f, 0.2f ) );
		_ghost.Draw( start, start, _corners, _positions, new Color( 0.1f, 0.92f, 0.74f ), 0.32f );
	}

	bool CanLink => this is SWPlaceWaypoint || this is SWPlaceBeacon || this is SWPlaceEyepod || this is SWPlacePod || this is SWPlaceTextentry || this is SWPlaceCam ||
		this is SWPlaceEgpHud || this is SWPlaceHoloemitter || this is SWPlaceHudindicator || this is SWPlaceRtScreen ||
		this is SWPlaceBuoyancy || this is SWPlaceClutch || this is SWPlaceDetonator || this is SWPlaceExitPoint ||
		this is SWPlaceFreezer || this is SWPlaceVehicle || this is SWPlaceMarkerList || this is SWPlaceDamageDetector || this is SWPlaceEmarker;
	SWDevice _linking;
	SWWaypoint _previousWaypoint;
	GameObject _pairStart;

	bool AllowedLink( GameObject obj )
	{
		return obj.IsValid() && obj.Scene == Scene && !obj.GetComponentInParent<Player>().IsValid() && CanTarget(obj) &&
			(IsWorldObject(obj) || (obj.WorldPosition-Player.EyeTransform.Position).Length <= ToolTraceDistance);
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void LinkRequest( SWDevice device, GameObject target, GameObject first, bool clear )
	{
		if ( !CanLink || !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller || !device.IsValid() ) return;
		if ( !AllowedLink(device.GameObject) || Match(device.GameObject) != device ) return;
		if ( !clear && !AllowedLink(target) ) return;
		if ( !FireToolAction(ToolInput.Secondary,true) ) return;
		if ( clear )
		{
			if ( device is SWClutch clutch && target.IsValid() && AllowedLink(target) ) clutch.UnlinkProp(target);
			else if ( device is SWMarkerList list ) list.Clear();
			else device.DirectLinks = null;
		}
		else if ( device is SWClutch pair )
		{
			if ( !AllowedLink(first) || !pair.AddPair(first,target) ) return;
		}
		else if ( !device.ToggleLink(target) ) return;
		device.GameObject.Network.Refresh();
		FirePostToolAction(ToolInput.Secondary);
	}

	bool LinkControl( SelectionPoint hit, SWDevice existing )
	{
		if ( !CanLink || Input.Down("run") ) return false;
		if ( Input.Pressed("reload") )
		{
			if ( _linking.IsValid() )
			{
				if ( _linking is SWClutch && !_pairStart.IsValid() && hit.IsValid() && !hit.IsWorld )
					LinkRequest(_linking,hit.GameObject,null,true);
				_linking = null;
				_pairStart = null;
				return true;
			}
			if ( !existing.IsValid() ) return false;
			LinkRequest(existing,null,null,true);
			return true;
		}
		if ( !Input.Pressed("attack2") && !(_linking is SWWaypoint && Input.Pressed("attack1")) ) return false;
		if ( !_linking.IsValid() )
		{
			if ( !existing.IsValid() ) return false;
			_linking = existing;
			_pairStart = null;
		}
		else if ( !hit.IsValid() || hit.IsPlayer || _linking == existing )
		{
			_linking = null;
			_pairStart = null;
		}
		else if ( _linking is SWClutch )
		{
			if ( !_pairStart.IsValid() ) { if ( !hit.IsWorld ) _pairStart = hit.GameObject; }
			else { LinkRequest(_linking,hit.GameObject,_pairStart,false); _pairStart = null; }
		}
		else if ( _linking.AcceptLink(hit.GameObject) )
		{
			LinkRequest(_linking,hit.GameObject,null,false);
			if ( !(this is SWPlaceCam || this is SWPlaceEgpHud || this is SWPlaceHudindicator || this is SWPlaceBuoyancy ||
				this is SWPlaceExitPoint || this is SWPlaceFreezer || this is SWPlaceMarkerList || this is SWPlaceDamageDetector) ) _linking = null;
		}
		else Notices.AddNotice("info","Choose a compatible target or press R to cancel.",2f);
		if ( hit.IsValid() ) ShootEffects(hit);
		ClearPreview();
		return true;
	}

	public override void OnControl()
	{
		if ( ApplySelectedModel() ) return;
		var hit = TraceSelect();
		if ( this is SWPlaceTrigger trigger )
			SWZonePreview.Inspect( trigger, hit.IsValid() && !hit.IsPlayer ? hit.GameObject : null );
		if ( LinkControl(hit,hit.IsValid() && !hit.IsPlayer ? Match(hit.GameObject) : null) ) return;
		if ( Input.Pressed( "reload" ) ) Angle = Angle > 135 ? Angle - 315 : Angle + 45;
		IsValidState = hit.IsValid() && !hit.IsPlayer;
		_updating = false;
		_canCopy = false;
		if ( !IsValidState ) { ClearPreview(); return; }
		var obj = hit.GameObject;
		var existing = Match( obj );
		_canCopy = existing != null;
		bool force = Input.Down( "run" );
		_updating = existing != null && !force;
		var aim = hit.WorldTransform();
		if ( _updating || _linking.IsValid() ) ClearPreview();
		else Preview( obj, Placement( aim.Position, aim.Forward, Player.EyeTransform.Forward, Angle ) );

		if ( Input.Pressed( "attack2" ) && existing != null )
		{
			Copy( existing );
			ShootEffects( hit );
		}
		if ( !Input.Pressed( "attack1" ) ) return;
		_linking = this is SWPlaceClutch ? existing : null;
		_pairStart = null;
		bool world = hit.IsWorld || !obj.GetComponentInParent<Rigidbody>().IsValid();
		PlaceRequest( obj, hit.LocalTransform, (Angle + 360) % 360, Attach && (!world || MountToWorld), force, Settings(), this is SWPlaceWaypoint waypoint && waypoint.AutoLink );
		ShootEffects( hit );
	}

	protected override void OnDisabled()
	{
		ClearPreview();
		_linking = null;
		_pairStart = null;
		_corners.Clear();
		_positions.Clear();
		base.OnDisabled();
	}

	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void SelectClutch( GameObject controller )
	{
		if ( Active && Player.IsValid() && Player.Network.Owner == Connection.Local && controller.IsValid() ) _linking = Match(controller);
	}

	public virtual GameObject CloneDevice() => Sandbox.GameObject.Clone( AssetPath );

	static Transform SeatModel( Transform tx, int id, Vector3 center, Vector3 size )
	{
		if ( id >= 400 && id <= 406 )
			tx.Position -= tx.Rotation.Up * (center.z - size.z*0.5f);
		return tx;
	}

	public GameObject Build( GameObject support, Transform tx, bool attach, bool force, string settings )
	{
		// Sandbox applies properties in order and catches conversion exceptions.
		// Validate the whole edit before a mode setter can disconnect anything.
		if ( this is SWPlaceClock && !SWClock.ValidSettings( settings ) ) return null;
		if ( this is SWPlaceGate && !SWGate.ValidSettings( settings ) ) return null;
		if ( this is SWPlaceBeacon && !SWBeacon.ValidSettings( settings ) ) return null;
		var existing = force ? null : Match( support );
		if ( existing != null )
		{
			int previous = existing.BodyId;
			var function = existing as SWFunction;
			var unary = function == null ? SWUnaryOp.Identity : function.Operation;
			var beacon = existing as SWBeacon;
			if ( beacon != null ) beacon.BeginEdit();
			try { ApplyConfiguration( existing, settings ); }
			finally { if ( beacon != null ) beacon.EndEdit(); }
			if ( function != null && !SWLimits.On(SWLimits.UnaryGroup(function.Operation)) ) function.Operation = unary;
			if ( previous != existing.BodyId ) existing.CustomModel = "";
			existing.RefreshBody();
			return existing.GameObject;
		}

		var obj = CloneDevice();
		if ( !obj.IsValid() ) return null;
		obj.WorldTransform = tx;
		obj.Tags.Add( "removable" );
		var device = Match( obj );
		if ( device != null )
		{
			if ( !IsWorldObject( support ) ) device.Support = support;
			ApplyConfiguration( device, settings );
			device.RefreshBody();
			if ( device.BodyId >= 400 && device.BodyId <= 406 )
			{
				var box = device.GetComponent<BoxCollider>(true);
				obj.WorldTransform = SeatModel( tx, device.BodyId, box.Center, box.Scale );
			}
		}
		if ( attach )
		{
			var body = support.GetComponentInParent<Rigidbody>();
			if ( body == null || IsWorldObject( support ) )
			{
				var own = obj.GetComponent<Rigidbody>();
				if ( own.IsValid() ) own.MotionEnabled = false;
			}
			else
			{
				var joint = obj.AddComponent<FixedJoint>();
				joint.Attachment = Joint.AttachmentMode.LocalFrames;
				joint.LocalFrame1 = new Transform( Vector3.Zero, Rotation.Identity );
				joint.LocalFrame2 = Joint.GetBodyLocalFrame( body.GameObject, obj.WorldTransform );
				joint.AngularFrequency = 0f;
				joint.LinearFrequency = 0f;
				joint.Body = body.GameObject;
				joint.EnableCollision = false;
			}
		}
		return obj;
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void PlaceRequest( GameObject support, Transform local, int angle, bool attach, bool force, string settings, bool autoLink )
	{
		// Paired controllers require validation of both attachment points.
		if ( this is SWPlaceHydraulic || this is SWPlaceMotor ) return;
		if ( !Networking.IsHost || !Active || !Player.IsValid() || !support.IsValid() || support.Scene != Scene ) return;
		if ( !CanTarget( support ) || support.GetComponentInParent<Player>() != null ) return;
		if ( settings == null || settings.Length > 16384 || angle < 0 || angle >= 360 ) return;
		var aim = support.WorldTransform.ToWorld( local );
		if ( !((aim.Position - Player.EyeTransform.Position).Length <= 4096f) || !float.IsFinite( aim.Forward.Length ) ) return;
		bool update = !force && Match( support ) != null;
		if ( !FireToolAction( ToolInput.Primary, update ) ) return;
		var placement = Placement( aim.Position, aim.Forward, Player.EyeTransform.Forward, angle );
		var spawn = update ? null : SWSpawn.Begin( Scene, Player.Network.Owner, AssetPath, placement );
		if ( !update && spawn == null ) return;
		var obj = Build( support, placement, attach, force, settings );
		if ( !obj.IsValid() ) return;
		if ( update ) obj.Network.Refresh();
		else
		{
			if ( !spawn.Publish( obj ) ) return;
			if ( this is SWPlaceWaypoint )
			{
				if ( autoLink && _previousWaypoint.IsValid() && AllowedLink(_previousWaypoint.GameObject) && _previousWaypoint.ToggleLink(obj) )
					_previousWaypoint.GameObject.Network.Refresh();
				_previousWaypoint = obj.GetComponent<SWWaypoint>();
			}
			Track( obj );
			if ( this is SWPlaceClutch ) SelectClutch(obj);
			AddUndoObject( obj, Name );
		}
		FirePostToolAction( ToolInput.Primary );
	}
}
