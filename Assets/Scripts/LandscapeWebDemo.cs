namespace Evergrove {
 public sealed partial class LandscapeDemo {
#if EVERGROVE_WEB_DEMO
  const bool WebDemo=true;
#else
  const bool WebDemo=false;
#endif
  const int WebDemoMap=3;
  const int WebDemoSlotCount=1;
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
