Shader "Wizarder/Starlight"
{
 Properties
 {
    _Stars ("J2000 sky", 2D) = "black" {}
    _Orbits ("Light paths", 2D) = "black" {}
    _Turbulence ("Noise", 2D) = "gray" {}
 }
 SubShader
 {
  // Draw the sky last among the opaques. Early depth rejection skips all
  // the pixels hidden by the ground, roofs, towers and characters.
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+500" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Front
   ZWrite Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Marches.hlsl"
   Texture2D _Stars, _Orbits, _Turbulence;
   SamplerState sampler_Stars;
   CBUFFER_START(UnityPerMaterial)
       float4 _Observatory;
   CBUFFER_END
   struct V { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
   V vert(float3 p:POSITION)
   {
       V o;
       o.pos = TransformObjectToHClip(p);
       o.pos.z = UNITY_RAW_FAR_CLIP_VALUE * o.pos.w;
       o.dir = TransformObjectToWorldDir(p, false);
       return o;
   }

   float grain(float2 p)
   {
       float2 f = frac(p);
       float2 s = (floor(p) + f*f*(3-2*f) + .5) / 256;
       return _Turbulence.SampleLevel(sampler_LinearRepeat,s,0).r;
   }

   float cirrus(float3 ray)
   {
       float2 p = ray.xz / (max(ray.y,0)+.18) * float2(2.9,6.4) + _Time.y*float2(.014,.006);
       p += .69*grain(p*1.6) + .23*grain(p*4.3);
       float f = .50*grain(p) + .28*grain(p*2.13) + .14*grain(p*5.4) + .08*grain(p*12.5);
       return f + .062*(grain(p*22 + f)-.5);
   }

   // Rotate the east/up/north view into the equatorial frame of the star
   // catalogue. Right ascension increases to the left on the NASA chart.
   float3 stars(float3 ray)
   {
       float pole = dot(ray.yz,_Observatory.xy);
       float meridian = dot(ray.yz,float2(_Observatory.y,-_Observatory.x));
       float2 uv = float2(.5 - _Observatory.z - atan2(ray.x,meridian+1e-7)/TWO_PI,
                          .5 + asin(clamp(pole,-1,1))/PI);
       float2 dx = ddx(uv), dy = ddy(uv);
       dx.x -= round(dx.x); dy.x -= round(dy.x);
       float3 field = _Stars.SampleGrad(sampler_Stars,uv,dx,dy).rgb;
       float3 wash = _Stars.SampleLevel(sampler_Stars,uv,3.5).rgb;
       // Separate bright points from broad clouds of unresolved stars. Only
       // the former scintillate. The Milky Way itself stays still.
       float3 diffuse = min(field, wash*1.4 + .004);
       float3 points = field - diffuse;
       float light = dot(diffuse,float3(.28,.54,.18));
       float3 colour = lerp(float3(.52,.85,1.52),float3(.98,.88,1.02),smoothstep(.034,.28,light));
       float3 dust = lerp(diffuse,light.xxx,.36) * colour * (.85 / (1+light*1.75));
       float phase = dot(ray,float3(76,287,139));
       float flicker = 1 + .10*sin(_Time.y*2.6+phase)*sin(_Time.y*1.43-phase*1.61);
       float3 halo = max(0,wash-.035) * float3(.17,.22,.31);
       return dust + points*(1.74*flicker) + halo;
   }

   // Inverse ray shooting through a tilted disk. Each intersection follows
   // the same rotating gas at a different apparent position and magnification.
   float4 gas(float u, float2 azimuth, float bX, float detail)
   {
       float edge = smoothstep(.055,.106,u) * (1-smoothstep(.29,.333,u));
       float4 result = 0;
       [branch] if (edge > 0)
       {
           float r = rcp(u);
           float a = _Time.y*.32 - 1.4*r;
           float2 t; sincos(a,t.x,t.y);
           float2 orbit = float2(dot(azimuth,t),dot(azimuth,float2(t.y,-t.x)));
           float2 p = float2(orbit.x*3 + 2*orbit.y, r*4);
           float strand = grain(p);
           float ripple = grain(float2(orbit.y*9, p.y*2.4 + .88*strand));
           float smoke = grain(p*float2(2.3,5.5)+ripple);
           float flow = .54*strand + .29*ripple + .17*smoke;
           float clump = lerp(1,exp2(5.3*(flow-.52)),detail);
           // Relativistic beaming favours the approaching side of the ring.
           float g = sqrt(1-1.5*u) / max(.4,1+bX*u*sqrt(.5*u));
           float heat = saturate(2.2*u + .58*(g-.8) + .27*(flow-.5));
           float3 amber = lerp(float3(.72,.075,.026),float3(1,.51,.18),smoothstep(.11,.45,heat));
           float3 tint = lerp(amber,float3(1.04,.92,.75),smoothstep(.38,.88,heat));
           float strength = edge * (u*u*15) * (.34+g*g*g*.87) * clump;
           result = float4(strength*tint,edge*.92);
       }
       return result;
   }

   // The table stores orbit crossings in units of the Schwarzschild radius.
   // In the sky the apparent size and position are artistic choices. Taper
   // deflection far away to keep the rest of the constellations navigable.
   float4 lens(inout float3 ray,float3 centre,float radius)
   {
       float z = dot(centre,ray);
       float3 right = normalize(cross(float3(0,1,0),centre));
       float3 up = cross(centre,right);
       float2 plane = float2(dot(right,ray),dot(up,ray));
       float norm = max(length(plane),1e-6);
       float b = norm / (z*radius);

       // Roll 13 degrees, inclination 82 degrees. The disk's back appears
       // above the shadow and its underside reappears below the shadow.
       float2 t = mul(float2x2(.97437,-.22495,.22495,.97437),plane/norm);
       float angle = atan2(.13917,-.99027*t.y);
       float q = sign(b-1)*sqrt(abs(b-1));
       float2 uv = (float2(256*(1+q),128*angle/PI)+.5)/float2(1025,129);
       float4 path = _Orbits.SampleLevel(sampler_LinearClamp,uv,0);
       float deflect = path.w*(1-smoothstep(5,10,b));
       float3 tangent = (ray*z-centre)/norm;
       ray = normalize(ray*cos(deflect)-tangent*sin(deflect));
       float aa = min(.16,1.25/(_ScaledScreenParams.y*radius));
       float mask = 1-smoothstep(1-aa,1+aa,b);
       float4 direct = 0, folded = 0;
       [branch] if (b<7.5)
       {
           float2 orbit = float2(t.x*sin(angle),cos(angle)/.99027);
           float speed = b*2.598076*t.x*.99027;
           direct = gas(path.x,orbit,speed,1);
           folded = gas(path.y,-orbit,speed,.55) + .7*gas(path.z,orbit,speed,.2);
       }
       float rim = abs(b-1);
       float3 ring = float3(1,.64,.35) * (.89-.42*t.x) *
                     (1.5*exp(-rim/max(.005,aa)) + .074*exp(-rim*20));
       float3 scatter = float3(1,.27,.08)*.067*exp(-abs(t.y*b)*2.1 - .39*b)*smoothstep(.70,1.6,b);
       float3 glow = direct.rgb + (1-direct.a)*(folded.rgb+ring) + scatter;
       return float4(glow,saturate(mask + direct.a + folded.a)) * (1-smoothstep(8,10,b));
   }

   float3 totality(float3 ray,float3 mist,float cloud)
   {
       // At the solar approach the lower limb clears the new Crown ridge.
       // Leave enough sky above it to see the corona from the level road.
       float3 sun = normalize(float3(.24,.437,-1));
       float d = length(ray-sun);
       float3 sky = lerp(mist,float3(.065,.042,.101),saturate(ray.y*1.72))*(.62+cloud*.81);
       float2 radial = (ray.xy - sun.xy)/max(.01,d);
       float streamers = grain(radial*14) + .35*grain(radial*58 + d*4);
       float rim = abs(d-.088);
       float halo = .014/(.02+rim) + (streamers+.18)*.57*exp(-rim*13);
       sky += float3(1,.29,.043)*halo;
       sky += float3(1,.48,.091)*3.7*exp(-rim*(195-43*streamers));
       return lerp(float3(.008,.004,.012),sky,smoothstep(.083,.086,d));
   }

   // One edge-on orbital plane through the world. Work in a local frame
   // on the unit sphere so the arcs do not slide when the camera turns.
   float3 afterglow(float3 ray,float day,float cloud)
   {
       float3 axis=normalize(float3(-.27,.91,.386));
       float3 west=normalize(cross(float3(0,0,1),axis));
       float3 pole=cross(west,axis);
       float h=dot(axis,ray);
       float3 color=0;
       [branch] if(abs(h)<.33)
       {
           float2 l=float2(dot(ray,west),dot(ray,pole));
           float2 q=l*14 + _Time.y*float2(.016,-.027);
           float dust=.56*grain(q+5*h)+.29*grain(2.44*q+21*h)+.15*grain(5.39*q+42*h);
           float wave=.037*(dust-.5);
           float width=abs(h-wave);
           float filaments=.39+.61*grain(l*173+_Time.y*.064);
           float volume=exp(-11*width)*filaments*pow(saturate(dust*1.6),2);
           float3 cloudLight=lerp(float3(.55,.22,.79),float3(.09,.84,.75),smoothstep(-.07,.073,h+.066*wave));
           color=cloudLight*volume*.44;
           float rim=abs(h+.0025);
           float lanes=.85*exp(-rim*460)+.25*exp(-abs(h+.021)*655)+.34*exp(-abs(h-.029)*557);
           color+=float3(.46,.94,.89)*(.087*exp(-41*rim)+lanes*(.37+.73*dust));
           [unroll] for(int j=0;j<4;j++)
           {
               float a=1.47+j*1.56 + _Time.y*(.014+.003*j);
               float2 difference=l-float2(cos(a),sin(a));
               float d2=dot(difference,difference)+h*h;
               float3 beacon=lerp(float3(.43,1,.91),float3(1,.68,.25),j%2);
               color+=beacon*(.000097/(.000031+d2)+.46*exp(-95*d2));
           }
           color*=lerp(1,1.26,day)*(1-.68*smoothstep(.39,.86,cloud))*(1-smoothstep(.18,.33,abs(h)));
       }
       return color;
   }

   float4 frag(V i):SV_Target
   {
       float3 eye = _WorldSpaceCameraPos;
       float3 ray = normalize(i.dir);
       float elevation = saturate(ray.y);
       float3 mist = Horizon(eye);
       float day = Sunlight(eye);
       float eclipse = BasinLight(eye)*(1-Sunlands(eye));
       float cloud = cirrus(ray);
       float3 sky = 0;
       [branch] if (day<1 && eclipse<1)
       {
           float3 light = ray;
           float4 disk = 0;
           float weight = AbyssLight(eye);
           float radius = .122*weight;
           float3 centre = normalize(float3(-.36,.58,-1));
           // Restrict all lens work to the cone within ten shadow radii.
           [branch] if (weight>.001 && dot(ray,centre)>rsqrt(1+100*radius*radius))
               disk = lens(light,centre,radius)*smoothstep(.001,.15,weight);
           float3 air = lerp(float3(.012,.033,.059),float3(.0016,.003,.009),sqrt(elevation));
           float3 space = air + stars(light)*smoothstep(.035,.32,elevation);
           sky = space*(1-disk.a) + disk.rgb + air*(.14*disk.a);
           float vapor = smoothstep(.59,.87,cloud)*(1-.7*elevation);
           sky = lerp(sky,air+float3(.021,.028,.043)*cloud,vapor*.79*(1-disk.a));
       }
       [branch] if (day>0 && eclipse<1)
       {
           float sun = length(ray-normalize(float3(.42,.37,-1)));
           float3 azure = lerp(mist,float3(.069,.245,.49),saturate(elevation*1.65));
           azure = lerp(azure,float3(1,.86,.63),smoothstep(.51,.84,cloud)*saturate(elevation*4));
           azure += float3(1,.7,.35)*(.025/(sun*sun+.009)+4*(1-smoothstep(.038,.04,sun)));
           sky = lerp(sky,azure,day);
       }
       [branch] if (eclipse>0) sky = lerp(sky,totality(ray,mist,cloud),eclipse);
       float fen=FenMist(eye),high=Highlands(eye);
       sky=lerp(sky,lerp(mist,float3(.018,.054,.042),elevation)*(.65+.59*cloud),.84*fen);
       [branch] if(high>0)
       {
           float dusk=StarsEnd(eye);
           float2 wind=ray.xz/max(.22,.12+ray.y)*float2(4.5,5.6)+_Time.y*float2(.012,-.009);
           float front=.43*grain(wind)+.26*grain(wind*2.13)+.17*grain(wind*5.37);
           front+=.09*grain(wind*12.53)+.05*grain(wind*24.93);
           float cloudBank=smoothstep(.53,.73,lerp(front,cloud,.19))*smoothstep(0,.32,elevation);
           float3 clear=lerp(mist,float3(.035,.18,.424),sqrt(elevation));
           float glow=length(ray-normalize(float3(-.84,.24,.39)));
           clear+=float3(.98,.7,.38)*(.022/(.009+glow*glow)+5*(1-smoothstep(.019,.021,glow)));
           float brightness=.54+.62*grain(wind+float2(-.084,.16));
           clear=lerp(clear,float3(1,.97,.93)*brightness,cloudBank*.89);
           float3 ribbon=lerp(float3(.049,.685,.538),float3(.181,.177,.731),cloud);
           // Each signal colours its own side of the summit aurora.
           float east=smoothstep(-.34,.34,ray.x+.09*sin(_Time.y*.11+ray.z*8));
           float4 lamp=lerp(_WestLamp,_EastLamp,east);
           float3 glowTint=lamp.rgb*(1.08+.42*cloud);
           ribbon=lerp(ribbon,glowTint/max(.001,lamp.w),.84*lamp.w);
           float arch=ray.y-.58-.13*sin(ray.x*4+_Time.y*.074)-.11*grain(ray.xz*5);
           float fold=grain(ray.xz*float2(62,8)+_Time.y*.031);
           float veil=exp(-abs(arch)*lerp(4,18,step(arch,0)))*(.047+.27*fold);
           sky=lerp(sky,lerp(clear,sky+ribbon*veil,dusk),high);
       }
       [branch] if(_Ascended>.5)sky+=afterglow(ray,day,cloud);
       float3 cloudDir = normalize(_StormAt.xyz+float3(0,9,0)-eye);
       float thunder = _Thunder*(.19+cloud*cloud)*(.52+3.7*pow(saturate(dot(ray,cloudDir)),6));
       sky = lerp(mist,sky,smoothstep(-.005,.16,ray.y));
       sky=lerp(sky,mist,fen*(1-smoothstep(.38,.88,ray.y)));
       return float4(sky + float3(.26,.32,.71)*thunder,1);
   }
   ENDHLSL
  }
 }
}
