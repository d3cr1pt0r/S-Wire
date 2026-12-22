public sealed class SWGlassTransfer
{
	public int Ticket,Count,Next,Revision;
	public GameObject Hit;
	public Rigidbody Support;
	public Transform Local;
	public string Key,Caption,Data="";
	public float Scale,Deadline;
	public bool Upright,Attach,MountToWorld,Interactive;
	public bool Append( int index, string part )
	{
		if ( index!=Next || Next>=Count || part==null || part.Length==0 || part.Length>4000 || Data.Length+part.Length>65536 ) return false;
		Data+=part; Next++;
		return true;
	}
}

[HiddenToolMode]
[Title( "Wire Multi-segment LCD" ), Group( "Wire / Visuals/Screens" ), Icon( "display_settings" )]
public sealed class SWPlaceMultiSegmentLcd : SWPlacement
{
	public override string AssetPath => "swire/outputs/multisegmentlcd.prefab";
	public override string ToolId => "SWPlaceMultiSegmentLcd";
	public override SWDevice Match( GameObject obj ) => obj.GetComponent<SWMultiSegmentLcd>();
	[Property, Title("Label")] public string Caption { get; set; }="";
	public override string Settings() => WriteConfiguration<SWMultiSegmentLcd>();
	[Property, Hide] public string CaseKey { get; set; }="monitor";
	[Property, Title("Mount upright")] public bool Upright { get; set; }=true;
	[Property, Title("Use housing controls")] public bool Interactive { get; set; }=true;
	[Property, Title("Screen scale"), Range(0.25f,10f), Step(0.05f)] public float ScaleFactor { get; set; }=1;
	public SWGlassLibrary Library=new SWGlassLibrary();
	public SWGlassEditor Editor;
	public override bool AbsorbMouseInput => Editor!=null && Editor.Visible;
	public override string Description => Time.Now<_until?_notice:"Right-click to design and test. Shift + click always places a new panel.";
	public override string PrimaryAction => _existing?"Upload layout":"Place panel";
	public override string SecondaryAction => _existing?"Download copy":"Open layout editor";
	public override string ReloadAction => "Rotate 45°  ·  Shift + R change housing";
	SWGlassView _ghost;
	string _last,_notice="";
	float _lift;
	bool _existing;
	float _until,_closed,_cooldown;
	int _ticket;
	SWGlassTransfer _transfer;
	SWGlassTab _sent;
	string _submitted;
	SWMultiSegmentLcd _confirm;
	public void Notify( string s )
	{
		_notice=s; _until=Time.Now+4;
		if ( AbsorbMouseInput ) Editor.Message(s);
		else Notices.AddNotice("info",s,3f);
	}
	[Button("Open layout editor")]
	public void OpenEditor()
	{
		HideGhost();
		Library.Restore();
		if ( Editor==null ) Editor=new SWGlassEditor();
		Editor.Open(this);
	}
	public void Closed() { _closed=Time.Now+0.2f; }
	void HideGhost()
	{
		if ( _ghost!=null ) _ghost.Dispose();
		_ghost=null;
	}
	public void ShowPreview( Transform tx )
	{
		var tab=Library.Active;
		var key=CaseKey+"|"+ScaleFactor+"|"+Upright;
		if ( _ghost==null || _last!=key )
		{
			HideGhost();
			var body=SWLcdCase.Find(CaseKey);
			if ( body==null ) return;
			_ghost=new SWGlassView();
			_ghost.Create(tab.Plan,body,ScaleFactor,null);
			_lift=Upright?body.Size.x*ScaleFactor/2:0;
			_ghost.Draw(0);
			_last=key;
		}
		var root=_ghost.Root;
		root.WorldPosition=tx.Position+tx.Up*_lift;
		root.WorldRotation=tx.Rotation*(Upright?Rotation.FromPitch(-90):Rotation.Identity);
	}
	public override void OnControl()
	{
		if ( AbsorbMouseInput || Time.Now<_closed ) return;
		Library.Restore();
		var hit=TraceSelect();
		IsValidState=hit.IsValid() && !hit.IsPlayer;
		var obj=IsValidState?hit.GameObject:null;
		var lcd=obj.IsValid()?obj.GetComponent<SWMultiSegmentLcd>():null;
		bool shift=Input.Down("run");
		_existing=lcd.IsValid() && !shift;
		if ( Input.Pressed("attack2") )
		{
			if ( lcd.IsValid() )
			{
				if ( !lcd.CanEdit(Connection.Local) || lcd.Plan==null ) { Notify("Panel unavailable or owned by another player"); return; }
				if ( !Library.Open(lcd.Design) ) { Notify(Library.Notice); return; }
				var tab=Library.Active;
				tab.Target=lcd; tab.Revision=lcd.Revision; tab.Uploaded=lcd.Design;
				Caption=lcd.Caption; CaseKey=lcd.CaseKey; ScaleFactor=lcd.ScaleFactor; Upright=lcd.Upright; Interactive=lcd.Interactive;
			}
			OpenEditor(); return;
		}
		if ( !IsValidState ) { HideGhost(); return; }
		if ( Input.Pressed("reload") )
		{
			if ( shift && lcd.IsValid() )
			{
				var body=SWLcdCase.Find(CaseKey);
				if ( body==null ) return;
				var keep=new HashSet<string>();
				for ( int i=0;i<body.Buttons+body.Knobs;i++ ) keep.Add(body.Port(i));
				var lost=lcd.Pins().Outputs.Where(p=>!p.Reference && !keep.Contains(p.Name)).Select(p=>p.Name).ToList();
				if ( lost.Count>0 && (_confirm!=lcd || Time.Now>=_until || _notice!=Warning(lost)) )
				{ _confirm=lcd; Notify(Warning(lost)); return; }
				_confirm=null;
				Swap(lcd,lcd.Revision,CaseKey,ScaleFactor,Upright,Interactive);
				return;
			}
			Angle=Angle>135?Angle-315:Angle+45;
		}
		var aim=hit.WorldTransform();
		var pose=Placement(aim.Position,aim.Forward,Player.EyeTransform.Forward,Angle);
		if ( _existing ) HideGhost(); else ShowPreview(pose);
		if ( !Input.Pressed("attack1") ) return;
		if ( _existing ) Upload(lcd);
		else
		{
			var body=obj.GetComponentInParent<Rigidbody>();
			Send(obj,body,obj.WorldTransform.ToLocal(pose),-1,Attach);
		}
		ShootEffects(hit);
	}
	string Warning( List<string> lost ) => "Shift + R again removes "+string.Join(", ",lost);
	public void Upload( SWMultiSegmentLcd panel )
	{
		if ( !panel.IsValid() ) { Notify("Right-click a placed panel to link a tab"); return; }
		var t=Library.Active;
		Send(panel.GameObject,null,new Transform(Vector3.Zero,Rotation.Identity),panel==t.Target?t.Revision:panel.Revision,false);
	}
	void Send( GameObject obj, Rigidbody support, Transform local, int revision, bool attach )
	{
		_sent=Library.Active; _submitted=_sent.Data;
		var chunks=SWGlass.Chunks(_submitted);
		_ticket++;
		Begin(_ticket,obj,support,local,revision,attach,CaseKey,ScaleFactor,Upright,Interactive,chunks.Count,Caption,MountToWorld);
		for ( int i=0;i<chunks.Count;i++ ) Chunk(_ticket,i,chunks[i]);
	}
	protected override void OnUpdate()
	{
		if ( _transfer!=null && (Time.Now>_transfer.Deadline || !_transfer.Hit.IsValid()) ) _transfer=null;
		if ( AbsorbMouseInput )
		{
			if ( !Player.IsValid() || !Player.Active || Player.FindForConnection(Connection.Local)!=Player ) Editor.Close();
			else Editor.Tick();
		}
	}
	protected override void OnDisabled()
	{
		_transfer=null;
		HideGhost();
		if ( AbsorbMouseInput ) Editor.Close();
		base.OnDisabled();
	}
	bool Allowed( GameObject obj ) => Networking.IsHost && Active && Player.IsValid() && Player.Active &&
		Player.Network.Owner==Rpc.Caller && obj.IsValid() && obj.Scene==Scene && !obj.GetComponentInParent<Player>().IsValid() && CanTarget(obj);
	bool Editable( SWMultiSegmentLcd panel ) => panel.IsValid() && panel.Active && Allowed(panel.GameObject) &&
		panel.CanEdit(Rpc.Caller) && (panel.WorldPosition-Player.EyeTransform.Position).Length<=ToolTraceDistance;
	[Rpc.Host(NetFlags.OwnerOnly)]
	public void Begin( int ticket, GameObject hit, Rigidbody support, Transform local, int revision, bool attach,
		string key, float scale, bool upright, bool interactive, int count, string caption, bool mountToWorld = true )
	{
		if ( caption==null || caption.Length>128 || !Allowed(hit) || Time.Now<_cooldown || count<1 || count>17 || key==null || key.Length>20 || revision< -1 )
		{ Reply(ticket,null,0,"Panel unavailable or busy"); return; }
		_cooldown=Time.Now+0.25f;
		_transfer=new SWGlassTransfer { Ticket=ticket,Hit=hit,Caption=caption,Support=support,Local=local,Revision=revision,Attach=attach,MountToWorld=mountToWorld,
			Key=key,Scale=scale,Upright=upright,Interactive=interactive,Count=count,Deadline=Time.Now+6 };
	}
	[Rpc.Host(NetFlags.OwnerOnly)]
	public void Chunk( int ticket, int index, string part )
	{
		var t=_transfer;
		if ( t==null || ticket!=t.Ticket ) return;
		if ( !Allowed(t.Hit) || Time.Now>t.Deadline || !t.Append(index,part) )
		{ _transfer=null; Reply(ticket,null,0,"Upload interrupted"); return; }
		if ( t.Next<t.Count ) return;
		_transfer=null;
		string error=Commit(t);
		if ( error!="" ) Reply(ticket,null,0,error);
	}
	string Commit( SWGlassTransfer t )
	{
		if ( t.Revision>=0 )
		{
			var panel=t.Hit.GetComponent<SWMultiSegmentLcd>();
			if ( !Editable(panel) || !FireToolAction(ToolInput.Primary,true) ) return "Edit denied";
			if ( !panel.Install(t.Data,t.Revision,panel.CaseKey,panel.ScaleFactor,panel.Upright,t.Interactive) ) return panel.Problem;
			panel.Caption=t.Caption;
			FirePostToolAction(ToolInput.Primary);
			Reply(t.Ticket,panel,panel.Revision,"Layout uploaded");
			return "";
		}
		var frame=t.Hit.WorldTransform.ToWorld(t.Local);
		if ( !((frame.Position-Player.EyeTransform.Position).Length<=ToolTraceDistance) ||
			!(MathF.Abs(frame.Forward.Length-1)<0.001f) || !(MathF.Abs(frame.Up.Length-1)<0.001f) ||
			t.Support!=t.Hit.GetComponentInParent<Rigidbody>() || t.Support.IsValid() && !CanTarget(t.Support.GameObject) ||
			!FireToolAction(ToolInput.Primary,false) ) return "Invalid attachment or out of range";
		var tx=new Transform(frame.Position,frame.Rotation);
		var spawn=SWSpawn.Begin(Scene,Player.Network.Owner,AssetPath,tx);
		if ( spawn==null ) return "LCD placement denied";
		var obj=Build(t.Hit,tx,t.Attach,true,"{}",t.MountToWorld);
		if ( !obj.IsValid() ) return "LCD placement failed";
		var lcd=obj.GetComponent<SWMultiSegmentLcd>();
		if ( !lcd.Install(t.Data,lcd.Revision,t.Key,t.Scale,t.Upright,t.Interactive) )
		{ string why=lcd.Problem; obj.Destroy(); return why; }
		lcd.Caption=t.Caption;
		if ( !spawn.Publish(obj) ) return "LCD placement limit reached";
		Track(obj); AddUndoObject(obj,Name); FirePostToolAction(ToolInput.Primary);
		Reply(t.Ticket,null,0,"LCD placed");
		return "";
	}
	[Rpc.Host(NetFlags.OwnerOnly)]
	public void Swap( SWMultiSegmentLcd panel, int revision, string key, float scale, bool upright, bool use )
	{
		if ( !Editable(panel) || Time.Now<_cooldown || !FireToolAction(ToolInput.Reload,true) ) return;
		_cooldown=Time.Now+0.25f;
		if ( !panel.Install(panel.Design,revision,key,scale,upright,use) ) { Reply(0,null,0,panel.Problem); return; }
		FirePostToolAction(ToolInput.Reload);
		Reply(0,null,0,"Housing changed");
	}
	[Rpc.Owner(NetFlags.HostOnly)]
	public void Reply( int ticket, SWMultiSegmentLcd panel, int revision, string message )
	{
		if ( ticket!=0 && ticket!=_ticket ) return;
		if ( panel.IsValid() && _sent!=null )
		{
			_sent.Target=panel; _sent.Uploaded=_submitted; _sent.Revision=revision;
		}
		Notify(message);
	}
}
