// Exclude / allow manage the blacklist. Include / disallow manage the
// whitelist. A nonempty whitelist is a union, with exclusions taking priority.
public sealed class SW2Filter
{
	HashSet<GameObject> _entities = new HashSet<GameObject>();
	HashSet<GameObject> _owners = new HashSet<GameObject>();
	HashSet<string> _classes = new HashSet<string>();
	HashSet<string> _models = new HashSet<string>();
	public bool Empty => _entities.Count+_owners.Count+_classes.Count+_models.Count == 0;
	public bool Matches( SW2World world, GameObject obj )
	{
		if ( _entities.Contains(obj) ) return true;
		if ( _classes.Count > 0 && _classes.Contains(world.ClassName(obj)) ) return true;
		if ( _models.Count > 0 && _models.Contains(world.ModelName(obj).ToLower()) ) return true;
		return _owners.Count > 0 && _owners.Contains(world.OwnedBy(obj));
	}
	void Entity( HashSet<GameObject> set, GameObject obj, bool add )
	{
		if ( !add ) set.Remove(obj);
		else if ( set.Count<64 && obj.IsValid() ) set.Add(obj);
	}
	public void Configure( string op, SW2Value value )
	{
		if ( op.StartsWith("findclear") )
		{
			bool all = op.EndsWith("blacklist") || op.EndsWith("whitelist");
			if ( all || op.EndsWith("entitylist") ) _entities.Clear();
			if ( all || op.EndsWith("playerproplist") ) _owners.Clear();
			if ( all || op.EndsWith("modellist") ) _models.Clear();
			if ( all || op.EndsWith("classlist") ) _classes.Clear();
			return;
		}
		bool add = op.StartsWith("findexclude") || op.StartsWith("findinclude");
		if ( value.Kind == "s" )
		{
			var set = op.EndsWith("model") ? _models : _classes;
			string item = SWText.Clip(value.S.ToLower(),128);
			if ( !add ) set.Remove(item);
			else if ( set.Count<64 ) set.Add(item);
		}
		else if ( value.Kind == "r" )
		{
			foreach ( var e in value.Items.Values ) Entity(_entities,e.Object,add);
		}
		else Entity(op.EndsWith("props") ? _owners : _entities,value.Object,add);
	}
}
