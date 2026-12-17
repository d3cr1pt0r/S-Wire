public sealed class SW2Math
{
	public static SW2Value N( float n ) => SW2Value.Number( n );
	public static SW2Value B( bool value ) => N( value ? 1f : 0f );
	public static SW2Value V( Vector3 v ) => SW2Value.Vector( v );
	public static SW2Value Text( string text ) => SW2Value.Text( text );
	public static float Div( float x, float y ) => y == 0 ? 0f : SWMath.Clean( x / y );
	public static Vector3 Ang( Rotation r )
	{
		var a = r.Angles();
		return new Vector3( a.pitch, a.yaw, a.roll );
	}
	public static Rotation Rot( SW2Value a )
	{
		if ( a.Kind == "q" ) return new Rotation( a.V.x, a.V.y, a.V.z, a.N ).Normal;
		return Rotation.From( a.V.x, a.V.y, a.V.z );
	}
	static SW2Value Quat( Rotation r ) => SW2Value.Vector( new Vector3( r.x, r.y, r.z ), "q", r.w );
	public static SW2Value Binary( string op, SW2Value a, SW2Value b )
	{
		if ( op == "==" ) return B( a.Same( b ) );
		if ( op == "!=" ) return B( !a.Same( b ) );
		if ( op == "+" && (a.Kind == "s" || b.Kind == "s") ) return Text( a.Display() + b.Display() );
		float x = a.N;
		float y = b.N;
		if ( a.Kind == "n" && b.Kind == "n" )
		{
			switch ( op )
			{
				case "+": return N( x + y );
				case "-": return N( x - y );
				case "*": return N( x * y );
				case "/": return N( Div( x, y ) );
				case "%": return N( x % y );
				case "<": return B( x < y );
				case ">": return B( x > y );
				case "<=": return B( x <= y );
				case ">=": return B( x >= y );
				case "^": return N( (int)x ^ (int)y );
				case "|": return N( (int)x | (int)y );
				case "&": return N( (int)x & (int)y );
				case "<<": return N( (int)x << (int)y );
				case ">>": return N( (int)x >> (int)y );
			}
		}
		if ( a.Kind == "m" )
		{
			if ( b.Kind == "v" )
				return V( new Vector3( Row( a, 0 ).Dot( b.V ), Row( a, 1 ).Dot( b.V ), Row( a, 2 ).Dot( b.V ) ) );
			var m = SW2Value.Zero( "m" );
			for ( int i = 0; i < 9; i++ ) m.Matrix[i] = SWMath.Clean( Row( a, i/3 ).Dot( Column( b, i%3 ) ) );
			return m;
		}
		if ( a.Kind == "n" ) return SW2Value.Vector( b.V * x, b.Kind, y*x );
		var u = a.V;
		var v = b.Kind == "n" ? Vector3.One * y : b.V;
		if ( op == "+" ) return SW2Value.Vector( u + v, a.Kind, x+y );
		if ( op == "-" ) return SW2Value.Vector( u - v, a.Kind, x-y );
		if ( a.Kind == "c" && b.Kind == "c" )
		{
			if ( op == "/" ) return SW2Value.Vector( new Vector3( Div( u.Dot( v ), v.LengthSquared ), Div( u.y*v.x-u.x*v.y, v.LengthSquared ), 0 ), "c" );
			return SW2Value.Vector( new Vector3( u.x*v.x-u.y*v.y, u.x*v.y+u.y*v.x, 0 ), "c" );
		}
		if ( a.Kind == "q" && b.Kind == "q" )
		{
			if ( op == "/" ) { float inv = Div( 1, v.LengthSquared+y*y ); v *= -inv; y *= inv; }
			return SW2Value.Vector( u*y + v*x + u.Cross( v ), "q", x*y-u.Dot( v ) );
		}
		if ( op == "*" ) return SW2Value.Vector( u*v, a.Kind, x*y );
		return SW2Value.Vector( new Vector3( Div( u.x, v.x ), Div( u.y, v.y ), Div( u.z, v.z ) ), a.Kind, Div( x,y ) );
	}
	public static SW2Value Scalar( string name, SW2Value[] args, int count )
	{
		float x = args[0].N;
		float y = args[1].N;
		float z = args[2].N;
		int i = (int)x;
		int j = (int)y;
		float rad = MathF.PI / 180f;
		float f = count == 2 ? MathF.Pow( 10, Math.Clamp( j, -8, 8 ) ) : 1f;
		switch ( name )
		{
			case "pi": return N( MathF.PI );
			case "e": return N( MathF.E );
			case "abs": return N( MathF.Abs( x ) );
			case "floor": return N( MathF.Floor( x*f ) / f );
			case "ceil": case "ceiling": return N( MathF.Ceiling( x*f ) / f );
			case "round": return N( MathF.Round( x*f, MidpointRounding.AwayFromZero ) / f );
			case "int": case "trunc": return N( i );
			case "frac": return N( x-MathF.Truncate( x ) );
			case "sign": return N( MathF.Sign( x ) );
			case "min": if ( count==4 ) return N(MathF.Min(MathF.Min(x,y),MathF.Min(z,args[3].N)));
				return N( count == 3 ? MathF.Min( MathF.Min( x,y ), z ) : MathF.Min( x,y ) );
			case "max": if ( count==4 ) return N(MathF.Max(MathF.Max(x,y),MathF.Max(z,args[3].N)));
				return N( count == 3 ? MathF.Max( MathF.Max( x,y ), z ) : MathF.Max( x,y ) );
			case "clamp": return N( SWMath.Limit( x,y,z ) );
			case "inrange": return B( x >= y && x <= z );
			case "mix": case "lerp": return N( y + x*(z-y) );
			case "math.lerp": return N( x + z*(y-x) );
			case "remap": return N( args[3].N + (args[4].N-args[3].N)*Div( x-y,z-y ) );
			case "pow": return N( MathF.Pow( x,y ) );
			case "sqrt": return N( MathF.Sqrt( x ) );
			case "cbrt": return N( MathF.Sign( x ) * MathF.Pow( MathF.Abs( x ), 1f/3f ) );
			case "root": return N( MathF.Pow( x,Div(1,y) ) );
			case "exp": return N( MathF.Exp( x ) );
			case "ln": case "log": return N( count == 2 ? Div( MathF.Log(x), MathF.Log(y) ) : MathF.Log(x) );
			case "log2": return N( MathF.Log(x)/MathF.Log(2) );
			case "log10": return N( MathF.Log10(x) );
			case "mod": return N( x%y );
			case "wrap": return N( SWMath.Wrap( x,y ) );
			case "isfinite": case "finite": return B( float.IsFinite( x ) );
			case "isinf": case "isnan": return B( !float.IsFinite( x ) );
			case "factorial":
				if ( i < 0 || i > 34 ) return N( 0 );
				float factorial = 1f;
				for ( int t = 2; t <= i; t++ ) factorial *= t;
				return N( factorial );
			case "random": case "randint":
				float low = count == 2 ? x : 0f;
				float high = count == 2 ? y : (count == 1 ? x : 1f);
				float n = Game.Random.Float( MathF.Min( low,high ), MathF.Max( low,high ) + (name == "randint" ? 1f : 0f) );
				return N( name == "randint" ? MathF.Floor( n ) : n );
			case "torad": return N( x*rad );
			case "todeg": return N( x/rad );
			case "bor": return N( i|j );
			case "band": return N( i&j );
			case "bxor": return N( i^j );
			case "bnot": return N( ~i );
			case "bshl": return N( i<<j );
			case "bshar": return N( i>>j );
			case "bshr": return N( (uint)i>>j );
			case "brol": return N( (i<<j) | (int)((uint)i>>(32-j)) );
			case "bror": return N( (i<<(32-j)) | (int)((uint)i>>j) );
			case "bswap": return N( (i<<24) | ((i&65280)<<8) | ((i>>8)&65280) | (int)((uint)i>>24) );
			case "btobit": return N( i );
			case "btohex":
				int width = count == 1 ? 8 : Math.Clamp(j,1,8);
				return Text(i.ToString("x8").Substring(8-width));
		}
		if ( name.StartsWith( "math." ) ) { name = name.Substring( 5 ); rad = 1f; }
		else if ( name.EndsWith( "r" ) ) { name = name.Substring( 0, name.Length-1 ); rad = 1f; }
		switch ( name )
		{
			case "sin": return N( MathF.Sin( x*rad ) );
			case "cos": return N( MathF.Cos( x*rad ) );
			case "tan": return N( MathF.Tan( x*rad ) );
			case "sec": return N( Div( 1,MathF.Cos( x*rad ) ) );
			case "csc": return N( Div( 1,MathF.Sin( x*rad ) ) );
			case "cot": return N( Div( 1,MathF.Tan( x*rad ) ) );
			case "asin": return N( MathF.Asin( x )/rad );
			case "acos": return N( MathF.Acos( x )/rad );
			case "atan": case "atan2": return N( (count == 1 ? MathF.Atan( x ) : MathF.Atan2( x,y ))/rad );
			case "sinh": return N( MathF.Sinh( x*rad ) );
			case "cosh": return N( MathF.Cosh( x*rad ) );
			case "tanh": return N( MathF.Tanh( x*rad ) );
			case "sech": return N( Div( 1,MathF.Cosh( x*rad ) ) );
			case "csch": return N( Div( 1,MathF.Sinh( x*rad ) ) );
			case "coth": return N( Div( 1,MathF.Tanh( x*rad ) ) );
		}
		return null;
	}
	static Vector3 Row( SW2Value m, int i ) => new Vector3( m.Matrix[3*i], m.Matrix[3*i+1], m.Matrix[3*i+2] );
	static Vector3 Column( SW2Value m, int i ) => new Vector3( m.Matrix[i], m.Matrix[i+3], m.Matrix[i+6] );
	static float At( Vector3 v, int i ) => i == 0 ? v.x : (i == 1 ? v.y : v.z);
	static SW2Value Matrix( string op, SW2Value[] args, int count )
	{
		var a = args[0];
		var m = SW2Value.Zero( "m" );
		var data = m.Matrix;
		int row = Math.Clamp( (int)args[1].N-1, 0, 2 );
		int col = Math.Clamp( (int)args[2].N-1, 0, 2 );
		if ( count == 0 ) { data[0] = 1; data[4] = 1; data[8] = 1; return m; }
		if ( op == "matrix" || op == "outerproduct" )
		{
			for ( int i = 0; i < 9; i++ )
			{
				if ( count == 9 ) data[i] = args[i].N;
				else if ( count == 3 ) data[i] = At( args[i%3].V,i/3 );
				else if ( count == 2 ) data[i] = At( a.V,i/3 ) * At( args[1].V,i%3 );
				else
				{
					var rot = Rot( a );
					data[i] = At( i%3 == 0 ? rot.Forward : (i%3 == 1 ? -rot.Right : rot.Up), i/3 );
				}
			}
			return m;
		}
		var d = a.Matrix;
		float det = Row( a, 0 ).Dot( Row( a, 1 ).Cross( Row( a, 2 ) ) );
		switch ( op )
		{
			case "row": return V( Row( a, row ) );
			case "column": return V( Column( a, row ) );
			case "diagonal": return V( new Vector3( d[0],d[4],d[8] ) );
			case "trace": return N( d[0]+d[4]+d[8] );
			case "det": return N( det );
			case "element": return N( d[3*row+col] );
		}
		for ( int i = 0; i < 9; i++ )
		{
			int r = i/3;
			int c = i%3;
			data[i] = d[i];
			if ( op == "transpose" ) data[i] = d[3*c+r];
			if ( op == "setrow" && r == row ) data[i] = At( args[2].V,c );
			if ( op == "setcolumn" && c == row ) data[i] = At( args[2].V,r );
			if ( op == "swaprows" && (r == row || r == col) ) data[i] = d[3*(row+col-r)+c];
			if ( op == "swapcolumns" && (c == row || c == col) ) data[i] = d[3*r+row+col-c];
			if ( op == "setdiagonal" && r == c ) data[i] = At( args[1].V,c );
			if ( op == "setelement" && r == row && c == col ) data[i] = args[3].N;
			if ( op == "adj" || op == "inversea" )
			{
				var cofactor = Row( a,(c+1)%3 ).Cross( Row( a,(c+2)%3 ) );
				data[i] = Div( At( cofactor,r ), op == "adj" ? 1f : det );
			}
		}
		return m;
	}

	static SW2Value ColorMath( string op, Vector3 v )
	{
		bool hsl = op.Contains( "hsl" );
		if ( op == "rgb2digi" ) return N( MathF.Floor( v.x )*1000000f+MathF.Floor( v.y )*1000f+MathF.Floor( v.z ) );
		if ( op.StartsWith( "rgb" ) )
		{
			v = v.Clamp( 0,255 ) / 255f;
			float hi = MathF.Max( v.x, MathF.Max( v.y,v.z ) );
			float lo = MathF.Min( v.x, MathF.Min( v.y,v.z ) );
			float d = hi-lo;
			float h = hi == v.x ? Div( v.y-v.z,d ) : (hi == v.y ? 2+Div( v.z-v.x,d ) : 4+Div( v.x-v.y,d ));
			float light = (hi+lo)/2;
			return V( new Vector3( (360+h*60)%360, Div( d,hsl ? 1-MathF.Abs(2*light-1) : hi ), hsl ? light : hi ) );
		}
		float hue = ((v.x%360)+360)%360/60f;
		float chroma = v.y*(hsl ? 1-MathF.Abs( 2*v.z-1 ) : v.z);
		float other = chroma*(1-MathF.Abs( hue%2-1 ));
		Vector3 rgb;
		switch ( (int)hue )
		{
			case 0: rgb = new Vector3( chroma,other,0 ); break;
			case 1: rgb = new Vector3( other,chroma,0 ); break;
			case 2: rgb = new Vector3( 0,chroma,other ); break;
			case 3: rgb = new Vector3( 0,other,chroma ); break;
			case 4: rgb = new Vector3( other,0,chroma ); break;
			default: rgb = new Vector3( chroma,0,other ); break;
		}
		return V( (rgb + Vector3.One*(v.z-chroma*(hsl ? 0.5f : 1f)))*255f );
	}
	static float Map( string op, float n )
	{
		if ( op == "ceil" ) return MathF.Ceiling( n );
		if ( op == "floor" ) return MathF.Floor( n );
		if ( op == "angnorm" ) return SWMath.Wrap( n,360 );
		if ( op == "positive" ) return MathF.Abs( n );
		return MathF.Round( n );
	}
	static SW2Value C( float x, float y ) => SW2Value.Vector(new Vector3(x,y,0),"c");
	static SW2Value ComplexSqrt( float x, float y )
	{
		float r = MathF.Sqrt(x*x+y*y);
		return C(MathF.Sqrt(MathF.Max(0,(r+x)*0.5f)),(y<0 ? -1 : 1)*MathF.Sqrt(MathF.Max(0,(r-x)*0.5f)));
	}
	static SW2Value ComplexFunction( string op, float x, float y )
	{
		if ( op=="sqrt" || op=="csqrt" ) return ComplexSqrt(x,y);
		if ( op=="log2" || op=="log10" )
		{
			float l = MathF.Log(op=="log2" ? 2 : 10);
			return C(MathF.Log(x*x+y*y)/(2*l),MathF.Atan2(y,x)/l);
		}
		if ( op=="asin" || op=="acos" )
		{
			var root = ComplexSqrt(1-x*x+y*y,-2*x*y).V;
			float a = root.x-y;
			float b = root.y+x;
			float re = MathF.Atan2(b,a);
			float im = -0.5f*MathF.Log(a*a+b*b);
			return op=="asin" ? C(re,im) : C(MathF.PI/2-re,-im);
		}
		if ( op=="atan" )
			return C(0.5f*MathF.Atan2(2*x,1-x*x-y*y),0.25f*MathF.Log(Div(x*x+(y+1)*(y+1),x*x+(y-1)*(y-1))));
		bool hyper = op.EndsWith("h");
		if ( hyper ) op=op.Substring(0,op.Length-1);
		var sin = hyper ? C(MathF.Sinh(x)*MathF.Cos(y),MathF.Cosh(x)*MathF.Sin(y)) : C(MathF.Sin(x)*MathF.Cosh(y),MathF.Cos(x)*MathF.Sinh(y));
		var cos = hyper ? C(MathF.Cosh(x)*MathF.Cos(y),MathF.Sinh(x)*MathF.Sin(y)) : C(MathF.Cos(x)*MathF.Cosh(y),-MathF.Sin(x)*MathF.Sinh(y));
		if ( op=="sin" ) return sin;
		if ( op=="cos" ) return cos;
		if ( op=="tan" ) return Binary("/",sin,cos);
		if ( op=="cot" ) return Binary("/",cos,sin);
		return Binary("/",C(1,0),op=="sec" ? cos : sin);
	}
	static float Between( float a, float b ) => Game.Random.Float(MathF.Min(a,b),MathF.Max(a,b));
	public static SW2Value Vector( string op, SW2Value[] args, int count, string k )
	{
		var a = args[0];
		var b = args[1];
		var c = args[2];
		var u = a.V;
		var v = b.V;
		float x = a.N;
		float y = b.N;
		float z = c.N;
		float len = MathF.Sqrt( u.LengthSquared+x*x );
		if ( a.Kind == "m" || k == "m" )
		{
			if ( op=="setdiagonal" && count==4 ) args[1]=V(new Vector3(y,z,args[3].N));
			if ( (op=="setcolumn" || op=="setrow") && count==5 ) args[2]=V(new Vector3(z,args[3].N,args[4].N));
			return Matrix(op,args,count);
		}
		if ( k=="c" && a.Kind=="c" && op!="conj" && op!="log" && op!="exp" &&
			" sqrt csqrt log2 log10 sin cos tan cot sec csc sinh cosh tanh coth sech csch asin acos atan ".Contains(" "+op+" ") )
			return ComplexFunction(op,u.x,u.y);
		switch ( op )
		{
			case "rgb2digi": case "rgb2hsv": case "rgb2hsl": case "hsv2rgb": case "hsl2rgb": return ColorMath( op,count==3 ? new Vector3(x,y,z) : u );
			case "randvec": case "randvec2": case "randvec4":
				if ( count==2 )
				{
					if ( a.Kind=="n" ) { u=Vector3.One*x; v=Vector3.One*y; }
					return SW2Value.Vector(new Vector3(Between(u.x,v.x),Between(u.y,v.y),Between(u.z,v.z)),k,Between(x,y));
				}
				return SW2Value.Vector( new Vector3( Game.Random.Float(-1,1),Game.Random.Float(-1,1),k == "2" ? 0f : Game.Random.Float(-1,1) ), k,k == "4" ? Game.Random.Float(-1,1) : 0f );
			case "ang": case "angles": case "vec": case "vector3":
				if ( a.Kind == "2" ) return V( new Vector3( u.x,u.y,y ) );
				if ( a.Kind == "v" || a.Kind == "q" || a.Kind == "4" || a.Kind == "a" ) return SW2Value.Vector( u,k );
				return SW2Value.Vector( count == 1 ? Vector3.One*x : new Vector3( x,y,z ),k );
			case "vec2": case "vector2": case "comp": case "complex":
				return SW2Value.Vector( a.Kind == "v" || a.Kind=="4" ? new Vector3( u.x,u.y,0 ) : new Vector3( x,count == 1 && k!="c" ? x : y,0 ),k );
			case "vec4": case "vector4": if ( a.Kind=="v" ) return SW2Value.Vector(u,k,y);
				return SW2Value.Vector( new Vector3(x,y,z),k,args[3].N );
			case "x": case "pitch": return N( u.x );
			case "y": case "yaw": return N( u.y );
			case "z": case "roll": return N( u.z );
			case "w": return N( x );
			case "setx": case "setpitch": return SW2Value.Vector( new Vector3( y,u.y,u.z ),k,x );
			case "sety": case "setyaw": return SW2Value.Vector( new Vector3( u.x,y,u.z ),k,x );
			case "setz": case "setroll": return SW2Value.Vector( new Vector3( u.x,u.y,y ),k,x );
			case "setw": return SW2Value.Vector( u,k,y );
			case "length": case "abs": return N( len );
			case "length2": return N( u.LengthSquared+x*x );
			case "normalized": case "normal": return SW2Value.Vector( u*Div(1,len),k,Div(x,len) );
			case "dot": return N( u.Dot(v)+x*y );
			case "cross": return a.Kind=="2" ? N(u.x*v.y-u.y*v.x) : V( u.Cross(v) );
			case "distance": return N( MathF.Sqrt( (u-v).LengthSquared+(x-y)*(x-y) ) );
			case "distance2": return N( (u-v).LengthSquared+(x-y)*(x-y) );
			case "torad": case "todeg":
				float factor = op=="torad" ? MathF.PI/180 : 180/MathF.PI;
				return SW2Value.Vector(u*factor,k,x*factor);
			case "inrange": return B(Vector3.Max(v,Vector3.Min(u,c.V))==u && x>=y && x<=z);
			case "mod":
				if ( b.Kind=="n" ) v=Vector3.One*y;
				return SW2Value.Vector(new Vector3(u.x%v.x,u.y%v.y,u.z%v.z),k,y==0 ? 0 : x%y);
			case "min": case "minvec": return SW2Value.Vector( Vector3.Min(u,v),k,MathF.Min(x,y) );
			case "max": case "maxvec": return SW2Value.Vector( Vector3.Max(u,v),k,MathF.Max(x,y) );
			case "clamp":
				if ( b.Kind=="n" ) return SW2Value.Vector(u.Clamp(MathF.Min(y,z),MathF.Max(y,z)),k,SWMath.Limit(x,y,z));
				return SW2Value.Vector( Vector3.Max( v,Vector3.Min(u,c.V) ),k,SWMath.Limit(x,y,z) );
			case "lerp": case "mix":
				if ( c.Kind=="n" ) return SW2Value.Vector(u+(v-u)*z,k,x+(y-x)*z);
				return SW2Value.Vector( v + (c.V-v)*x,k,y+(z-y)*x );
			case "ceil": case "floor": case "round": case "positive": case "angnorm":
				float scaleBy = count==2 ? MathF.Pow(10,Math.Clamp((int)y,-8,8)) : 1f;
				return SW2Value.Vector( new Vector3( Map(op,u.x*scaleBy),Map(op,u.y*scaleBy),Map(op,u.z*scaleBy) )/scaleBy,k,Map(op,x*scaleBy)/scaleBy );
			case "shiftl": return SW2Value.Vector( new Vector3(u.y,u.z,u.x),k,x );
			case "shiftr": return SW2Value.Vector( new Vector3(u.z,u.x,u.y),k,x );
			case "rotatearoundaxis":
				if ( v.Length<0.00001f ) return a;
				var spin = Rotation.FromAxis(v.Normal,z);
				return SW2Value.Vector(k=="a" ? Ang(spin*Rot(a)) : spin*u,k);
			case "rotate": if ( count==4 ) return V(Rotation.From(y,z,args[3].N)*u);
				return SW2Value.Vector( (b.Kind == "n" ? Rotation.FromYaw( y ) : Rot( b ))*u,k );
			case "forward": return V( Rot(a).Forward );
			case "right": return V( Rot(a).Right );
			case "up": return V( Rot(a).Up );
			case "toangle": if ( count==2 && u.Length>0 && v.Length>0 ) return SW2Value.Vector(Ang(Rotation.LookAt(u.Normal,v.Normal)),k);
				return SW2Value.Vector( a.Kind == "q" ? Ang( Rot(a) ) : (u.Length > 0 ? Ang( Rotation.LookAt( u.Normal ) ) : Vector3.Zero),k );
			case "bearing": case "heading": case "elevation":
				var dir = Rot( b ).Inverse * (c.V-u);
				var angles = dir.Length > 0 ? Ang( Rotation.LookAt( dir.Normal ) ) : Vector3.Zero;
				if ( op == "heading" ) return SW2Value.Vector( angles,"a" );
				return N( op == "bearing" ? -angles.y : -angles.x );
			case "real": return N( a.Kind == "q" ? x : u.x );
			case "imag": return N( u.y );
			case "arg": return N( MathF.Atan2( u.y,u.x ) );
			case "conj": case "inv":
				if ( k == "c" ) return SW2Value.Vector( new Vector3( u.x,-u.y,0 ),k );
				float scale = op == "inv" ? Div(1,len*len) : 1f;
				return SW2Value.Vector( -u*scale,k,x*scale );
			case "exp": case "log": case "csqrt":
				if ( a.Kind=="n" ) return ComplexSqrt(x,0);
				if ( a.Kind=="q" )
				{
					float norm = u.Length;
					if ( op=="exp" ) return SW2Value.Vector(u.Normal*(MathF.Exp(x)*MathF.Sin(norm)),k,MathF.Exp(x)*MathF.Cos(norm));
					return SW2Value.Vector(u.Normal*MathF.Atan2(norm,x),k,MathF.Log(len));
				}
				float angle = MathF.Atan2( u.y,u.x );
				if ( op == "log" ) return SW2Value.Vector( new Vector3( MathF.Log(len),angle,0 ),k );
				float t = op == "exp" ? u.y : angle/2;
				return SW2Value.Vector( new Vector3( MathF.Cos(t), MathF.Sin(t),0 ) * (op == "exp" ? MathF.Exp(u.x) : MathF.Sqrt(len)),k );
			case "i": return k=="c" ? C(0,count==0 ? 1 : x) : N(u.x);
			case "j": return N(u.y);
			case "k": return N(u.z);
			case "qi": case "qj": case "qk": return SW2Value.Vector( (op == "qi" ? Vector3.Forward : (op == "qj" ? -Vector3.Right : Vector3.Up))*(count==0 ? 1 : x),k );
			case "quat": case "quaternion":
				if ( a.Kind == "a" ) return Quat( Rot(a) );
				if ( a.Kind == "c" ) return SW2Value.Vector(new Vector3(u.y,0,0),k,u.x);
				if ( count==2 ) return Quat(u.Length>0 && v.Length>0 ? Rotation.LookAt(u.Normal,v.Normal) : Rotation.Identity);
				return SW2Value.Vector( a.Kind == "v" ? u : new Vector3( y,z,args[3].N ),k,x );
			case "qrotation": return Quat( u.Length==0 ? Rotation.Identity : Rotation.FromAxis( u.Normal,count==1 ? u.Length : y ) );
			case "rotationaxis": return V( u.Normal );
			case "rotationangle": return N( Rot(a).Angle() );
			case "rotationvector": return V( u.Normal*Rot(a).Angle() );
			case "slerp": return Quat( Rotation.Slerp( Rot(a),Rot(b),z ) );
			case "nlerp": return Quat( Rotation.Lerp( Rot(a),Rot(b),z ) );
		}
		return null;
	}
}
