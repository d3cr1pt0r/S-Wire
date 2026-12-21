// Keep the first five IDs stable. Both pickers share indices.
public enum SWThrustEffect
{
	Thruster, Fire, Smoke, Sparks, Off, Plasma, SmokeRandom, [Title( "Smoke · housing color" )] SmokeDiy,
	Exhaust, [Title( "Exhaust · housing color" )] ExhaustDiy, Rings, RingsGrowing, RingsShrinking, Bubbles,
	Magic, MagicRandom, [Title( "Magic · housing color" )] MagicDiy,
	Colors, ColorsRandom, [Title( "Colors · housing color" )] ColorsDiy,
	Blood, Money, Sperm, Feathers, CandyCane, GoldStar,
	WaterSmall, WaterMedium, WaterBig, WaterHuge, StriderBloodSmall, StriderBloodMedium, StriderBloodBig, StriderBloodHuge,
	MoreSparks, SparkFountain, JetFlame, [Title( "Jet flame · housing color" )] JetFlameDiy,
	JetFlameBlue, JetFlameRed, JetFlamePurple, ComicBalls, ComicBallsRandom, ComicBallsFire,
	Souls, FireAndSmoke, FireAndSmokeHuge, Flamethrower, FiveGrowingRings, ColorAndMagic
}
public enum SWUnderwaterEffect
{
	[Title( "Same as above water" )] Same = -1,
	Thruster, Fire, Smoke, Sparks, Off, Plasma, SmokeRandom, [Title( "Smoke · housing color" )] SmokeDiy,
	Exhaust, [Title( "Exhaust · housing color" )] ExhaustDiy, Rings, RingsGrowing, RingsShrinking, Bubbles,
	Magic, MagicRandom, [Title( "Magic · housing color" )] MagicDiy,
	Colors, ColorsRandom, [Title( "Colors · housing color" )] ColorsDiy,
	Blood, Money, Sperm, Feathers, CandyCane, GoldStar,
	WaterSmall, WaterMedium, WaterBig, WaterHuge, StriderBloodSmall, StriderBloodMedium, StriderBloodBig, StriderBloodHuge,
	MoreSparks, SparkFountain, JetFlame, [Title( "Jet flame · housing color" )] JetFlameDiy,
	JetFlameBlue, JetFlameRed, JetFlamePurple, ComicBalls, ComicBallsRandom, ComicBallsFire,
	Souls, FireAndSmoke, FireAndSmokeHuge, Flamethrower, FiveGrowingRings, ColorAndMagic
}

// One local particle system per running nozzle. Emit in world space so the
// smoke already emitted doesn't swing around with a steering thruster.
public sealed class SWPlume
{
	public SWThrustEffect Kind { get; private set; }
	GameObject _root;
	ParticleEffect _particles;
	Texture _icon;
	float _owed = 1;
	float _speed = 205, _spread = 0.06f, _size = 13, _end = 3, _rate = 95, _life = 0.32f;
	Color _color = new Color( 1, 0.42f, 0.06f );
	bool _random, _tinted, _rings;
	string _texture = "particle_glow_05";
	bool _glow = true;
	int _serial;

	void Smoke( bool exhaust )
	{
		_texture = "smoke/smoke_static_a";
		_glow = false;
		_color = new Color( 0.72f, 0.74f, 0.8f, exhaust ? 0.32f : 0.6f );
		_speed = exhaust ? 52 : 30;
		_size = exhaust ? 4 : 13;
		_end = exhaust ? 23 : 47;
		_life = 2;
		_rate = 28;
		_spread = 0.22f;
	}
	void Icon( string art )
	{
		using ( var image = Bitmap.CreateFromSvgString( "<svg xmlns='http://www.w3.org/2000/svg' width='64' height='64'>" + art + "</svg>", 64, 64, null, null, null ) )
			_icon = image.ToTexture( false );
		_glow = false;
		_rate = 22;
		_size = 11;
		_end = 6;
		_life = 1.65f;
		_speed = 45;
		_spread = 0.42f;
		_color = Color.White;
	}

