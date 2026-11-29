#ifndef CITYFORGE_WEATHERING_PAVING
#define CITYFORGE_WEATHERING_PAVING
// Analytic, metre-scaled stamps. No texture atlas, mesh objects or extra render pass.
float PavingLine(float2 p,float2 a,float2 b,float width,float aa)
{
    float2 ab=b-a;
    float d=length(p-a-ab*saturate(dot(p-a,ab)/max(dot(ab,ab),.00001)));
    return 1-smoothstep(width,width+aa,d);
}
float PavingBox(float2 p,float2 halfSize,float aa)
{
    float2 q=abs(p)-halfSize;
    return 1-smoothstep(0,aa,length(max(q,0))+min(max(q.x,q.y),0));
}
void WeatherApplyPaving(float2 world,float boundaryDistance,inout SurfaceData surface,float kind,float detailCoverage,float4 ribbon)
{
    UNITY_BRANCH if(_WeatherPaving.x<.5 || kind<.5 || _WeatherGrime.w>.5)return;
    float master=_WeatherIntensity;
    float footprint=max(length(ddx(world)),length(ddy(world)));
    float aa=max(.002,footprint*.65);
    float seed=_WeatherVariation.z;
    // Broad irregular gray patches remain legible after fine detail fades.
    float n=lerp(.5,WeatherNoise(world*.29+seed*.173),WeatherFeatureFade(footprint,.29));
    float small=lerp(.5,WeatherNoise(world*.91+float2(13.7,seed*.217)),WeatherFeatureFade(footprint,.91));
    float wear=smoothstep(.32,.72,n*.75+small*.25)*_WeatherPaving.y*master;
    surface.albedo*=1-wear*(kind<1.5?.38:.28);
    surface.smoothness=saturate(surface.smoothness-wear*.08);
    // Once even the largest repair is subpixel, avoid hashes and boundary samples.
    UNITY_BRANCH if(footprint>=1.3)return;
    // Independent sparse stamp families, each confined to its own cell interior.
    float2 cell=floor(world/12), key=cell+float2(seed*.137,seed*.319);
    float2 center=(cell+.25+.5*float2(WeatherHash(key+3),WeatherHash(key+7)))*12;
    float2 p=WeatherLayerRotate(world-center,float2(.6,.8));
    float roadClearance=boundaryDistance;
    // The actual footprint rejects entire stamps near a curb, including at curves/junctions.
    UNITY_BRANCH if(_RecessUseFootprint>.5)roadClearance=RoadRecessDistance(center);
    else
    {
        // Ribbon-distance derivatives estimate clearance at the stamp center on standalone paths.
        float2 dx=ddx(world),dy=ddy(world);float det=dx.x*dy.y-dx.y*dy.x;
        if(abs(det)>1e-10)
        {
            float2 g=float2(ddx(boundaryDistance)*dy.y-ddy(boundaryDistance)*dx.y,
                dx.x*ddy(boundaryDistance)-dy.x*ddx(boundaryDistance))/det;
            roadClearance-=dot(world-center,g);
        }
    }
    float fineFade=1-smoothstep(.035,.20,footprint);
    float patchFade=1-smoothstep(.3,1.3,footprint);
    float coverFade=1-smoothstep(.12,.5,footprint);
    UNITY_BRANCH if(_WeatherStreetDetails.x>0 && coverFade>0 && roadClearance>.65 && detailCoverage>.995
        && WeatherHash(key+19)<_WeatherStreetDetails.y)
    {
        float r=length(p);
        float disc=1-smoothstep(.35,.35+aa,r);
        // A narrow cast rim and dark seating joint replace the broad bright outline.
        float rim=smoothstep(.324-aa,.324,r)*disc;
        float seat=1-smoothstep(.004,.004+aa,abs(r-.342));
        float2 hatch=abs(frac(p*26)-.5)/26;
        float grooves=1-smoothstep(.0015,.0015+aa,min(hatch.x,hatch.y));
        float liftingHoles=max(1-smoothstep(.014,.014+aa,length(p-float2(.245,0))),
                               1-smoothstep(.014,.014+aa,length(p+float2(.245,0))));
        float tarnish=lerp(.5,WeatherNoise(p*7+key*.31),WeatherFeatureFade(footprint,7));
        float pits=lerp(.5,WeatherNoise(p*61+key*.73),WeatherFeatureFade(footprint,61));
        float stains=lerp(.5,WeatherNoise(p*19+key*.17),WeatherFeatureFade(footprint,19));
        // Desaturated aged copper, with uneven oxidation and fine cast-metal texture.
        half3 copper=lerp(half3(.20,.13,.085),half3(.255,.18,.12),rim);
        copper*=lerp(.62,1.08,tarnish)*lerp(.78,1.12,pits);
        copper=lerp(copper,half3(.065,.078,.073),smoothstep(.62,.86,stains)*.30);
        copper*=1-grooves*.20*fineFade*(1-rim);
        copper=lerp(copper,half3(.025,.027,.026),saturate(seat*.8+liftingHoles*.85));
        float amount=disc*master*_WeatherStreetDetails.x*coverFade;
        surface.albedo=lerp(surface.albedo,copper,amount);
        surface.metallic=lerp(surface.metallic,lerp(.30,.55,tarnish),amount);
        surface.smoothness=lerp(surface.smoothness,lerp(.09,.17,pits),amount);
    }
    // A second independently seeded cell field prevents repairs clustering around every cover.
    float2 repairCell=floor((world+float2(5.3,8.9))/9);
    float2 repairKey=repairCell+seed*.193;
    float2 repairCenter=(repairCell+.5)*9-float2(5.3,8.9);
    float angle=WeatherHash(repairKey+71)*6.2831853;
    float2 q=WeatherLayerRotate(world-repairCenter,float2(sin(angle),cos(angle)));
    float safe=smoothstep(.55,1.5,boundaryDistance)*detailCoverage;
    UNITY_BRANCH if(_WeatherPaving.w>0 && patchFade>0 && WeatherHash(repairKey+31)<.24)
    {
        float patch=PavingBox(q,float2(.5+WeatherHash(repairKey+83)*.35,.7+WeatherHash(repairKey+97)*.5),aa);
        float chipped=lerp(.5,WeatherNoise(world*13+17),WeatherFeatureFade(footprint,13));
        patch*=lerp(.85,1,chipped);
        surface.albedo*=1-patch*_WeatherPaving.w*master*safe*patchFade*(kind<1.5?.5:.3);
    }
    UNITY_BRANCH if(_WeatherPaving.z>0 && fineFade>0 && WeatherHash(repairKey+47)<.42)
    {
        float bend=(WeatherHash(repairKey+59)-.5)*.6;
        float crack=PavingLine(q,float2(-1.1,-.7),float2(-.3,bend),.008,aa);
        crack=max(crack,PavingLine(q,float2(-.3,bend),float2(.35,-.2),.009,aa));
        crack=max(crack,PavingLine(q,float2(.35,-.2),float2(.95,.75),.007,aa));
        crack=max(crack,PavingLine(q,float2(-.3,bend),float2(-.45,.65),.005,aa));
        surface.albedo*=1-crack*_WeatherPaving.z*master*fineFade*safe*.75;
    }
    // Sparse concrete construction joints. Asphalt retains irregular damage only.
    UNITY_BRANCH if(kind>1.5 && fineFade>0 && abs(ribbon.w)>.01 && ribbon.y<1000)
    {
        float2 slab=abs(frac(float2(ribbon.x,ribbon.z)/float2(4.3,5.7)+float2(.31,.17))-.5)*float2(4.3,5.7);
        float seam=1-smoothstep(.006,.006+aa,min(slab.x,slab.y));
        surface.albedo*=1-seam*.23*master*fineFade*detailCoverage;
    }
}
#endif
