using System;
using System.Collections.Generic;
namespace Evergrove {
 [Serializable] public class Item { public string id; public int n, hp; public Item(string id,int n){this.id=id;this.n=n;hp=id.StartsWith("iron_")?90:30;} }
 [Serializable] public class Backpack {
  public const int Size=24, Quick=6, Stack=99;
  public Item[] slots=new Item[Size]; public int selected;
  static readonly HashSet<string> Tools=new HashSet<string>{"axe","pick","hoe","can","shovel","rod","iron_axe","iron_pick","iron_hoe","iron_can","iron_shovel","iron_rod"};
  public Backpack(){foreach(var id in new[]{"axe","pick","hoe","can"})Add(id,1);Add("seed",8);}
  public static bool IsTool(string id)=>Tools.Contains(id);
  public string Held=>slots[selected]?.id??"";
  public string Tool=>Held.StartsWith("iron_")?Held.Substring(5):Held;
  public int Quantity(string id){int n=0;foreach(var s in slots)if(s!=null&&s.id==id)n+=s.n;return n;}
  public bool Add(string id,int n){if(string.IsNullOrEmpty(id)||n<=0)return false;int cap=0,limit=IsTool(id)?1:Stack;foreach(var s in slots)cap+=s==null?limit:s.id==id?limit-s.n:0;if(n>cap)return false;for(int pass=0;pass<2;pass++)for(int i=0;i<Size&&n>0;i++){var s=slots[i];if(pass==0&&(s==null||s.id!=id))continue;if(pass==1&&s!=null)continue;if(s==null)slots[i]=s=new Item(id,0);int take=Math.Min(n,limit-s.n);s.n+=take;n-=take;}return n==0;}
  public bool Remove(string id,int n){if(n<=0||Quantity(id)<n)return false;for(int i=Size-1;i>=0&&n>0;i--){var s=slots[i];if(s==null||s.id!=id)continue;int take=Math.Min(n,s.n);s.n-=take;n-=take;if(s.n==0)slots[i]=null;}return true;}
  public void Wear(){var s=slots[selected];if(s!=null&&IsTool(s.id)&&--s.hp<=0)slots[selected]=null;}
  public bool UseOne(){var s=slots[selected];if(s==null)return false;if(--s.n==0)slots[selected]=null;return true;}
  public void Move(int a,int b){if(a<0||b<0||a>=Size||b>=Size||a==b||slots[a]==null)return;var x=slots[a];var y=slots[b];if(y!=null&&x.id==y.id&&!IsTool(x.id)){int n=Math.Min(x.n,Stack-y.n);y.n+=n;x.n-=n;if(x.n==0)slots[a]=null;}else{slots[a]=y;slots[b]=x;}}
 }
}
