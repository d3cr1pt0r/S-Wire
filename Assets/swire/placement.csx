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
	public override string SecondaryAction => _canCopy ? "Copy settings" : null;
	public override string ReloadAction => "Rotate 45°  ·  " + _angle + "°" + ModelHint;
	public override bool UseSnapGrid => true;
	int _angle;
	bool _updating;
	bool _canCopy;
	SWLine _ghost = new SWLine();
	[Property, Hide] public int Housing { get; set; }
	public int ModelId => DefaultHousing == 0 ? 0 : SWModel.Resolve(Housing == 0 ? DefaultHousing : Housing, DefaultHousing >= 100 && DefaultHousing < 250, DefaultHousing >= 250 && DefaultHousing < 300);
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
		if ( (device.WorldPosition-Player.EyeTransform.Position).Length > 4096f || id != SWModel.Resolve(id,DefaultHousing >= 100 && DefaultHousing < 250,DefaultHousing >= 250 && DefaultHousing < 300) ) return;
		if ( !FireToolAction(ToolInput.Primary,true) ) return;
		device.Housing = id;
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

	public override void OnControl()
	{
		if ( ApplySelectedModel() ) return;
		if ( Input.Pressed( "reload" ) ) _angle = (_angle + 45) % 360;
		var hit = TraceSelect();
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
		if ( _updating ) ClearPreview();
		else Preview( obj, Placement( aim.Position, aim.Forward, Player.EyeTransform.Forward, _angle ) );

		if ( Input.Pressed( "attack2" ) && existing != null )
		{
			Copy( existing );
			ShootEffects( hit );
		}
		if ( !Input.Pressed( "attack1" ) ) return;
		PlaceRequest( obj, hit.LocalTransform, _angle, Attach, force, Settings() );
		ShootEffects( hit );
	}

	protected override void OnDisabled()
	{
		ClearPreview();
		_corners.Clear();
		_positions.Clear();
		base.OnDisabled();
	}

	public virtual GameObject CloneDevice() => Sandbox.GameObject.Clone( AssetPath );

	public GameObject Build( GameObject support, Transform tx, bool attach, bool force, string settings )
	{
		var existing = force ? null : Match( support );
		if ( existing != null )
		{
			ApplyConfiguration( existing, settings );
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
				joint.LocalFrame2 = Joint.GetBodyLocalFrame( body.GameObject, tx );
				joint.AngularFrequency = 0f;
				joint.LinearFrequency = 0f;
				joint.Body = body.GameObject;
				joint.EnableCollision = false;
			}
		}
		return obj;
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void PlaceRequest( GameObject support, Transform local, int angle, bool attach, bool force, string settings )
	{
		// Hydraulic has its own request which validates both attachment points.
		if ( this is SWPlaceHydraulic ) return;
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
			Track( obj );
			AddUndoObject( obj, Name );
		}
		FirePostToolAction( ToolInput.Primary );
	}
}
