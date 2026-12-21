// Event handlers only take a snapshot. Running the program here could reenter
// game code while the player is still spawning or taking damage.
public sealed class SW2PlayerEvent
{
	public string Name;
	public GameObject Player;
	public GameObject Attacker;
	public GameObject Weapon;
	public float Amount;
	public float Time;
}

public sealed class SW2Players : Component, Global.IPlayerEvents
{
	public SW2Chip Chip;
	List<SW2PlayerEvent> _queue = new List<SW2PlayerEvent>();
	SW2PlayerEvent _spawn = new SW2PlayerEvent();
	SW2PlayerEvent _death = new SW2PlayerEvent();
	public void Clear()
	{
		_queue.Clear();
		_spawn = new SW2PlayerEvent();
		_death = new SW2PlayerEvent();
	}
	void Push( string name, Player player, float amount, GameObject attacker = null, GameObject weapon = null )
	{
		if ( !Networking.IsHost || !Chip.IsValid() || !Chip.Active || !player.IsValid() || _queue.Count>=16 || Chip.Machine==null || !SWLimits.On("ext_Player") ) return;
		var item = new SW2PlayerEvent();
		item.Player = player.GameObject;
		item.Name = name;
		item.Amount = amount;
		item.Attacker = attacker;
		item.Weapon = weapon;
		item.Time = Time.Now;
		_queue.Add(item);
	}
	public void OnPlayerSpawned( Player player ) { Push("OnSpawn",player,0); }
	public void OnPlayerDied( Player player, PlayerDiedParams args ) { Push("OnDeath",player,0,args.Instigator,args.Weapon); }
	public void OnPlayerDamage( Player player, PlayerDamageParams args ) { Push("OnPlayerDamage",player,args.DamageTaken,args.Instigator,args.Weapon); }
	public void OnPlayerJumped( Player player ) { Push("OnJump",player,0); }
	public void OnPlayerLanded( Player player, float distance, Vector3 velocity ) { Push("OnLand",player,distance); }
	public void Deliver( SW2Runtime vm )
	{
		int count = _queue.Count;
		for ( int i=0; i<count; i++ )
		{
			var item = _queue[0];
			_queue.RemoveAt(0);
			if ( item.Name=="OnSpawn" ) _spawn=item;
			if ( item.Name=="OnDeath" ) _death=item;
			vm.Fire(item.Name,"",SW2Value.Entity(item.Player),item.Amount);
		}
	}
	public SW2Value Query( string op, SW2Runtime vm )
	{
		switch ( op )
		{
			case "deathclk": return SW2Math.B(vm.Event=="OnDeath");
			case "spawnclk": return SW2Math.B(vm.Event=="OnSpawn");
			case "lastspawntime": return SW2Math.N(_spawn.Time);
			case "lastdeathtime": return SW2Math.N(_death.Time);
			case "lastdeathvictim": return SW2Value.Entity(_death.Player);
			case "lastdeathattacker": return SW2Value.Entity(_death.Attacker);
			case "lastdeathinflictor": return SW2Value.Entity(_death.Weapon);
			default: return SW2Value.Entity(_spawn.Player);
		}
	}
}
