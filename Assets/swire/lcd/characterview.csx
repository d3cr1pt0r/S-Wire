// A page uses the same UV orientation and point sampling as Console Screen.
// Redraw only cells affected by a page edit or by a cursor transition.
public sealed class SWCharacterView
{
	SWDisplayTexture _surface=new SWDisplayTexture();
	public Bitmap Picture => _surface.Picture;
	Dictionary<int,Bitmap> _glyphs=new Dictionary<int,Bitmap>();
	string _page;
	int[] _codes;
	int _width,_rows,_cursor=-1;
	Color _paper,_shade,_ink;
	float _height,_elapsed;
	public void Release()
	{
		_surface.Release();
		ReleaseGlyphs();
		_page=null;
		_codes=null;
		_width=0;
		_cursor=-1;
	}
	void ReleaseGlyphs()
	{
		foreach ( var pair in _glyphs ) pair.Value.Dispose();
		_glyphs.Clear();
	}
	Bitmap Glyph( int code )
	{
		if ( _glyphs.ContainsKey(code) ) return _glyphs[code];
		if ( _glyphs.Count>=256 ) ReleaseGlyphs();
		string bits=SWCharacterFont.Bits(code);
		Bitmap mask;
		if ( bits==null ) mask=SWDisplayTexture.TextMask(char.ConvertFromUtf32(code),18,24,20);
		else
		{
			var data=System.Convert.FromBase64String(bits);
			mask=new Bitmap(18,24);
			mask.SetFill(Color.Transparent);
			mask.DrawRect(new Rect(0,0,18,24));
			for ( int i=0;i<432;i++ )
				if ( (data[i/8] & (1<<(i%8)))!=0 ) mask.SetPixel(i%18,i/18,Color.White);
		}
		if ( mask!=null ) _glyphs[code]=mask;
		return mask;
	}
	public static bool Blink( float elapsed, float seconds )
	{
		return seconds<=0 || elapsed%(2*seconds)>=seconds;
	}
	public void Draw( SWLcd lcd )
	{
		string page=lcd.Lines;
		if ( string.IsNullOrEmpty(page) ) return;
		var caret=lcd.Cursor;
		if ( caret.y>0 ) _elapsed+=Time.Delta;
		int cursor=caret.y>0 && Blink(_elapsed,caret.z) ? (int)caret.x : -1;
		bool colors=_ink!=lcd.Ink || _paper!=lcd.Paper || _shade!=lcd.Shade;
		bool changed=page!=_page || lcd.PageWidth!=_width;
		if ( !colors && !changed && cursor==_cursor && _height==caret.y ) return;
		int rows=_rows;
		if ( changed )
		{
			rows=1;
			int n=0;
			for ( int j=0;j<page.Length;j++ )
			{
				if ( page[j]=='\n' ) { if ( n!=lcd.PageWidth ) return; rows++; n=0; }
				else if ( !char.IsLowSurrogate(page[j]) ) n++;
			}
			if ( n!=lcd.PageWidth ) return;
		}
		if ( lcd.PageWidth!=_width || rows!=_rows )
		{
			_surface.Release();
			_width=lcd.PageWidth;
			_rows=rows;
			_codes=new int[_width*_rows];
			colors=true;
		}
		_paper=lcd.Paper; _shade=lcd.Shade; _ink=lcd.Ink;
		var image=_surface.Get(lcd.Lens,_width*18,_rows*24);
		if ( !colors && !changed )
		{
			if ( _cursor>=0 && _cursor<_codes.Length && cursor!=_cursor ) Paint(image,_cursor,0);
			if ( cursor>=0 && cursor<_codes.Length ) Paint(image,cursor,caret.y);
		}
		else
		{
			int j=0;
			for ( int i=0;i<_codes.Length;i++ )
			{
				if ( page[j]=='\n' ) j++;
				int code=char.ConvertToUtf32(page,j);
				j+=code>65535 ? 2 : 1;
				if ( !colors && code==_codes[i] && i!=cursor && i!=_cursor ) continue;
				_codes[i]=code;
				Paint(image,i,i==cursor ? caret.y : 0);
			}
		}
		_page=page; _height=caret.y; _cursor=cursor;
		_surface.Upload();
	}
	void Paint( Bitmap image, int i, float cursor )
	{
		int x=18*(i%_width),y=24*(i/_width);
		var rect=new Rect(x,y,18,24);
		image.SetFill(_paper);
		image.DrawRect(rect);
		image.SetFill(_shade);
		image.DrawRect(new Rect(x+1,y+1,16,22));
		image.SetFill(_shade.WithAlpha(0.5f));
		image.DrawRect(new Rect(x+2,y+2,16,22));
		if ( _codes[i]!=32 )
		{
			var glyph=Glyph(_codes[i]);
			if ( glyph!=null )
			{
				glyph.Colorize(_ink);
				// DrawBitmap inherits the fill alpha from the cell shadow.
				image.SetFill(Color.White);
				image.DrawBitmap(glyph,rect);
			}
		}
		if ( cursor<=0 ) return;
		float h=Math.Min(23,24*cursor);
		image.SetFill(_ink);
		image.DrawRect(new Rect(x+1,y+23-h,16,h));
	}
}
