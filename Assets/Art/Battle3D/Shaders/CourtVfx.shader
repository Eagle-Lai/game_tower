Shader "FT/Courtyard Fire and Sparks"
{
    Properties { _Noise ("Flow", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Noise;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR0;
            };

            Varyings vert(float4 vertex : POSITION, float4 uv : TEXCOORD0, half4 color : COLOR0)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = uv;
                o.color = color;
                return o;
            }

            // RGB noise channels scroll independently. The coarse field advects the finer
            // eddies so a flame breaks into tongues instead of moving as a single texture.
            half2 flow(float2 p, float t)
            {
                float2 uv = (p - float2(0, t * 5.2)) / 64;
                half2 wind = tex2D(_Noise, uv).rg - .5h;
                half2 curls = tex2D(_Noise, uv * 2.19 + wind * .032 + float2(0, t * .029)).gb - .5h;
                half2 detail = tex2D(_Noise, uv * 4.7 + curls * .031).br - .5h;
                return wind * .58h + curls * .30h + detail * .12h;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv.xy;
                float2 p = uv * 2 - 1;
                float r2 = dot(p,p);
                half3 rgb = i.color.rgb;
                half alpha = i.color.a;
                half coverage = 1;
                float profile = i.uv.z;
                float t = i.uv.w;
                if (profile < .5) // Soft, mostly additive light with no opaque disk.
                {
                    half k = saturate(1-r2);
                    alpha *= k*k*k;
                    coverage = .18h;
                }
                else if (profile < 1.5) // Feathered streak with a hot spine.
                {
                    half k = saturate(1-abs(p.x));
                    alpha *= k*k * saturate((1-abs(p.y))*12);
                    coverage = .68h;
                }
                else if (profile < 2.5) // Rolling ash and exhaust.
                {
                    half2 n = flow(uv*3.0, t*.37);
                    half d = saturate(1-r2 + n.x*.83);
                    alpha *= saturate(1-r2) * smoothstep(.01,.65,d);
                    rgb *= .84h + .37h*uv.y + .34h*n.y;
                }
                else if (profile < 3.5 || (profile > 9.5 && profile < 10.5)) // Fire, from incandescent throat to fading scarlet tips.
                {
                    float y = uv.y;
                    half2 n = flow(float2(uv.x*4.8, y*3.65), t);
                    float x = abs(p.x + n.x * (.22 + .83*y));
                    float edge = .48 + y*(1.74 - 2.76*y) + n.y*(.36 + 1.44*y) - x;
                    float heat = saturate(edge * .93 + .48 - y*.78 + n.x*.47);
                    half3 fire = lerp(half3(.90,.075,.011), half3(1,.42,.019), smoothstep(.02,.43,heat));
                    fire = lerp(fire, half3(1,.88,.18), smoothstep(.41,.78,heat));
                    fire = lerp(fire, half3(1,1,.86), smoothstep(.77,1,heat));
                    #ifndef UNITY_COLORSPACE_GAMMA
                        fire = GammaToLinearSpace(fire);
                    #endif
                    // The coloured inner jet has the same turbulent silhouette as the
                    // outer flame. Its white centre leaves the grade colour at the lip.
                    if (profile > 9.5)
                    {
                        rgb = lerp(rgb * (.59h + .53h*heat), half3(1,.99,.86), smoothstep(.37,.91,heat));
                        alpha *= .69h + .31h*heat;
                    }
                    else
                    {
                        // Keep a vermilion edge against the sunlit grass.
                        rgb *= lerp(half3(.68,.021,.004), fire, smoothstep(-.035,.24,edge));
                    }
                    alpha *= smoothstep(-.21,.16,edge) * saturate((1-abs(p.x))*6)
                           * saturate(y*15) * saturate((1-y)*9);
                    coverage = .89h;
                }
                else if (profile < 4.5) // Four-point sparkle.
                {
                    half k = saturate(1-r2);
                    alpha *= k * saturate(.026 / (.016+abs(p.x*p.y)*5+r2*.035));
                    coverage = .35h;
                }
                else if (profile < 5.5) // Sticky droplets, with dark rim and a fixed highlight.
                {
                    float2 shine = p - float2(-.28,.39);
                    rgb = lerp(rgb * (.98-.61*r2+.2*p.y), half3(1,1,.82), saturate(1-dot(shine,shine)*10));
                    alpha *= 1-smoothstep(.64,1,r2);
                }
                else if (profile < 6.5) // Folded petals on a newly placed or upgraded tower.
                {
                    float x = p.x + .21*sin(t+uv.y*3.4);
                    float width = (.12+.76*sin(uv.y*3.14159))*(1.12-.42*uv.y);
                    alpha *= smoothstep(0,.14,width-abs(x))*saturate((1-abs(p.y))*8);
                    rgb = lerp(rgb*(.71+.29*uv.y), half3(1,.95,.73),
                        .36*smoothstep(.36,1,uv.y)+.54*saturate(1-abs(x)*9));
                }
                else if (profile < 7.5) // Expanding shock front, feathered for small projected sizes.
                {
                    float r = sqrt(r2);
                    float width = max(.045, fwidth(r)*1.1);
                    float wave = 1-smoothstep(.0, width, abs(r-.82));
                    float afterglow = saturate(1-abs(r-.74)*4.25);
                    alpha *= (wave*.88 + afterglow*.22) * saturate((1-r)*9);
                    coverage = .46h;
                }
                else if (profile < 8.5) // Tapered plume with a curved quill and a cut vane.
                {
                    float y = uv.y;
                    float arc = 4*y*(1-y);
                    float x = p.x - t*arc*.31;
                    float spread = arc*(.47+.57*y);
                    float vein = abs(x);
                    float notch = saturate(1-abs(y-.37-.33*vein)*21) * saturate(vein*4);
                    float vane = saturate((spread-vein)*7)*(1-notch*.77);
                    float shaft = saturate(1-4.4*vein);
                    rgb = lerp(rgb * (.68 + .44*y), half3(1,1,.87), shaft*.73 + .21*y);
                    alpha *= saturate(vane+shaft) * saturate(arc*2.8);
                    coverage = .86h;
                }
                else if (profile < 9.5) // A turning broken rim, with four inlaid lozenges. No texture atlas.
                {
                    float2 q = abs(float2(p.x*cos(t)-p.y*sin(t), p.y*cos(t)+p.x*sin(t)));
                    float across = min(q.x,q.y);
                    float along = max(q.x,q.y);
                    float r = sqrt(r2);
                    float aa = clamp(fwidth(r), .015, .083);
                    float gap = smoothstep(.082,.17,across);
                    float outer = saturate(1-abs(r-.82)/(.029+aa))*gap;
                    float inner = saturate(1-abs(r-.70)/(.017+aa))*saturate((across-.20)*9);
                    float gem = 1-smoothstep(.123,.123+aa,abs(along-.786)+across*1.53);
                    float pin = saturate(1-abs(along-.51)/(.03+aa))*saturate(1-abs(q.x-q.y)*11);
                    rgb = lerp(rgb, half3(1,.98,.80), .69*gem+.46*pin);
                    alpha *= saturate(outer+.77*inner+gem+pin);
                    coverage = .78h;
                }
                else if (profile < 11.5) // Silk trail, one UV span over the whole curve.
                {
                    float x = abs(p.x);
                    float y = uv.y;
                    float glimmer = saturate(1-abs(frac(y*2.8-t)-.5)*5);
                    float edge = smoothstep(.57,.84,x);
                    float spine = saturate(1-abs(p.x+.13)*3.5);
                    rgb = lerp(rgb*(1.07-.67*edge), half3(1,.99,.87), spine*(.48+.52*glimmer));
                    alpha *= (1-smoothstep(.76,1,x))*saturate(14*y)*saturate(14*(1-y));
                    coverage = .94h;
                }
                else if (profile < 12.5) // Curved phoenix feather with a gold eye and notched vanes.
                {
                    float y = uv.y;
                    float arch = 4*y*(1-y);
                    float x = p.x-.29*t*arch;
                    float w = arch*(.33+.89*y);
                    float band = abs(x)/max(w,.015);
                    float barb = frac(y*7-abs(x)*1.8);
                    float cut = smoothstep(.72,.99,barb)*smoothstep(.36,.96,band);
                    float shaft = saturate(1-abs(x)*8);
                    float2 eyeUV = float2(x*2.42,(y-.717)*7.4);
                    float eye = dot(eyeUV,eyeUV);
                    half3 gold = half3(1,.68,.072);
                    rgb = lerp(rgb*(.76+.24*barb),gold,smoothstep(.42,.92,y));
                    rgb = lerp(rgb,half3(1,.95,.52),shaft*.84);
                    rgb = lerp(rgb,gold,1-smoothstep(.69,1,eye));
                    rgb = lerp(rgb,half3(.35,.049,.065),1-smoothstep(.22,.54,eye));
                    rgb = lerp(rgb,half3(1,1,.77),1-smoothstep(.02,.16,eye));
                    alpha *= (1-smoothstep(.79,1,band))*(1-.86*cut)*saturate(arch*4);
                }
                else if (profile < 13.5) // A transparent globe; leave the unit inside legible.
                {
                    float r = sqrt(r2);
                    float rim = smoothstep(.68,.95,r);
                    float shine = saturate(1-abs(r-.78)*15)*smoothstep(.25,.89,p.y-p.x*.73);
                    float2 spot = (p-float2(-.32,.54))*float2(4.9,9.1);
                    shine += saturate(1-dot(spot,spot));
                    float caustic = saturate(1-abs(r-.9)*12)*saturate(-p.y*1.3);
                    rgb = lerp(rgb*(.65+.32*r),half3(1,1,.89),saturate(shine+caustic));
                    alpha *= saturate(.11+.68*rim+shine+caustic)*(1-smoothstep(.925,1,r));
                    coverage = .85h;
                }
                else if (profile < 14.5) // Turbulent ribbon of coloured fire, white at the throat.
                {
                    float y = uv.y;
                    half2 n = flow(float2(uv.x*4.7,y*5.3),t);
                    float x = abs(p.x+n.x*(.24+.64*y));
                    float heat = saturate(1.15-x*1.2-y*.58+n.y*.56);
                    float edge = .62+.41*y-y*y*.82-x+n.y*(.42+.93*y);
                    half3 shade = rgb*rgb*.59;
                    rgb = lerp(shade,rgb,smoothstep(.018,.36,heat));
                    rgb = lerp(rgb,half3(1,.998,.83),smoothstep(.50,.94,heat));
                    alpha *= smoothstep(-.13,.085,edge)*saturate(uv.y*14)
                           * saturate((1-y)*9)*saturate((1-abs(p.x))*7);
                    coverage = .96h;
                }
                else // Facets of an amethyst spire, with a lit edge and dark foot.
                {
                    float y = uv.y;
                    float x = p.x+.12*y;
                    float side = min(.64+.51*y,(1-y)*2.88)-abs(x);
                    float split = x-.24+.43*y;
                    float face = y-.64+.24*abs(split);
                    half3 stone = rgb*(split<0 ? .56 : .96)*(.55+.55*y);
                    stone = lerp(stone,rgb*1.18,smoothstep(-.01,.01,face));
                    float bevel = min(abs(face),min(abs(split),abs(side)));
                    float light = .71*saturate(1-bevel*16)+smoothstep(.73,1,y);
                    rgb = lerp(stone,half3(.94,.95,1),saturate(light));
                    alpha *= smoothstep(-.06,.04,side)*saturate(y*10);
                }
                return half4(rgb*alpha, alpha*coverage);
            }
            ENDCG
        }
    }
}
