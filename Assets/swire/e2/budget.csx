// Host admission control across chips. Account actual elapsed time at chip
// boundaries, including native calls. This is cooperative, not preemption.
public sealed class SW2Budget
{
	static readonly SW2Budget[] Shared = new SW2Budget[1];
	Dictionary<Connection,double> _owners = new Dictionary<Connection,double>();
	double _total;
	float _time;
	Guid _scene;

	public static SW2Budget Current( Scene scene )
	{
		if ( Shared[0]==null ) Shared[0]=new SW2Budget();
		var state=Shared[0];
		if ( state._time!=Time.Now || state._scene!=scene.Id )
		{
			state._scene=scene.Id;
			state._time=Time.Now;
			state._total=0;
			state._owners.Clear();
		}
		return state;
	}
	public bool Available( Connection owner )
	{
		if ( _total>=SWLimits.Get("scene_us")/1000.0 ) return false;
		return owner==null || !_owners.ContainsKey(owner) || _owners[owner]<SWLimits.Get("owner_us")/1000.0;
	}
	public void Record( Connection owner, double milliseconds )
	{
		_total+=milliseconds;
		if ( owner==null ) return;
		if ( !_owners.ContainsKey(owner) ) _owners[owner]=0;
		_owners[owner]+=milliseconds;
	}
}
