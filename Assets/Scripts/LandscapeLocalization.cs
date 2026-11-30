using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const string LanguageKey="evergrove.language";
  readonly string[] languageNames={"Português","English","Español","日本語","简体中文"};
  int language=-1;
  Dictionary<string,string[]> localeEntries;
  Regex localePattern;
  readonly Dictionary<string,string> localeCache=new Dictionary<string,string>(StringComparer.Ordinal);
  Font japaneseFont,chineseFont;
  bool localeFontsLoaded;
  int Language{get{if(language<0)language=Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey,0),0,4);return language;}}
  void SetLanguage(int value){language=Mathf.Clamp(value,0,4);PlayerPrefs.SetInt(LanguageKey,language);PlayerPrefs.Save();localeCache.Clear();}
  void InitLocale(){
   if(localeEntries!=null)return;
   localeEntries=new Dictionary<string,string[]>(StringComparer.Ordinal);
   foreach(var asset in Resources.LoadAll<TextAsset>("Localization")){
    foreach(var line in asset.text.Split('\n')){
     var parts=line.TrimEnd('\r').Split('|');if(parts.Length!=5||string.IsNullOrWhiteSpace(parts[0]))continue;
     localeEntries[parts[0]]=parts;
    }
   }
   var keys=new List<string>(localeEntries.Keys);
   keys.Sort((a,b)=>b.Length.CompareTo(a.Length));
   for(int i=0;i<keys.Count;i++)keys[i]=Regex.Escape(keys[i]);
   if(keys.Count>0)localePattern=new Regex(@"(?<![\p{L}\p{M}])(?:"+string.Join("|",keys)+@")(?![\p{L}\p{M}])",RegexOptions.CultureInvariant);
  }
  string Localize(string source){
   if(Language==0||string.IsNullOrEmpty(source))return source;
   InitLocale();
   if(localeEntries.TryGetValue(source,out var exact))return exact[Language];
   if(localeCache.TryGetValue(source,out var cached))return cached;
   // Translate composed labels once, without modifying saved names or IDs.
   string result=localePattern==null?source:localePattern.Replace(source,m=>localeEntries[m.Value][Language]);
   if(localeCache.Count>=2048)localeCache.Clear();
   localeCache[source]=result;return result;
  }
  void LoadLocaleFonts(){
   if(localeFontsLoaded)return;localeFontsLoaded=true;
   japaneseFont=Resources.Load<Font>("LocalizationFonts/NotoSansJP");
   chineseFont=Resources.Load<Font>("LocalizationFonts/NotoSansSC");
   if(japaneseFont==null)try{japaneseFont=Font.CreateDynamicFontFromOSFont(new[]{"Noto Sans CJK JP","Noto Sans JP","Yu Gothic","Meiryo","sans-serif"},18);if(japaneseFont!=null)owned.Add(japaneseFont);}catch{}
   if(chineseFont==null)try{chineseFont=Font.CreateDynamicFontFromOSFont(new[]{"Noto Sans CJK SC","Noto Sans SC","Microsoft YaHei","SimHei","sans-serif"},18);if(chineseFont!=null)owned.Add(chineseFont);}catch{}
  }
  Font LocaleFont(string displayed,Font fallback){
   // Native language names must render even when the selected language is Portuguese.
   if(Language!=3&&Language!=4&&displayed!="日本語"&&displayed!="简体中文")return fallback;
   if(displayed=="Evergrove")return fallback;
   LoadLocaleFonts();
   if(displayed=="日本語")return japaneseFont!=null?japaneseFont:fallback;
   if(displayed=="简体中文")return chineseFont!=null?chineseFont:fallback;
   if(Language==3&&japaneseFont!=null)return japaneseFont;
   if(Language==4&&chineseFont!=null)return chineseFont;
   return fallback;
  }
  // Preserve the original Portuguese layout; fit longer localized labels conservatively.
  int LocalizedLabelSize(string text,int size,Rect r){
   if(Language==0||string.IsNullOrEmpty(text)||r.width<24)return size;
   float em=0;foreach(char c in text){if(c>=0x3000&&c<=0x9fff||c>=0xff00)em+=1f;else if(char.IsWhiteSpace(c))em+=.30f;else if("ilI.,:;!|".IndexOf(c)>=0)em+=.27f;else if("MW@%".IndexOf(c)>=0)em+=.86f;else em+=.55f;}
   return Mathf.Clamp(Mathf.FloorToInt((r.width-5)/Mathf.Max(1f,em)),Mathf.Min(11,size),size);
  }
  Rect LanguageEntry(Rect p,bool title)=>title?new Rect(p.xMax-Mathf.Min(152,p.width*.43f),p.y+5,Mathf.Min(152,p.width*.43f),42):new Rect(p.xMax-222,p.y+24,182,45);
  string LanguageEntryLabel()=>"Idioma • "+languageNames[Language];
  Rect LanguagePanel()=>PausePanel(570,460);
  Rect LanguageOption(Rect p,int i)=>new Rect(p.x+30,p.y+92+i*(p.height-155)/5,p.width-60,(p.height-155)/5-6);
  Rect LanguageBack(Rect p)=>new Rect(p.center.x-110,p.yMax-53,220,43);
  void DrawLanguagePanel(){
   var p=LanguagePanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+12,p.width-40,38),"Escolha seu idioma",uiHeading);
   UiLabel(new Rect(p.x+20,p.y+50,p.width-40,30),"Alteração imediata, sem reiniciar.",uiSecondary);
   for(int i=0;i<languageNames.Length;i++)PauseButton(LanguageOption(p,i),languageNames[i],Language==i);
   PauseButton(LanguageBack(p),"Voltar");
  }
  bool LanguagePointer(Vector2 p){
   var panel=LanguagePanel();
   for(int i=0;i<languageNames.Length;i++)if(LanguageOption(panel,i).Contains(p)){SetLanguage(i);return false;}
   return LanguageBack(panel).Contains(p)||!panel.Contains(p);
  }
 }
}
