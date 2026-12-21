// A single S&Wire request, never registered as a spawn menu item. Sandbox
// examines Prefab (including its children) for limits before anything is sent.
// Procedural objects supply their configured, disabled root instead.
public sealed class SWSpawn : ISpawner
{
	GameObject _prefab;
	string _path;
	public GameObject Prefab => _prefab;
	public string Data => _path;
	public string DisplayName => Prefab.Name;
	public string Icon => Data;
	public BBox Bounds => Prefab.GetBounds();
	public bool IsReady => Prefab.IsValid();
	public System.Threading.Tasks.Task<bool> Loading => Ready();
	async System.Threading.Tasks.Task<bool> Ready() { return IsReady; }

	// The tool owns preview, configuration, undo and the only spawn. A listener
	// cannot replay this request through the generic spawn menu.
	public void DrawPreview( Transform transform, Material overrideMaterial ) {}
	public async System.Threading.Tasks.Task<List<GameObject>> Spawn( Transform transform, Player player )
	{
		return new List<GameObject>();
	}

	Global.ISpawnEvents.SpawnData _request;

	public static SWSpawn Begin( Scene scene, Connection owner, string path, Transform tx, GameObject candidate = null )
	{
		if ( !Networking.IsHost || !scene.IsValid() ) return null;
		if ( owner == null && Networking.IsActive && Networking.MaxPlayers > 1 ) return null;
		var prefab = candidate ?? GameObject.GetPrefab( path );
		if ( !prefab.IsValid() ) return null;
		var spawn = new SWSpawn { _prefab = prefab, _path = path };
		var request = new Global.ISpawnEvents.SpawnData { Spawner = spawn, Player = owner, Transform = tx };
		scene.RunEvent<Global.ISpawnEvents>( x => x.OnSpawn( request ) );
		if ( request.Cancelled || !scene.IsValid() || !prefab.IsValid() ) return null;
		spawn._request = request;
		return spawn;
	}

	public bool Publish( GameObject obj )
	{
		var request = _request;
		_request = null;
		if ( request == null || !obj.IsValid() ) return false;
		// Check the configured object before networking. The selected gate
		// category and the final batch can differ from the preview prefab.
		var objects = new List<GameObject>();
		objects.Add( obj );
		if ( !SWLimits.Current().Allows( obj.Scene, request.Player, objects ) )
		{
			obj.Destroy();
			return false;
		}
		if ( request.Player != null ) Ownable.Set( obj, request.Player );
		if ( !obj.NetworkSpawn( true, null ) )
		{
			obj.Destroy();
			return false;
		}
		var post = new Global.ISpawnEvents.PostSpawnData
		{
			Spawner = this, Player = request.Player, Transform = request.Transform, Objects = objects
		};
		obj.Scene.RunEvent<Global.ISpawnEvents>( x => x.OnPostSpawn( post ) );
		return obj.IsValid();
	}

	public static bool PublishGenerated( GameObject obj, Connection owner, string path )
	{
		var spawn = Begin( obj.Scene, owner, path, obj.WorldTransform, obj );
		if ( spawn != null ) return spawn.Publish( obj );
		if ( obj.IsValid() ) obj.Destroy();
		return false;
	}
}
