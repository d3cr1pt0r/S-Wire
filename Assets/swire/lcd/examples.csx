public static class SWGlassExamples
{
	static void Poly( SWGlassNode group, string name, float[] coords )
	{
		var n=group.Add("Polygon");
		n.Name=name;
		n.Points.Clear();
		for ( int i=0;i<coords.Length;i+=2 ) n.Points.Add(new Vector2(coords[i],coords[i+1]));
	}
	static void Digit( SWGlassNode parent, float x, string name )
	{
		var g=parent.Add("Group");
		g.X=x; g.Name=name;
		Poly(g,"A  Top",new float[]{5,5,10,0,50,0,55,5,50,10,10,10});
		Poly(g,"B  Upper right",new float[]{56,6,61,11,61,50,56,55,51,50,51,11});
		Poly(g,"C  Lower right",new float[]{56,57,61,62,61,101,56,106,51,101,51,62});
		Poly(g,"D  Bottom",new float[]{5,107,10,102,50,102,55,107,50,112,10,112});
		Poly(g,"E  Lower left",new float[]{4,57,9,62,9,101,4,106,-1,101,-1,62});
		Poly(g,"F  Upper left",new float[]{4,6,9,11,9,50,4,55,-1,50,-1,11});
		Poly(g,"G  Middle",new float[]{5,56,10,51,50,51,55,56,50,61,10,61});
		parent.Add("Align");
	}
	public static SWGlass Make( string name )
	{
		var d=new SWGlass();
		var root=d.Root;
		root.Name=name;
		if ( name=="Blank" ) return d;
		d.MinX=-12; d.MinY=-12; d.MaxY=124; d.MaxX=124;
		if ( name=="Elevator" )
		{
			Digit(root,0,"Floor");
			for ( int i=0;i<2;i++ )
			{
				var arrow=root.Add("Union");
				arrow.Name=i==0?"Up":"Down"; arrow.X=93; arrow.Y=i*112; arrow.Rotation=i*180;
				Poly(arrow,"Head",new float[]{-20,28,0,4,20,28});
				Poly(arrow,"Stem",new float[]{-8,28,8,28,8,47,-8,47});
			}
		}
		if ( name=="Clock" )
		{
			d.MaxX=305;
			Digit(root,0,"Hours tens"); Digit(root,71,"Hours units");
			Digit(root,159,"Minutes tens"); Digit(root,230,"Minutes units");
			var dots=root.Add("Union"); dots.Name="Colon";
			Poly(dots,"Upper",new float[]{140,32,149,32,149,41,140,41});
			Poly(dots,"Lower",new float[]{140,72,149,72,149,81,140,81});
		}
		if ( name=="Battery" )
		{
			d.MaxX=202; d.MaxY=112;
			var bars=root.Add("Matrix");
			bars.Name="Charge"; bars.Rows=1; bars.X=12; bars.Y=12; bars.PitchX=39; bars.Width=34; bars.Height=76;
			var rim=root.Add("Union"); rim.Name="Case";
			Poly(rim,"Frame",new float[]{0,0,175,0,175,8,8,8,8,92,175,92,175,100,0,100});
			Poly(rim,"Terminal",new float[]{167,8,175,8,175,32,189,32,189,68,175,68,175,92,167,92});
		}
		if ( name=="RGB matrix" )
		{
			d.MinX=d.MinY=-2; d.MaxX=97; d.MaxY=65; d.Face="#10171fff";
			for ( int i=0;i<3;i++ )
			{
				var grid=root.Add("Matrix"); grid.Name=i==0?"Red":i==1?"Green":"Blue";
				grid.Ink=i==0?"#ff3838ff":i==1?"#38ff70ff":"#408affff";
				grid.X=i*4; grid.PitchX=12; grid.Width=3; grid.Columns=grid.Rows=8;
			}
		}
		return d;
	}
}
