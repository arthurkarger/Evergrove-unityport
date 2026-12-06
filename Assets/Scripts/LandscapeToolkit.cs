using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // The existing touch controller owns input (including multi-touch and drag/drop).
  // The retained visual tree owns presentation; it never intercepts gameplay input.
  sealed class UiTextStyle {
   public int fontSize=18;
   public FontStyle fontStyle=FontStyle.Normal;
   public TextAnchor alignment=TextAnchor.MiddleLeft;
   public Color color=Color.white;
   public Font font;
   public UiTextStyle(){}
   public UiTextStyle(UiTextStyle src){fontSize=src.fontSize;fontStyle=src.fontStyle;alignment=src.alignment;color=src.color;font=src.font;}
  }
  // Shared design primitives, derived from the existing Figma inventory palette.
  Color UiPanelColor=>C("203b30");
  Color UiTileColor=>C("395747");
  Color UiSelectedColor=>C("587963");
  Color UiAccentColor=>C("f1dfae");
  Color UiMutedColor=>C("b7c8af");
  UiTextStyle uiHeading,uiSecondary,uiSmall,uiDarkCenter;
  void UiPanel(Rect r){
   UiBox(new Rect(r.x,r.y+5,r.width,r.height),new Color(.03f,.08f,.05f,.35f),20);
   UiBox(r,UiPanelColor,18);
  }
  void UiScrim(){UiBox(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(.04f,.08f,.06f,.53f),0);}
  void UiTile(Rect r,bool selected=false){
   UiBox(r,selected?UiAccentColor:UiTileColor,9);
   if(selected)UiBox(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),UiSelectedColor,7);
  }
  void UiClose(Vector2 p){Circle(p,20,UiTileColor);GatherIcon("close",p,25);}
  void UiControl(Vector2 p,float radius,string icon,float iconSize,bool active=false){
   Circle(p,radius,active?UiAccentColor:new Color(.13f,.23f,.19f,.76f));
   Circle(p,radius-2,active?UiSelectedColor:new Color(.23f,.34f,.28f,.82f));
   GatherIcon(icon,p,iconSize);
  }
  UIDocument gameDocument;
  PanelSettings gamePanel;
  VisualElement gameSurface;
  Font defaultUiFont;
  int visualCursor;
  readonly List<VisualElement> visualPool=new List<VisualElement>();
  // The pooled UI is retained: never invalidate layout or text styles for unchanged controls.
  sealed class VisualCache {
   public bool positioned,boxReady,imageReady,labelReady,visible;
   public Rect rect,uv;
   public Color color;
   public float radius,labelWidth;
   public int language,fontSize;
   public Font font;
   public FontStyle fontStyle;
   public TextAnchor alignment;
   public string text;
  }
  readonly List<VisualCache> visualCache=new List<VisualCache>();
  VisualCache currentVisual;
  float lastUiScale=-1;
  void InitToolkit(){
   if(gameDocument!=null)return;
   var host=new GameObject("Evergrove UI Toolkit");host.SetActive(false);host.transform.SetParent(transform,false);
   gamePanel=ScriptableObject.CreateInstance<PanelSettings>();
   gamePanel.name="Evergrove runtime panel";
   gamePanel.scaleMode=PanelScaleMode.ConstantPixelSize;
   gamePanel.scale=UiScale;lastUiScale=UiScale;
   gamePanel.sortingOrder=100;
   gamePanel.clearColor=false;
   var theme=Resources.Load<ThemeStyleSheet>("UI/EvergroveTheme");if(theme!=null)gamePanel.themeStyleSheet=theme;
   gameDocument=host.AddComponent<UIDocument>();gameDocument.panelSettings=gamePanel;
   gameDocument.visualTreeAsset=Resources.Load<VisualTreeAsset>("UI/Evergrove");
   host.SetActive(true);
   var root=gameDocument.rootVisualElement;root.pickingMode=PickingMode.Ignore;
   root.style.flexGrow=1;
   gameSurface=root.Q<VisualElement>("surface");
   if(gameSurface==null){gameSurface=new VisualElement{name="surface"};root.Add(gameSurface);}
   gameSurface.pickingMode=PickingMode.Ignore;
   gameSurface.style.position=Position.Absolute;
   gameSurface.style.left=0;gameSurface.style.top=0;gameSurface.style.right=0;gameSurface.style.bottom=0;
   var sheet=Resources.Load<StyleSheet>("UI/EvergroveStyles");if(sheet!=null)root.styleSheets.Add(sheet);
   defaultUiFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   uiLabel=new UiTextStyle{fontSize=18,fontStyle=FontStyle.Bold,color=C("f5eddb"),font=defaultUiFont};
   uiRun=new UiTextStyle(uiLabel){alignment=TextAnchor.MiddleCenter};
   uiHeading=new UiTextStyle(uiLabel){fontSize=25};
   uiSecondary=new UiTextStyle(uiLabel){fontSize=15,fontStyle=FontStyle.Normal,color=UiMutedColor};
   uiSmall=new UiTextStyle(uiSecondary){fontSize=14,alignment=TextAnchor.MiddleCenter,color=C("f5eddb")};
   uiDarkCenter=new UiTextStyle(uiRun){color=UiPanelColor};
  }
  T NextVisual<T>() where T:VisualElement,new(){
   T v;
   bool created=false;
   if(visualCursor>=visualPool.Count){
    v=new T();visualPool.Add(v);visualCache.Add(new VisualCache());gameSurface.Add(v);created=true;
   }else if(visualPool[visualCursor].GetType()==typeof(T)){v=(T)visualPool[visualCursor];}
   else{
    visualPool[visualCursor].RemoveFromHierarchy();
    v=new T();visualPool[visualCursor]=v;visualCache[visualCursor]=new VisualCache();gameSurface.Insert(visualCursor,v);created=true;
   }
   currentVisual=visualCache[visualCursor++];
   if(created){v.pickingMode=PickingMode.Ignore;v.style.position=Position.Absolute;}
   if(!currentVisual.visible){v.style.display=DisplayStyle.Flex;currentVisual.visible=true;}
   return v;
  }
  void PositionVisual(VisualElement v,Rect r){
   if(currentVisual.positioned&&currentVisual.rect.Equals(r))return;
   var old=currentVisual.rect;bool first=!currentVisual.positioned;
   if(first||old.x!=r.x)v.style.left=r.x;
   if(first||old.y!=r.y)v.style.top=r.y;
   if(first||old.width!=r.width)v.style.width=Mathf.Max(0,r.width);
   if(first||old.height!=r.height)v.style.height=Mathf.Max(0,r.height);
   currentVisual.rect=r;currentVisual.positioned=true;
  }
  // Bounded number cache for the hot HUD and inventory; lazy allocation only
  // on first use of a value. Never truncate counts or modify localization.
  static readonly string[] uiNumbers=new string[1000],uiStackNumbers=new string[1000];
  static string UiNumber(int value){
   if(value<0||value>=uiNumbers.Length)return value.ToString();
   return uiNumbers[value]??(uiNumbers[value]=value.ToString());
  }
  static string UiStackNumber(int value){
   if(value<0||value>=uiStackNumbers.Length)return "×"+value;
   return uiStackNumbers[value]??(uiStackNumbers[value]="×"+UiNumber(value));
  }
  void RenderToolkit(){
   InitToolkit();if(gameSurface==null)return;
   if(!Mathf.Approximately(lastUiScale,UiScale)){lastUiScale=UiScale;gamePanel.scale=lastUiScale;}
   visualCursor=0;DrawGameUI();if(!demoFinished&&!cinematicActive){if(!gameHudHidden)DrawDevPerformance();DrawHomeFade();DrawCaveFade();}
   for(int i=visualCursor;i<visualPool.Count;i++)if(visualCache[i].visible){visualPool[i].style.display=DisplayStyle.None;visualCache[i].visible=false;}
  }
  void UiBox(Rect r,Color color,float radius){
   var v=NextVisual<VisualElement>();
   PositionVisual(v,r);var state=currentVisual;
   if(!state.boxReady||!state.color.Equals(color)){v.style.backgroundColor=color;state.color=color;}
   if(!state.boxReady||state.radius!=radius){v.style.borderTopLeftRadius=radius;v.style.borderTopRightRadius=radius;v.style.borderBottomLeftRadius=radius;v.style.borderBottomRightRadius=radius;state.radius=radius;}
   state.boxReady=true;
  }
  void Circle(Vector2 c,float r,Color color){UiBox(new Rect(c.x-r,c.y-r,r*2,r*2),color,r);}
  void UiImage(Rect r,Texture2D texture,Rect uv){
   var image=NextVisual<Image>();PositionVisual(image,r);
   if(image.image!=texture)image.image=texture;
   var state=currentVisual;
   if(!state.imageReady||!state.uv.Equals(uv)){image.uv=uv;state.uv=uv;}
   if(!state.imageReady){image.scaleMode=ScaleMode.StretchToFill;image.tintColor=Color.white;state.imageReady=true;}
  }
  void UiLabel(Rect r,string text,UiTextStyle look,bool translate=true){
   if(translate)text=Localize(text);
   var v=NextVisual<Label>();PositionVisual(v,r);
   var state=currentVisual;bool first=!state.labelReady;
   bool changed=first||state.text!=text||state.language!=Language;
   if(v.text!=text)v.text=text;
   if(first){v.AddToClassList("eg-label");v.style.overflow=Overflow.Hidden;v.style.textOverflow=TextOverflow.Ellipsis;}
   Font fallback=look.font!=null?look.font:defaultUiFont;
   if(changed||state.font!=fallback){v.style.unityFont=LocaleFont(text,fallback);state.font=fallback;}
   if(changed||state.fontSize!=look.fontSize||state.labelWidth!=r.width){v.style.fontSize=LocalizedLabelSize(text,look.fontSize,r);state.fontSize=look.fontSize;state.labelWidth=r.width;}
   if(first||state.fontStyle!=look.fontStyle){v.style.unityFontStyleAndWeight=look.fontStyle;state.fontStyle=look.fontStyle;}
   if(first||state.alignment!=look.alignment){v.style.unityTextAlign=look.alignment;state.alignment=look.alignment;}
   if(first||!state.color.Equals(look.color)){v.style.color=look.color;state.color=look.color;}
   state.text=text;state.language=Language;state.labelReady=true;
  }
  void DisposeToolkit(){
   if(gameDocument!=null)Destroy(gameDocument.gameObject);
   if(gamePanel!=null)Destroy(gamePanel);
   visualPool.Clear();visualCache.Clear();currentVisual=null;
  }
 }
}
