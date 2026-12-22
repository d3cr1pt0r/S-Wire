// Share the original state between controllers on the same target. This marker
// is local to each simulation and lasts until the last controller releases it.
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
		if ( !target.IsValid() || target.IsProxy && kind != SWRestrictionKind.Collisions ) return null;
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
		SuppressContacts();
	}

	public void SuppressContacts()
	{
		var body = _target as Rigidbody;
		if ( !body.IsValid() || !body.PhysicsBody.IsValid() ) return;
		for ( int i = _solids.Count - 1; i >= 0; i-- )
			if ( !_solids[i].IsValid() ) _solids.RemoveAt(i);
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
		if ( _target.IsValid() && (!_target.IsProxy || _kind == SWRestrictionKind.Collisions) )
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

// Retain the saved component name for both world and prop placement welds.
// Keep tool traces active. The joint child owns one contact restriction, so
// unwelding releases it without cancelling a Freezer on the same device.
public sealed class SWWorldWeldContacts : Component
{
	SWRestriction _contacts;
	FixedJoint _joint;
	Rigidbody _body;
	GameObject _prop;

	protected override void OnEnabled()
	{
		_joint = GetComponent<FixedJoint>();
		_body = GetComponentInParent<Rigidbody>();
		if ( Networking.IsHost && _joint.IsValid() && _joint.Body.IsValid() &&
			_joint.Body.GetComponent<Rigidbody>().IsValid() && !ToolMode.IsWorldObject(_joint.Body) )
			_prop = _joint.Body;
		UpdateContacts();
	}

	protected override void OnFixedUpdate() => UpdateContacts();

	void UpdateContacts()
	{
		if ( !_joint.IsValid() || !_joint.Active || _joint.IsBroken )
		{
			Release();
			return;
		}
		// WireLib.Weld requests DeleteOnRemove for the attached device.
		// Sandbox can leave the joint active against the world if its prop goes away.
		if ( Networking.IsHost && _prop != null && !_prop.IsValid() && _body.IsValid() && GameObject.Parent == _body.GameObject )
		{
			_body.GameObject.Destroy();
			return;
		}
		if ( !_contacts.IsValid() )
			_contacts = SWRestriction.Update( null, _body, SWRestrictionKind.Collisions );
		else
			_contacts.SuppressContacts(); // Housing and scale changes can replace shapes.
	}

	void Release() => _contacts = SWRestriction.Update( _contacts, null, SWRestrictionKind.Collisions );
	protected override void OnDisabled() => Release();
}
