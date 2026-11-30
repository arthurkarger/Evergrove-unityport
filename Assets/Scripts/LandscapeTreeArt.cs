using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  Texture2D leafSurface;
  Texture2D TreeLeafSurface(){
   if(leafSurface!=null)return leafSurface;
   const int n=128;
   leafSurface=new Texture2D(n,n,TextureFormat.RGBA32,true,false);
   leafSurface.name="Painted leaf veins";leafSurface.wrapMode=TextureWrapMode.Clamp;leafSurface.filterMode=FilterMode.Trilinear;
   var px=new Color32[n*n];
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    float u=x/(float)(n-1),v=y/(float)(n-1),mid=Mathf.Abs(u-.5f);
    float noise=Mathf.PerlinNoise(u*12+5,v*17+9)*.09f+Mathf.PerlinNoise(u*49,v*35)*.055f;
    float vein=Mathf.Exp(-mid*mid*1900)*.13f;
    float branches=Mathf.Exp(-Mathf.Pow(Mathf.Sin((v-mid*.78f)*Mathf.PI*7)*6,2))*.055f*Smooth(.03f,.13f,mid)*(1-Smooth(.38f,.5f,mid));
    float shade=.75f+.10f*v+noise+vein+branches;
    byte c=(byte)Mathf.RoundToInt(Mathf.Clamp01(shade)*255);px[y*n+x]=new Color32(c,c,c,255);
   }
   leafSurface.SetPixels32(px);leafSurface.Apply(true,true);owned.Add(leafSurface);return leafSurface;
  }
  Material TreeSurfaceMaterial(string raw){
   string cache="TreeArt/"+raw;
   if(materials.TryGetValue(cache,out var existing))return existing;
   bool leaf=raw.StartsWith("FLeaf_"),wood=raw.StartsWith("FWood_");
   int offset=raw.IndexOf('_')+1;
   string hex=raw.Length>=offset+6?raw.Substring(offset,6):"719650";
   var m=Copy(leaf?"LandscapeFoliage":"LandscapeLit");
   m.SetColor("_BaseColor",C(hex));
   if(leaf){m.SetTexture("_BaseMap",TreeLeafSurface());m.SetFloat("_Wind",.045f);m.SetFloat("_GrassMode",0);}
   else{if(wood)m.SetTexture("_BaseMap",SurfaceTexture("Wood"));m.SetFloat("_Smoothness",wood?.20f:.36f);m.SetFloat("_Metallic",0);}
   m.enableInstancing=true;materials[cache]=m;return m;
  }
 }
}
