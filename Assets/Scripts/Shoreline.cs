using UnityEngine;
namespace Evergrove {
 public class Shoreline {
  public static readonly string[] IDs={"vale","pinhal","pomar","brejo"};
  public static readonly string[] Names={"Vale das Flores","Rio dos Pinheiros","Lago do Pomar","Margens de Junco"};
  public static readonly int[] Seeds={731,419,853,263};
  public static readonly string[] Grass={"#9fbc70","#789c69","#abc578","#8eaf83"};
  static readonly Vector3[,] Coves={{new Vector3(-39,-11,8),new Vector3(24,31,7)},{new Vector3(31,-25,12),new Vector3(-39,9,6)},{new Vector3(-28,30,11),new Vector3(36,8,8)},{new Vector3(-36,18,12),new Vector3(22,-30,10)}};
  public readonly int Variant; readonly float phase,side; public readonly Vector2 Lake; readonly Vector2 radii;
  public Shoreline(int layout,int seed){Variant=Mathf.Clamp(layout,0,3);phase=Mathf.Repeat(seed*.173f,Mathf.PI*2);side=Variant%2==0?1:-1;Lake=new Vector2(side*(18+Variant),-10+Variant*3);radii=new Vector2(5+Variant,7-Variant);}
  static float Smooth(float a,float b,float x){var t=Mathf.Clamp01((x-a)/(b-a));return t*t*(3-2*t);}
  static float Union(float a,float b,float k){float h=Mathf.Max(k-Mathf.Abs(a-b),0)/k;return Mathf.Min(a,b)-h*h*k*.25f;}
  public float Coast(Vector2 p){float a=Mathf.Atan2(p.y/31.5f,p.x/38.5f);float norm=Mathf.Pow(Mathf.Pow(Mathf.Abs(p.x/38.5f),4)+Mathf.Pow(Mathf.Abs(p.y/31.5f),4),.25f);float d=(1-norm)*34+1.35f*Mathf.Sin(3*a+phase)+.85f*Mathf.Sin(5*a-phase)+.45f*Mathf.Cos(8*a+phase)+1.15f*Mathf.Sin(2*a+Variant)*Mathf.Cos(3*a-phase);for(int i=0;i<2;i++){var c=Coves[Variant,i];d=Union(d,Vector2.Distance(p,new Vector2(c.x,c.y))-c.z,3.5f);}return d;}
  public float RiverCenter(float z){float bend=side*(21+4*Mathf.Sin(z*.14f+Variant)+2*Mathf.Cos(z*.23f));return Mathf.Lerp(bend,Lake.x,1-Smooth(2,9,Mathf.Abs(z-Lake.y)));}
  public float RiverEnd=>9.5f-Variant*.7f;
  public float Inland(Vector2 p){Vector2 q=Vector2.Scale(p-Lake,new Vector2(1/radii.x,1/radii.y));float a=Mathf.Atan2(q.y,q.x);float edge=.84f+.055f*Mathf.Cos(3*a+phase)+.045f*Mathf.Sin(2*a-phase);float pond=(q.magnitude-edge)*Mathf.Min(radii.x,radii.y);float z=Mathf.Min(p.y,RiverEnd);float w=(1.28f+.20f*Variant+.23f*Mathf.Sin(z*.26f+phase))*Mathf.Lerp(1,.73f,Smooth(RiverEnd-4,RiverEnd,z));float river=new Vector2(p.x-RiverCenter(z),Mathf.Max(0,p.y-RiverEnd)).magnitude-w;return Union(pond,river,1.1f);}
  public float Distance(Vector2 p)=>Mathf.Min(Coast(p),Inland(p));
  public float BeachWidth(Vector2 p){float a=Mathf.Atan2(p.y/31.5f,p.x/38.5f);return 3.05f+.85f*Mathf.Sin(2*a+phase)+.55f*Mathf.Cos(3*a-Variant);}
  public string Terrain(Vector2 p){float sea=Coast(p),fresh=Inland(p);if(sea<0)return "ocean";if(fresh<0)return "freshwater";if(sea<.85f||fresh<.35f)return "wet_bank";if(sea<BeachWidth(p)||fresh<.75f)return "sand";return "grass";}
 }
}
