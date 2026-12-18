// Light skims the rims of the painted craters. The far side keeps a blue earthshine.
float3 Lunar(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(63,64),float2(58,59));
    float slope = c.g-ReadArt(p-float2(1,1)).g;
    float light = Sun(n,.18+.44*cos(t*.32))+.43*clamp(slope,-.25,.25);
    float phase = Ramp(smoothstep(-.07,.08,light),4,d);
    float lit = Ramp(light,6,d);
    float3 silver = c*float3(.90,.97,1.04)*(.71+.86*lit);
    silver += max(slope,0)*float3(.45,.51,.62)*(1-lit);
    float3 dark = c*float3(.068,.12,.22)+float3(.004,.009,.021);
    float3 result = lerp(dark,silver,phase);
    return result+Edge(n)*phase*float3(.045,.060,.080);
}

// Fine dust follows two winds at different heights. Leave the canyon readable underneath.
float3 Mars(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(64,64),float2(59.5,59));
    float light = Sun(n,.51+.21*cos(t*.31));
    float day = Ramp(smoothstep(-.16,.19,light),5,d);
    float2 wind = n.xy/(1+n.z)*float2(5,16);
    wind.x -= t*.54;
    wind.y += .85*sin(1.2*wind.x+.47*wind.y);
    float dust = Noise2(wind+12)*.66+.34*Noise2(wind*float2(2,3)+float2(-t*.52,0));
    float haze = Ramp((dust-.49)*3.2,4,d)*smoothstep(0,.38,n.z);
    float3 rust = c*float3(1.18,.93,.84)*(.84+.46*Ramp(light,5,d));
    rust = lerp(rust,float3(.98,.40,.12),haze*.38);
    float cap = Ramp((-n.y-.89)*10+Noise2(p*.19)-.42,4,d);
    rust = lerp(rust,float3(1,.87,.69),cap*.70);
    float3 result = lerp(c*float3(.18,.12,.18)+float3(.022,.006,.012),rust,day);
    return result + Edge(n)*day*float3(.46,.115,.028);
}

// Copper sunward faces, cool basalt in shadow, small inclusions around the deep shaft.
float3 Belt(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(64,63),38);
    float light = Sun(n,.41+.36*cos(.55*t));
    float lit = Ramp(smoothstep(-.22,.42,light),5,d);
    float rock = dot(c,float3(.35,.57,.08));
    float3 ore = lerp(c,c.r*float3(.79,.47,.31),.32);
    float3 result = lerp(float3(.020,.012,.032)+rock*float3(.28,.23,.34),ore*.96,lit);
    float2 delta = p-float2(60,61);
    float dist = length(delta);
    float pulse = .56+.44*sin(t*1.32);
    float core = Ramp(1-dist/6,4,d);
    float ring = (1-smoothstep(.4,1.7,abs(dist-10)))*step(.29,rock);
    float inclusions = step(.30,rock)*step(.58,Grain(floor(p/2)));
    float sweep = Ramp(1-abs(frac(.006*p.x+.010*p.y-.25*t)-.5)*8,3,d);
    result = lerp(result,float3(.08,.71,1),inclusions*(.25+.69*sweep));
    result += (core*(.33+.67*pulse)+ring*.23)*float3(.14,.76,1);
    return result;
}

// A ragged, ivory nitrogen-ice basin on the ochre surface of the Kuiper object.
float3 Kuiper(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(63,62),float2(55,54));
    float light = Sun(n,.48+.32*cos(.32*t));
    float day = Ramp(smoothstep(-.18,.23,light),5,d);
    float cracks = Noise2(p*.137)*.67+Noise2(p*.34)*.33;
    float terrain = saturate((c.r-.045)*1.8);
    float rim = n.y+.31-.28*n.x;
    float basin = .43-abs(rim+.27*sin(n.x*3.65+.33))-.57*abs(n.x+.08);
    float frost = Ramp(3.6*(max(basin,-n.y-.72)+.55*(cracks-.50)+.31*terrain),5,d);
    float glint = Ramp(1-abs(n.x+.48*n.y-.65*sin(t*.61))*5,4,d);
    float3 ice = lerp(float3(.13,.19,.28),float3(.78,.88,.97),terrain);
    ice += float3(.43,.45,.48)*glint*cracks;
    float3 rock = c*float3(1.16,.93,.88)+float3(.028,.014,.014);
    rock = lerp(rock,ice,frost*.84);
    float3 result = lerp(rock*float3(.084,.14,.27)+float3(.012,.008,.024),rock,day);
    return result+Edge(n)*day*float3(.16,.22,.31);
}

// Preserve the hand-drawn orbiting fragments outside the Oort nucleus.
float3 Oort(float2 p, float3 c, float t, float d)
{
    float3 n = Sphere(p,float2(64,64),float2(46.5,46));
    float ice = dot(c,float3(.24,.64,.12));
    float wave = Ramp(1-abs(frac(.006*p.x+.008*p.y-.16*t)-.5)*8,4,d);
    if (dot(n.xy,n.xy)>1.08)
        return ice*float3(.52,.84,1)+wave*float3(.33,.56,.72);
    float light = Sun(n,.21+.28*cos(.41*t));
    float day = Ramp(smoothstep(-.25,.26,light),5,d);
    float3 result = lerp(float3(.005,.022,.067)+ice*float3(.13,.27,.48),
                         ice*float3(.60,.93,1.09),day);
    float field = Noise2(p*.064+18)+.19*Noise2(p*.21);
    float fault = Ramp(1-abs(field-.61)*23,3,d);
    float glint = step(.70,Grain(floor(p/3)))*step(.30,ice);
    result += (fault*(.23+.52*wave)+glint*wave*.31)*float3(.15,.78,1);
    return result+Edge(n)*float3(.12,.32,.48)*(.35+day*.65);
}
