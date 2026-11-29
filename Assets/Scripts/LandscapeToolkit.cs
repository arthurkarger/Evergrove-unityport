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
   visualCursor=0;DrawGameUI();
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
  void UiLabel(Rect r,string text,UiTextStyle look){
   var v=NextVisual<Label>();PositionVisual(v,r);
   if(v.text!=text)v.text=text;
   v.AddToClassList("eg-label");
   v.style.unityFont=look.font!=null?look.font:defaultUiFont;
   v.style.fontSize=look.fontSize;v.style.unityFontStyleAndWeight=look.fontStyle;
   v.style.unityTextAlign=look.alignment;v.style.color=look.color;
  }
  void DisposeToolkit(){
   if(gameDocument!=null)Destroy(gameDocument.gameObject);
   if(gamePanel!=null)Destroy(gamePanel);
   visualPool.Clear();
  }
 }
}