	void Configure()
	{
		switch ( Kind )
		{
			case SWThrustEffect.Thruster: _texture = "flame/flame_01_side"; _speed = 145; _size = 19; break;
			case SWThrustEffect.Fire: _texture = "flame/flame_01_side"; _speed = 245; _size = 20; _end = 34; break;
			case SWThrustEffect.Plasma: _color = Color.Cyan; _size = 10; _end = 15; break;
			case SWThrustEffect.SmokeRandom: _random = true; Smoke( false ); break;
			case SWThrustEffect.SmokeDiy: case SWThrustEffect.Smoke: _tinted = Kind == SWThrustEffect.SmokeDiy; Smoke( false ); break;
			case SWThrustEffect.ExhaustDiy: case SWThrustEffect.Exhaust: _tinted = Kind == SWThrustEffect.ExhaustDiy; Smoke( true ); break;
			case SWThrustEffect.Rings: case SWThrustEffect.RingsGrowing: case SWThrustEffect.RingsShrinking: case SWThrustEffect.FiveGrowingRings:
				_texture = "particle_ring_soft_inner"; _rings = true; _rate = 14; _life = 0.5f; _speed = 256; _spread = 0;
				_color = new Color( 0.15f, 0.7f, 1 ); _size = 16;
				_end = Kind == SWThrustEffect.Rings ? 16 : Kind == SWThrustEffect.RingsShrinking ? 2 : 52;
				break;
			case SWThrustEffect.Bubbles:
				_texture = "particle_ring_wave"; _size = 7; _end = 1; _speed = 38; _life = 1.7f; _rate = 32; _spread = 0.36f; _color = Color.Cyan; break;
			case SWThrustEffect.Magic: case SWThrustEffect.MagicRandom: case SWThrustEffect.MagicDiy:
				_texture = "spark_white"; _color = Color.White; _speed = 72; _spread = 0.35f; _life = 1; _size = 5; _end = 0;
				_random = Kind == SWThrustEffect.MagicRandom; _tinted = Kind == SWThrustEffect.MagicDiy; break;
			case SWThrustEffect.Colors: case SWThrustEffect.ColorsRandom: case SWThrustEffect.ColorsDiy: case SWThrustEffect.ColorAndMagic:
				_random = Kind == SWThrustEffect.ColorsRandom; _tinted = Kind == SWThrustEffect.ColorsDiy; _end = 24; break;
			case SWThrustEffect.Money:
				Icon( "<rect x='2' y='16' width='60' height='32' rx='4' fill='#76c26c' stroke='#134f39' stroke-width='3'/><circle cx='32' cy='32' r='12' fill='#185134'/><path d='M32 24V40M26 30L32 24' stroke='white' stroke-width='3'/>" ); break;
			case SWThrustEffect.Sperm:
				Icon( "<ellipse cx='20' cy='20' rx='9' ry='12' fill='white'/><path d='M20 30Q18 40 38 38T52 57' fill='none' stroke='white' stroke-width='3'/>" ); break;
			case SWThrustEffect.Feathers:
				Icon( "<path fill='#fff4da' d='M10 55Q4 14 56 5L49 28 38 32 47 33Q38 49 10 55'/><path stroke='#90694a' stroke-width='2' d='M5 61L46 16'/>" ); _speed = 27; break;
			case SWThrustEffect.CandyCane:
				Icon( "<path stroke='white' stroke-width='12' fill='none' d='M15 22C15 2 44 2 44 22V61'/><path stroke='#df1331' stroke-width='12' stroke-dasharray='8 7' fill='none' d='M15 22C15 2 44 2 44 22V61'/>" ); break;
			case SWThrustEffect.GoldStar:
				Icon( "<path fill='#ffdc2e' stroke='#ef9514' stroke-width='2' d='M32 3L41 22 62 25 46 39 50 60 32 50 14 60 18 39 2 25 23 22Z'/>" ); _speed = 165; _life = 0.65f; break;
			case SWThrustEffect.Souls:
				Icon( "<path fill='#ccffff' d='M8 55V28A24 24 0 0 1 56 28V55L44 46 32 57 20 46Z'/><circle cx='22' cy='27' r='5'/><circle cx='42' cy='27' r='5'/>" ); _size = 2; _end = 14; break;
			case SWThrustEffect.Blood: case SWThrustEffect.WaterSmall: case SWThrustEffect.WaterMedium: case SWThrustEffect.WaterBig: case SWThrustEffect.WaterHuge:
			case SWThrustEffect.StriderBloodSmall: case SWThrustEffect.StriderBloodMedium: case SWThrustEffect.StriderBloodBig: case SWThrustEffect.StriderBloodHuge:
				bool water = (int)Kind >= (int)SWThrustEffect.WaterSmall && (int)Kind <= (int)SWThrustEffect.WaterHuge;
				int size = Kind == SWThrustEffect.Blood ? 1 : (int)Kind - (int)(water ? SWThrustEffect.WaterSmall : SWThrustEffect.StriderBloodSmall);
				_color = water ? new Color( 0.45f, 0.8f, 1 ) : Kind == SWThrustEffect.Blood ? Color.Red : new Color( 1, 0.75f, 0.13f );
				_texture = water ? "fluid/water_drop" : "fluid/blood_drop"; _glow = false;
				_spread = 0.5f; _size = 3 + size*4; _end = 1; _speed = 55 + size*28; _life = 0.6f; break;
			case SWThrustEffect.Sparks: case SWThrustEffect.MoreSparks: case SWThrustEffect.SparkFountain:
				_texture = "spark_white"; _rate = Kind == SWThrustEffect.Sparks ? 45 : 130; _size = 5; _end = 0;
				_spread = Kind == SWThrustEffect.SparkFountain ? 0.24f : 0.7f; _life = Kind == SWThrustEffect.SparkFountain ? 0.7f : 0.3f; break;
			case SWThrustEffect.JetFlame: case SWThrustEffect.JetFlameDiy: case SWThrustEffect.JetFlameBlue: case SWThrustEffect.JetFlameRed: case SWThrustEffect.JetFlamePurple:
				_texture = "flame/flame_01_above"; _tinted = Kind == SWThrustEffect.JetFlameDiy;
				_color = Kind == SWThrustEffect.JetFlameBlue ? Color.Blue : Kind == SWThrustEffect.JetFlameRed ? Color.Red :
					Kind == SWThrustEffect.JetFlamePurple ? new Color( 0.8f, 0.12f, 1 ) : Color.Yellow; break;
			case SWThrustEffect.ComicBalls: case SWThrustEffect.ComicBallsRandom: case SWThrustEffect.ComicBallsFire:
				Icon( "<circle cx='32' cy='32' r='28' fill='white' stroke='black' stroke-width='5'/><ellipse cx='23' cy='20' rx='9' ry='5' fill='#999'/>" );
				_speed = 80; _spread = 0.08f; _life = 1; _end = 1; _size = 8; _rate = 40;
				_random = Kind == SWThrustEffect.ComicBallsRandom; _tinted = Kind == SWThrustEffect.ComicBalls; break;
			case SWThrustEffect.FireAndSmoke: case SWThrustEffect.FireAndSmokeHuge:
				_texture = "smoke/smoke_static_b"; _glow = false; _life = 0.85f; _speed = 120; _end = Kind == SWThrustEffect.FireAndSmoke ? 33 : 90; break;
			case SWThrustEffect.Flamethrower:
				_texture = "flame/flame_01_side"; _speed = 510; _end = 55; _life = 0.4f; break;
		}
	}
	public SWPlume( GameObject parent, SWThrustEffect kind )
	{
		Kind = kind;
		Configure();
		_root = new GameObject( false, "Wire exhaust" );
		_root.NetworkMode = NetworkMode.Never;
		_root.Flags = GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		_root.Parent = parent;
		_root.LocalTransform = Transform.Zero;
		_particles = _root.AddComponent<ParticleEffect>();
		_particles.MaxParticles = 128;
		_particles.Lifetime = _life;
		_particles.ApplyColor = _particles.ApplyShape = _particles.ApplyAlpha = false;
		_particles.LocalSpace = 0f;
		var renderer = _root.AddComponent<ParticleSpriteRenderer>();
		renderer.Sprite = Sprite.FromTexture( _icon ?? Texture.Load( "textures/particles/" + _texture + ".vtex" ) );
		renderer.Additive = _glow;
		if ( _rings ) renderer.Alignment = ParticleSpriteRenderer.BillboardAlignment.Object;
		_root.Enabled = true;
	}
	public void Destroy()
	{
		if ( _root.IsValid() ) _root.Destroy();
		if ( _icon != null ) _icon.Dispose();
	}
	public void Update( Vector3 outlet, Vector3 axis, Color tint, float force )
	{
		_root.LocalPosition = outlet;
		_root.LocalRotation = _root.Parent.WorldRotation.Inverse * Rotation.LookAt( axis );
		foreach ( var p in _particles.Particles )
		{
			float age = p.LifeDelta;
			p.Size = _size + (_end - _size)*age;
			p.Color = p.Color.WithAlpha( (1-age) * (_glow ? 0.66f : 0.9f) );
			if ( Kind == SWThrustEffect.FireAndSmoke || Kind == SWThrustEffect.FireAndSmokeHuge )
				p.Color = Color.Lerp( _color, Color.Gray, MathF.Min( 1, age*3 ) ).WithAlpha( 1-age );
		}
		_owed = MathF.Min( 10, _owed + Time.Delta * _rate );
		while ( _owed >= 1 )
		{
			_owed--;
			for ( int i=0; i<(Kind == SWThrustEffect.FiveGrowingRings ? 5 : 1); i++ )
			{
				if ( _particles.ParticleCount >= _particles.MaxParticles ) return;
				var particle = _particles.Emit( _root.WorldPosition, 0f );
				if ( particle == null ) return;
				var random = Vector3.Random;
				float speed = _speed;
				if ( Kind == SWThrustEffect.FireAndSmoke ) speed *= Math.Clamp( MathF.Abs(force)/75000f, 0.3f, 2f );
				particle.Velocity = (axis + random * _spread) * (speed - i*26);
				particle.Size = _size;
				var color = _tinted ? tint : _random ? new Color( MathF.Abs(random.x), MathF.Abs(random.y), MathF.Abs(random.z) ) : _color;
				if ( Kind == SWThrustEffect.Colors || Kind == SWThrustEffect.ColorAndMagic )
					color = _serial%3 == 0 ? Color.Red : _serial%3 == 1 ? Color.Green : Color.Blue;
				if ( Kind == SWThrustEffect.ColorAndMagic && _serial%2 == 0 )
				{
					particle.Velocity = (axis + random*0.5f)*90;
					color = Color.White;
				}
				if ( Kind == SWThrustEffect.ComicBallsFire ) color = new Color( 1, 0.45f + random.y*0.25f, 0 );
				particle.Color = color;
				_serial++;
			}
		}
	}
}
