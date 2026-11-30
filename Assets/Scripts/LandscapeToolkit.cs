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
   if(visualCursor>=visualPool.Count){
    v=new T();visualPool.Add(v);gameSurface.Add(v);
   }else if(visualPool[visualCursor].GetType()==typeof(T)){v=(T)visualPool[visualCursor];}
   else{
    visualPool[visualCursor].RemoveFromHierarchy();
    v=new T();visualPool[visualCursor]=v;gameSurface.Insert(visualCursor,v);
   }
   visualCursor++;
   v.pickingMode=PickingMode.Ignore;v.style.position=Position.Absolute;v.style.display=DisplayStyle.Flex;
   return v;
  }
  void PositionVisual(VisualElement v,Rect r){
   v.style.left=r.x;v.style.top=r.y;v.style.width=Mathf.Max(0,r.width);v.style.height=Mathf.Max(0,r.height);
  }
  void RenderToolkit(){
   InitToolkit();if(gameSurface==null)return;
   if(!Mathf.Approximately(lastUiScale,UiScale)){lastUiScale=UiScale;gamePanel.scale=lastUiScale;}
   visualCursor=0;DrawGameUI();DrawDevPerformance();DrawHomeFade();
   for(int i=visualCursor;i<visualPool.Count;i++)visualPool[i].style.display=DisplayStyle.None;
  }
  void UiBox(Rect r,Color color,float radius){
   var v=NextVisual<VisualElement>();
   PositionVisual(v,r);v.style.backgroundColor=color;
   v.style.borderTopLeftRadius=radius;v.style.borderTopRightRadius=radius;v.style.borderBottomLeftRadius=radius;v.style.borderBottomRightRadius=radius;
  }
  void Circle(Vector2 c,float r,Color color){UiBox(new Rect(c.x-r,c.y-r,r*2,r*2),color,r);}
  void UiImage(Rect r,Texture2D texture,Rect uv){
   var image=NextVisual<Image>();PositionVisual(image,r);
   if(image.image!=texture)image.image=texture;
   image.uv=uv;image.scaleMode=ScaleMode.StretchToFill;image.tintColor=Color.white;
  }
  void UiLabel(Rect r,string text,UiTextStyle look,bool translate=true){
   if(translate)text=Localize(text);
   var v=NextVisual<Label>();PositionVisual(v,r);
   if(v.text!=text)v.text=text;
   v.AddToClassList("eg-label");
   v.style.unityFont=LocaleFont(text,look.font!=null?look.font:defaultUiFont);
   v.style.fontSize=LocalizedLabelSize(text,look.fontSize,r);v.style.unityFontStyleAndWeight=look.fontStyle;
   v.style.unityTextAlign=look.alignment;v.style.color=look.color;v.style.overflow=Overflow.Hidden;v.style.textOverflow=TextOverflow.Ellipsis;
  }
  void DisposeToolkit(){
   if(gameDocument!=null)Destroy(gameDocument.gameObject);
   if(gamePanel!=null)Destroy(gamePanel);
   visualPool.Clear();
  }
 }
}
