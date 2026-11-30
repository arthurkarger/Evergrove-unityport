using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
#if EVERGROVE_WEB_DEMO
  const bool WebDemo=true;
#else
  const bool WebDemo=false;
#endif
  const int WebDemoMap=3;
  const int WebDemoSlotCount=1;
  const int WebDemoDays=7;
  const string WebDemoCompletedKey="evergrove.webdemo.completed.v1";
  const string WebDemoFallbackUrl="https://github.com/arthurkarger/Evergrove-unityport/actions/workflows/build.yml";
  bool demoFinished;
  string demoDownloadUrl;
  void InitWebDemoLimit(){
   if(!WebDemo)return;
   var link=Resources.Load<TextAsset>("WebDemoFullGameUrl");
   string url=link==null?"":link.text.Trim();
   demoDownloadUrl=System.Uri.TryCreate(url,System.UriKind.Absolute,out var uri)&&uri.Scheme=="https"?url:WebDemoFallbackUrl;
   var save=ReadAlphaSave(0);
   demoFinished=PlayerPrefs.GetInt(WebDemoCompletedKey,0)==1||(save!=null&&save.day>WebDemoDays);
   if(demoFinished){PlayerPrefs.SetInt(WebDemoCompletedKey,1);PlayerPrefs.Save();}
  }
  void FinishWebDemo(){
   if(!WebDemo||demoFinished)return;
   day=WebDemoDays+1;dayClock=0;
   demoFinished=true;
   stick=Vector2.zero;running=false;actionQueued=false;moveFinger=runFinger=-1;
   CancelBagDrag();
   PlayerPrefs.SetInt(WebDemoCompletedKey,1);
   SaveRoots();PlayerPrefs.Save();
  }
  Rect DemoEndPanel()=>PausePanel(610,370);
  Rect DemoDownloadButton(Rect p)=>new Rect(p.x+24,p.yMax-85,p.width-48,56);
  void UpdateDemoEnd(){
   Rect button=DemoDownloadButton(DemoEndPanel());
   if(Input.touchCount>0){
    for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began&&button.Contains(GatherGuiPoint(t.position))){Application.OpenURL(demoDownloadUrl);return;}}
   }else if(Input.GetMouseButtonDown(0)&&button.Contains(GatherGuiPoint(Input.mousePosition)))Application.OpenURL(demoDownloadUrl);
   else if(Input.GetKeyDown(KeyCode.Return))Application.OpenURL(demoDownloadUrl);
  }
  void DrawDemoEnd(){
   InitTitleStyles();UiScrim();var p=DemoEndPanel();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+22,p.width-40,30),"EVERGROVE • WEB DEMO",uiSmall);
   UiLabel(new Rect(p.x+20,p.y+61,p.width-40,55),"Sua primeira semana terminou!",new UiTextStyle(uiHeading){alignment=TextAnchor.MiddleCenter});
   UiBox(new Rect(p.x+48,p.y+129,p.width-96,9),UiTileColor,5);
   UiBox(new Rect(p.x+48,p.y+129,p.width-96,9),UiAccentColor,5);
   UiLabel(new Rect(p.x+20,p.y+146,p.width-40,28),"7 de 7 dias",uiSmall);
   UiLabel(new Rect(p.x+20,p.y+186,p.width-40,30),"Obrigado por experimentar Evergrove.",uiSmall);
   UiLabel(new Rect(p.x+20,p.y+220,p.width-40,30),"Baixe a versão completa para seguir sua aventura.",uiSmall);
   TitleBtn(DemoDownloadButton(p),"Baixar versão completa",true);
  }
  int AvailableWorldSlots=>WebDemo?WebDemoSlotCount:3;
  bool DemoRecipe(int r){
   if(!WebDemo)return true;
   // Keep the first three crops, the fishing rod, construction essentials and replacement tools.
   switch(r){
    case 0:case 1:case 2:case 3:case 4:case 5:case 6:case 8:case 10:case 11:case 12:case 13:case 14:case 15:case 16:case 17:case 18:case 35:return true;
    default:return false;
   }
  }
 }
}
