public sealed class SWLcdPress : Component, Component.IPressable
{
	public SWMultiSegmentLcd Device;
	public bool CanPress( Component.IPressable.Event e ) => Device.IsValid() && Device.Active && Device.Interactive &&
		Device.Body.Buttons+Device.Body.Knobs>0;
	public bool Press( Component.IPressable.Event e )
	{
		var p=e.Source.GetComponentInParent<Player>();
		if ( !CanPress(e) || !p.IsValid() || p.IsProxy || SpawnMenuHost.IsOpen ) return false;
		if ( Device.User.IsValid() && Device.User!=p ) Notices.AddNotice("info","In use by "+Device.User.Network.Owner.DisplayName,2f);
		else Device.OpenControls(p);
		return true;
	}
}

public sealed class SWLcdButton : Sandbox.UI.Label
{
	public SWLcdControls PanelOwner;
	public int Slot;
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		if ( e.Button!="mouseleft" ) return;
		SetMouseCapture(true);
		PanelOwner.Send(Slot,1);
	}
	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		if ( !HasMouseCapture ) return;
		SetMouseCapture(false);
		PanelOwner.Send(Slot,0);
	}
}

public sealed class SWLcdControls
{
	SWMultiSegmentLcd _device;
	GameObject _window;
	List<Sandbox.UI.SliderControl> _sliders=new List<Sandbox.UI.SliderControl>();
	List<Sandbox.UI.Label> _labels=new List<Sandbox.UI.Label>();
	float[] _last=new float[8];
	float _next,_keep;
	public int Session;
	public SWLcdControls( SWMultiSegmentLcd device )
	{
		_device=device;
		Session=device.Session;
		_window=new GameObject(true,"LCD controls");
		_window.NetworkMode=NetworkMode.Never; _window.Flags=GameObjectFlags.Hidden|GameObjectFlags.NotSaved;
		var screen=_window.AddComponent<ScreenPanel>();
		screen.ZIndex=200;
		var host=screen.GetPanel();
		host.Style.Set("align-items:center; justify-content:center; pointer-events:all;");
		var card=host.AddChild<Sandbox.UI.Panel>();
		card.Style.Set("width:480px; max-height:85%; overflow-y:scroll; flex-direction:column; padding:16px; background-color:#101d2c; font-size:17px; color:white;");
		var close=card.AddChild<SW2Action>();
		close.Text=device.Body.Title+"    ·    "+device.User.Network.Owner.DisplayName+"     Close ×";
		close.Style.Set("background-color:#25688a; padding:12px; cursor:pointer; pointer-events:all;");
		close.Run=()=>device.CloseControls();
		for ( int i=0;i<device.Body.Buttons;i++ )
		{
			var button=card.AddChild<SWLcdButton>();
			button.Slot=i; button.PanelOwner=this; button.Text=device.Body.Port(i);
			button.Style.Set("margin-top:4px; background-color:#28425d; padding:10px; cursor:pointer; pointer-events:all; flex-shrink:0;");
		}
		for ( int i=0;i<device.Body.Knobs;i++ )
		{
			var row=card.AddChild<Sandbox.UI.Panel>();
			row.Style.Set("height:44px; align-items:center;");
			var label=row.AddChild<Sandbox.UI.Label>(); label.Style.Set("width:180px;");
			_labels.Add(label);
			var slider=row.AddChild<Sandbox.UI.SliderControl>();
			slider.Style.Set("width:240px; height:36px;");
			string key=device.Body.Port(i+device.Body.Buttons);
			slider.Min=-1; slider.Max=1; slider.Step=0.0001f;
			slider.Value=device.Values.ContainsKey(key)?device.Values[key]:0;
			_last[i]=slider.Value;
			_sliders.Add(slider);
		}
	}
	public void Dispose() { if ( _window.IsValid() ) _window.Destroy(); }
	public void Send( int i, float v ) { if ( _device.IsValid() ) _device.Control(Session,i,v); }
	public void Tick()
	{
		if ( Time.Now<_next ) return;
		_next=Time.Now+0.04f;
		if ( Time.Now>=_keep ) { Send(-2,0); _keep=Time.Now+0.5f; }
		for ( int i=0;i<_sliders.Count;i++ )
		{
			float v=_sliders[i].Value;
			if ( v!=_last[i] ) Send(_device.Body.Buttons+i,v);
			_last[i]=v;
			_labels[i].Text="Knob"+(i+1)+"    "+v.ToString("0.0000");
		}
	}
}
