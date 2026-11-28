using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public class WorldGrid {
  public RectInt Bounds=new RectInt(-44,-36,89,73);
  public readonly HashSet<Vector2Int> Cultivated=new HashSet<Vector2Int>();
  public readonly Dictionary<Vector2Int,string> Reserved=new Dictionary<Vector2Int,string>();
  static readonly Dictionary<string,Vector2Int> Footprints=new Dictionary<string,Vector2Int>{{"workbench",Vector2Int.one},{"path",Vector2Int.one},{"fence",new Vector2Int(2,1)},{"bench",new Vector2Int(2,1)},{"table",Vector2Int.one},{"chest",Vector2Int.one},{"arch",new Vector2Int(2,2)},{"flower",Vector2Int.one},{"shrub",Vector2Int.one},{"lamp",Vector2Int.one},{"tree",new Vector2Int(2,2)},{"fountain",new Vector2Int(3,3)},{"house",new Vector2Int(5,4)},{"shop",new Vector2Int(6,5)}};
  public static Vector2Int Cell(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x+.5f),Mathf.FloorToInt(p.y+.5f));
  public static Vector2Int Footprint(string id,int rotation){if(!Footprints.TryGetValue(id,out var s))s=Vector2Int.one;return (rotation&1)==1?new Vector2Int(s.y,s.x):s;}
  public string Reason(RectInt box){if(box.xMin<Bounds.xMin||box.xMax>Bounds.xMax||box.yMin<Bounds.yMin||box.yMax>Bounds.yMax)return "Fora do mapa";foreach(var p in box.allPositionsWithin){if(Cultivated.Contains(p))return "Solo cultivado";if(Reserved.TryGetValue(p,out var why))return why;}return "";}
  public void Reserve(RectInt box,string reason){foreach(var p in box.allPositionsWithin)if(Bounds.Contains(p)&&!Reserved.ContainsKey(p))Reserved[p]=reason;}
 }
}
