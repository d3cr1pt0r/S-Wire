[Icon("display_settings"), Title("Wire Multi-segment LCD")]
public sealed class SWMultiSegmentLcd : SWMemoryEndpoint
{
	// Only configuration is saved by the duplicator. State, user leases and
	// compiled geometry are rebuilt for each new root.
	[Property, Hide] public string Design { get; set; } = "";
	[Property, Hide] public string CaseKey { get; set; } = "monitor";
	[Property, Hide] public float ScaleFactor { get; set; } = 1;
	[Property, Hide] public bool Upright { get; set; } = true;
	[Property, Hide] public bool Interactive { get; set; } = true;
	[Sync(SyncFlags.FromHost)] public override NetDictionary<string,int> RetiredOutputs { get; set; } = new NetDictionary<string,int>();
	[Sync(SyncFlags.FromHost)] public NetDictionary<int,string> Blocks { get; set; } = new NetDictionary<int,string>();
	[Sync(SyncFlags.FromHost)] public NetDictionary<string,float> Values { get; set; } = new NetDictionary<string,float>();
	[Sync(SyncFlags.FromHost)] public Player User { get; private set; }
	[Sync(SyncFlags.FromHost)] public int Session { get; private set; }
	public int Revision { get; private set; }
	public SWGlassPlan Plan;
	public override string DeviceName => "Multi-segment LCD";
	SWLcdCase _case;
	public SWLcdCase Body
	{
		get
		{
			if ( _case==null || _case.Key!=CaseKey ) _case=SWLcdCase.Find(CaseKey) ?? SWLcdCase.Find("monitor");
			return _case;
		}
	}
	protected override int Layout => Body.Buttons+16*Body.Knobs+(CaseKey=="keypad"?256:0);
	Dictionary<string,SWOutput> _pins=new Dictionary<string,SWOutput>();
	protected override void DefinePorts( SWPorts p )
	{
		p.Reference("Memory");
		if ( !p.Registering ) return;
		for ( int i=0;i<Body.Buttons+Body.Knobs;i++ )
		{
			string name=Body.Port(i);
			if ( !_pins.ContainsKey(name) ) _pins[name]=new SWOutput();
			p.Output(name,_pins[name]);
		}
	}
	public bool CanEdit( Connection player )
	{
		var own=GetComponentInParent<Ownable>();
		return player!=null && (own.IsValid()?own.Owner==player:player.IsHost);
	}
	float[] _ram=new float[4096];
	byte[] _shown=new byte[4096];
	HashSet<int> _dirty=new HashSet<int>();
	public override float Read( float address ) => address>=0 && address<4096 ? _ram[(int)address] : 0;
	public int VisibleByte( int index ) => ((int)MathF.Round(_ram[index]%256f))&255;
	public int Live( int index ) => _shown[index];
	public override bool WriteCell( float address, float value )
	{
		if ( !Networking.IsHost || !(address>=0 && address<4096) || !float.IsFinite(value) ) return false;
		int i=(int)address;
		_ram[i]=value;
		if ( VisibleByte(i)!=_shown[i] ) _dirty.Add(i/64);
		return true;
	}
	public bool ValidDesign()
	{
		if ( Body.Key!=CaseKey || !(ScaleFactor>=0.25f && ScaleFactor<=10) || SWGlass.Bytes(Design)>SWLimits.Get("lcd_bytes") ) return false;
		var d=Design==""?SWGlass.Preset("Elevator"):SWGlass.Read(Design);
		return d!=null && d.Compile(true).Error=="";
	}
	public string Problem="";
	public bool Install( string data, int expected, string key, float scale, bool upright, bool interactive )
	{
		Problem="Panel changed. Download it again before uploading.";
		if ( !Networking.IsHost || expected!=Revision ) return false;
		Problem="Invalid LCD housing or scale";
		if ( SWLcdCase.Find(key)==null || !(scale>=0.25f && scale<=10) ) return false;
		Problem="Layout exceeds the server byte limit";
		if ( SWGlass.Bytes(data)>SWLimits.Get("lcd_bytes") ) return false;
		Problem="Invalid layout file";
		var d=SWGlass.Read(data);
		if ( d==null ) return false;
		var next=d.Compile(true);
		Problem=next.Error;
		if ( Problem!="" ) return false;
		bool change=CaseKey!=key;
		var old=change?BeforePortEdit():null;
		if ( change || !interactive ) Unlock();
		CaseKey=key; ScaleFactor=scale; Upright=upright; Interactive=interactive;
		Design=data; Plan=next; Revision++;
		if ( change )
		{
			if ( old!=null ) OutputsChanged(old);
			foreach ( var pair in _pins )
				if ( !Pins().Outputs.Any(p=>p.Name==pair.Key) ) { Send(pair.Value,0); Values.Remove(pair.Key); }
		}
		Resize();
		Publish();
		return true;
	}
	// The root stays on the contact plane, even after changing case or scale.
	public Rotation Tilt => Upright ? Rotation.FromPitch(-90) : Rotation.Identity;
	public Vector3 Lift => Upright ? Vector3.Up*(Body.Size.x*ScaleFactor/2) : Vector3.Zero;
	void Resize()
	{
		var box=GetComponent<BoxCollider>(true);
		if ( !box.IsValid() ) return;
		var s=Body.Size*ScaleFactor;
		box.Scale=Upright?new Vector3(s.z,s.y,s.x):s;
		box.Center=Lift+Tilt*(Vector3.Up*s.z*0.5f);
	}
	// Negative keys hold design chunks. Snapshot commits the revision and the
	// sequence required for each nonempty 64-cell page. A changed page replaces
	// its prior value, so a late join needs no RPC history or zero-fill replay.
	int[] _serial=new int[64];
	int _parts;
	[Sync(SyncFlags.FromHost)] public string Snapshot { get; private set; } = "";
	string _received="";
	public int Flushes;
	public string Summary()
	{
		string status=Plan==null?Body.Title:Plan.Document.Root.Name+" · "+Plan.Shapes.Count+" shapes · "+Plan.Cells+" cells";
		if ( User.IsValid() && User.Network.Owner!=null ) status+=" · In use by "+User.Network.Owner.DisplayName;
		return status;
	}
	void Publish()
	{
		Blocks.Clear();
		_serial=new int[64]; _shown=new byte[4096];
		var chunks=SWGlass.Chunks(Design);
		_parts=chunks.Count;
		for ( int i=0;i<_parts;i++ ) Blocks[-2-i]=Revision+"|"+chunks[i];
		for ( int i=0;i<Plan.Cells;i++ ) if ( VisibleByte(i)!=0 ) _dirty.Add(i/64);
		Flush(true);
	}
	void Flush( bool force )
	{
		if ( Plan==null || !force && _dirty.Count==0 ) return;
		bool changed=force;
		foreach ( int page in _dirty )
		{
			bool write=false;
			for ( int i=page*64;i<Math.Min(Plan.Cells,page*64+64);i++ )
			{
				int b=VisibleByte(i);
				if ( _shown[i]==b ) continue;
				_shown[i]=(byte)b;
				if ( _view!=null && _view.HasGlass && _drawn==Revision ) _view.SetByte(i,b,Time.Now);
				write=true;
			}
			if ( !write ) continue;
			changed=true;
			_serial[page]++;
			Blocks[page]=Revision+"|"+_serial[page]+"|"+System.Convert.ToBase64String(_shown,page*64,64);
		}
		_dirty.Clear();
		if ( !changed ) return;
		string header=Revision+"|"+_parts+"|"+CaseKey+"|"+ScaleFactor+"|"+(Upright?1:0)+"|"+(Interactive?1:0);
		for ( int page=0;page<64;page++ ) if ( _serial[page]>0 ) header+="|"+page+"|"+_serial[page];
		Snapshot=header;
		Flushes++;
	}
	void ReceiveSnapshot()
	{
		if ( string.IsNullOrEmpty(Snapshot) ) return;
		var h=Snapshot.Split('|');
		int rev=int.Parse(h[0]),parts=int.Parse(h[1]);
		if ( rev<Revision ) return;
		for ( int i=6;i<h.Length;i+=2 )
		{
			int k=int.Parse(h[i]);
			if ( !Blocks.ContainsKey(k) || !Blocks[k].StartsWith(h[0]+"|"+h[i+1]+"|") ||
				rev==Revision && _serial[k]>int.Parse(h[i+1]) ) return;
		}
		if ( rev!=Revision || Plan==null )
		{
			string data="";
			for ( int i=0;i<parts;i++ )
			{
				if ( !Blocks.ContainsKey(-2-i) || !Blocks[-2-i].StartsWith(h[0]+"|") ) return;
				data+=Blocks[-2-i].Substring(h[0].Length+1);
			}
			var d=SWGlass.Read(data);
			if ( d==null ) return;
			var next=d.Compile();
			if ( next.Error!="" ) return;
			Design=data; Plan=next; Revision=rev;
			CaseKey=h[2]; ScaleFactor=float.Parse(h[3]); Upright=h[4]=="1"; Interactive=h[5]=="1";
			_serial=new int[64]; _shown=new byte[4096];
			Resize();
		}
		for ( int i=6;i<h.Length;i+=2 )
		{
			int k=int.Parse(h[i]),seq=int.Parse(h[i+1]);
			if ( _serial[k]>=seq ) continue;
			_serial[k]=seq;
			var bytes=System.Convert.FromBase64String(Blocks[k].Split('|')[2]);
			for ( int j=0;j<64;j++ )
			{
				int cell=k*64+j;
				if ( _shown[cell]==bytes[j] ) continue;
				_shown[cell]=bytes[j];
				if ( _view!=null && _view.HasGlass && _drawn==Revision ) _view.SetByte(cell,bytes[j],Time.Now);
			}
		}
		_received=Snapshot;
	}
	SWGlassView _view;
	int _drawn;
	protected override void OnStart()
	{
		base.OnStart();
		if ( Networking.IsHost && Plan==null )
			Install(Design==""?SWGlass.Preset("Elevator").Save():Design,Revision,CaseKey,ScaleFactor,Upright,Interactive);
	}
	protected override void OnUpdate()
	{
		if ( !Networking.IsHost && _received!=Snapshot ) ReceiveSnapshot();
		PanelTick();
		if ( _drawn!=Revision && _view!=null ) { _view.Dispose(); _view=null; }
		if ( Plan==null || !Scene.Camera.IsValid() ) return;
		if ( _view==null )
		{
			_view=new SWGlassView();
			_view.CreateHousing(Body,ScaleFactor,GameObject);
			_view.Root.LocalRotation=Tilt; _view.Root.LocalPosition=Lift;
			_drawn=Revision;
		}
		if ( (Scene.Camera.WorldPosition-WorldPosition).Length>512+Body.Size.Length*ScaleFactor ) return;
		if ( !_view.HasGlass )
		{
			_view.AddGlass(Plan);
			for ( int i=0;i<Plan.Cells;i++ ) if ( _shown[i]!=0 ) _view.SetByte(i,_shown[i],Time.Now,true);
		}
		_view.Draw(Time.Now);
	}
	protected override void OnDisabled()
	{
		if ( _view!=null ) _view.Dispose();
		_view=null;
		CloseControls();
		base.OnDisabled();
	}
	protected override void Step( float dt )
	{
		Flush(false);
		if ( _locked && (!Near(User) || !Interactive || Time.Now>_expires) ) Unlock();
		foreach ( var pair in _pins ) if ( Values.ContainsKey(pair.Key) ) Send(pair.Value,Values[pair.Key]);
	}
	protected override void ReleaseOutputs()
	{
		Unlock();
		foreach ( var pair in _pins ) Send(pair.Value,0);
	}
	protected override Component CreateAdapter()
	{
		var a=GameObject.AddComponent<SWLcdPress>();
		a.Device=this;
		return a;
	}
	bool _locked;
	float _expires,_next;
	bool Near( Player p ) => p.IsValid() && p.Active && p.Scene==Scene && p.Network.Owner!=null &&
		Player.FindForConnection(p.Network.Owner)==p && (p.EyeTransform.Position-WorldPosition).Length<=192;
	void Unlock()
	{
		_locked=false; User=null;
		for ( int i=0;i<Body.Buttons;i++ )
		{
			string name=Body.Port(i);
			if ( Values.ContainsKey(name) ) Values[name]=0;
			if ( _pins.ContainsKey(name) ) Send(_pins[name],0);
		}
	}
	[Rpc.Host]
	public void OpenControls( Player player )
	{
		if ( !Active || !Interactive || !Near(player) || player.Network.Owner!=Rpc.Caller || _locked ||
			Time.Now<_next || Body.Buttons+Body.Knobs==0 ) return;
		_next=Time.Now+0.1f; _expires=Time.Now+2; User=player; Session++; _locked=true;
	}
	[Rpc.Host]
	public void Control( int session, int slot, float value )
	{
		if ( !_locked || session!=Session || !User.IsValid() || User.Network.Owner!=Rpc.Caller ) return;
		if ( slot==-1 || !Near(User) || !Interactive || !Active ) { Unlock(); return; }
		if ( slot==-2 ) { _expires=Time.Now+2; return; }
		if ( slot<0 || slot>=Body.Buttons+Body.Knobs || !(value>=-1 && value<=1) || slot<Body.Buttons && value!=0 && value!=1 ) return;
		Values[Body.Port(slot)]=MathF.Round(value*10000f)/10000f;
	}
	SWLcdControls _controls;
	int _closed;
	public void CloseControls()
	{
		if ( _controls==null ) return;
		_closed=_controls.Session;
		_controls.Dispose();
		_controls=null;
		if ( Active ) Control(_closed,-1,0f);
	}
	void PanelTick()
	{
		if ( _controls!=null && (Session!=_controls.Session || !Near(User) || User.IsProxy || SpawnMenuHost.IsOpen || !Interactive || Input.EscapePressed) )
			CloseControls();
		if ( _controls==null && User.IsValid() && !User.IsProxy && Session!=_closed && Near(User) )
			_controls=new SWLcdControls(this);
		if ( _controls!=null ) _controls.Tick();
	}
}
