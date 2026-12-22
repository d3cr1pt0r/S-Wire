// Shared control surface for LCDs and oscilloscopes. Storage and drawing stay independent.
public class SWLcdPanel : SWMemoryEndpoint
{
	public virtual bool Interactive { get; set; } = true;
	SWLcdCase _case;
	public virtual SWLcdCase Body => _case ?? SWScreenFit.Body(SWScreenFit.Monitor);
	public void RefreshPanel()
	{
		var next=SWScreenFit.Body(BodyId);
		if ( next!=_case )
		{
			var old=_case==null ? null : BeforePortEdit();
			if ( Networking.IsHost && _case!=null ) Unlock();
			_case=next;
			if ( Networking.IsHost ) ReconcileControls(old);
		}
	}
	[Sync(SyncFlags.FromHost)] public override NetDictionary<string,int> RetiredOutputs { get; set; } = new NetDictionary<string,int>();
	[Sync(SyncFlags.FromHost)] public NetDictionary<string,float> Values { get; set; } = new NetDictionary<string,float>();
	[Sync(SyncFlags.FromHost)] public Player User { get; private set; }
	[Sync(SyncFlags.FromHost)] public int Session { get; private set; }
	protected override int Layout => Body.Buttons+16*Body.Knobs+(Body.Key=="keypad"?256:0);
	Dictionary<string,SWOutput> _pins=new Dictionary<string,SWOutput>();
	protected void ControlPorts( SWPorts p )
	{
		if ( !p.Registering ) return;
		for ( int i=0;i<Body.Buttons+Body.Knobs;i++ )
		{
			string name=Body.Port(i);
			if ( !_pins.ContainsKey(name) ) _pins[name]=new SWOutput();
			p.Output(name,_pins[name]);
		}
	}
	protected void ReconcileControls( SWPorts old )
	{
		if ( old!=null ) OutputsChanged(old);
		var current=Pins();
		foreach ( var pair in _pins )
			if ( !current.Outputs.Any(p=>p.Name==pair.Key) ) { Send(pair.Value,0); Values.Remove(pair.Key); }
	}
	protected void StepControls()
	{
		if ( _locked && (!Near(User) || !Interactive || Time.Now>_expires) ) Unlock();
		foreach ( var pair in _pins ) if ( Values.ContainsKey(pair.Key) ) Send(pair.Value,Values[pair.Key]);
	}
	protected override void ReleaseOutputs()
	{
		base.ReleaseOutputs();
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
	protected void Unlock()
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
	protected void PanelTick()
	{
		if ( _controls!=null && (Session!=_controls.Session || !Near(User) || User.IsProxy || SpawnMenuHost.IsOpen || !Interactive || Input.EscapePressed) )
			CloseControls();
		if ( _controls==null && User.IsValid() && !User.IsProxy && Session!=_closed && Near(User) )
			_controls=new SWLcdControls(this);
		if ( _controls!=null ) _controls.Tick();
	}
}
