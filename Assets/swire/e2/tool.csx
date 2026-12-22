// The placement tool owns the local document session. Only explicit upload
// and placement send source to the host. A stale tab cannot overwrite a chip.
[HiddenToolMode]
[Title( "Wire Expression 2" ), Group( "Wire / Chips, Gates" ), Icon( "code" )]
public sealed class SWPlaceExpression2 : SWPlacement
{
	public override string AssetPath => "swire/computing/expression2.prefab";
	public override string ToolId => "SWPlaceExpression2";
	public override int DefaultHousing => 54;
	public override float Depth => 14f;
	public override float Span => 20f;
	[Property, Title( "Label" )] public string Caption { get; set; } = "";
	public override GameObject CloneDevice()
	{
		var obj = base.CloneDevice();
		if ( obj.IsValid() || !Game.IsEditor || !FileSystem.Mounted.FileExists(AssetPath) ) return obj;

		// During editor hotload a newly compiled prefab can be mounted before
		// the active game resource list refreshes. Clone our fixed addon asset
		// in a scratch scene so the engine remaps all child and component IDs.
		Log.Info("SWire Expression 2 using mounted source in the editor");
		var source = Json.ParseToJsonObject(FileSystem.Mounted.ReadAllText(AssetPath));
		var staging = new Scene();
		try
		{
			GameObject template;
			using ( staging.Push() )
			{
				template = new GameObject();
				template.Deserialize(source["RootObject"].AsObject());
			}
			return template.Clone();
		}
		finally { staging.Destroy(); }
	}
	public override string Settings() => WriteConfiguration<SW2Chip>();
	public override SWDevice Match( GameObject obj ) => obj.GetComponent<SW2Chip>();
	public override string Description => _feedback > 0f ? _message : "Right-click to code. Left-click to place or upload the active tab.";
	public override string PrimaryAction => _existing ? "Upload program" : "Place chip";
	public override string SecondaryAction => _existing ? "Edit program" : "Open editor";
	public override string ReloadAction => (_existing ? "Restart chip" : "Rotate 45°") + ModelHint;
	public override bool AbsorbMouseInput => Editor != null && Editor.Visible;
	public SW2Editor Editor;
	bool _existing;
	int _angle;
	float _feedback;
	float _nextUpload;
	float _nextRead;
	float _nextInspect, _nextExtensions;
	float _closed;
	string _message = "";
	public void Notify( string text )
	{
		_message = text;
		_feedback = 4;
		if ( Editor != null && Editor.Visible ) Editor.Message( text );
	}
	public override void OnControl()
	{
		if ( AbsorbMouseInput || _closed > 0 || ApplySelectedModel() ) return;
		var hit = TraceSelect();
		IsValidState = hit.IsValid() && !hit.IsPlayer;
		var obj = IsValidState ? hit.GameObject : null;
		var chip = obj.IsValid() ? obj.GetComponent<SW2Chip>() : null;
		_existing = chip.IsValid() && !Input.Down("run");
		if ( Input.Pressed("attack2") )
		{
			if ( Editor == null ) Editor = new SW2Editor();
			ClearPreview();
			Editor.Open( this );
			if ( Editor.Visible && chip.IsValid() ) Request( chip,"Edit",0,"",Editor.BeginEdit() );
			return;
		}
		if ( !IsValidState ) { ClearPreview(); return; }
		if ( Input.Pressed("reload") )
		{
			if ( _existing ) Request( chip,"Restart",0,"",0 );
			else _angle = (_angle+45)%360;
		}
		var tx = hit.WorldTransform();
		if ( _existing ) ClearPreview();
		else Preview( obj,Placement(tx.Position,tx.Forward,Player.EyeTransform.Forward,_angle) );
		if ( !Input.Pressed("attack1") ) return;
		if ( Editor == null ) Editor = new SW2Editor();
		Editor.Restore();
		var doc = Editor.Active;
		if ( _existing ) Request( chip,"Upload",doc.Target == chip ? doc.Revision : chip.Revision,doc.Code,Editor.BeginUpload(chip) );
		else PlaceProgram( obj,hit.LocalTransform,_angle,Attach,MountToWorld,Settings(),doc.Code );
		ShootEffects(hit);
	}
	public void Closed() { _closed = 0.2f; ClearPreview(); }
	protected override void OnUpdate()
	{
		_feedback -= Time.Delta;
		_nextUpload -= Time.Delta;
		_nextRead -= Time.Delta;
		_nextInspect -= Time.Delta;
		_nextExtensions -= Time.Delta;
		_closed -= Time.Delta;
		if ( Editor != null && Editor.Visible ) Editor.Tick( Time.Delta );
	}
	protected override void OnDisabled()
	{
		if ( Editor != null ) Editor.Close();
		base.OnDisabled();
	}
	bool Allowed( GameObject obj )
	{
		if ( !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller || !obj.IsValid() || obj.Scene != Scene ) return false;
		if ( obj.GetComponentInParent<Player>() != null || !CanTarget(obj) ) return false;
		return true;
	}
	SW2Compiler Validate( string source )
	{
		if ( _nextUpload > 0 ) { Reply(null,"Error","Wait a moment before uploading again",0,0); return null; }
		_nextUpload = 0.35f;
		var program = new SW2Compiler();
		if ( program.Compile(source) && program.Bind() ) return program;
		Reply(null,"Error",program.Error,0,0);
		return null;
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void ReadExtensions( int ticket )
	{
		if ( !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner!=Rpc.Caller || _nextExtensions>0 ) return;
		_nextExtensions = 1;
		ExtensionReply(ticket,SW2Availability.Snapshot());
	}
	[Rpc.Owner( NetFlags.HostOnly )]
	public void ExtensionReply( int ticket, string enabled )
	{
		if ( Editor!=null && Editor.Visible ) Editor.ReceiveExtensions(ticket,enabled);
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void PlaceProgram( GameObject support, Transform local, int angle, bool attach, bool mountToWorld, string settings, string source )
	{
		if ( !Allowed(support) || angle < 0 || angle >= 360 || settings == null || settings.Length > 1024 ) return;
		var aim = support.WorldTransform.ToWorld( local );
		if ( !((aim.Position - Player.EyeTransform.Position).Length <= 4096f) || !float.IsFinite(aim.Forward.Length) ) return;
		var program = Validate(source);
		if ( program == null || !FireToolAction(ToolInput.Primary,false) ) return;
		var tx = Placement(aim.Position,aim.Forward,Player.EyeTransform.Forward,angle);
		var spawn = SWSpawn.Begin( Scene, Player.Network.Owner, AssetPath, tx );
		if ( spawn == null ) { Reply(null,"Error","Placement denied",0,0); return; }
		var obj = Build( support,tx,attach,true,settings,mountToWorld );
		if ( !obj.IsValid() ) return;
		SetOwner(obj);
		var chip = obj.GetComponent<SW2Chip>();
		chip.Install(program,source,true);
		if ( !spawn.Publish( obj ) ) return;
		Track(obj);
		AddUndoObject(obj,Name);
		FirePostToolAction(ToolInput.Primary);
		Reply(null,"Placed","Expression 2 placed",0,0);
	}
	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Request( SW2Chip chip, string action, int revision, string source, int ticket )
	{
		if ( !chip.IsValid() || !chip.Active || !Allowed(chip.GameObject) || !chip.CanEdit(Rpc.Caller) ||
			!((chip.WorldPosition-Player.EyeTransform.Position).Length <= 4096f) )
		{
			Reply(null,"Error","Chip unavailable, out of range or owned by another player",0,0);
			return;
		}
		if ( action == "Edit" )
		{
			if ( _nextRead > 0 ) return;
			_nextRead = 0.35f;
			Reply(chip,action,chip.SourceCode,chip.Revision,ticket);
			return;
		}
		if ( action == "Inspect" )
		{
			if ( _nextInspect > 0 || chip.Machine == null ) return;
			_nextInspect = 0.3f;
			var vm = chip.Machine;
			string output = chip.Status + "\nBreen   " + chip.LastMilliseconds.ToString("0.000") + " ms   " + chip.DeferredSteps + " deferred steps\n" + vm.Spent + " / " + vm.Budget + " ops\n";
			foreach ( var f in vm.Program.Fields )
			{
				if ( output.Length > 2400 ) break;
				output += "\n" + f.Mode + "   " + f.Name + "\n" + SWText.Clip(vm.Fields[f.Slot].Display(),64) + "\n";
			}
			Reply(chip,action,output+"\nCONSOLE\n"+vm.ConsoleText,chip.Revision,0);
			return;
		}
		if ( action == "Upload" )
		{
			if ( revision != chip.Revision ) { Reply(chip,"Error","Chip changed. Reopen it before uploading.",chip.Revision,0); return; }
			var program = Validate(source);
			if ( program == null || !FireToolAction(ToolInput.Primary,true) ) return;
			chip.Install(program,source,true);
			FirePostToolAction(ToolInput.Primary);
			Reply(chip,action,"Uploaded",chip.Revision,ticket);
		}
		else if ( action == "Restart" || action == "Pause" )
		{
			if ( _nextUpload > 0 || !FireToolAction(ToolInput.Reload,true) ) return;
			_nextUpload = 0.2f;
			chip.Control(action);
			FirePostToolAction(ToolInput.Reload);
			Reply(chip,action,action == "Restart" ? "Restarting" : (chip.Paused ? "Paused" : "Running"),chip.Revision,0);
		}
	}
	[Rpc.Owner( NetFlags.HostOnly )]
	public void Reply( SW2Chip chip, string action, string message, int revision, int ticket )
	{
		if ( action == "Edit" )
		{
			if ( Editor != null && chip.IsValid() ) Editor.ReceiveEdit(chip,message,revision,ticket);
			return;
		}
		if ( action == "Inspect" )
		{
			if ( Editor != null && Editor.Visible && Editor.Active.Target == chip ) Editor.Inspect(message,revision);
			return;
		}
		if ( action == "Upload" && Editor != null && chip.IsValid() ) Editor.Uploaded(chip,revision,ticket);
		Notify(message);
	}
}
