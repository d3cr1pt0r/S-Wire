public sealed class SWLcdCase
{
	public string Key,Title,Group;
	public Vector3 Size,Center;
	public float Width,Height;
	public int Buttons,Knobs;
	public string ModelPath;
	public bool QuarterTurn;
	// A joining player can have an older Workshop mount with only the common cases.
	bool MissingFrame => ModelPath!=null && !QuarterTurn && !FileSystem.Mounted.FileExists(ModelPath+"_c");
	public void FitModel( ModelRenderer body, Vector3 scale )
	{
		body.LocalRotation=QuarterTurn ? Rotation.FromYaw(90) : Rotation.Identity;
		body.LocalScale=ModelPath!=null && !QuarterTurn ? Size/body.Model.Bounds.Size : scale;
		if ( MissingFrame ) body.LocalScale*=new Vector3(1,1,0.9f);
		body.LocalPosition=Vector3.Zero;
	}
	public string Path => MissingFrame ? "wiremodels/lcd/square.vmdl" : ModelPath ?? "wiremodels/lcd/"+Key+".vmdl";
	public SWLcdCase( string key, string title, string group, float w, float h, float d, float fw, float fh, float z, float x, float y, int buttons, int knobs )
	{
		Key=key; Title=title; Group=group; Size=new Vector3(h,w,d); Center=new Vector3(x,y,z);
		Width=fw; Height=fh; Buttons=buttons; Knobs=knobs;
	}
	public string Port( int i ) => i<Buttons ? (Key=="keypad"?"":"Button")+(i+1) : "Knob"+(i-Buttons+1);
	public static SWLcdCase Find( string key )
	{
		foreach ( var c in SWLcdCases.All() ) if ( c.Key==key ) return c;
		return null;
	}
}
