// Commands edit the draft only. A complete gesture passes through Commit once.
public class SWGlassEdit
{
	public SWGlassTab Tab;
	public SWGlassNode Selected;
	public List<SWGlassNode> Selection=new List<SWGlassNode>();
	public int Vertex=-1,Bit=-1,Cell;
	public string Mode="Design",Kind="Polygon";
	public SWGlass Doc => Tab.Doc;
	public SWGlassPlan Plan => Tab.Plan;
	public SWGlassNode Parent( SWGlassNode n ) => Plan.Parents[n.Id];
	public SWGlassNode Container => Selected.Branch?Selected:Parent(Selected);
	public virtual void Changed( string message ) {}
	public void Select( SWGlassNode n )
	{
		Selected=n ?? Doc.Root;
		Selection.Clear(); Selection.Add(Selected);
		Vertex=-1;
		Bit=Plan.First[Selected.Id]<Plan.End[Selected.Id]?Plan.Shapes[Plan.First[Selected.Id]].Bit:-1;
		if ( Bit>=0 ) Cell=Bit>>3;
	}
	public SWGlassNode Find( SWGlassNode n, string id )
	{
		if ( n.Id==id ) return n;
		foreach ( var child in n.Children )
		{
			var found=Find(child,id);
			if ( found!=null ) return found;
		}
		return null;
	}
	public void Commit( string note="" )
	{
		string id=Selected.Id;
		var old=Plan;
		string error=Tab.Commit();
		if ( error!="" ) { Select(Find(Doc.Root,Tab.RejectedId) ?? Find(Doc.Root,id)); Changed(error); return; }
		if ( Find(Doc.Root,id)==null ) Select(Doc.Root);
		else
		{
			if ( Vertex>=Selected.Points.Count ) Vertex=-1;
			if ( Plan.First[id]<Plan.End[id] )
			{
				Bit=Plan.Shapes[Plan.First[id]].Bit;
				Cell=Bit>>3;
			}
		}
		foreach ( var key in old.First.Keys )
		{
			if ( !Plan.First.ContainsKey(key) || old.First[key]==old.End[key] || Plan.First[key]==Plan.End[key] ) continue;
			if ( old.Shapes[old.First[key]].Bit!=Plan.Shapes[Plan.First[key]].Bit )
			{ note="Addresses changed. Check the display order before uploading."; break; }
		}
		Changed(note);
	}
	public void History( bool redo )
	{
		if ( Mode!="Design" ) { Changed("Switch to Design to undo or redo edits"); return; }
		string id=Selected.Id;
		Tab.History(redo);
		Select(Find(Doc.Root,id)); Changed("");
	}
	public Vector2 Snap( Vector2 p )
	{
		float f=Tab.Snap;
		return f<=0?p:new Vector2(MathF.Floor(p.x/f+0.5f)*f,MathF.Floor(p.y/f+0.5f)*f);
	}
	public void Add( string kind, Vector2 world )
	{
		if ( Mode!="Design" ) return;
		var parent=Container;
		var at=Snap(Plan.Frames[parent.Id].Local(world));
		var n=parent.Add(kind);
		n.X=at.x; n.Y=at.y;
		Selected=n; Selection.Clear(); Selection.Add(n); Vertex=-1; Bit=-1;
		if ( kind=="Polygon" || kind=="Matrix" ) Kind=kind;
		if ( kind=="Polygon" )
			for ( int i=0;i<n.Points.Count;i++ ) n.Points[i]*=MathF.Max(1,Tab.Snap);
		Commit();
	}
	public void Delete( bool vertex )
	{
		if ( Mode!="Design" || Selected==Doc.Root ) return;
		if ( vertex && Vertex>=0 )
		{
			if ( Selected.Points.Count<=3 ) { Changed("A polygon needs three vertices. Select Delete to remove the shape."); return; }
			Selected.Points.RemoveAt(Vertex); Vertex=-1;
		}
		else
		{
			var parent=Parent(Selected);
			foreach ( var n in Selection ) Parent(n).Children.Remove(n);
			Select(parent);
		}
		Commit();
	}
	void Rebase( SWGlassNode n, SWGlassFrame src, SWGlassFrame dest, Vector2 offset )
	{
		var p=dest.Local(src.P+offset);
		n.X=p.x; n.Y=p.y;
		n.U=dest.Local(src.P+src.U+offset)-p; n.V=dest.Local(src.P+src.V+offset)-p;
		n.ShearX=n.ShearY=n.Rotation=0;
	}
	// The insertion slot is measured before removing the source.
	public void MoveInto( SWGlassNode dest, int slot=-1 )
	{
		if ( Mode!="Design" || Selected==Doc.Root || !dest.Branch || Find(Selected,dest.Id)!=null ) return;
		var parent=Parent(Selected);
		if ( slot<0 ) slot=dest.Children.Count;
		if ( parent==dest )
		{
			int old=parent.Children.IndexOf(Selected);
			if ( old<slot ) slot--;
			if ( old==slot ) { Changed(""); return; }
		}
		else Rebase(Selected,Plan.Frames[Selected.Id],Plan.Frames[dest.Id],Vector2.Zero);
		parent.Children.Remove(Selected); dest.Children.Insert(slot,Selected);
		Commit();
	}
	public void Ungroup()
	{
		if ( Selected==Doc.Root || !Selected.Branch ) return;
		var p=Parent(Selected);
		int index=p.Children.IndexOf(Selected);
		p.Children.Remove(Selected);
		foreach ( var n in Selected.Children )
		{
			Rebase(n,Plan.Frames[n.Id],Plan.Frames[p.Id],Vector2.Zero);
			if ( n.Ink=="" ) n.Ink=Selected.Ink;
			p.Children.Insert(index,n); index++;
		}
		bool shared=Selected.Kind=="Union";
		Select(p); Commit(shared?"Union removed. Children now use separate bits.":"");
	}
	string _copy;
	List<string> _ids=new List<string>();
	Vector2 _origin;
	public void Copy( Vector2 at )
	{
		if ( Selected==Doc.Root ) return;
		_copy=Tab.Data; _ids.Clear(); _origin=at;
		foreach ( var n in Selection ) _ids.Add(n.Id);
		Changed("Copied "+_ids.Count+" item(s)");
	}
	void Fresh( SWGlassNode n )
	{
		n.Id=Guid.NewGuid().ToString("N");
		foreach ( var child in n.Children ) Fresh(child);
	}
	public void Paste( Vector2 world )
	{
		if ( Mode!="Design" || _copy==null ) return;
		var doc=SWGlass.Read(_copy); var plan=doc.Compile();
		var dest=Container; var frame=Plan.Frames[dest.Id];
		var offset=frame.Map(Snap(frame.Local(world)))-_origin;
		Selection.Clear();
		foreach ( var id in _ids )
		{
			var n=Find(doc.Root,id);
			Rebase(n,plan.Frames[id],frame,offset);
			Fresh(n); dest.Children.Add(n); Selection.Add(n);
		}
		Selected=Selection[0]; Vertex=-1; Commit();
	}
	public void Toggle( int bit )
	{
		if ( Mode!="Test" ) return;
		Bit=bit; Cell=bit>>3;
		Tab.Bytes[Cell]=Tab.Value(Cell)^(1<<(bit&7));
		Changed("");
	}
	public void StepBit( int dir )
	{
		if ( Plan.Driven.Count==0 ) return;
		int i=Bit<0 && dir<0?0:Bit;
		for ( int j=0;j<Plan.Cells*8;j++ )
		{
			i=(i+dir+Plan.Cells*8)%(Plan.Cells*8);
			if ( Plan.Driven.ContainsKey(i) ) break;
		}
		Tab.Bytes.Clear(); Toggle(i);
	}
}
