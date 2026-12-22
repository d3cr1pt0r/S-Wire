// Wiremod 7d8a345, core/constraint.lua. A weld joins two physics bodies.
// Neither its anchor objects nor the scene are parent/child entities.
void CheckE2Connections( SWChecks t )
{
	var scene = new Scene();
	try
	{
		using ( scene.Push() )
		{
			GameObject Prop()
			{
				var obj = new GameObject();
				obj.AddComponent<BoxCollider>();
				obj.AddComponent<Rigidbody>().MotionEnabled = false;
				return obj;
			}
			void Tick() { for ( int i=0; i<4; i++ ) scene.GameTick(0.02); }
			var tool = new GameObject().AddComponent<SWPlaceExpression2>();
			var plate = Prop();
			var obj = tool.Build(plate,Transform.Zero,true,true,tool.Settings());
			var chip = obj.GetComponent<SW2Chip>();
			Tick();
			var api = SW2Api.Library();
			SW2Value Query( GameObject from, string name, SW2Value arg = null, SW2Value next = null )
			{
				var args = new SW2Value[12];
				args[0] = SW2Value.Entity(from);
				args[1] = arg;
				args[2] = next;
				var sig = api.Resolve(name,"e"+(arg==null?"":arg.Kind)+(next==null?"":next.Kind));
				chip.Machine.Spent = 0;
				return chip.World.Invoke(sig,args,chip.Machine);
			}
			SW2Value Text( string value ) => SW2Value.Text(value);
			SW2Value Num( float value ) => SW2Value.Number(value);
			SW2Value Ent( GameObject value ) => SW2Value.Entity(value);
			bool Contains( SW2Value array, GameObject target ) => array.Items.Values.Any(x=>x.Object==target);
			bool Solid( GameObject target ) => target.GetComponent<Rigidbody>().PhysicsBody.Shapes.First().EnableSolidCollisions;
			// Wiremod 7d8a345, tool_loader.lua:102 and server/wirelib.lua:949-955.
			t.Check( !Solid(obj) && Solid(plate) && Query(obj,"isFrozen").N == 0, "prop weld suppresses only chip contacts" );
			t.Check( Query(obj,"parent").Object == null && Query(obj,"children").Items.Values.Count == 0, "E2 hides scene, rendering and weld helpers" );
			t.Check( Query(obj,"isWeldedTo").Object == plate && Query(plate,"isWeldedTo",Num(1)).Object == obj, "E2 placement weld both ways" );
			t.Check( Query(obj,"hasConstraints").N == 1 && Query(plate,"isConstrained").N == 1 &&
				Query(plate,"isConstrainedTo",Ent(obj)).N == 1, "E2 read placement and pair" );
			t.Check( Query(obj,"constraintBreak",Ent(plate)).N == 0 && Query(obj,"isConstrainedTo").Object == plate, "E2 cannot break placement weld" );
			var arm = Prop();
			var hinge = arm.AddComponent<HingeJoint>();
			hinge.Body = plate;
			var child = new GameObject();
			child.Parent = arm;
			var source = child.AddComponent<SWValue>();
			SWCable.Connect(source,"Out",chip,"A");
			Tick();
			t.Check( Query(plate,"hasConstraints").N == 2 && Query(plate,"hasConstraints",Text("aXiS")).N == 1 &&
				Query(plate,"isConstrainedTo",Text("axis"),Num(1.9f)).Object == arm &&
				Query(plate,"isConstrainedTo",Text("weld")).Object == obj, "E2 typed constraint count and lookup" );
			t.Check( Query(plate,"isConstrainedTo",Num(1)).Object != Query(plate,"isConstrainedTo",Num(2)).Object &&
				Query(plate,"isConstrainedTo",Num(0)).Object == null && Query(plate,"isWeldedTo",Num(2)).Object == null, "E2 one-based constraint indices" );
			t.Check( Query(child,"parent").Object == arm && Contains(Query(arm,"children"),child), "E2 real hierarchy" );
			var all = Query(obj,"getConnectedEntities");
			t.Check( all.Items.Values.Count == 4 && all.Items.Values[0].Object == obj && Contains(all,arm) && Contains(all,child), "E2 cycle, default filters and self" );
			var physical = Query(obj,"getConstraints");
			t.Check( physical.Items.Values.Count == 2 && Contains(physical,plate) && Contains(physical,arm), "E2 recursive physical neighbours exclude self" );
			t.Check( Query(obj,"getConnectedEntities",Text("Weld")).Items.Values.Count == 2 &&
				Query(obj,"getConnectedEntities",Text("constraints"),Text("-Axis")).Items.Values.Count == 2, "E2 include and exclude constraints" );
			var filters = SW2Value.Zero("r");
			filters.Items.Store("0",Text("parents"),true);
			filters.Items.Store("1",Text("wire"),true);
			var mixed = Query(obj,"getConnectedEntities",filters);
			t.Check( mixed.Items.Values.Count == 3 && Contains(mixed,arm) && !Contains(mixed,plate) &&
				Contains(Query(child,"getConnectedEntities",Text("WIRES")),obj), "E2 array filters and outgoing wire" );
			SWCable.Unlink(chip,"A");
			obj.GetComponentInChildren<FixedJoint>().GameObject.Destroy();
			Tick();
			t.Check( Solid(obj) && Solid(plate), "unwelding restores chip contacts" );
			t.Check( Query(obj,"getConnectedEntities").Items.Values.Count == 1 && Query(obj,"isConstrained").N == 0 &&
				Query(plate,"hasConstraints").N == 1 && Query(plate,"isConstrainedTo",Ent(obj)).N == 0, "E2 unlink and unweld clear both directions" );
			t.Check( chip.Machine.Error == "", "E2 relationship calls "+chip.Machine.Error );

			// Wiremod core/constraint.lua returns world directly, but IsValid(world)
			// stops recursive queries from joining every device on the same floor.
			var floor = new GameObject();
			floor.Tags.Add("world");
			floor.AddComponent<BoxCollider>();
			GameObject Place( int x, bool weld ) => tool.Build( floor, new Transform(new Vector3(x,0,100),Rotation.Identity), weld, true, tool.Settings() );
			var ground = Place(200,true);
			Place(300,true);
			tool.MountToWorld = false;
			var frozen = Place(400,true);
			var loose = Place(500,false);
			var prop = Prop();
			var onProp = tool.Build(prop,Transform.Zero,true,true,tool.Settings());
			var looseOnProp = tool.Build(prop,new Transform(Vector3.Up*200,Rotation.Identity),false,true,tool.Settings());
			tool.MountToWorld = true;
			Tick();
			t.Check( Query(ground,"isFrozen").N == 0 && Query(ground,"hasConstraints",Text("Weld")).N == 1 &&
				Query(ground,"isConstrained").N == 1 && Query(ground,"isConstrainedTo",Ent(floor)).N == 1, "E2 world weld counts without freezing" );
			t.Check( Query(ground,"isWeldedTo").Object == floor && Query(ground,"isConstrainedTo",Text("Weld"),Num(1)).Object == floor &&
				Query(floor,"isWorld").N == 1 && Query(floor,"isValid").N == 0 && Query(ground,"isWeldedTo",Num(2)).Object == null, "E2 world endpoint and indices" );
			t.Check( Query(ground,"getConstraints").Items.Values.Count == 0 && Query(ground,"getConnectedEntities").Items.Values.Count == 1 &&
				Query(ground,"children").Items.Values.Count == 0, "E2 map and joint helpers stay outside contraptions" );
			t.Check( Query(frozen,"isFrozen").N == 1 && Query(frozen,"isConstrained").N == 0 &&
				Query(loose,"isFrozen").N == 0 && Query(loose,"isConstrained").N == 0, "E2 frozen versus loose placement" );
			t.Check( Query(onProp,"isWeldedTo").Object == prop && Query(prop,"isValid").N == 1 &&
				Query(prop,"isWorld").N == 0 && !Solid(onProp) && Solid(prop), "E2 prop weld unaffected by world opt-out" );
			t.Check( Solid(looseOnProp) && Query(looseOnProp,"hasConstraints").N == 0 &&
				Query(looseOnProp,"isFrozen").N == 0, "Weld off leaves a loose solid chip on a prop" );
			var older = tool.Build(prop,new Transform(Vector3.Up*100,Rotation.Identity),true,true,tool.Settings());
			older.GetComponentInChildren<SWWorldWeldContacts>().Destroy();
			Tick();
			t.Check( !Solid(older) && Query(older,"isWeldedTo").Object == prop, "old placement child gains contact suppression on load" );
			prop.Destroy();
			Tick();
			t.Check( !onProp.IsValid() && !older.IsValid() && looseOnProp.IsValid(), "prop removal only removes still-welded chips" );
			t.Check( Query(ground,"constraintBreak",Ent(floor)).N == 0, "E2 cannot break a placement weld to world" );
			var weld = ground.GetComponentInChildren<FixedJoint>();
			if ( weld.IsValid() ) weld.GameObject.Destroy();
			Tick();
			t.Check( Query(ground,"isWeldedTo").Object == null && Query(ground,"hasConstraints").N == 0 &&
				Query(ground,"isFrozen").N == 0 && ground.GetComponent<Rigidbody>().PhysicsBody.Shapes.First().EnableSolidCollisions,
				"E2 sees release and contacts return" );

			var gps = new GameObject().AddComponent<SWGps>();
			var receiver = new GameObject().AddComponent<SWVectorGate>();
			var typed = SWCable.Connect(gps,"Vector",receiver,"A");
			t.Check( Contains(Query(gps.GameObject,"getConnectedEntities",Text("Wire")),receiver.GameObject),
				"E2 outgoing reference cable" );
			typed.Rebind();
			t.Check( gps.GetComponent<SWCableOutputs>().Cables.Count == 1, "E2 cable rebind registers once" );
			typed.Enabled = false;
			t.Check( Query(gps.GameObject,"getConnectedEntities",Text("Wires")).Items.Values.Count == 1 &&
				Query(receiver.GameObject,"getConnectedEntities",Text("Wires")).Items.Values.Count == 1, "E2 disabled cable removed both ways" );
			typed.Enabled = true;
			t.Check( Contains(Query(receiver.GameObject,"getConnectedEntities",Text("Wire")),gps.GameObject), "E2 reference cable enabled" );
			receiver.GameObject.Destroy();
			Tick();
			t.Check( !gps.GetComponent<SWCableOutputs>().IsValid(), "E2 last receiver removal releases reverse links" );

			// A duplicator remaps both children and the joint target. Its reverse
			// cable lookup must be rebuilt from the clone's own bindings.
			var group = new GameObject();
			var copyBase = Prop();
			copyBase.Parent = group;
			var mounted = tool.Build(copyBase,Transform.Zero,true,true,tool.Settings());
			mounted.Parent = group;
			var input = new GameObject().AddComponent<SWValue>();
			input.GameObject.Parent = group;
			SWCable.Connect(input,"Out",mounted.GetComponent<SW2Chip>(),"A");
			Tick();
			var clone = group.Clone();
			Tick();
			var copy = clone.GetComponentInChildren<SW2Chip>();
			var sender = clone.GetComponentInChildren<SWValue>();
			t.Check( Query(copy.GameObject,"isWeldedTo").Object == copy.Support && copy.Support != copyBase &&
				Query(copy.Support,"isWeldedTo").Object == copy.GameObject, "E2 cloned mount has independent endpoints" );
			var copied = Query(sender.GameObject,"getConnectedEntities",Text("Wire"));
			t.Check( copied.Items.Values.Count == 2 && Contains(copied,copy.GameObject) && !Contains(copied,mounted),
				"E2 cloned source finds only its own receiver" );

			var other = Prop();
			t.Check( Query(plate,"weld",Ent(other)).N == 1, "E2 creates weld" );
			Tick();
			t.Check( Query(other,"isWeldedTo").Object == plate && Query(plate,"children").Items.Values.Count == 0,
				"E2 own weld returns real body and hides anchor" );
			t.Check( Solid(plate) && Solid(other), "E2-created weld keeps both props solid" );
			t.Check( Query(other,"constraintBreak",Ent(plate)).N == 1, "E2 releases own weld from reverse end" );
			Tick();
			t.Check( other.IsValid() && plate.IsValid() && Query(other,"hasConstraints").N == 0 &&
				Query(plate,"isConstrainedTo",Ent(arm)).N == 1, "E2 release preserves bodies and unrelated hinge" );
			Tick();
			t.Check( Query(plate,"weld",Ent(other)).N == 1, "E2 recreate weld" );
			Tick();
			t.Check( chip.Upload("Entity H; Entity P; float C; void OnStart(){ H=holoCreate(1); holoParent(1,entity()); } void OnTick(){ P=H.parent(); C=entity().getConnectedEntities(\"Parented\").count(); }"),
				"E2 compiled relationship program" );
			Tick();
			t.Check( chip.Problem == "" && chip.Machine.Fields[chip.Machine.Find("P")].Object == obj &&
				chip.Machine.Fields[chip.Machine.Find("C")].N == 2, "E2 hologram parent in program "+chip.Problem );
			t.Check( !plate.GetComponentInChildren<FixedJoint>().IsValid() && hinge.IsValid(), "E2 upload cleans only owned joints" );
		}
	}
	finally { scene.Destroy(); }
}
