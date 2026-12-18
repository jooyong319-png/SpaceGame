// Bend neighbouring bands around the painted storm. Rotate only the textured interior.
float3 JetStream(float2 p, float3 baseArt, float2 eye, float2 radii, float speed, float t, float z)
{
    float2 r = (p-eye)/radii;
    float dist = length(r);
    float falloff = smoothstep(.06,.62,z);
    float flow = (sin(p.y*.39+t*speed)+.53*sin(p.y*.76-t*speed*1.4))*4.1;
    float2 drift = float2(flow,1.45*sin(.26*p.x-t*speed))*falloff;
    float2 swirl = Spin(r,t*speed+.95*dist);
    float2 shift = lerp((swirl-r)*radii,drift,smoothstep(.63,1.20,dist));
    half4 shade = ReadArt(p+shift);
    return lerp(baseArt,shade.rgb,shade.a*.68*falloff);
}

float3 Jupiter(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(64,64),float2(57,56));
    float light = Sun(n,.53+.22*cos(t*.31));
    float day = Ramp(smoothstep(-.24,.19,light),5,d);
    float2 eye = float2(59,84);
    float2 size = float2(12,6.5);
    float2 r = (p-eye)/size;
    float dist = length(r);
    float3 band = JetStream(p,c,eye,size,.67,t,n.z);
    float streak = Noise2(float2(.13*p.x-t*.70,.72*p.y+.44*sin(p.x*.19-t)));
    float clouds = Ramp((streak-.45)*2.6,4,d);
    band *= float3(1.04,.84,.70)*(.86+.21*Ramp(light,4,d));
    band = lerp(band,float3(1,.79,.54),.17*clouds*smoothstep(0,.48,n.z));
    float2 corkscrew = Spin(r,.94*t+dist*6.5);
    float eddy = Ramp(.25+.58*corkscrew.x+.42*Noise2(corkscrew*3),5,d);
    float3 red = lerp(float3(.29,.009,.005),float3(1,.235,.037),eddy);
    red = lerp(red,float3(1,.66,.25),smoothstep(.81,1.05,dist));
    band = lerp(band,red,1-smoothstep(.95,1.29,dist));
    float3 result = lerp(band*float3(.12,.11,.17)+float3(.014,.008,.017),band,day);
    return result+Edge(n)*day*float3(.33,.21,.13);
}

float3 Saturn(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(61,65),float2(56,59));
    float light = Sun(n,.57+.24*cos(.33*t));
    float day = Ramp(smoothstep(-.26,.24,light),5,d);
    float latitude = p.y + 2.7*n.z;
    float wind = Noise2(float2(p.x*.075-t*.32,latitude*.49));
    float band = Ramp(.40+.20*sin(latitude*1.17)+.56*wind,5,d);
    float3 honey = lerp(float3(.50,.252,.078),float3(1,.88,.57),band);
    float3 cloud = lerp(c*float3(1.03,.95,.85),honey,.20);
    // Shadow offset behind the front rim. The ring plane is tilted by six degrees.
    float ringOffset = n.y-.105*n.x-.32*n.z;
    float shadow = Ramp(smoothstep(.01,.06,ringOffset)*(1-smoothstep(.22,.27,ringOffset)),4,d);
    cloud *= 1-.64*shadow;
    cloud *= lerp(float3(.67,.74,.85),float3(1.04,.98,.84),smoothstep(-.87,-.11,n.y));
    float3 result = lerp(cloud*float3(.075,.083,.19)+float3(.003,.004,.009),cloud,day);
    return result+Edge(n)*day*float3(.29,.22,.10);
}

half4 Rings(float2 uv, float seconds)
{
    // Screen-space aspect of the ring mesh is 1 : 0.3. Match the planet's pixel pitch.
    float2 resolution = float2(176,53);
    float2 cell = floor(uv*resolution);
    float2 sampleUV = (cell+.5)/resolution;
    half4 dust = SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,sampleUV,0);
    clip(dust.a-.01);
    float2 q = sampleUV*2-1;
    float dist = length(q);
    float separation = 1-smoothstep(.005,.017,abs(dist-.861));
    float shadow = smoothstep(.1,.45,q.x)*smoothstep(-.09,.21,q.y);
    float angle = atan2(q.y,q.x);
    float arc = .5+.5*cos(2*angle+seconds*.64+dist*3);
    float fleck = step(.78,Grain(cell))*smoothstep(.77,.99,arc);
    float3 gold = dust.rgb*float3(1.13,1.04,1.0)*(.83+.42*arc);
    gold += float3(.38,.36,.34)*fleck;
    gold *= 1-.78*shadow;
    return half4(gold,saturate(dust.a*1.16)*(1-.84*separation));
}

