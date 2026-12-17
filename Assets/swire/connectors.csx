// Connections are symmetric. A fixed step samples the opposite inputs, never its outputs.
public class SWConnector : SWMemory
{
	[Property, ClientEditable] public int Channel { get; set; }
	[Property, ClientEditable] public float JoinDistance { get; set; } = 28f;
	public virtual int Mode => 0;
	public virtual bool Plug => false;
	public SWConnector Peer { get; set; }
	public SWMemoryEndpoint Local { get; set; }
	public SWOutput Connected = new SWOutput();
	public float[] Input = new float[8];
	public SWOutput[] Lines = new SWOutput[8];
	public float Eject { get; set; }
	float _scan;
	bool _linked;
	int Count => Mode == 1 ? 4 : 8;

	bool Matches( SWConnector other )
	{
		if ( !other.IsValid() || !other.Active || other == this || Mode != other.Mode || Channel != other.Channel ) return false;
		if ( Eject > 0f || other.Eject > 0f || !SharesOwner( other.GameObject ) ) return false;
		if ( Mode == 1 ) return true;
		float distance = (WorldPosition - other.WorldPosition).Length;
		return Plug != other.Plug && distance <= SWMath.Limit( MathF.Min( JoinDistance, other.JoinDistance ), 1f, 256f );
	}

	void Unpair()
	{
		if ( Peer.IsValid() && Peer.Peer == this ) Peer.Peer = null;
		Peer = null;
	}

	void Search()
	{
		float nearest = float.MaxValue;
		foreach ( var candidate in Scene.GetAllComponents<SWConnector>() )
		{
			if ( candidate.Peer.IsValid() || !Matches( candidate ) ) continue;
			float distance = (WorldPosition - candidate.WorldPosition).Length;
			if ( distance < nearest ) { Peer = candidate; nearest = distance; }
		}
		if ( Peer.IsValid() ) Peer.Peer = this;
	}

	SWMemoryEndpoint Remote()
	{
		if ( !Matches( Peer ) || !Peer.Local.IsValid() || !Peer.Local.Active || !Peer.Local.AcceptsWriteFrom( this ) ) return null;
		return Peer.Local;
	}
	public override float Read( float address )
	{
		if ( Mode != 2 ) return Peer.IsValid() && address >= 0f && address < Count ? Peer.Input[(int)address] : 0f;
		var memory = Remote();
		return memory == null ? 0f : memory.Read( address );
	}
	public override bool WriteCell( float address, float value )
	{
		var memory = Mode == 2 ? Remote() : null;
		return memory != null && memory.WriteCell( address, value );
	}

	public override float Evaluate( float dt )
	{
		_scan -= dt;
		if ( _scan <= 0f )
		{
			_scan = 0.1f;
			if ( !Matches( Peer ) ) { Unpair(); if ( Eject <= 0f ) Search(); }
		}
		bool paired = Peer.IsValid() && Peer.Active && Peer.Peer == this && Eject <= 0f;
		if ( Mode != 2 && (paired || _linked) )
			for ( int i = 0; i < Count; i++ ) Send( Lines[i], paired ? Peer.Input[i] : 0f );
		_linked = paired;
		Send( Connected, paired ? 1f : 0f );
		return paired ? 1f : 0f;
	}

	protected override void ReleaseOutputs()
	{
		Unpair();
		Send( Connected, 0f );
		for ( int i = 0; i < Count; i++ ) Send( Lines[i], 0f );
		base.ReleaseOutputs();
	}

	protected override void DefinePorts( SWPorts p )
	{
		p.Output( "Connected", Connected );
		if ( p.Number( "Eject" ) ) { Eject = p.Value; if ( Eject > 0f ) Unpair(); }
		if ( Mode == 2 )
		{
			if ( p.Link( "Memory", SWLink.Bank ) ) Local = p.Source as SWMemoryEndpoint;
			p.Reference( "Memory" );
			return;
		}
		for ( int i = 0; i < Count; i++ )
		{
			string line = "ABCDEFGH".Substring( i, 1 );
			if ( p.Number( line ) ) Input[i] = p.Value;
			if ( Lines[i] == null ) Lines[i] = new SWOutput();
			p.Output( line, Lines[i] );
		}
	}
}

[Icon( "memory" ), Title( "Wire Plug" )]
public sealed class SWPlug : SWConnector
{
	public override string DeviceName => "Plug";

	public override bool Plug => true;
}

[Icon( "memory" ), Title( "Wire Socket" )]
public sealed class SWSocketDevice : SWConnector
{
	public override string DeviceName => "Socket";
}

[Icon( "memory" ), Title( "Wire Two-way Radio" )]
public sealed class SWDuplex : SWConnector
{
	public override string DeviceName => "Two-way Radio";

	public override int Mode => 1;
}

[Icon( "memory" ), Title( "Wire Data Plug" )]
public sealed class SWDataPlug : SWConnector
{
	public override string DeviceName => "Data Plug";

	public override bool Plug => true;
	public override int Mode => 2;
}

[Icon( "memory" ), Title( "Wire Data Socket" )]
public sealed class SWDataSocket : SWConnector
{
	public override string DeviceName => "Data Socket";

	public override int Mode => 2;
}
