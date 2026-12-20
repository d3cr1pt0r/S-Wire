// Share the original state between controllers on the same target. This marker
// lives only on the host and only until the last controller releases it.
public enum SWRestrictionKind { Seat, Motion, Collisions, Gravity }

public sealed class SWRestriction : Component
{
	Component _target;
	SWRestrictionKind _kind;
	int _users;
	bool _changed;
	List<PhysicsShape> _solids;

	public static SWRestriction Update( SWRestriction current, Component target, SWRestrictionKind kind )
	{
		if ( current.IsValid() )
		{
			if ( current._target == target && target.IsValid() ) return current;
			current.Release();
		}
		if ( !target.IsValid() || target.IsProxy ) return null;
		if ( target is BaseChair chair && chair.IsOccupied ) return null;
		if ( kind == SWRestrictionKind.Collisions && !(target as Rigidbody).PhysicsBody.IsValid() ) return null;

		foreach ( var held in target.GameObject.GetComponents<SWRestriction>() )
		{
			if ( held._target != target || held._kind != kind || held._users == 0 ) continue;
			held._users++;
			return held;
		}

		var state = target.GameObject.AddComponent<SWRestriction>( false );
		state.Flags |= ComponentFlags.NotNetworked | ComponentFlags.NotSaved | ComponentFlags.NotCloned | ComponentFlags.Hidden;
		state._target = target;
		state._kind = kind;
		state._users = 1;
		state.Enabled = true;
		state.Apply();
		return state;
	}

	void Apply()
	{
		if ( _kind == SWRestrictionKind.Seat )
		{
			_changed = _target.Enabled;
			if ( _changed ) _target.Enabled = false;
			return;
		}
		var body = _target as Rigidbody;
		if ( _kind == SWRestrictionKind.Gravity )
		{
			_changed = body.Gravity;
			if ( _changed ) body.Gravity = false;
			return;
		}
		if ( _kind == SWRestrictionKind.Motion )
		{
			_changed = body.MotionEnabled;
			if ( _changed ) body.MotionEnabled = false;
			return;
		}
		_solids = new List<PhysicsShape>();
		foreach ( var shape in body.PhysicsBody.Shapes )
		{
			if ( !shape.EnableSolidCollisions ) continue;
			_solids.Add( shape );
			shape.EnableSolidCollisions = false;
		}
	}

	void Release()
	{
		_users--;
		if ( _users > 0 ) return;
		if ( _target.IsValid() && !_target.IsProxy )
		{
			if ( _kind == SWRestrictionKind.Seat && _changed ) _target.Enabled = true;
			if ( _kind == SWRestrictionKind.Motion && _changed ) (_target as Rigidbody).MotionEnabled = true;
			if ( _kind == SWRestrictionKind.Gravity && _changed ) (_target as Rigidbody).Gravity = true;
			if ( _solids != null )
				foreach ( var shape in _solids ) if ( shape.IsValid() ) shape.EnableSolidCollisions = true;
		}
		Destroy();
	}
}