// A nearly sideways pole, faint methane bands and a slowly folding auroral curtain.
float3 Uranus(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(64,61),float2(46,48));
    float light = Sun(n,.55+.21*cos(.30*t));
    float day = Ramp(smoothstep(-.27,.34,light),12,.33*d+.34);
    float2 tilted = Spin(n.xy,-.32);
    float latitude = tilted.x+.12*n.z;
    float band = Noise2(float2(latitude*13,tilted.y*1.7-t*.35));
    float3 gas = c*float3(.64,1.01,1.08)*(.72+.46*Ramp(band,5,.30*d+.35));
    float3 result = lerp(c*float3(.042,.11,.25)+float3(.003,.026,.068),gas,day);
    float fold = Noise2(float2(tilted.y*4+t*.47,t*.29));
    float contour = latitude-.48-.15*fold-.036*sin(14*tilted.y-t*.94);
    float veil = exp2(-abs(contour)*(contour<0?21:11))*(.19+.81*Noise2(float2(tilted.y*27-t,4)));
    float curtain = Ramp(veil*1.47,6,.48*d+.26)*smoothstep(0,.49,n.z);
    result += float3(.083,.89,.52)*curtain;
    result += float3(.045,.16,.32)*Ramp(1-abs(contour-.18)*25,4,.4*d+.3)*n.z;
    return result+Edge(n)*float3(.12,.48,.49)*(.37+day*.63);
}

// Fast white jets wrap a deep blue eye. In-cloud lightning stays under the storm rim.
float3 Neptune(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(64,62.5),float2(50,51.5));
    float light = Sun(n,.59+.18*cos(t*.39));
    float day = Ramp(smoothstep(-.22,.18,light),5,d);
    float2 eye = float2(74,72);
    float2 radii = float2(12,7);
    float2 r = (p-eye)/radii;
    float dist = length(r);
    float3 cloud = JetStream(p,c,eye,radii,-1.10,t,n.z);
    float bend = sin(.16*p.x-t*1.2)*1.1+4*exp2(-.44*dist*dist);
    float2 stream = float2(p.x*.08-t*1.19,(p.y-bend)*.36);
    float jet = Ramp((Noise2(stream)-.61)*4,4,d);
    cloud = lerp(cloud*float3(.54,.93,1.32),float3(.29,.73,1),jet*.54*n.z);
    float2 spin = Spin(r,-t*1.24+dist*4.5);
    float spiral = Ramp(.50+.46*spin.x,4,d);
    float wall = 1-smoothstep(.06,.30,abs(dist-1-.085*spin.y));
    float flash = smoothstep(.88,1,sin(2.2*t+1.4))*(.57+.43*sin(19*t));
    cloud = lerp(cloud,float3(.001,.007,.063),1-smoothstep(.52,1,dist));
    cloud += wall*(spiral*.55+flash*.74)*float3(.27,.65,1);
    float3 result = lerp(cloud*float3(.055,.125,.25)+float3(.003,.008,.038),cloud,day);
    return result+Edge(n)*float3(.058,.22,.48)*(.11+day*.89);
}

// Retain the original flame silhouette, letting the solar wind travel through the ridges.
float3 Heliopause(float2 p, float3 c, float t, float d)
{
    float2 q = (p-float2(65,63))/48;
    float dist = length(q);
    float2 stream = Spin(q,.13*t+dist*1.7)*5;
    float field = Noise2(stream+13)+.39*Noise2(stream*2.6+float2(t*.5,0));
    float wave = .5+.5*cos(13*dist-2.28*t+field*4);
    float energy = Ramp((field-.35)*.74+.41*wave,5,d);
    float filament = saturate(.67*c.r+1.3*c.g);
    float3 ember = lerp(float3(.051,.002,.075),float3(.64,.014,.167),energy);
    float3 plasma = lerp(ember,float3(1,.231,.038),filament*energy);
    float rim = smoothstep(.82,.96,dist);
    float flare = Ramp(wave*.45+field*.74,5,d);
    plasma += float3(.84,.57,.20)*smoothstep(.74,.98,filament*energy);
    float3 corona = lerp(float3(.74,.024,.22),float3(1,.79,.31),flare*filament);
    return lerp(plasma,corona,rim)*(.61+.39*energy);
}

// Energy propagates only along the violet fractures already drawn on the last body.
float Fracture(float3 c)
{
    return saturate((c.b-max(c.r,c.g)*1.26)*5);
}

float3 Interstellar(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(63.5,64),float2(47.5,48));
    float signal = Fracture(c);
    float adjacent = max(max(Fracture(ReadArt(p+float2(1,0)).rgb),Fracture(ReadArt(p-float2(1,0)).rgb)),
                         max(Fracture(ReadArt(p+float2(0,1)).rgb),Fracture(ReadArt(p-float2(0,1)).rgb)));
    float r = length(p-float2(56,60));
    float pulse = Ramp(1-abs(frac(r*.024-t*.31)-.5)*4.8,5,d);
    float lit = Ramp(Sun(n,.24),4,d);
    float3 basalt = c*float3(.62,.62,.84)*(.44+.64*lit)+float3(.004,.003,.017);
    float3 current = lerp(float3(.195,.022,.63),float3(.42,.68,1),pulse);
    float3 result = lerp(basalt+adjacent*(.16+.84*pulse)*float3(.071,.015,.26),current,signal);
    result += float3(.46,.25,1)*signal*pulse*step(.21,c.r);
    return result+Edge(n)*float3(.134,.063,.304)*(.21+.79*lit);
}
