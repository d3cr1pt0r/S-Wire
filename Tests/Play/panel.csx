// SWPlaceInteractiveprop SWInteractiveProp
place.OpenPanel = true;
place.SwitchCount = place.KnobCount = place.ButtonCount = 2;
// PREVIEW
foreach ( int count in new[] { 0, 1, 16, 2 } )
{
	place.SwitchCount = place.KnobCount = place.ButtonCount = count;
	Verify( help, place );
	Expect( d.ButtonCount == 2, "preview" );
}
// ACTIONS
if ( n == 43 )
{
	Link( lamp, "A", d, "Button2" );
	Link( sink, "A", d, "Knob", true );
	Expect( d.Press( new Component.IPressable.Event( player, null ) ), "open" );
	d.Adjust( 0, 1 );
	d.Adjust( 16, .7f );
	d.Adjust( 33, 1 );
}
if ( n == 61 )
{
	Expect( lamp.A == 1 && sink.A == .7f && d.Switch1.Value == 1, "held" );
	place.ButtonCount = 1;
	Apply();
}
if ( n == 115 )
{
	Expect( Lines() == 1 && !lamp.Wired( "A" ) && !d.State.ContainsKey( 33 ) && SWCable.At( sink, "A" ).Anchors.Count == 1, "released" );
	var tab = Tab();
	var help = Help( tab );
	var sliders = tab.Descendants.OfType<Sandbox.UI.SliderControl>().ToList();
	sliders[0].Value = 0;
	sliders[1].Value = 1;
	sliders[2].Value = 2;
	Verify( help, d );
	Expect( d.SwitchCount == 0 && d.KnobCount == 1 && d.ButtonCount == 2 && sink.A == .7f, "moved" );
}
if ( n == 183 ) Link( lamp, "A", d, "Button2" );
if ( n == 243 )
{
	Expect( d.Press( new Component.IPressable.Event( player, null ) ), "reopen" );
	var panel = scene.GetAllComponents<ScreenPanel>().First( x => x.GameObject.Name == "Wire interactive panel" ).GetPanel();
	Expect( panel.Descendants.OfType<SWPanelControl>().Count() == 4 && panel.Descendants.OfType<SWPanelControl>().Any( x => x.Slot == 33 ), "hit targets" );
	d.Adjust( 33, 1 );
}
if ( n == 251 )
{
	Expect( lamp.A == 1, "rewired" );
	d.ClosePanel();
}
