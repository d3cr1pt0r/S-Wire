// Stable saved IDs, appended to SWScreenFit. Openings follow wiremonitors.lua
// where defined. Unmounted game props use fitted S&Wire frames.
public static class SWRTCases
{
	public static void Append( List<SWLcdCase> cases )
	{
		string group = "TVs";
		void Frame( string title, string model, float width, float height, float depth )
		{
			float outer = model=="plate" ? 1.025f : model=="plasma" || model=="sign" || model=="tray" ? 1.1f : 1.2f;
			cases.Add(new SWLcdCase(model,title,group,width*outer,height*outer,depth,width,height,depth*0.95f,0,0,0,0)
				{ ModelPath="wiremodels/rt/"+model+".vmdl" });
		}
		// 535–544
		Frame("Old TV","crt",14.6f,10.4f,9);
		Frame("Plasma 4:3","plasma",55.74f,41.86f,2);
		Frame("Desk CRT","crt",18.6f,15.3f,15);
		Frame("Studio CRT","crt",18,14.9f,16);
		Frame("Wide plasma","plasma",57,34,2);
		Frame("Wall TV","plasma",20.9f,17.3f,4);
		Frame("TV console","console",44,32,14);
		Frame("TV console 2","console",44,31,22);
		Frame("Office LCD","plasma",21,16.1f,1);
		Frame("Office plasma","rack",57,34,4);
		// 545–560
		group="Stations";
		Frame("Workspace 1","console",17.2f,15,11);
		Frame("Workspace 2","console",36.2f,35,4);
		Frame("Workspace 3","console",39,22.7f,3);
		Frame("Workspace 4","console",17.2f,15,12);
		Frame("Scope 3","rack",6.9f,5.1f,11);
		Frame("Scope 4","rack",6.5f,2.2f,16);
		Frame("Combine console","console",15.6f,7.9f,12);
		Frame("Combine console 2","console",25.65f,4.8f,12);
		Frame("Combine console 3","console",40.2f,2.2f,5);
		Frame("Cash register","rack",13.6f,3.1f,6);
		Frame("Monitor bay","rack",68.7f,60.7f,8);
		Frame("Interior monitor 2","rack",32,48.5f,6);
		Frame("Interior monitor 3","rack",26,45.5f,4);
		Frame("Security bank","rack",29.6f,20.5f,12);
		Frame("Servers","rack",13.5f,11.3f,12);
		Frame("Teleporter","console",9.4f,4.4f,8);
		// 561–570. Turn the chip's long axis across the glass.
		group="Devices";
		void Chip( string title, string path, float width, float height )
		{
			var size=Model.Load(path+".vmdl").Bounds.Size;
			cases.Add(new SWLcdCase(path,title,group,size.x,size.y,size.z,width,height,size.z+0.02f,0,0,0,0)
				{ ModelPath=path+".vmdl", QuarterTurn=true });
		}
		Chip("E2","wiremodels/wire_54",5.6f,5.6f);
		Chip("Target finder","models/swire/beer/wiremod/targetfinder",6.4f,3.5f);
		Chip("GPS","models/swire/beer/wiremod/gps",5.8f,5);
		Chip("4-pin DIP","wiremodels/wire_3",4.6f,2.4f);
		Chip("8-pin DIP","wiremodels/wire_4",8.6f,2.4f);
		Chip("Gate","wiremodels/wire_43",5.8f,5.8f);
		Chip("Controller","wiremodels/wire_42",6.8f,3);
		Frame("C4 display","rack",6.3f,3.25f,3);
		Frame("Tool display","plasma",2.45f,2.46f,1);
		Frame("Tray","tray",7.68f,4.608f,0.8f);
		// 571–588
		group="Panels";
		Frame("Panel 1 × 1","plasma",18.4f,18.4f,0.6f);
		Frame("Panel 1 × 2","plasma",18.4f,40.4f,0.6f);
		Frame("Panel box","rack",18.4f,18.4f,10);
		Frame("Quarter strip","plate",46.55f,11.6f,1);
		Frame("Plate ¼ × ¼","plate",11.6f,11.6f,1);
		Frame("Plate ¼ × ½","plate",23.65f,11.6f,1);
		Frame("Plate ½ × ¾","plate",35.4f,23.65f,1);
		Frame("Plate ½ × 1","plate",46.55f,23.65f,1);
		Frame("Plate 1 × 1","plate",46.55f,46.55f,1.7f);
		Frame("Plate 2 × 2","plate",94.9f,94.9f,1.7f);
		Frame("Plate 4 × 4","plate",190,190,1.7f);
		Frame("Plate 8 × 8","plate",380,380,1.7f);
		Frame("Plate ½ × ½","plate",23.653f,23.653f,1.7f);
		Frame("Cube","plate",46.55f,46.55f,47.71f);
		Frame("Window","window",34.6f,34.6f,1.7f);
		Frame("Billboard","sign",221.024f,115.294f,3);
		Frame("Large billboard","sign",336,192,3);
		Frame("Wide billboard","sign",612,192,3);
	}
}
