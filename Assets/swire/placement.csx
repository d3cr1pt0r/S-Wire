[HiddenToolMode]
public class SWPlacement : ToolMode, ICustomSettingsSheet
{
	// Breen requires a concrete base. Only device tools supply a spawnable asset.
	public virtual string AssetPath => "";
	bool _attach;
	bool _configured;
	[Property, Title( "Weld" ), Description( "Attach to props and map surfaces. Turn off to place loose devices." )] public bool Attach
	{
		get => _configured ? _attach : !(this is SWPlacePlug || this is SWPlaceDataplug || this is SWPlaceCdDisk || IsEgp);
		set { _configured = true; _attach = value; }
	}
	bool _mountWorld, _worldConfigured;
	[Property, Title( "Allow Weld to World" ), EnabledIf( "Attach", true ), Description( "Weld to floors and walls. Turn off to freeze the device there instead." )] public bool MountToWorld
	{
		get => _worldConfigured ? _mountWorld : !IsEgp && !(this is SWPlaceLocator || this is SWPlaceWaypoint);
		set { _worldConfigured = true; _mountWorld = value; }
	}
	public virtual string ToolId => "";
	public virtual bool IsGate => false;
	public virtual int GateIndex { get; set; }
	public virtual string Settings() => "{}";
	public virtual SWDevice Match( GameObject obj ) => null;
	public virtual void Copy( SWDevice device )
	{
		if ( !device.IsValid() ) return;
		CopyConfiguration( device );
		// Older saves can have an implicit Mini LED indicator or medium pixel.
		if ( (this is SWPlaceIndicator && device is SWIndicator || this is SWPlacePixel && device is SWPixel) &&
			device.BodyId != ModelId ) Housing = device.BodyId;
	}
	public virtual int DefaultHousing => 0;
	public virtual SWScreenFit ScreenFit() => SWScreenFit.Fixed(ModelId);
	public virtual float Depth => 28f;
	public virtual float Span => 40f;
	bool PlaceOnly => this is SWPlacePixel || this is SWPlaceGpulibSwitcher;
	public override string PrimaryAction => this is SWPlaceWaypoint ? (_linking.IsValid() ? "Select next waypoint" : "Create or update waypoint") : PlaceOnly && _canCopy ? "" : _turn != null ? "Confirm rotation  ·  Shift snaps 45°" : _updating ? "Update settings" : "Place";
	SWHudIndicator _aimedGauge;
	public override string SecondaryAction => this is SWPlaceWaypoint ? (_linking.IsValid() ? "Select next waypoint" : "Link to next waypoint") : this is SWPlaceBeacon && _linking.IsValid() ? "Select a beacon" : this is SWPlaceGpulibSwitcher && _linking.IsValid() ? "Select a screen" : LinksChairs && _linking.IsValid() ? "Link chair  ·  Hold Shift for more" :
		this is SWPlaceHudindicator ?
		(_linking.IsValid() ? "Cancel linking" : _aimedGauge.IsValid() && _aimedGauge.Registered ? "Registered · Unregister" : "Register  ·  Shift + right-click copies") : _turn != null ? "Cancel rotation" : _linking.IsValid() ? (_linking is SWClutch ? (_pairStart.IsValid() ? "Select second prop or map" : "Select first prop") : "Link or unlink target") :
		this is SWPlaceHologrid ? "Select Holo Emitter  ·  Shift + right-click copies grid" :
		_canCopy ? (CanLink ? "Link target  ·  Shift + right-click copies" : "Copy settings") : this is SWPlaceCdDisk ? "Sample physics prop" :
		_canPlaceLock ? (_placingLock ? "Release to place Disk Lock" : "Place Disk Lock · Hold to preview") : null;
	public override string ReloadAction => this is SWPlaceWaypoint ? (_linking.IsValid() ? "" : "Remove next link") : this is SWPlaceTargetFinder ? "Sample entity class" + ModelHint : LinksChairs && _linking.IsValid() ? "Unlink chair  ·  Same device clears links" :
		this is SWPlaceHudindicator && (_linking.IsValid() || _canCopy) ?
		(_linking.IsValid() ? "Toggle chair  ·  Same indicator clears links" : "Select indicator to link" + ModelHint) : _turn != null ? "Cancel rotation" : _linking.IsValid() ? "Cancel or unlink" :
		IsEgp && _canCopy ? "Reload drawing" + ModelHint :
		this is SWPlaceHologrid && _canCopy ? "Disconnect Reference" + ModelHint :
		CanLink && _canCopy ? "Clear links" + ModelHint : "Rotate 45°  ·  " + Angle + "°" + ModelHint;
	public override bool UseSnapGrid => !(this is SWPlaceWaypoint);
	[Property, Title( "Spawn angle" ), Range( -180, 180 ), Step( 15 )] public int Angle { get; set; }
	bool _updating;
	bool _canCopy;
	bool _canPlaceLock, _placingLock;
	SWLine _ghost = new SWLine();
	bool IsEgp => IsProjection || this is SWPlaceGraphics;
	bool IsProjection => this is SWPlaceEgpEmitter || this is SWPlaceEgpHud;
	public bool IsThruster => this is SWPlaceThruster || this is SWPlaceVthruster;
	int _housing;
	[Property, Hide] public int Housing
	{
		get => DefaultHousing==SWScreenFit.Auto && _housing!=0 ? SWScreenFit.Design(_housing) : _housing;
		set => _housing = this is SWPlaceBeacon ? 0 : (this is SWPlaceRtCamera || this is SWPlaceLocator || this is SWPlaceWaypoint || this is SWPlaceTargetFinder) && value != 0 ? SelectHousing(value) :
			this is SWPlaceCdRay && !SWDiskHead.Models.Contains(value) ? 0 :
			IsThruster && value != 0 ? SWModel.ThrustHousing( value ) : value;
	}
	int SelectHousing( int id ) => SWModel.Select( id, DefaultHousing, this is SWPlaceIndicator, this is SWPlaceRtScreen );
	public int ModelId => SelectHousing( Housing );
	bool CanChangeModel => DefaultHousing != 0 && !(this is SWPlaceBeacon || this is SWPlaceCdDisk || this is SWPlaceCdLock);
	protected string ModelHint => !CanChangeModel ? "" : "   ·   Shift + R apply model";
	SWModel _preview;
	int _previewId;
	string _previewPath;
	GameObject _digit;
	ModelRenderer[] _bars;
	public virtual void ThrustPreset( string name ) {}
	public void BuildSettingsSheet( Sandbox.UI.Panel body )
	{
		if ( this is SWPlaceMultiSegmentLcd lcd ) body.AddChild<SWGlassPicker>().Bind(lcd);
		if ( this is SWPlaceCdDisk disk ) body.AddChild<SWDiskPicker>().Setup( disk, null );
		else if ( CanChangeModel )
		{
			var picker = body.AddChild<SWModelPicker>();
			picker.Bind(this);
		}
		if ( this is SWPlaceLcd character ) body.AddChild<SWCharacterPresets>().Bind(character);
		if ( IsThruster )
		{
			var row = body.AddChild<Sandbox.UI.Panel>();
			row.StyleSheet.AddInline( ".thrustpreset { pointer-events: all; flex-grow: 1; padding: 5px; font-size: 13px; color: white; background-color: #193952; cursor: pointer; } .thrustpreset:hover { background-color: #26749b; }", "swire/thrustpresets" );
			foreach ( string name in new string[] { "Standard", "Fine control", "Submarine" } )
			{
				var button = row.AddChild<SWThrustPreset>();
				button.Tool = this;
				button.Text = name;
				button.Classes = "thrustpreset";
			}
		}
		// Pass serialized properties to avoid recursively rebuilding this custom sheet.
		if ( this is SWPlaceMotor ) body = body.AddChild<SWMotorSettings>().Bind( this );
		if ( this is SWPlaceValues ) body = body.AddChild<SWConstantSettings>().Bind();
		var sheet = body.AddChild<UISheet>();
		sheet.Target = Game.TypeLibrary.GetSerializedObject(this).Where(x => UISheet.PropertiesAndButtons(x)).ToList();
		if ( this is SWPlaceWaypoint )
		{
			// Breen cannot read SerializedProperty.Name. Build the native controls
			// and initialize the sheet's target hash before removing placement rows.
			sheet.Tick();
			foreach ( var row in sheet.Descendants.OfType<UISheetRow>().ToList() )
			{
				var label = row.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
				if ( label != null && (label.Text == "Weld" || label.Text == "Allow Weld to World" || label.Text == "Spawn angle") )
					row.Delete( true );
			}
			return;
		}
		sheet.Rebuild();
		if ( IsEgp )
		{
			// This tool exposes independent weld switches, including world-only placement.
			foreach ( var row in sheet.Descendants.OfType<UISheetRow>().ToList() )
			{
				var label = row.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
				if ( label!=null && (label.Text=="Weld" || label.Text=="Allow Weld to World") ) row.Delete(true);
			}
			if ( this is SWPlaceGraphics )
			{
				body.AddChild<SWReloadScreens>();
				return;
			}
			var options = body.AddChild<UISheet>();
			if ( this is SWPlaceEgpHud )
			{
				options.Target = Game.TypeLibrary.GetSerializedObject(SWEgpHudOptions.Current()).Where(x => UISheet.PropertiesAndButtons(x)).ToList();
				options.Rebuild();
				body.AddChild<SWEgpHudButton>().Text="Reload all HUD drawings";
				var unlink=body.AddChild<SWEgpHudButton>();
				unlink.Unlink=true;
				unlink.Text="Disconnect from all EGP HUDs";
				return;
			}
			options.Target = Game.TypeLibrary.GetSerializedObject(SWEmitterOptions.Current()).Where(x => UISheet.PropertiesAndButtons(x)).ToList();
			options.Rebuild();
			body.AddChild<SWReloadEmitters>();
		}
		if ( this is SWPlaceCam )
		{
			var personal=body.AddChild<UISheet>();
			personal.Target=Game.TypeLibrary.GetSerializedObject(SWCameraOptions.Current()).Where(x=>UISheet.PropertiesAndButtons(x)).ToList();
			personal.Rebuild();
			var leave=body.AddChild<SWLeaveCamera>();
			leave.Text="Leave camera view (Backspace)";
			leave.Style.Set("pointer-events:all; cursor:pointer; padding:6px; color:white; background-color:#193952;");
		}
		if ( this is SWPlaceRtCamera || this is SWPlaceRtScreen )
		{
			var personal = body.AddChild<UISheet>();
			body.AddChild<SWApplyRT>().Bind( personal, this is SWPlaceRtScreen );
		}
		if ( this is SWPlaceHudindicator )
		{
			var personal = body.AddChild<UISheet>();
			personal.Target = Game.TypeLibrary.GetSerializedObject(SWGaugeOptions.Current()).Where(x => UISheet.PropertiesAndButtons(x)).ToList();
			personal.Rebuild();
			body.AddChild<SWGaugeRegistrations>().Style.Set( "flex-direction:column; gap:4px;" );
		}
		if ( body is SWMotorSettings motorSettings ) motorSettings.Refresh();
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
		if ( this is SWPlaceWaypoint || !CanChangeModel || !Input.Down("run") || !Input.Pressed("reload") ) return false;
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
		if ( this is SWPlaceWaypoint || !CanChangeModel || Match(device.GameObject) != device || !CanTarget(device.GameObject) ) return;
		if ( (device.WorldPosition-Player.EyeTransform.Position).Length > 4096f || id != (IsThruster ? SWModel.ThrustHousing( id ) : SelectHousing(id)) ) return;
		if ( device is SWDiskHead && !SWDiskHead.Models.Contains(id) ) return;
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

	// WireToolObj.GetAngle pitches the normal by 90 degrees, then spins about local up.
	public static Transform ThrustPose( Vector3 point, Vector3 normal, float angle )
	{
		float yaw = MathF.Abs( normal.x ) < 0.001f && MathF.Abs( normal.y ) < 0.001f
			? 0 : MathF.Atan2( normal.y, normal.x ) * 180f / MathF.PI;
		float pitch = MathF.Acos( Math.Clamp( normal.z, -1f, 1f ) ) * 180f / MathF.PI;
		return new Transform( point, Rotation.From( pitch, yaw, 0 ) * Rotation.FromYaw( angle ) );
	}

	public static Transform EmitterPose( Vector3 point, Vector3 normal, float angle )
	{
		return ThrustPose( point + normal * 0.25f, normal, angle );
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
		int previewId = _placingLock ? SWDiskLock.Spindle : ModelId;
		if ( previewId != 0 )
		{
			var disk = this as SWPlaceCdDisk;
			if ( disk != null && disk.Shape == null ) { ClearPreview(); return; }
			string path = disk == null ? "" : disk.SamplePath;
			if ( _preview == null || _previewId != previewId || _previewPath != path )
			{
				ClearPreview();
				_preview = new SWModel();
				_previewId = previewId;
				_previewPath = path;
				_preview.Create( null, _previewId, path, IsThruster, this is SWPlaceIndicator, this is SWPlaceRtCamera );
				if ( this is SWPlaceIndicator ) _preview.Case.MaterialOverride = SWIndicator.Surface(true);
			}
			if ( disk != null )
				_preview.Case.MaterialGroup = path != "" ? disk.SampleGroup : SWDiskShape.Group(disk.Finish);
			tx = SeatModel( tx, _previewId, _preview.Center, _preview.Dimensions );
			if ( this is SWPlaceTrigger trigger && trigger.ZonePreview != SWZoneMode.Off )
				SWZonePreview.Placement( trigger, tx );
			if ( this is SWPlaceHudindicator hud && _preview.Case.IsValid() )
			{
				_preview.Case.MaterialOverride = SWHudIndicator.Surface(hud.Finish);
				_preview.Case.Tint = hud.LowColour.WithAlpha(0.6f);
			}
			if ( this is SWPlaceIndicator indicator )
			{
				_preview.Case.Attributes.Set( "IndicatorFinish", (float)indicator.Finish );
				_preview.Case.Tint = indicator.Low.WithAlpha(0.6f);
			}
			if ( this is SWPlaceButton button )
				_preview.PreviewButton(button.Caption,Color.White);
			else if ( this is SWPlaceDynamicButton variable )
				_preview.PreviewButton(variable.Caption,variable.OffColor);
			if ( !CreateFlatMount )
				tx = StandOnEdge( tx, _preview.Dimensions.x );
			else if ( this is SWPlaceLcd character && !character.CreateFlat || this is SWPlaceGraphics screen && !screen.CreateFlat || this is SWPlaceScope scope && !scope.CreateFlat )
				tx = SWPlacement.StandOnEdge( tx, ScreenFit().Size.x );
			_preview.Root.WorldTransform = tx;
			if ( SWScreenFit.Known(_previewId) ) _preview.Root.LocalScale=ScreenFit().Scale;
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

	bool CanLink => this is SWPlaceGpulibSwitcher || this is SWPlaceWaypoint || this is SWPlaceBeacon || this is SWPlaceEyepod || this is SWPlacePod || this is SWPlaceTextentry || this is SWPlaceCam ||
		this is SWPlaceEgpHud || this is SWPlaceHoloemitter || this is SWPlaceHologrid || this is SWPlaceHudindicator || this is SWPlaceRtScreen ||
		this is SWPlaceBuoyancy || this is SWPlaceClutch || this is SWPlaceDetonator || this is SWPlaceExitPoint ||
		this is SWPlaceFreezer || this is SWPlaceVehicle || this is SWPlaceMarkerList || this is SWPlaceDamageDetector || this is SWPlaceEmarker;
	SWDevice _linking;
	SWWaypoint _previousWaypoint;
	GameObject _pairStart;

	// Both holographic tools select an emitter first. Placement and copying still match grids.
	SWDevice LinkSource( GameObject obj ) => this is SWPlaceHologrid ? obj.GetComponent<SWHolo>() : Match( obj );

	bool AllowedLink( GameObject obj )
	{
		return obj.IsValid() && obj.Scene == Scene && !obj.GetComponentInParent<Player>().IsValid() && CanTarget(obj) &&
			(IsWorldObject(obj) || (obj.WorldPosition-Player.EyeTransform.Position).Length <= ToolTraceDistance);
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void LinkRequest( SWDevice device, GameObject target, GameObject first, bool clear )
	{
		if ( !CanLink || !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller || !device.IsValid() ) return;
		if ( !AllowedLink(device.GameObject) ) return;
		if ( this is SWPlaceHologrid && device is SWHoloGrid grid )
		{
			if ( !clear || Match(grid.GameObject) != grid || !FireToolAction(ToolInput.Reload,true) ) return;
			if ( !SWCable.Unlink(grid,"Reference") ) return;
			grid.GameObject.Network.Refresh();
			FirePostToolAction(ToolInput.Reload);
			return;
		}
		if ( LinkSource(device.GameObject) != device ) return;
		if ( !clear && !AllowedLink(target) ) return;
		var action = this is SWPlaceHudindicator || clear && (this is SWPlaceGpulibSwitcher || this is SWPlaceBeacon || this is SWPlaceWaypoint) ? ToolInput.Reload : ToolInput.Secondary;
		if ( !FireToolAction(action,true) ) return;
		if ( device is SWBeacon beacon )
		{
			bool invalid = !clear && !beacon.AcceptLink( target );
			beacon.LinkBeacon( clear || invalid ? null : SWBeacon.Provider( target ) );
			BeaconNotice( invalid ? "Link cleared. Select a Locator, Waypoint, Target Finder, Pod Controller or Pointer Receiver." :
				clear ? "Direct link cleared." : beacon.Wired( "Target" ) ? "Linked. The Target wire still takes priority." : "Beacon linked." );
		}
		else if ( clear && device is SWWaypoint point ) point.SetNext( null );
		else if ( clear || device is SWHolo && (target == device.GameObject || IsWorldObject(target)) )
		{
			if ( LinksChairs && target.IsValid() )
			{
				if ( !AllowedLink(target) || device.DirectLinks==null ) return;
				var chair=device.ChairForLink(target);
				if ( !chair.IsValid() || !device.DirectLinks.Remove(chair) ) return;
			}
			else if ( device is SWClutch clutch && target.IsValid() && AllowedLink(target) ) clutch.UnlinkProp(target);
			else if ( device is SWMarkerList list ) list.Clear();
			else device.DirectLinks = null;
			if ( device is SWHolo emitter ) emitter.RefreshFrame();
		}
		else if ( device is SWClutch pair )
		{
			if ( !AllowedLink(first) || !pair.AddPair(first,target) ) return;
		}
		else if ( device is SWHolo && device.LinkedObject == target ) return;
		else if ( !device.ToggleLink(target) ) return;
		device.GameObject.Network.Refresh();
		FirePostToolAction(action);
	}

	[Rpc.Owner( NetFlags.HostOnly )]
	public void BeaconNotice( string message )
	{
		Notices.AddNotice( "info", message, 3f );
	}

	// Registration is a local viewing choice. Only chair edits go through the host.
	bool GaugeControl( SelectionPoint hit, bool valid )
	{
		_aimedGauge = valid ? Match(hit.GameObject) as SWHudIndicator : null;
		if ( Input.Pressed("attack2") )
		{
			if ( _linking.IsValid() ) _linking = null;
			else if ( _aimedGauge.IsValid() ) _aimedGauge.Toggle();
			return true;
		}
		if ( !Input.Pressed("reload") ) return false;
		if ( !_linking.IsValid() )
		{
			if ( !_aimedGauge.IsValid() ) return false;
			_linking = _aimedGauge;
		}
		else
		{
			if ( _aimedGauge == _linking ) LinkRequest(_linking,null,null,true);
			else if ( valid && _linking.AcceptLink(hit.GameObject) ) LinkRequest(_linking,hit.GameObject,null,false);
			else
			{
				Notices.AddNotice("info","Choose a chair or right-click to cancel.",2f);
				return true;
			}
			_linking = null;
		}
		ClearPreview();
		return true;
	}

	// Only the local player's active tool owns these temporary link marks.
	bool _multiLink;
	List<SWLine> _marks=new List<SWLine>();
	bool LinksChairs => this is SWPlaceEgpHud || this is SWPlaceCam;
	public void MarkLinks( SWDevice hud )
	{
		int count=0;
		if ( hud is SWBeacon sensor && sensor.IsValid() )
		{
			if ( sensor.ActiveBeacon.IsValid() )
			{
				if ( _marks.Count == 0 ) _marks.Add( new SWLine() );
				_marks[count++].Draw( sensor.WorldPosition + sensor.WorldRotation.Up * 3f, sensor.ActiveBeacon.WorldPosition, null, null, Color.Yellow, 0.18f );
			}
		}
		else if ( hud.IsValid() && hud.DirectLinks!=null )
			foreach ( var item in hud.DirectLinks )
			{
				if ( !item.IsValid() ) continue;
				if ( count==_marks.Count ) _marks.Add(new SWLine());
				_marks[count++].Draw(hud.WorldPosition,item.WorldPosition,null,null,Color.Yellow,0.12f);
			}
		while ( _marks.Count>count )
		{
			_marks[_marks.Count-1].Clear();
			_marks.RemoveAt(_marks.Count-1);
		}
	}

	bool LinkControl( SelectionPoint hit )
	{
		if ( !CanLink ) return false;
		if ( this is SWPlaceWaypoint )
		{
			bool selectable = hit.IsValid() && !hit.IsPlayer;
			var point = selectable ? Match( hit.GameObject ) : null;
			if ( Input.Pressed("reload") )
			{
				if ( !_linking.IsValid() && point.IsValid() ) LinkRequest( point, null, null, true );
				return true;
			}
			if ( _linking.IsValid() )
			{
				if ( selectable && (Input.Pressed("attack1") || Input.Pressed("attack2")) )
				{
					if ( point.IsValid() ) LinkRequest( _linking, point.GameObject, null, false );
					_linking = null;
				}
				return true;
			}
			if ( Input.Pressed("attack2") && point.IsValid() )
			{
				_linking = point;
				ClearPreview();
				return true;
			}
			return false;
		}
		if ( LinksChairs && _linking.IsValid() )
		{
			var hud=_linking;
			bool unlink=Input.Pressed("reload");
			if ( !unlink && !Input.Pressed("attack2") ) return false;
			if ( hit.IsValid() && !hit.IsPlayer && !hit.IsWorld )
			{
				if ( Match(hit.GameObject)==hud )
				{
					if ( unlink ) LinkRequest(hud,null,null,true);
					_linking=null;
					return true;
				}
				LinkRequest(hud,hit.GameObject,null,unlink);
				ShootEffects(hit);
				if ( Input.Down("run") ) { _multiLink=true; return true; }
			}
			_linking=null;
			return true;
		}
		if ( Input.Down("run") ) return false;
		bool valid = hit.IsValid() && !hit.IsPlayer;
		if ( this is SWPlaceHudindicator ) return GaugeControl( hit, valid );
		if ( Input.Pressed("reload") )
		{
			if ( _linking.IsValid() )
			{
				if ( valid && (_linking is SWGpuSwitcher || _linking is SWBeacon && !hit.IsWorld) ) LinkRequest(_linking,null,null,true);
				if ( _linking is SWClutch && !_pairStart.IsValid() && hit.IsValid() && !hit.IsWorld )
					LinkRequest(_linking,hit.GameObject,null,true);
				_linking = null;
				_pairStart = null;
				return true;
			}
			var aimed = valid ? Match(hit.GameObject) : null;
			if ( !aimed.IsValid() ) return false;
			LinkRequest(aimed,null,null,true);
			return true;
		}
		if ( !Input.Pressed("attack2") ) return false;
		var existing = valid ? LinkSource(hit.GameObject) : null;
		if ( !_linking.IsValid() )
		{
			if ( this is SWPlaceHologrid && !existing.IsValid() )
			{
				Notices.AddNotice("info","Select a Holo Emitter first. Shift + right-click copies grid settings.",2f);
				return true;
			}
			if ( !existing.IsValid() ) return false;
			_linking = existing;
			_pairStart = null;
		}
		else if ( !valid || _linking == existing || hit.IsWorld && (_linking is SWHolo || _linking is SWBeacon) )
		{
			if ( _linking is SWHolo && (_linking == existing || hit.IsValid() && hit.IsWorld) ) LinkRequest( _linking, null, null, true );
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
			if ( !(this is SWPlaceBuoyancy ||
				this is SWPlaceExitPoint || this is SWPlaceFreezer || this is SWPlaceMarkerList || this is SWPlaceDamageDetector) ) _linking = null;
		}
		else if ( _linking is SWBeacon ) LinkRequest( _linking, hit.GameObject, null, false );
		else Notices.AddNotice("info","Choose a compatible target or press R to cancel.",2f);
		if ( hit.IsValid() ) ShootEffects(hit);
		ClearPreview();
		return true;
	}

	// This ToolMode belongs to one player's gun. No network object or undo
	// entry exists until confirmation passes the same host checks as quick placement.
	SWVectorMount _turn;
	public override bool AbsorbMouseInput => _turn != null;

	void TurnMount()
	{
		var turn = _turn;
		if ( Input.Pressed("reload") || Input.Pressed("attack2") || !turn.Valid() ||
			!(this is SWPlaceVthruster nozzle) || !nozzle.RotateBeforeWelding )
		{
			_turn = null;
			ClearPreview();
			return;
		}
		var local = turn.Rotate( Input.AnalogLook.yaw, Input.Down("run") );
		var world = turn.Frame.WorldTransform.ToWorld( local );
		var pose = new Transform( world.Position, world.Rotation );
		IsValidState = (pose.Position - Player.EyeTransform.Position).Length <= ToolTraceDistance;
		Preview( turn.Target, pose );
		SWVectorMount.Axes( Scene, pose, nozzle.Axes );
		if ( !Input.Pressed("attack1") || !IsValidState ) return;
		_turn = null;
		ClearPreview();
		MountRequest( turn.Target, turn.Body, local, Attach, Settings(), MountToWorld );
	}

	public int MountAngle
	{
		get
		{
			if ( this is SWPlaceWaypoint ) return 0;
			bool indicator = this is SWPlaceIndicator lamp && lamp.RotateSegment;
			if ( !indicator && !(this is SWPlaceHudindicator gauge && gauge.RotateSegment) ) return Angle;
			int id = ModelId;
			if ( id == 431 || id == 432 || indicator && id == SWModel.StationClock ) return Angle + 90;
			return Angle;
		}
	}

	public override void OnControl()
	{
		if ( AssetPath == "" ) return;
		if ( _turn != null ) { TurnMount(); return; }
		if ( _multiLink && !Input.Down("run") ) { _linking=null; _multiLink=false; }
		if ( ApplySelectedModel() ) return;
		var hit = TraceSelect();
		if ( this is SWPlaceTrigger trigger )
			SWZonePreview.Inspect( trigger, hit.IsValid() && !hit.IsPlayer ? hit.GameObject : null );
		if ( LinksChairs || this is SWPlaceBeacon )
			MarkLinks(hit.IsValid() && !hit.IsPlayer ? Match(hit.GameObject) : null);
		if ( IsEgp && Input.Pressed("reload") && hit.IsValid() && !hit.IsPlayer &&
			!_linking.IsValid() && Match(hit.GameObject) is SWEgpCanvas projection )
		{
			projection.ReloadDrawing();
			Notices.AddNotice( "info", "Drawing reloaded.", 2f );
			return;
		}
		if ( this is SWPlaceTargetFinder finder && Input.Pressed( "reload" ) )
		{
			var player = hit.IsValid() ? hit.GameObject.GetComponentInParent<Player>() : null;
			finder.EntityClasses = player.IsValid() ? "player" : hit.IsValid() ? SWFinder.EntityClass( hit.GameObject.Root ) : "";
			Notices.AddNotice( "info", finder.EntityClasses == "" ? "Entity filter cleared" : "Target class · " + finder.EntityClasses, 2f );
			return;
		}
		if ( LinkControl(hit) ) return;
		if ( Input.Pressed( "reload" ) ) Angle = Angle > 135 ? Angle - 315 : Angle + 45;
		IsValidState = hit.IsValid() && !hit.IsPlayer;
		_updating = false;
		_canCopy = false;
		_canPlaceLock = false;
		if ( !IsValidState ) { _placingLock = false; ClearPreview(); return; }
		var obj = hit.GameObject;
		var existing = Match( obj );
		_canCopy = existing != null;
		bool force = !(this is SWPlaceWaypoint) && Input.Down( "run" );
		_updating = existing != null && !force && !PlaceOnly;
		bool blocked = PlaceOnly && existing != null;
		var aim = hit.WorldTransform();
		if ( this is SWPlaceCdRay )
		{
			_canPlaceLock = !obj.GetComponentInParent<SWDiskHead>().IsValid() && !obj.GetComponentInParent<SWDiskLock>().IsValid();
			if ( Input.Pressed("attack2") ) _placingLock = _canPlaceLock;
			if ( _placingLock )
			{
				if ( !_canPlaceLock ) { _placingLock = false; ClearPreview(); return; }
				Preview( obj, Placement( aim.Position, aim.Forward, Player.EyeTransform.Forward, Angle ) );
				if ( Input.Down("attack2") ) return;
				_placingLock = false;
				ClearPreview();
				PlaceLockRequest( obj, hit.LocalTransform, (Angle+360)%360, Attach, MountToWorld );
				ShootEffects( hit );
				return;
			}
		}
		if ( _updating && existing is SWVectorThruster jet ) SWVectorMount.Inspect( jet );
		if ( blocked || _updating || _linking.IsValid() ) ClearPreview();
		else if ( IsProjection ) Preview( obj, EmitterPose( aim.Position, aim.Forward, Angle ) );
		else if ( IsThruster ) Preview( obj, ThrustPose( aim.Position, aim.Forward, Angle ) );
		else Preview( obj, Placement( aim.Position, aim.Forward, Player.EyeTransform.Forward, MountAngle ) );

		if ( this is SWPlaceCdDisk disk && existing == null && Input.Pressed("attack2") )
		{
			if ( !disk.Sample( obj.GetComponentInParent<Prop>() ) )
				Notices.AddNotice("info", "Choose a mounted physics prop with one solid body and usable bounds.", 3f);
			else ShootEffects( hit );
			return;
		}
		if ( Input.Pressed( "attack2" ) && existing != null )
		{
			Copy( existing );
			ShootEffects( hit );
		}
		if ( blocked || !Input.Pressed( "attack1" ) && !(this is SWPlaceWaypoint && Input.Pressed("attack2")) ) return;
		_linking = this is SWPlaceClutch ? existing : null;
		_pairStart = null;
		if ( IsThruster && !_updating )
		{
			var body = obj.GetComponentInParent<Rigidbody>();
			var frame = body.IsValid() ? body.GameObject : obj;
			if ( this is SWPlaceVthruster nozzle && nozzle.RotateBeforeWelding )
			{
				_turn = new SWVectorMount { Target = obj, Body = body, Frame = frame, Degrees = Angle,
					Contact = frame.WorldTransform.ToLocal( ThrustPose( aim.Position, aim.Forward, 0 ) ) };
				ShootEffects( hit );
				return;
			}
			var local = frame.WorldTransform.ToLocal( ThrustPose( aim.Position, aim.Forward, Angle ) );
			MountRequest( obj, body, local, Attach, Settings(), MountToWorld );
		}
		else if ( this is SWPlaceWaypoint waypoint )
			PlaceRequest( obj, hit.LocalTransform, 0, !Input.Down("walk"), false, Settings(), waypoint.AutoLink, false, waypoint.CreateFlat );
		else PlaceRequest( obj, hit.LocalTransform, (MountAngle + 360) % 360, Attach, force, Settings(), false, MountToWorld, CreateFlatMount );
		ShootEffects( hit );
	}

	protected override void OnDisabled()
	{
		MarkLinks(null);
		_multiLink=false;
		_turn = null;
		_canPlaceLock = _placingLock = false;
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

	public virtual GameObject CloneDevice() => AssetPath == "" ? null : Sandbox.GameObject.Clone( AssetPath );

	bool CreateFlatMount => this is SWPlaceWaypoint point ? point.CreateFlat : !(this is SWPlaceLocator locator) || locator.CreateFlat;

	public static Transform StandOnEdge( Transform mount, float height )
	{
		return new Transform( mount.Position + mount.Up * (height * 0.5f), mount.Rotation * Rotation.FromPitch(-90) );
	}

	static Transform SeatModel( Transform tx, int id, Vector3 center, Vector3 size )
	{
		if ( id == SWDiskLock.Spindle ) tx.Position += tx.Up * SWDiskLock.MountOffset;
		else if ( SWDiskShape.Known(id) || id >= 400 && id <= 406 )
			tx.Position -= tx.Rotation.Up * (center.z - size.z*0.5f);
		return tx;
	}

	bool ValidButtonSettings( string settings )
	{
		try
		{
			foreach ( var pair in Json.ParseToJsonObject( settings ) )
			{
				if ( pair.Value == null ) return false;
				switch ( pair.Key )
				{
					case "Caption": pair.Value.GetValue<string>(); break;
					case "Housing": pair.Value.GetValue<int>(); break;
					case "OnColor": case "OffColor":
						if ( !(this is SWPlaceDynamicButton) || !Color.Parse( pair.Value.GetValue<string>() ).HasValue ) return false;
						break;
					case "StartOn": case "PositiveSetOnly":
						if ( !(this is SWPlaceButton) ) return false;
						pair.Value.GetValue<bool>(); break;
					case "Toggle": case "OutputEntity": pair.Value.GetValue<bool>(); break;
					case "OnValue": case "OffValue": if ( !float.IsFinite( pair.Value.GetValue<float>() ) ) return false; break;
					default: return false;
				}
			}
			return true;
		}
		catch ( Exception ) { return false; }
	}

	bool ValidOperationSettings( string settings )
	{
		try
		{
			string name = null;
			foreach ( var pair in Json.ParseToJsonObject( settings ) )
			{
				if ( pair.Value == null ) return false;
				switch ( pair.Key )
				{
					case "Caption": pair.Value.GetValue<string>(); break;
					case "Housing": pair.Value.GetValue<int>(); break;
					case "Literal":
						if ( !(this is SWPlaceText) ) return false;
						pair.Value.GetValue<string>();
						break;
					case "Operation": name = pair.Value.GetValue<string>(); break;
					default: return false;
				}
			}
			if ( name == null ) return true;
			if ( this is SWPlaceFunction ) return Enum.TryParse<SWUnaryOp>( name, out var opFunction ) &&
				opFunction.ToString() == name && (int)opFunction >= 0 && (int)opFunction <= (int)SWUnaryOp.BitNot && SWLimits.On( SWLimits.UnaryGroup( opFunction ) );
			if ( this is SWPlaceMulti ) return Enum.TryParse<SWFold>( name, out var opMulti ) &&
				opMulti.ToString() == name && (int)opMulti >= 0 && (int)opMulti <= (int)SWFold.Select;
			if ( this is SWPlaceMeasure ) return Enum.TryParse<SWMeasureOp>( name, out var opMeasure ) &&
				opMeasure.ToString() == name && (int)opMeasure >= 0 && (int)opMeasure <= (int)SWMeasureOp.LessOrEqual;
			if ( this is SWPlaceCalendar ) return Enum.TryParse<SWCalendarOp>( name, out var opCalendar ) &&
				opCalendar.ToString() == name && (int)opCalendar >= 0 && (int)opCalendar <= (int)SWCalendarOp.TimeDateDecoder;
			if ( this is SWPlaceText ) return Enum.TryParse<SWTextOp>( name, out var opText ) &&
				opText.ToString() == name && (int)opText >= 0 && (int)opText <= (int)SWTextOp.ToCode;
			if ( this is SWPlaceVectorGate ) return Enum.TryParse<SWVectorOp>( name, out var opVectorGate ) &&
				opVectorGate.ToString() == name && (int)opVectorGate >= 0 && (int)opVectorGate <= (int)SWVectorOp.ToStringValue;
			if ( this is SWPlaceAngleGate ) return Enum.TryParse<SWAngleOp>( name, out var opAngleGate ) &&
				opAngleGate.ToString() == name && (int)opAngleGate >= 0 && (int)opAngleGate <= (int)SWAngleOp.ToStringValue;
			if ( this is SWPlaceServerinfo ) return Enum.TryParse<SWServerOp>( name, out var report ) &&
				report.ToString() == name && (int)report >= 0 && (int)report <= (int)SWServerOp.Uptime;
			if ( this is SWPlaceEntityGate ) return Enum.TryParse<SWEntityOp>( name, out var opEntityGate ) &&
				opEntityGate.ToString() == name && (int)opEntityGate >= 0 && (int)opEntityGate <= (int)SWEntityOp.Scale;
			return false;
		}
		catch ( Exception ) { return false; }
	}

	// Script tools can read the serialized settings but cannot inspect CLR
	// property types. Use the same keys and JSON shapes as WriteConfiguration.
	protected bool ValidModeSettings( string settings )
	{
		try
		{
			var schema = Json.ParseToJsonObject( Settings() );
			foreach ( var pair in Json.ParseToJsonObject( settings ) )
			{
				var expected = schema[pair.Key];
				var value = pair.Value;
				if ( expected == null || value == null ) return false;
				switch ( expected.GetValueKind().ToString() )
				{
					case "True": case "False": value.GetValue<bool>(); break;
					case "Number":
						if ( this is SWPlaceTargetFinder )
						{
							if ( pair.Key == "MaxTargets" && (value.GetValue<int>() < 1 || value.GetValue<int>() > 10) ) return false;
							if ( pair.Key == "MaxBogeys" && (value.GetValue<int>() < 0 || value.GetValue<int>() > 30) ) return false;
							if ( (pair.Key == "MinRange" || pair.Key == "Radius") && (value.GetValue<float>() < 1f || value.GetValue<float>() > 10000f) ) return false;
						}
						if ( this is SWPlaceMotor || this is SWPlaceServo )
						{
							float setting = value.GetValue<float>();
							if ( !float.IsFinite( setting ) || setting < 0f ) return false;
							if ( this is SWPlaceServo && (pair.Key == "Torque" && setting < 10 ||
								pair.Key == "MaxSpeed" && (setting < 1 || setting > 1440) ||
								pair.Key == "Friction" && setting > 100) ) return false;
							if ( pair.Key == "RPM" && setting > 120 || pair.Key == "Torque" && setting > 10000 ||
								pair.Key == "Friction" && setting > SWMotor.MaxFriction || pair.Key == "ForceLimit" && setting > 50000 ||
								pair.Key == "PositionOffset" && setting > 512 ) return false;
						}
						if ( this is SWPlaceLcd && (pair.Key=="Columns" || pair.Key=="Rows") )
						{
							int n=value.GetValue<int>();
							if ( n<1 || n>(pair.Key=="Columns"?56:16) ) return false;
						}
						switch ( pair.Key )
						{
							case "Housing":
								int housing = value.GetValue<int>();
								if ( (SWScreenFit.Known(DefaultHousing) || this is SWPlaceLocator || this is SWPlaceWaypoint || this is SWPlaceRtCamera || this is SWPlaceIndicator || this is SWPlaceTargetFinder) && housing != 0 && SelectHousing(housing) != housing ) return false;
								if ( this is SWPlaceCdRay && housing != 0 && !SWDiskHead.Models.Contains(housing) ) return false;
								if ( IsThruster && housing != 0 && housing != SWModel.ThrustHousing( housing ) ) return false;
								break;
							case "MaxFadeTime":
								float cutoff = value.GetValue<float>();
								if ( !float.IsFinite(cutoff) || cutoff < 0 || cutoff > 100 ) return false;
								break;
							case "Range":
								float range = value.GetValue<float>();
								if ( !float.IsFinite(range) || this is SWPlaceWaypoint && (range < 1 || range > 2000) || this is SWPlaceCdRay && (range < 1 || range > 512) ) return false;
								break;
							case "Force": case "ForceMin": case "ForceMax":
								float number = value.GetValue<float>();
								if ( !float.IsFinite( number ) || IsThruster && (number < (pair.Key == "Force" ? 1f : -10000f) || number > 10000f) ) return false;
								break;
							case "Channel": case "MaxBogeys": case "NormalPosition":
							case "Poles": case "Throws": case "Signals": case "MaxTargets":
							case "ButtonCount": case "SwitchCount": case "KnobCount":
								value.GetValue<int>();
								break;
							default: if ( !float.IsFinite( value.GetValue<float>() ) ) return false; break;
						}
						break;
					case "String":
						if ( !ValidModeChoice( pair.Key, value.GetValue<string>() ) ) return false;
						break;
					case "Object":
						if ( !(this is SWPlaceRelay) || !Enum.IsDefined( Json.Deserialize<ClientInput>( value.ToJsonString() ).Source ) ) return false;
						break;
					default: return false;
				}
			}
			return true;
		}
		catch ( Exception ) { return false; }
	}

	bool ValidModeChoice( string key, string name )
	{
		if ( this is SWPlaceValues && key.StartsWith( "Type" ) )
			return Enum.TryParse<SWConstantKind>( name, out var kind ) && Enum.IsDefined( kind ) && kind.ToString() == name;
		switch ( key )
		{
			case "DriveMode": return Enum.TryParse<SWMotorMode>( name, out var drive ) && Enum.IsDefined( drive ) && drive.ToString() == name;
			case "Effect": return Enum.TryParse<SWMonitorEffect>( name, out var effect ) && Enum.IsDefined( effect ) && effect.ToString() == name;
			case "UnderwaterEffect": return Enum.TryParse<SWUnderwaterEffect>( name, out var wet ) && Enum.IsDefined( wet ) && wet.ToString() == name;
			case "Exhaust": return Enum.TryParse<SWThrustEffect>( name, out var exhaust ) && Enum.IsDefined( exhaust ) && exhaust.ToString() == name;
			case "ThrustSound": return Enum.TryParse<SWThrustSound>( name, out var sound ) && Enum.IsDefined( sound ) && sound.ToString() == name;
			case "Axes": return Enum.TryParse<SWThrustSpace>( name, out var axes ) && Enum.IsDefined( axes ) && axes.ToString() == name;
			case "Dimensions": case "VectorValue": case "AngleValue":
				return Vector3.TryParse( name, out var v ) && float.IsFinite( v.Length );
			case "Style": return Enum.TryParse<SWGaugeStyle>( name, out var style ) && Enum.IsDefined(style) && style.ToString() == name;
			case "ShowValue": return Enum.TryParse<SWGaugeValue>( name, out var value ) && Enum.IsDefined(value) && value.ToString() == name;
			case "Finish": return Enum.TryParse<SWGaugeFinish>( name, out var finish ) && Enum.IsDefined(finish) && finish.ToString() == name;
			case "Low": case "High": case "BackgroundColour": case "TextColour":
				var color = Color.Parse( name );
				return color.HasValue && float.IsFinite( color.Value.r ) && float.IsFinite( color.Value.g )
					&& float.IsFinite( color.Value.b ) && float.IsFinite( color.Value.a );
			case "LowColour": case "HighColour": case "Colour": case "PlayerColor": return Color.Parse( name ).HasValue;
			default: return true;
		}
	}

	public GameObject Build( GameObject support, Transform tx, bool attach, bool force, string settings )
		=> Build( support, tx, attach, force, settings, MountToWorld );

	public GameObject Build( GameObject support, Transform tx, bool attach, bool force, string settings, bool mountToWorld )
		=> Build( support, tx, attach, force, settings, mountToWorld, CreateFlatMount );

	public GameObject Build( GameObject support, Transform tx, bool attach, bool force, string settings, bool mountToWorld, bool createFlat )
	{
		// Sandbox applies properties in order and catches conversion exceptions.
		// Validate the whole edit before a mode setter can disconnect anything.
		if ( (SWScreenFit.Known(DefaultHousing) || this is SWPlaceLocator || this is SWPlaceWaypoint || this is SWPlaceRtCamera || this is SWPlaceMotor || this is SWPlaceServo || this is SWPlaceCdRay || this is SWPlaceColorer || this is SWPlaceSpeed || this is SWPlaceScreen || this is SWPlaceRelay ||
			this is SWPlaceRadio || this is SWPlaceTargetFinder || this is SWPlaceInteractiveprop || this is SWPlaceRanger ||
			this is SWPlaceTextreceiver || this is SWPlaceValues || IsThruster || this is SWPlacePlug ||
			this is SWPlaceSocket || this is SWPlaceLight || this is SWPlaceIndicator || this is SWPlaceHudindicator || this is SWPlaceHoloemitter || this is SWPlaceHologrid || IsProjection || this is SWPlaceRtScreen) &&
			!ValidModeSettings( settings ) ) return null;
		if ( (this is SWPlaceFunction || this is SWPlaceMulti || this is SWPlaceMeasure || this is SWPlaceCalendar ||
			this is SWPlaceText || this is SWPlaceVectorGate || this is SWPlaceAngleGate || this is SWPlaceEntityGate || this is SWPlaceServerinfo) &&
			!ValidOperationSettings( settings ) ) return null;
		if ( (this is SWPlaceButton || this is SWPlaceDynamicButton) && !ValidButtonSettings( settings ) ) return null;
		if ( this is SWPlaceLatch && !SWLatch.ValidSettings( settings ) ) return null;
		if ( this is SWPlaceClock && !SWClock.ValidSettings( settings ) ) return null;
		if ( this is SWPlaceGate && !SWGate.ValidSettings( settings ) ) return null;
		if ( this is SWPlaceBeacon && !SWBeacon.ValidSettings( settings ) ) return null;
		if ( this is SWPlaceCdDisk && !SWPlaceCdDisk.Validate( settings ) ) return null;
		if ( PlaceOnly && Match(support) != null ) return null;
		var existing = force ? null : Match( support );
		if ( existing != null )
		{
			if ( existing is SWWaypoint point )
			{
				var range = Json.ParseToJsonObject( settings )["Range"];
				if ( range != null ) point.Range = range.GetValue<float>();
				return point.GameObject;
			}
			if ( existing is SWDisk existingDisk ) return SWPlaceCdDisk.UpdateDisk( existingDisk, settings );
			int previous = existing.BodyId;
			var function = existing as SWFunction;
			var unary = function == null ? SWUnaryOp.Identity : function.Operation;
			// Compare only the final set for devices with interacting settings.
			bool batch = existing is SWBeacon || existing is SWRelay || existing is SWInteractiveProp ||
				existing is SWRanger || existing is SWTextReceiver || existing is SWConstants;
			if ( batch ) existing.BeginConfiguration();
			try { ApplyConfiguration( existing, settings ); }
			finally { if ( batch ) existing.EndConfiguration(); }
			if ( function != null && !SWLimits.On(SWLimits.UnaryGroup(function.Operation)) ) function.Operation = unary;
			if ( existing is SWFinder finder ) finder.ResetSelection();
			if ( existing is SWLcd lcd ) lcd.Configure(true);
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
			if ( device is SWDisk optical ) SWPlaceCdDisk.Seat( optical, tx, settings );
			device.RefreshBody();
			if ( (device is SWLocator || device is SWWaypoint) && !createFlat )
				obj.WorldTransform = StandOnEdge( tx, obj.GetComponent<BoxCollider>(true).Scale.x );
			else if ( device is SWGraphics screen && !screen.CreateFlat || device is SWScope scope && !scope.CreateFlat )
				obj.WorldTransform = SWPlacement.StandOnEdge( tx, device.ScreenFace.Size.x );
			if ( device is SWDisk placed ) placed.Paint();
			if ( device is SWDiskLock ) obj.WorldTransform = SeatModel( tx, SWDiskLock.Spindle, Vector3.Zero, Vector3.Zero );
			if ( device.BodyId >= 400 && device.BodyId <= 406 )
			{
				var box = device.GetComponent<BoxCollider>(true);
				obj.WorldTransform = SeatModel( tx, device.BodyId, box.Center, box.Scale );
			}
		}
		if ( device is SWEgpCanvas projection && projection.Freeze )
			obj.GetComponent<Rigidbody>().MotionEnabled = false;
		if ( attach || device is SWEgpCanvas && mountToWorld )
		{
			var body = support.GetComponentInParent<Rigidbody>();
			bool world = !body.IsValid() || IsWorldObject( support );
			if ( device is SWEgpCanvas && !(world ? mountToWorld : attach) ) return obj;
			if ( world && !mountToWorld )
			{
				var own = obj.GetComponent<Rigidbody>();
				if ( own.IsValid() ) own.MotionEnabled = false;
			}
			else
			{
				// Map traces hit transient, hidden collision children. Anchor to the
				// map itself so saves and E2 have a stable world endpoint.
				var target = world ? support : body.GameObject;
				if ( world && support.GetComponentInParent<MapInstance>() is MapInstance map ) target = map.GameObject;
				var frame = Joint.GetBodyLocalFrame( target, obj.WorldTransform );
				var joint = CreatePlacementWeld( obj, target, new Transform( Vector3.Zero, Rotation.Identity ), frame );
				if ( device is SWThrust thrust ) thrust.AttachTo( joint );
			}
		}
		return obj;
	}

	// WeldTool removes the entire object which owns a FixedJoint. Keep the
	// joint disposable while the device root owns its physics and cables.
	public const string WeldHostName = "Wire placement weld";
	public static FixedJoint CreatePlacementWeld( GameObject obj, GameObject support, Transform first, Transform second )
	{
		var host = new GameObject( false, WeldHostName );
		host.Parent = obj;
		host.LocalTransform = new Transform( Vector3.Zero, Rotation.Identity );
		host.Tags.Add( "constraint" );
		var joint = host.AddComponent<FixedJoint>();
		joint.Attachment = Joint.AttachmentMode.LocalFrames;
		joint.LocalFrame1 = first;
		joint.LocalFrame2 = second;
		joint.AngularFrequency = 0f;
		joint.LinearFrequency = 0f;
		joint.Body = support;
		joint.EnableCollision = false;
		// WireLib.Weld disables contacts with third bodies too. Thrusters
		// already manage their contacts through their replicated weld state.
		if ( !obj.GetComponent<SWThrust>(true).IsValid() ) host.AddComponent<SWWorldWeldContacts>();
		host.Enabled = true;
		return joint;
	}

	// Send the complete contact frame. Recomputing yaw on receipt would change
	// local X and Y when a moving support rolls between the trace and the RPC.
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void MountRequest( GameObject support, Rigidbody body, Transform local, bool attach, string settings, bool mountToWorld = true )
	{
		if ( !IsThruster || !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller ) return;
		if ( !support.IsValid() || support.Scene != Scene || !CanTarget( support ) || support.GetComponentInParent<Player>() != null ) return;
		if ( settings == null || settings.Length > 16384 || body != support.GetComponentInParent<Rigidbody>() ) return;
		if ( body != null && (!body.IsValid() || !CanTarget( body.GameObject )) ) return;
		var frame = body.IsValid() ? body.GameObject : support;
		var pose = frame.WorldTransform.ToWorld( local );
		if ( !((pose.Position - Player.EyeTransform.Position).Length <= ToolTraceDistance) ||
			!(MathF.Abs( pose.Forward.Length - 1 ) < 0.001f) || !(MathF.Abs( pose.Up.Length - 1 ) < 0.001f) ) return;
		Submit( support, new Transform( pose.Position, pose.Rotation ), attach, true, settings, false, mountToWorld );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void PlaceRequest( GameObject support, Transform local, int angle, bool attach, bool force, string settings, bool autoLink, bool mountToWorld = true, bool createFlat = true )
	{
		// Paired controllers require validation of both attachment points.
		if ( this is SWPlaceHydraulic || this is SWPlaceMotor || this is SWPlaceServo || this is SWPlaceMultiSegmentLcd ) return;
		if ( !Networking.IsHost || !Active || !Player.IsValid() || !support.IsValid() || support.Scene != Scene ) return;
		if ( IsThruster && Player.Network.Owner != Rpc.Caller ) return;
		if ( !CanTarget( support ) || support.GetComponentInParent<Player>() != null ) return;
		if ( settings == null || settings.Length > 16384 || angle < 0 || angle >= 360 ) return;
		var aim = support.WorldTransform.ToWorld( local );
		if ( !((aim.Position - Player.EyeTransform.Position).Length <= 4096f) || !float.IsFinite( aim.Forward.Length ) ) return;
		var placement = IsProjection ? EmitterPose( aim.Position, aim.Forward, angle )
			: IsThruster ? ThrustPose( aim.Position, aim.Forward, angle )
			: Placement( aim.Position, aim.Forward, Player.EyeTransform.Forward, angle );
		Submit( support, placement, attach, force, settings, autoLink, mountToWorld, null, createFlat );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void PlaceLockRequest( GameObject support, Transform local, int angle, bool attach, bool mountToWorld = true )
	{
		if ( !(this is SWPlaceCdRay) || !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller ) return;
		if ( !support.IsValid() || support.Scene != Scene || !CanTarget(support) || support.GetComponentInParent<Player>().IsValid() ) return;
		if ( support.GetComponentInParent<SWDiskLock>().IsValid() || support.GetComponentInParent<SWDiskHead>().IsValid() ) return;
		var body = support.GetComponentInParent<Rigidbody>();
		if ( body.IsValid() && !CanTarget(body.GameObject) ) return;
		var aim = support.WorldTransform.ToWorld(local);
		if ( angle < 0 || angle >= 360 || !(MathF.Abs(aim.Forward.Length-1) < .001f) ||
			!((aim.Position - Player.EyeTransform.Position).Length <= ToolTraceDistance) ) return;
		var tool = GetComponent<SWPlaceCdLock>(true);
		if ( !tool.IsValid() ) return;
		var tx = Placement( aim.Position, aim.Forward, Player.EyeTransform.Forward, angle );
		Submit( support, tx, attach, true, "{}", false, mountToWorld, tool );
	}

	void Submit( GameObject support, Transform placement, bool attach, bool force, string settings, bool autoLink, bool mountToWorld, SWPlaceCdLock shortcut = null, bool createFlat = true )
	{
		SWPlacement tool = shortcut == null ? this : shortcut;
		if ( tool.AssetPath == "" ) return;
		var input = shortcut == null ? ToolInput.Primary : ToolInput.Secondary;
		bool update = !force && tool.Match( support ) != null;
		if ( !FireToolAction( input, update ) ) return;
		var spawn = update ? null : SWSpawn.Begin( Scene, Player.Network.Owner, tool.AssetPath, placement );
		if ( !update && spawn == null ) return;
		var obj = tool.Build( support, placement, attach, force, settings, mountToWorld, createFlat );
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
			AddUndoObject( obj, tool.Name );
		}
		FirePostToolAction( input );
	}
}


public sealed class SWThrustPreset : Sandbox.UI.Label
{
	public SWPlacement Tool;
	protected override void OnClick( Sandbox.UI.MousePanelEvent e ) { Choose(); }
	public void Choose()
	{
		Tool.ThrustPreset( Text );
		Parent.Parent.Children.OfType<UISheet>().First().Rebuild();
	}
}

// A surface frame at zero spin, expressed in the selected body's coordinates.
public sealed class SWVectorMount
{
	public GameObject Target;
	public GameObject Frame;
	public Rigidbody Body;
	public Transform Contact;
	public float Degrees;
	bool _snapped;
	float _shown;
	public bool Valid() => Target.IsValid() && Frame.IsValid() && Target.GetComponentInParent<Rigidbody>() == Body &&
		(Body == null ? Frame == Target : Body.IsValid() && Frame == Body.GameObject);
	public Transform Rotate( float delta, bool snap )
	{
		if ( _snapped && !snap ) Degrees = _shown;
		_snapped = snap;
		Degrees = (Degrees + delta) % 360;
		_shown = snap ? MathF.Round( Degrees / 45f ) * 45f : Degrees;
		var local = Contact;
		local.Rotation = Contact.Rotation * Rotation.FromYaw( _shown );
		return local;
	}

	static void Arrow( Scene scene, Vector3 start, Vector3 direction, Color color, string label )
	{
		var end = start + direction;
		var back = direction.Normal * 3f;
		var side = Rotation.LookAt( direction ).Left * 1.5f;
		var overlay = scene.DebugOverlay;
		overlay.Line( start, end, color, overlay: true );
		overlay.Line( end, end-back+side, color, overlay: true );
		overlay.Line( end, end-back-side, color, overlay: true );
		var text = new TextRendering.Scope( label, color, 14f )
		{
			Shadow = new TextRendering.Shadow { Enabled = true, Color = Color.Black, Offset = 1, Size = 3 }
		};
		overlay.Text( end+back, text, TextFlag.CenterBottom, overlay: true );
	}
	static void Arrows( Scene scene, Vector3 point, Vector3 axis, bool reverse )
	{
		var side = Rotation.LookAt( axis ).Left * 4f;
		Arrow( scene, point+side, axis*39, Color.Cyan, "Exhaust" );
		Arrow( scene, point-side, axis*(reverse ? 26 : -26), Color.Yellow, "Force" );
	}
	public static void Inspect( SWVectorThruster jet )
	{
		if ( jet.Running ) Arrows( jet.Scene, jet.WorldTransform.PointToWorld( jet.Outlet ), jet.ExhaustAxis, jet.AppliedForce < 0 );
	}
	public static void Axes( Scene scene, Transform pose, SWThrustSpace mode )
	{
		Arrow( scene, pose.Position, pose.Forward*18, Color.Red, "X" );
		Arrow( scene, pose.Position, pose.Rotation.Left*18, Color.Green, "Y" );
		Arrow( scene, pose.Position, pose.Rotation.Up*18, Color.Blue, "Z" );
		// Example for X=1, Mul=1. Mixed space can project vertical X to zero.
		var axis = mode == SWThrustSpace.World ? Vector3.Forward : pose.Forward;
		if ( mode == SWThrustSpace.LocalXYWorldZ ) axis.z = 0;
		if ( axis.Length > 0.0001f ) Arrows( scene, pose.Position+pose.Rotation.Up*27, axis.Normal, false );
	}
}
