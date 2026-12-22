public sealed class SWLcdCase
{
	public string Key,Title,Group;
	public Vector3 Size,Center;
	public float Width,Height;
	public int Buttons,Knobs;
	public string Path => "wiremodels/lcd/"+Key+".vmdl";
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
