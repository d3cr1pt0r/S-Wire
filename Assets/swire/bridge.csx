// The two paths are independent. Native delivery never recursively drives
// another native signal during a wire callback.
[Title( "Wire Signal Bridge" ), Icon( "swap_horiz" )]
public sealed class SWSignalBridge : SWNumber
{
	public override string DeviceName => "Signal Bridge";
	public float A;
	float _received;
	[Property, Hide, SignalOutput.Analog( Default = true ), Title( "To Sandbox" )]
	public SignalOutput ToSandbox { get; set; } = new SignalOutput();

	[SignalInput.Analog( Id = "FromSandbox", Default = true ), Title( "From Sandbox" )]
	public void FromSandbox( float value )
	{
		if ( Networking.IsHost && Active ) _received = SWMath.Clean( value );
	}

	public override float Evaluate( float dt )
	{
		ToSandbox.Emit( this, A );
		return _received;
	}

	protected override void ReleaseOutputs()
	{
		_received = 0f;
		ToSandbox.Emit( this, 0f );
		base.ReleaseOutputs();
	}

	protected override void DefinePorts( SWPorts p )
	{
		base.DefinePorts( p );
		if ( p.Number( "A" ) ) A = p.Value;
	}
}

[HiddenToolMode]
[Title( "Wirelink" ), Group( "Wire" ), Icon( "link" )]
public sealed class SWWirelinkTool : ToolMode
{
	public override string Description => "Add or remove a Wirelink output on a Wire device. Built-in outputs are permanent.";
	SWDevice _target;
	public override string PrimaryAction => _target is SWProjectedGraphics ? "Built-in Wirelink" : _target.IsValid() && _target.ExposeWirelink ? "Remove Wirelink" : "Add Wirelink";
	public override void OnControl()
	{
		var hit = TraceSelect();
		_target = hit.IsValid() && !hit.IsPlayer ? SWDevice.AtHit( hit.GameObject ) : null;
		IsValidState = _target.IsValid() && !(_target is SW2Chip || _target is SWProjectedGraphics);
		if ( IsValidState && !SpawnMenuHost.IsOpen && Input.Pressed( "attack1" ) ) Change( _target );
	}

	[Rpc.Host( NetFlags.OwnerOnly )]
	public void Change( SWDevice target )
	{
		if ( !Networking.IsHost || !Active || !Player.IsValid() || Player.Network.Owner != Rpc.Caller || !target.IsValid() || !target.Active || target is SW2Chip || target is SWProjectedGraphics ) return;
		if ( target.Scene != Scene || (target.WorldPosition - Player.EyeTransform.Position).Length > 4096f || !CanTarget( target.GameObject ) ) return;
		if ( !FireToolAction( ToolInput.Primary, true ) ) return;
		target.ExposeWirelink = !target.ExposeWirelink;
		if ( !target.ExposeWirelink && !target.TracksOutputChanges )
		{
			foreach ( var cable in Scene.GetAllComponents<SWCable>().ToList() )
			{
				if ( cable.Source != target || cable.Output != "Wirelink" ) continue;
				var obj = cable.GameObject;
				cable.Enabled = false;
				cable.Destroy();
				obj.Network.Refresh();
			}
		}
		target.GameObject.Network.Refresh();
		FirePostToolAction( ToolInput.Primary );
	}
}
