public sealed class SW2Data
{
	// Multipliers from Source inches (or inches per second), kg and degrees.
	static float Factor( string unit )
	{
		switch ( unit.ToLower() )
		{
			case "in": case "inch": case "su": case "kg": case "deg": return 1f;
			case "mm": return 25.4f;
			case "cm": return 2.54f;
			case "m": case "m/s": case "mps": return 0.0254f;
			case "km": return 0.0000254f;
			case "ft": case "feet": case "ft/s": return 1f/12f;
			case "yd": return 1f/36f;
			case "mi": return 1f/63360f;
			case "mph": return 3600f/63360f;
			case "kph": case "km/h": case "kmh": return 0.09144f;
			case "kn": case "knot": return 0.09144f/1.852f;
			case "g": return 1000f;
			case "lb": case "lbs": return 2.2046226f;
			case "rad": return MathF.PI/180;
		}
		return 0;
	}
	public static SW2Value Index( SW2Runtime vm, SW2Value a, SW2Value index, SW2Value write )
	{
		int i = (int)index.N;
		if ( a.Kind=="i" || a.Kind=="f" )
		{
			if ( i<0 || i>=a.Length ) { vm.Fail("Buffer index out of bounds"); return SW2Math.N(0); }
			if ( write!=null )
			{
				if ( a.Kind=="i" )
				{
					if ( a.Packed )
					{
						if ( a.Edited==null ) a.Edited=new HashSet<int>();
						a.Edited.Add(i);
						a.NoiseSeed = 0;
					}
					a.Integers[i] = (int)write.N;
				}
				else a.Numbers[i] = write.N;
				return write;
			}
			return SW2Math.N(a.Kind=="i" ? a.IntegerAt(i) : a.Numbers[i]);
		}
		if ( a.Kind == "s" ) return SW2Value.Text( i >= 0 && i < a.S.Length ? a.S.Substring(i,1) : "" );
		if ( a.Kind == "w" )
		{
			if ( !vm.Charge( 8 ) ) return SW2Math.N( 0 );
			var link = a.Link;
			if ( !link.IsValid() || !link.Active ) return SW2Math.N( 0 );
			var args = new SW2Value[3];
			args[0] = a;
			args[1] = index;
			args[2] = write;
			return vm.Host.Invoke( vm.Program.Api.Resolve( write == null ? "readCell" : "writeCell",write == null ? "wn" : "wnn" ),args,vm );
		}
		string key = index.Kind == "s" ? index.S : i.ToString();
		var list = a.Items;
		if ( write != null )
		{
			if ( !list.Store( key,write,a.Kind == "r" ) ) vm.Fail( "Bad index or collection limit" );
			return write;
		}
		if ( a.Kind == "t" ) i = list.Keys.IndexOf( key );
		if ( i < 0 || i >= list.Values.Count || list.Values[i].Kind != "n" ) return SW2Math.N( 0 );
		return list.Values[i];
	}
	public static SW2Value Apply( SW2Runtime vm, string op, SW2Value[] args, int count, string result )
	{
		var a = args[0];
		var b = args[1];
		string s = a.S;
		string t = b.S;
		int i = (int)b.N;
		if ( op.StartsWith("json") ) return JsonCall(vm,op,a,result);
		switch ( op )
		{
			case "fromunit": case "tounit": case "convertunit":
				float from = Factor(s);
				float to = op == "convertunit" ? Factor(t) : 1f;
				if ( from==0 || to==0 ) return SW2Math.N(-1);
				if ( op == "convertunit" ) return SW2Math.N(args[2].N*to/from);
				return SW2Math.N(op=="tounit" ? b.N*from : b.N/from);
			case "type": return SW2Value.Text( SW2Api.TypeName( a.Kind ) );
			case "tostring":
				if ( count==1 ) return SW2Value.Text(a.Display());
				string digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
				int radix = Math.Clamp(i,2,36);
				long whole = (long)Math.Clamp(a.N,-2147483520f,2147483520f);
				string encoded = "";
				bool negative = whole<0;
				if ( negative ) whole = -whole;
				do { encoded = digits[(int)(whole%radix)].ToString()+encoded; whole /= radix; } while ( whole>0 );
				return SW2Value.Text((negative ? "-" : "")+encoded);
			case "array":
				var array = SW2Value.Zero( "r" );
				for ( int j = 0; j < count; j++ ) array.Items.Store( j.ToString(),args[j],true );
				return array;
			case "table": return SW2Value.Zero( "t" );
			case "tounicodechar":
				int code = (int)a.N;
				return SW2Value.Text( code < 0 || code > 1114111 || (code >= 55296 && code <= 57343) ? "" : char.ConvertFromUtf32(code) );
			case "tochar": return SW2Value.Text( ((char)Math.Clamp( (int)a.N,0,55295 )).ToString() );
		}
		if ( a.Items != null ) return Collection( vm,op,args,result,count );
		if ( !vm.Charge( (s.Length+t.Length)/32 ) ) return SW2Value.Zero( result );
		int start = Math.Clamp( i,0,s.Length );
		switch ( op )
		{
			case "unicodelength":
				int size = 0;
				for ( int j = 0; j < s.Length; j++ )
				{
					if ( char.IsSurrogatePair(s,j) ) j++;
					size++;
				}
				return SW2Math.N(size);
			case "index": case "tounicodebyte":
				int at = count == 1 ? 0 : i-1;
				if ( at < 0 || at >= s.Length ) return SW2Math.N(0);
				return SW2Math.N( char.IsSurrogatePair(s,at) ? char.ConvertToUtf32(s,at) : (int)s[at] );
			case "length": return SW2Math.N( s.Length );
			case "tobyte": int pos = count==1 ? 0 : i-1; return SW2Math.N(pos<0 || pos>=s.Length ? 0 : (int)s[pos]);
			case "upper": case "toupper": return SW2Value.Text( s.ToUpper() );
			case "lower": case "tolower": return SW2Value.Text( s.ToLower() );
			case "trim": return SW2Value.Text( s.Trim() );
			case "trimleft": return SW2Value.Text( s.TrimStart() );
			case "trimright": return SW2Value.Text( s.TrimEnd() );
			case "left": return SW2Value.Text( s.Substring( 0,start ) );
			case "right": return SW2Value.Text( s.Substring( s.Length-start ) );
			case "reverse":
				var chars = new char[s.Length];
				for ( int j = 0; j < s.Length; j++ ) chars[j] = s[s.Length-1-j];
				return SW2Value.Text( new string( chars ) );
			case "find": case "indexof":
				int offset = op == "find" ? 1 : 0;
				int begin = count == 3 ? Math.Clamp((int)args[2].N-offset,0,s.Length) : 0;
				return SW2Math.N( s.IndexOf(t,begin)+offset );
			case "contains": return SW2Math.B( s.Contains( t ) );
			case "startswith": return SW2Math.B( s.StartsWith( t ) );
			case "endswith": return SW2Math.B( s.EndsWith( t ) );
			case "tonumber":
				if ( count==2 )
				{
					int baseValue = Math.Clamp(i,2,36);
					string symbols = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
					float total = 0;
					string str = s.ToUpper();
					bool minus = str.StartsWith("-");
					for ( int j=minus ? 1 : 0; j<str.Length; j++ )
					{
						int digit = symbols.IndexOf(str[j]);
						if ( digit<0 || digit>=baseValue ) return SW2Math.N(0);
						total = total*baseValue+digit;
					}
					return SW2Math.N(minus ? -total : total);
				}
				float number;
				return SW2Math.N( float.TryParse( s,out number ) ? number : 0f );
			case "substring": return SW2Value.Text( s.Substring( start,count == 2 ? s.Length-start : Math.Clamp( (int)args[2].N,0,s.Length-start ) ) );
			case "sub":
				int end = count == 2 ? s.Length : (int)args[2].N;
				if ( end < 0 ) end += s.Length+1;
				if ( i < 0 ) i += s.Length+1;
				start = Math.Clamp( i,1,s.Length+1 )-1;
				return SW2Value.Text( s.Substring( start,Math.Clamp( end-start,0,s.Length-start ) ) );
			case "repeat":
				string repeated = "";
				if ( s.Length == 0 ) return a;
				for ( int j = 0; j < i && repeated.Length < 1024 && vm.Charge( 1 ); j++ ) repeated += s;
				return SW2Value.Text( repeated );
			case "replace":
				if ( t.Length == 0 ) return a;
				string changed = "";
				while ( changed.Length < 1024 && vm.Charge( 1 ) )
				{
					int match = s.IndexOf( t,StringComparison.Ordinal );
					if ( match < 0 ) break;
					changed += s.Substring(0,match) + args[2].S;
					s = s.Substring(match+t.Length);
				}
				return SW2Value.Text( changed+s );
			case "split": case "explode":
				var parts = SW2Value.Zero( "r" );
				if ( t.Length > 0 )
				{
					foreach ( string part in s.Split( t ) )
						if ( !parts.Items.Store( parts.Items.Keys.Count.ToString(),SW2Value.Text(part),true ) ) break;
				}
				return parts;
		}
		return null;
	}
	static SW2Value JsonCall( SW2Runtime vm, string op, SW2Value source, string kind )
	{
		if ( op == "jsonerror" ) return SW2Value.Text(vm.JsonError);
		vm.JsonError = "";
		try
		{
			if ( op == "jsonencode" )
			{
				bool array = source.Kind=="r";
				var list = source.Items;
				string text = array ? "[" : "{";
				for ( int i=0; i<list.Keys.Count; i++ )
				{
					var item = list.Values[i];
					if ( item.Kind!="s" && item.Kind!="n" ) { vm.JsonError = "JSON values must be strings or numbers"; break; }
					if ( !vm.Charge(4+item.S.Length/8) ) return SW2Value.Text("");
					if ( i>0 ) text += ",";
					if ( !array ) text += Json.Serialize(list.Keys[i])+":";
					text += item.Kind=="n" ? Json.Serialize(item.N) : Json.Serialize(item.S);
					if ( text.Length>=1024 ) { vm.JsonError="JSON length limit"; break; }
				}
				return SW2Value.Text(vm.JsonError=="" ? text+(array ? "]" : "}") : "");
			}
			var output = SW2Value.Zero(kind);
			string input = source.S.Trim();
			if ( kind=="r" ) input = "{\"items\":"+input+"}";
			if ( !vm.Charge(input.Length/4) || !input.StartsWith("{") ) { vm.JsonError = "Expected object"; return output; }
			var root = Json.ParseToJsonObject(input);
			if ( kind=="r" )
			{
				foreach ( var node in root["items"].AsArray() )
					if ( !JsonItem(vm,output,output.Items.Keys.Count.ToString(),node==null ? "null" : node.ToJsonString()) ) break;
			}
			else
			{
				foreach ( var pair in root )
					if ( !JsonItem(vm,output,pair.Key,pair.Value==null ? "null" : pair.Value.ToJsonString()) ) break;
			}
			if ( vm.JsonError=="" ) return output;
		}
		catch ( Exception ) { vm.JsonError="Invalid JSON"; }
		return SW2Value.Zero(kind);
	}
	static bool JsonItem( SW2Runtime vm, SW2Value output, string key, string json )
	{
		if ( !vm.Charge(4) ) return false;
		SW2Value value;
		float n;
		if ( json.StartsWith("\"") ) value = SW2Value.Text(Json.Deserialize<string>(json));
		else if ( json=="true" || json=="false" ) value = SW2Math.B(json=="true");
		else if ( float.TryParse(json,out n) && float.IsFinite(n) ) value = SW2Math.N(n);
		else { vm.JsonError="Expected a flat array or object"; return false; }
		if ( output.Items.Store(key,value,output.Kind=="r") ) return true;
		vm.JsonError = "JSON collection limit";
		return false;
	}
	static SW2Value Collection( SW2Runtime vm, string op, SW2Value[] args, string result, int count )
	{
		var a = args[0];
		var b = args[1];
		var list = a.Items;
		int n = list.Values.Count;
		int i = a.Kind == "r" ? (int)b.N : list.Keys.IndexOf( b.Kind == "n" ? ((int)b.N).ToString() : b.S );
		bool valid = i >= 0 && i < n;
		if ( op == "indexof" )
		{
			for ( int j=0; j<n && vm.Charge(1); j++ ) if ( list.Values[j].Same(b) ) return SW2Math.N(j);
			return SW2Math.N(-1);
		}
		if ( op.StartsWith("unshift") || op.StartsWith("insert") )
		{
			int slot = op.StartsWith("unshift") ? 0 : i;
			if ( slot<0 || slot>n || n>=128 ) vm.Fail("Invalid insertion");
			else if ( vm.Charge(n-slot) )
			{
				list.Values.Insert(slot,op.StartsWith("unshift") ? b : args[2]);
				list.Keys.Add(n.ToString());
			}
			return a;
		}
		if ( op.StartsWith("pop") || op.StartsWith("shift") )
		{
			if ( n == 0 ) return SW2Value.Zero(result);
			int slot = op.StartsWith("pop") ? n-1 : 0;
			var popped = list.Values[slot];
			list.Values.RemoveAt(slot);
			list.Keys.RemoveAt(a.Kind=="r" ? n-1 : slot);
			return popped.Kind == result ? popped : SW2Value.Zero(result);
		}
		if ( op.StartsWith( "get" ) ) return valid && list.Values[i].Kind == result ? list.Values[i] : SW2Value.Zero( result );
		if ( op.StartsWith( "push" ) || op.StartsWith( "set" ) || op == "add" )
		{
			bool array = a.Kind == "r";
			bool append = !op.StartsWith("set");
			if ( !list.Store( array ? (append ? n : i).ToString() : b.S,append ? b : args[2],array ) ) vm.Fail( "Collection limit" );
			return a;
		}
		switch ( op )
		{
			case "count": case "ncount": case "length": return SW2Math.N( n );
			case "exists": return SW2Math.B( valid );
			case "unset": case "remove":
				if ( valid && a.Kind == "r" ) { list.Values.RemoveAt(i); list.Keys.RemoveAt(n-1); }
				else list.Remove(i);
				return SW2Math.B( valid );
			case "clear": list.Keys.Clear(); list.Values.Clear(); return a;
		}
		if ( !vm.Charge(n) ) return SW2Value.Zero( result );
		if ( result == "r" || result == "t" )
		{
			var copy = SW2Value.Zero( result );
			for ( int j = 0; j < n; j++ )
			{
				var item = list.Values[j];
				string key = list.Keys[j];
				if ( (op == "difference" || op == "intersect") && b.Items.Keys.Contains(key) != (op == "intersect") ) continue;
				if ( op.StartsWith("clip") && (item.Kind == b.S) != op.StartsWith("clipto") ) continue;
				if ( op == "keys" ) item = SW2Value.Text(key);
				if ( op.StartsWith("typeids") ) item = SW2Value.Text(item.Kind);
				if ( op == "flip" || op == "invert" )
				{
					key = item.Display();
					item = SW2Value.Text(list.Keys[j]);
				}
				if ( !copy.Items.Store(key,item,result == "r") ) vm.Fail("Invalid key");
			}
			if ( op == "merge" && vm.Charge(b.Items.Keys.Count) )
			{
				for ( int j=0; j<b.Items.Values.Count; j++ )
					if ( !copy.Items.Store(result == "r" ? (n+j).ToString() : b.Items.Keys[j],b.Items.Values[j],result == "r") ) vm.Fail("Collection limit");
			}
			return copy;
		}
		if ( op == "concat" )
		{
			bool separator = count>=2 && b.Kind=="s";
			int index = separator ? 2 : 1;
			int first = count>index ? Math.Max(0,(int)args[index].N) : 0;
			int last = count>index+1 ? Math.Min(n-1,(int)args[index+1].N) : n-1;
			string text = "";
			for ( int j=first; j<=last && text.Length<1024; j++ )
				text += (separator && j>first ? b.S : "")+list.Values[j].Display();
			return SW2Value.Text(text);
		}
		float sum = 0f;
		int best = 0;
		for ( int j = 0; j < n; j++ )
		{
			float x = list.Values[j].N;
			sum += x;
			if ( op.StartsWith( "min" ) ? x < list.Values[best].N : x > list.Values[best].N ) best = j;
		}
		if ( op == "sum" ) return SW2Math.N( sum );
		if ( op == "average" ) return SW2Math.N( SW2Math.Div(sum,n) );
		if ( op.EndsWith( "index" ) ) return SW2Math.N( n == 0 ? -1 : best );
		return SW2Math.N( n == 0 ? 0 : list.Values[best].N );
	}
}
