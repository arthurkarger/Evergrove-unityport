using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Figma: Evergrove | Enciclopédia • mobile landscape (8:13).
  // All hit targets and text use the same fitted 920x500 coordinate space.
  const int EncyclopediaPageSize=12;
  int encyclopediaSelected=-1;
  bool encyclopediaDiscoveredOnly;
  Rect EncyclopediaPanel(){
   Rect safe=Screen.safeArea;float k=UiScale;
   float scale=Mathf.Min(1f,Mathf.Min((safe.width/k-28)/920f,(safe.height/k-30)/500f));
   scale=Mathf.Max(.1f,scale);
   float w=920*scale,h=500*scale;
   return new Rect(safe.center.x/k-w*.5f,(Screen.height-safe.center.y)/k-h*.5f,w,h);
  }
  Rect EncyclopediaRect(Rect p,float x,float y,float w,float h){
   float s=p.width/920f;return new Rect(p.x+x*s,p.y+y*s,w*s,h*s);
  }
  void EncyclopediaBox(Rect p,float x,float y,float w,float h,Color color,float radius=10){
   UiBox(EncyclopediaRect(p,x,y,w,h),color,radius*p.width/920f);
  }
  void EncyclopediaText(Rect p,float x,float y,float w,float h,string value,int size=14,Color? tint=null,bool bold=false,bool center=false,bool translate=true){
   var style=new UiTextStyle(uiSecondary){fontSize=Mathf.Max(10,Mathf.RoundToInt(size*p.width/920f)),fontStyle=bold?FontStyle.Bold:FontStyle.Normal,color=tint??C("f5eddb"),alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft};
   UiLabel(EncyclopediaRect(p,x,y,w,h),value,style,translate);
  }
  int EncyclopediaCount(int kind)=>journalBugs?discoveries[6+kind]:FishCaughtCount(kind);
  string EncyclopediaName(int kind)=>journalBugs?itemNames[18+kind]:FishName(kind);
  string EncyclopediaIcon(int kind)=>journalBugs?itemIcons[18+kind]:FishIcon(kind);
  string EncyclopediaRarity(int kind)=>journalBugs?rarity[6+kind]:FishRarity(kind);
  int EncyclopediaFound(bool bugs){
   int found=0;
   for(int i=0;i<(bugs?6:FishSpeciesCount);i++)if((bugs?discoveries[6+i]:FishCaughtCount(i))>0)found++;
   return found;
  }
  // The small collection stays allocation-free when drawing each frame.
  readonly int[] encyclopediaVisible=new int[FishSpeciesCount];
  int EncyclopediaVisibleCount(){
   int n=0;
   for(int i=0;i<(journalBugs?6:FishSpeciesCount);i++)if(!encyclopediaDiscoveredOnly||EncyclopediaCount(i)>0)encyclopediaVisible[n++]=i;
   return n;
  }
  void ResetEncyclopediaSelection(){fishJournalPage=0;encyclopediaSelected=-1;}
  void NormalizeEncyclopedia(int count){
   int pages=Mathf.Max(1,(count+EncyclopediaPageSize-1)/EncyclopediaPageSize);
   fishJournalPage=Mathf.Clamp(fishJournalPage,0,pages-1);
   int first=fishJournalPage*EncyclopediaPageSize,last=Mathf.Min(count,first+EncyclopediaPageSize);
   bool selected=false;
   for(int i=first;i<last;i++)if(encyclopediaVisible[i]==encyclopediaSelected)selected=true;
   if(!selected)encyclopediaSelected=first<last?encyclopediaVisible[first]:-1;
  }
  Rect EncyclopediaCell(Rect p,int i)=>EncyclopediaRect(p,24+(i%4)*122,128+(i/4)*102,112,92);
  bool EncyclopediaPointer(Vector2 point){
   var p=EncyclopediaPanel();
   if(!p.Contains(point)||EncyclopediaRect(p,862,10,44,44).Contains(point)){journalOpen=false;return true;}
   if(EncyclopediaRect(p,24,74,158,37).Contains(point)){journalBugs=false;ResetEncyclopediaSelection();return true;}
   if(EncyclopediaRect(p,190,74,158,37).Contains(point)){journalBugs=true;ResetEncyclopediaSelection();return true;}
   if(EncyclopediaRect(p,366,99,158,25).Contains(point)){encyclopediaDiscoveredOnly=!encyclopediaDiscoveredOnly;ResetEncyclopediaSelection();return true;}
   int count=EncyclopediaVisibleCount();NormalizeEncyclopedia(count);
   int pages=Mathf.Max(1,(count+EncyclopediaPageSize-1)/EncyclopediaPageSize);
   if(EncyclopediaRect(p,24,438,94,38).Contains(point)){fishJournalPage=Mathf.Max(0,fishJournalPage-1);NormalizeEncyclopedia(count);return true;}
   if(EncyclopediaRect(p,406,438,94,38).Contains(point)){fishJournalPage=Mathf.Min(pages-1,fishJournalPage+1);NormalizeEncyclopedia(count);return true;}
   for(int i=0;i<EncyclopediaPageSize&&fishJournalPage*EncyclopediaPageSize+i<count;i++)
    if(EncyclopediaCell(p,i).Contains(point)){encyclopediaSelected=encyclopediaVisible[fishJournalPage*EncyclopediaPageSize+i];return true;}
   return true;
  }
  string EncyclopediaHabitat(int kind){
   if(journalBugs)return kind==2||kind==5?"Margens e regiões úmidas":kind==3?"Solo e vegetação":"Vegetação e flores";
   return kind==4||kind==5||kind==11?"Mar":kind==8||kind==12?"Pântano":"Água doce";
  }
  string EncyclopediaAvailability(int kind){
   if(journalBugs)return "Ao longo do ano";
   return kind==10?"Outono":kind==12?"À noite":"Ao longo do ano";
  }
  Color EncyclopediaRarityColor(int kind){
   string r=EncyclopediaRarity(kind);
   return C(r=="Lendário"?"d9b9ec":r=="Muito raro"?"f1dfae":r=="Raro"?"94c9de":r=="Incomum"?"a5cd8b":"b7c8af");
  }
  void EncyclopediaField(Rect p,int i,string field,string value){
   float y=252+i*32;
   EncyclopediaText(p,550,y,178,27,field,13,UiMutedColor);
   EncyclopediaText(p,732,y,145,27,value,14,null,true, false,false);
  }
  void DrawEncyclopedia(){
   if(!journalOpen)return;
   var p=EncyclopediaPanel();float scale=p.width/920f;
   UiScrim();UiPanel(p);
   EncyclopediaText(p,24,10,420,38,"Enciclopédia",26,null,true);
   EncyclopediaText(p,24,44,300,21,"GUIA DA NATUREZA",11,UiMutedColor,true);
   int fish=EncyclopediaFound(false),bugs=EncyclopediaFound(true),found=fish+bugs;
   EncyclopediaText(p,650,12,208,36,found+" / "+(FishSpeciesCount+6)+" "+Localize("espécies"),16,null,true,true,false);
   EncyclopediaBox(p,866,14,36,36,UiTileColor,18);
   GatherIcon("close",EncyclopediaRect(p,866,14,36,36).center,24*scale);
   for(int i=0;i<2;i++){
    bool active=journalBugs==(i==1);float x=i==0?24:190;
    EncyclopediaBox(p,x,74,158,37,active?UiAccentColor:UiTileColor,9);
    string label=Localize(i==0?"Peixes":"Insetos")+" · "+(i==0?fish+"/"+FishSpeciesCount:bugs+"/6");
    EncyclopediaText(p,x+6,74,146,37,label,14,active?UiPanelColor:C("f5eddb"),active,true,false);
   }
   EncyclopediaBox(p,366,87,530,10,C("182e27"),5);
   if(found>0)EncyclopediaBox(p,366,87,530f*found/(FishSpeciesCount+6),10,C("a5cd8b"),5);
   EncyclopediaText(p,366,99,158,25,encyclopediaDiscoveredOnly?"Só descobertos":"Todas as espécies",12,UiMutedColor,true,false);
   int count=EncyclopediaVisibleCount();NormalizeEncyclopedia(count);
   int pages=Mathf.Max(1,(count+EncyclopediaPageSize-1)/EncyclopediaPageSize);
   for(int i=0;i<EncyclopediaPageSize&&fishJournalPage*EncyclopediaPageSize+i<count;i++){
    int kind=encyclopediaVisible[fishJournalPage*EncyclopediaPageSize+i];int caught=EncyclopediaCount(kind);
    float x=24+(i%4)*122,y=128+(i/4)*102;
    bool selected=kind==encyclopediaSelected;
    if(selected)EncyclopediaBox(p,x,y,112,92,UiAccentColor,10);
    EncyclopediaBox(p,x+(selected?2:0),y+(selected?2:0),112-(selected?4:0),92-(selected?4:0),selected?C("587963"):UiTileColor,9);
    EncyclopediaText(p,x+9,y+4,42,19,(kind+1).ToString("00"),11,UiMutedColor,false,false,false);
    if(caught>0){
     GatherIcon(EncyclopediaIcon(kind),EncyclopediaRect(p,x+29,y+20,54,45).center,44*scale);
     EncyclopediaBox(p,x+96,y+9,6,6,EncyclopediaRarityColor(kind),3);
    }else EncyclopediaText(p,x+26,y+19,60,43,"?",28,UiMutedColor,true,true,false);
    EncyclopediaText(p,x+5,y+66,102,23,caught>0?EncyclopediaName(kind):"???",12,caught>0?C("f5eddb"):UiMutedColor,true,true);
   }
   if(count==0)EncyclopediaText(p,24,230,476,40,"Nenhuma espécie descoberta.",15,UiMutedColor,false,true);
   EncyclopediaBox(p,24,438,94,38,fishJournalPage>0?UiTileColor:C("182e27"),9);
   EncyclopediaBox(p,406,438,94,38,fishJournalPage+1<pages?UiTileColor:C("182e27"),9);
   EncyclopediaText(p,24,438,94,38,"‹",24,null,true,true,false);
   EncyclopediaText(p,406,438,94,38,"›",24,null,true,true,false);
   EncyclopediaText(p,126,438,272,38,(fishJournalPage+1)+" / "+pages,15,null,true,true,false);
   EncyclopediaBox(p,530,128,366,348,C("182e27"),14);
   int selectedKind=encyclopediaSelected;
   if(selectedKind<0||EncyclopediaCount(selectedKind)==0){
    EncyclopediaText(p,550,155,326,28,"ESPÉCIE NÃO DESCOBERTA",13,UiMutedColor,true,true);
    EncyclopediaText(p,550,196,326,106,"?",64,UiMutedColor,true,true,false);
    EncyclopediaText(p,550,310,326,32,"Capture para revelar a ficha.",15,null,false,true);
    return;
   }
   EncyclopediaText(p,550,141,210,23,Localize(journalBugs?"INSETO":"PEIXE")+"  •  "+(selectedKind+1).ToString("00"),12,UiMutedColor,true,false,false);
   EncyclopediaText(p,550,163,220,38,EncyclopediaName(selectedKind),23,null,true);
   EncyclopediaBox(p,550,205,148,26,UiTileColor,8);
   EncyclopediaText(p,557,205,134,26,EncyclopediaRarity(selectedKind),13,EncyclopediaRarityColor(selectedKind),true,true);
   EncyclopediaBox(p,777,148,100,92,UiTileColor,12);
   GatherIcon(EncyclopediaIcon(selectedKind),EncyclopediaRect(p,777,148,100,92).center,76*scale);
   EncyclopediaField(p,0,"Habitat",Localize(EncyclopediaHabitat(selectedKind)));
   EncyclopediaField(p,1,"Disponibilidade",Localize(EncyclopediaAvailability(selectedKind)));
   EncyclopediaField(p,2,"Capturas",EncyclopediaCount(selectedKind).ToString());
   if(journalBugs){
    EncyclopediaField(p,3,"Na mochila",ItemCount(18+selectedKind).ToString());
    EncyclopediaText(p,550,395,327,50,"Observe a vegetação da ilha.",14,UiMutedColor,false,true);
   }else{
    EncyclopediaField(p,3,"Maior comprimento",fishRecordLength[selectedKind]>0?fishRecordLength[selectedKind].ToString("0.0")+" cm":"—");
    EncyclopediaField(p,4,"Maior peso",fishRecordWeight[selectedKind]>0?fishRecordWeight[selectedKind].ToString("0.00")+" kg":"—");
    EncyclopediaField(p,5,"Valor de venda",FishSellPrice(selectedKind)+" "+Localize("folhas"));
   }
  }
 }
}
