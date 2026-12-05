using System;
using UnityEngine;
using UnityEngine.UI;
namespace SpatialSurvivor {
public sealed partial class SurvivorUI {
 static readonly Color Ink=new Color(.105f,.09f,.2f),Cream=new Color(.96f,.92f,.82f),Gold=new Color(.86f,.69f,.39f),Muted=new Color(.68f,.68f,.79f),Card=new Color(.16f,.14f,.27f),Mint=new Color(.49f,.85f,.7f);
 static Sprite round;readonly Sprite[] atlas=new Sprite[16];Texture2D hero;
 static Sprite Round {get{if(round)return round;const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);for(int y=0;y<n;y++)for(int x=0;x<n;x++){float dx=Mathf.Max(14-x,0,x-49),dy=Mathf.Max(14-y,0,y-49);float alpha=Mathf.Clamp01(15-Mathf.Sqrt(dx*dx+dy*dy));t.SetPixel(x,y,new Color(1,1,1,alpha));}t.Apply();round=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16));return round;}}
 void Art(){if(hero)return;hero=Resources.Load<Texture2D>("Art/MenuIllustration");var texture=Resources.Load<Texture2D>("Art/SkillAtlas");if(texture)for(int i=0;i<16;i++){float w=texture.width/4f,h=texture.height/4f;atlas[i]=Sprite.Create(texture,new Rect(i%4*w,(3-i/4)*h,w,h),new Vector2(.5f,.5f));}}
 void Icon(Transform parent,int index,Vector2 p,float size){Art();var image=Image(parent,"Spell Icon",p,Vector2.one*size,Color.white);image.sprite=atlas[Mathf.Clamp(index,0,15)];image.type=UnityEngine.UI.Image.Type.Simple;image.preserveAspect=true;}
 Text Copy(Transform parent,string text,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft){var t=Label(parent,text,new Vector2(x,y),new Vector2(w,h),size,color);t.alignment=align;return t;}
 void Rule(float y){Image(panel.transform,"Gold rule",new Vector2(0,y),new Vector2(1080,2),new Color(Gold.r,Gold.g,Gold.b,.45f));}
 void Heading(string title,string subtitle){Copy(panel.transform,SurvivorIdentity.EnglishName+"  /  魔法生物志",0,345,1080,26,17,Gold);Copy(panel.transform,title,0,294,1080,70,42,Cream);Copy(panel.transform,subtitle,0,240,1080,42,22,Muted);Rule(207);}
 Button Action(string text,float x,float y,float w,float h,Action action,bool primary=false){return AddButton(panel.transform,text,new Vector2(x,y),new Vector2(w,h),action,primary?Gold:Card,buttons);}
 void Footer(string text){Copy(panel.transform,text,0,-307,1080,32,19,Muted,TextAnchor.MiddleCenter);}
 void BuildHud(){Art();hud=Canvas("Player HUD",new Vector2(840,220));hudGroup=hud.gameObject.AddComponent<CanvasGroup>();Image(hud.transform,"HUD outer gold",Vector2.zero,new Vector2(840,220),Gold);Image(hud.transform,"HUD ink",Vector2.zero,new Vector2(836,216),new Color(Ink.r,Ink.g,Ink.b,.94f));
  Icon(hud.transform,9,new Vector2(-375,69),46);healthText=Copy(hud.transform,"",-130,78,420,30,22,Cream);healthFill=Bar(hud.transform,"Health",new Vector2(-113,48),new Vector2(500,9),Mint);expFill=Bar(hud.transform,"Experience",new Vector2(-113,29),new Vector2(500,5),Gold);expText=Copy(hud.transform,"",-120,10,500,25,17,Muted);hudPause=AddButton(hud.transform,"暂停",new Vector2(339,61),new Vector2(112,58),()=>game.Pause(),Card,hudButtons);
  for(int i=0;i<9;i++){var tile=Image(hud.transform,"Skill "+i,new Vector2(-336+i*84,-47),new Vector2(74,75),Card);skillTiles[i]=tile.gameObject;Icon(tile.transform,i,new Vector2(0,10),48);skillLevels[i]=Label(tile.transform,"",new Vector2(0,-23),new Vector2(74,24),15,Cream);}
  modeText=Label(hud.transform,"",new Vector2(0,115),new Vector2(800,28),19,Gold);noticeText=Label(hud.transform,"",new Vector2(0,153),new Vector2(800,50),19,Cream);statsText=Label(hud.transform,"",new Vector2(0,-123),new Vector2(830,44),15,Muted);bossText=Label(hud.transform,"",new Vector2(0,221),new Vector2(780,66),23,Gold);bossFill=Bar(hud.transform,"Boss HP",new Vector2(0,181),new Vector2(720,9),new Color(.83f,.38f,.36f));damageFlash=Image(hud.transform,"Damage Flash",Vector2.zero,new Vector2(840,220),Color.clear);BuildTacticalHud();
 }
 void Build(){DisposePreview();Art();buttons.Clear();hovered=null;if(panel)Destroy(panel.gameObject);previous=game.screen;previousMoney=game.meta.crystals;previousOptions=game.options.GetHashCode();menuStart=null;mrText=null;if(game.screen==ScreenState.Playing){panel=null;modalAnchor.Close();return;}
  panel=Canvas(game.screen.ToString(),new Vector2(1200,800));panel.sortingOrder=30;Image(panel.transform,"Book gilt edge",Vector2.zero,new Vector2(1200,800),Gold);Image(panel.transform,"Book cover",Vector2.zero,new Vector2(1194,794),Ink);
  panel.transform.SetParent(platform.Origin,true);modalAnchor.Apply(panel.transform,platform.Head.transform,platform.Origin);pointerClick.RequireRelease();
  inputText=Label(panel.transform,"",new Vector2(0,-371),new Vector2(1100,28),17,Muted);if(!string.IsNullOrEmpty(game.saveError))Copy(panel.transform,game.saveError,0,-336,1080,35,18,Gold,TextAnchor.MiddleCenter);
  switch(game.screen){
   case ScreenState.Menu:BuildMenu();break;
   case ScreenState.Skills:case ScreenState.Bestiary:case ScreenState.Shop:BuildLibrary();break;
   case ScreenState.Upgrade:BuildUpgrade();break;
   case ScreenState.Paused:Heading("林间小憩","战斗已暂停，准备好后继续旅程。");Action("继续战斗",-265,115,520,90,()=>game.Pause(),true);Action("永久强化（下局生效）",285,115,520,90,OpenProgression);Action("音效 "+(game.meta.soundEnabled?"开":"关"),-265,-5,520,80,()=>{game.Feedback.SoundEnabled=!game.Feedback.SoundEnabled;previous=(ScreenState)(-1);});Action("触觉 "+(game.meta.hapticsEnabled?"开":"关"),285,-5,520,80,()=>{game.Feedback.HapticsEnabled=!game.Feedback.HapticsEnabled;previous=(ScreenState)(-1);});Action("MR 设置 · 重新扫描房间",-265,-112,520,70,OpenMr);Action("返回主菜单并结算",285,-112,520,70,()=>game.Menu());Action("技能手册",-366,-208,348,58,()=>OpenLibrary(ScreenState.Skills));Action("生物图鉴",0,-208,348,58,()=>OpenLibrary(ScreenState.Bestiary));Action("武器商店",366,-208,348,58,()=>OpenLibrary(ScreenState.Shop));Action("舒适度",-366,-269,348,45,()=>OpenQuality(ScreenState.Comfort));Action("行者指南",0,-269,348,45,()=>OpenQuality(ScreenState.Guide));Action("挑战与核心",366,-269,348,45,()=>OpenQuality(ScreenState.Journal));Footer("本局装备锁定；商店装备和核心在下局生效。");break;
   case ScreenState.Comfort:BuildComfort();break;
   case ScreenState.Guide:BuildGuide();break;
   case ScreenState.Journal:BuildJournal();break;
   case ScreenState.Camp:BuildCamp();break;
   case ScreenState.Modes:BuildModes();break;
   case ScreenState.MR:BuildMr();break;
   case ScreenState.Progression:BuildProgression();break;
   case ScreenState.Victory:case ScreenState.Defeat:BuildResult();break;
  }
  Action("移到面前",470,351,180,48,()=>modalAnchor.Apply(panel.transform,platform.Head.transform,platform.Origin,true));
 }
 void BuildMenu(){
  var illustration=new GameObject("Enchanted forest illustration",typeof(RectTransform),typeof(RawImage));illustration.transform.SetParent(panel.transform,false);var rect=illustration.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(1190,788);var raw=illustration.GetComponent<RawImage>();raw.texture=hero;raw.raycastTarget=false;
  Image(panel.transform,"Title plate",new Vector2(-304,0),new Vector2(566,756),new Color(Ink.r,Ink.g,Ink.b,.94f));
  Copy(panel.transform,"魔法生物志  /  第一章",-305,318,480,35,21,Gold);Copy(panel.transform,SurvivorIdentity.MenuTitle,-305,205,480,170,66,Cream);Copy(panel.transform,SurvivorIdentity.EnglishName,-305,91,480,30,21,Gold);Copy(panel.transform,"让魔法走进你的房间。\n真实走位，收集晶核，编织专属法术。",-305,21,480,92,21,Cream);
  menuStart=Action("开始生存",-305,-79,480,72,()=>{if(game.Ready){historyPage=0;game.StartRun();}},true);
  Action("永久强化  ·  晶核 "+game.meta.crystals,-305,-163,480,64,OpenProgression);Action("MR 设置 · 扫描房间",-305,-239,480,60,OpenMr);
  Action("音效 "+(game.meta.soundEnabled?"开":"关"),-427,-307,234,48,()=>{game.Feedback.SoundEnabled=!game.Feedback.SoundEnabled;previous=(ScreenState)(-1);});Action("触觉 "+(game.meta.hapticsEnabled?"开":"关"),-182,-307,234,48,()=>{game.Feedback.HapticsEnabled=!game.Feedback.HapticsEnabled;previous=(ScreenState)(-1);});Action(SurvivorLocalization.LanguageButtonText,63,-307,234,48,ToggleLanguage);
  Action("玩法模式 · "+SurvivorModes.Get(game.SelectedMode).name,295,168,470,61,()=>game.screen=ScreenState.Modes,true);Action("技能手册",295,92,470,61,()=>OpenLibrary(ScreenState.Skills));Action("生物图鉴",295,16,470,61,()=>OpenLibrary(ScreenState.Bestiary));Action("武器商店 · "+game.meta.coins+" 金币",295,-60,470,61,()=>OpenLibrary(ScreenState.Shop),true);Copy(panel.transform,"已装备："+SurvivorArmory.Get(game.meta.equippedWeapon).name,295,-128,470,36,22,Gold,TextAnchor.MiddleCenter);Action("行者指南",174,-184,228,50,()=>OpenQuality(ScreenState.Guide));Action("舒适度设置",417,-184,228,50,()=>OpenQuality(ScreenState.Comfort));Action("挑战与武器核心",295,-245,470,50,()=>OpenQuality(ScreenState.Journal));statusText=Copy(panel.transform,platform.Status,390,-307,390,54,14,Cream,TextAnchor.MiddleCenter);Copy(panel.transform,"手柄射线 + 扳机  /  手势捏合",285,331,510,34,20,Cream,TextAnchor.MiddleCenter);inputText.transform.SetAsLastSibling();
 }
 void BuildModes(){
  Heading("选择你的挑战","四种目标，四种战斗节奏。精英额外奖励 12 金币，胜负都会结算本局收获。");
  for(int i=0;i<SurvivorModes.All.Length;i++){
   int index=i;var mode=SurvivorModes.All[i];float x=i%2==0?-278:278,y=i<2?105:-83;bool selected=(int)game.SelectedMode==i;
   var button=Action(mode.name,x,y,530,170,()=>{game.SelectMode((SurvivorMode)index);previous=(ScreenState)(-1);},selected);button.GetComponentInChildren<Text>().text="";
   var color=selected?Ink:Cream;Copy(button.transform,(selected?"已选择 · ":"")+mode.name,0,52,480,35,29,color);
   Copy(button.transform,mode.description,0,-3,480,66,22,color);Copy(button.transform,"目标："+mode.objective,0,-59,480,30,20,selected?Ink:Gold);
  }
  Action("返回主菜单",-278,-244,530,60,()=>game.screen=ScreenState.Menu);
  var start=Action("开始 · "+SurvivorModes.Get(game.SelectedMode).name,278,-244,530,60,()=>{if(game.Ready){historyPage=0;game.StartRun();}},true);start.interactable=game.Ready;
  Footer("非经典模式开局附带环绕飞剑与雷电领域；武器与局外强化照常生效。");
 }
 int CardIcon(UpgradeId id){for(int i=0;i<SurvivorRules.Weapons.Length;i++)if(SurvivorRules.Weapons[i]==id)return i;string name=id.ToString();if(name.Contains("HEALTH")||name.Contains("HEAL"))return 9;if(name.Contains("SHIELD"))return 11;if(name.Contains("EXPERIENCE")||name.Contains("CRYSTAL"))return 12;if(name.Contains("INTERVAL")||name.Contains("COOLDOWN"))return 14;if(name.Contains("PICKUP"))return 15;return 13;}
 void BuildUpgrade(){Heading("选择你的下一道魔法","等级 "+game.player.level+"   ·   战斗暂停中，每次选择将改变你的旅程。");int n=game.options.Count;float width=n==4?250:340,gap=20;for(int i=0;i<n;i++){int index=i;var card=game.options[i];float x=(i-(n-1)*.5f)*(width+gap);var accent=new[]{Muted,new Color(.4f,.72f,.94f),new Color(.75f,.55f,.94f),Gold}[(int)card.rarity];
   var button=Action(card.title,x,-5,width,366,()=>game.Select(index));button.GetComponentInChildren<Text>().text="";Image(button.transform,"Rarity edge",new Vector2(0,168),new Vector2(width-20,4),accent);Copy(button.transform,RarityName(card.rarity),0,137,width-36,30,20,accent,TextAnchor.MiddleCenter);Icon(button.transform,CardIcon(card.id),new Vector2(0,65),110);Copy(button.transform,card.title,0,-14,width-32,54,24,Cream,TextAnchor.MiddleCenter);Copy(button.transform,card.description,0,-94,width-36,104,16,Muted,TextAnchor.MiddleCenter);Copy(button.transform,"当前 "+game.player.Stack(card.id)+" / "+card.maxLevel,0,-158,width-30,24,16,accent,TextAnchor.MiddleCenter);
  }if(game.reroll)Action("刷新卡牌 · 本次一次",0,-257,420,60,()=>game.Reroll());Footer("瞄准卡牌后按下扳机，将魔法收入手册。");}
 void BuildMr(){Heading("为魔法划定舞台","扫描真实房间，让生物在地面移动，并避开空间中的障碍。");Image(panel.transform,"Room state card",new Vector2(-240,-23),new Vector2(590,400),Card);Icon(panel.transform,8,new Vector2(-240,110),92);mrText=Copy(panel.transform,platform.MR.Diagnostics,-240,-65,535,240,22,Cream);
  mrScan=Action(platform.Simulation?"刷新编辑器模拟房间":"扫描 / 重扫房间",335,124,390,68,()=>platform.MR.ScanRoom(),true);Action("魔法场景："+(platform.MR.ThemeVisible?"开":"关"),335,37,390,68,()=>{platform.MR.ToggleTheme();previous=(ScreenState)(-1);});mrRetry=Action("重新授权 / 重试 MR 服务",335,-50,390,68,()=>platform.MR.Retry());Copy(panel.transform,"保留房间主题替换，原始扫描网格隐藏",335,-137,390,66,20,Muted,TextAnchor.MiddleCenter);Action("返回",0,-267,300,58,()=>game.screen=returnFromMr);}

 void BuildProgression(){Heading("晶核工坊","可用晶核 "+game.meta.crystals+"   ·   永久强化将在下一局生效。");for(int i=0;i<8;i++){int index=i;float x=i%2==0?-277:277,y=141-i/2*103;bool max=game.meta.levels[i]>=MetaSave.Caps[i];var b=Action(MetaSave.Names[i],x,y,530,89,()=>game.Buy(index));b.GetComponentInChildren<Text>().text="";Icon(b.transform,new[]{9,13,14,8,15,12,10,12}[i],new Vector2(-217,0),62);Copy(b.transform,MetaSave.Names[i]+"  "+game.meta.levels[i]+"/"+MetaSave.Caps[i],-21,18,310,31,23,Cream);Copy(b.transform,EffectText(i,game.meta.levels[i])+(max?"  已满级":"  → "+EffectText(i,game.meta.levels[i]+1)),-21,-17,310,30,19,Muted);Copy(b.transform,max?"满级":game.meta.Cost(i)+" 晶核",197,0,110,50,20,Gold,TextAnchor.MiddleCenter);b.interactable=!max&&game.meta.crystals>=game.meta.Cost(i);}
  if(returnFromProgression==ScreenState.Menu&&string.IsNullOrEmpty(game.meta.legacyImportHash))Action("导入原版进度",-275,-264,530,58,()=>{game.TryImportLegacy();previous=(ScreenState)(-1);});Action("返回",280,-264,530,58,()=>game.screen=returnFromProgression);Footer(game.notice);}
 void BuildResult(){bool win=game.screen==ScreenState.Victory;Heading(win?"森林记住了你的名字":"每一次旅程，都留下星光",game.ModeName+" · "+(win?"目标完成":"旅程结束")+" · 精英击破 "+game.EliteKills+" · 额外金币 +"+game.EliteBounty);
  string[] values={TimeText(game.player.elapsed),game.player.kills.ToString(),game.player.level.ToString(),"+"+game.lastCoinReward+" 金币"};string[] captions={"生存时间","击退生物","最终等级","另获晶核 +"+game.lastReward};for(int i=0;i<4;i++){float x=-417+i*278;Image(panel.transform,"Journey stat",new Vector2(x,125),new Vector2(256,117),Card);Copy(panel.transform,values[i],x,143,230,55,37,i==3?Gold:Cream,TextAnchor.MiddleCenter);Copy(panel.transform,captions[i],x,96,230,30,20,Muted,TextAnchor.MiddleCenter);}
  int pages=Mathf.Max(1,Mathf.CeilToInt(game.history.Count/8f));historyPage=Mathf.Clamp(historyPage,0,pages-1);Image(panel.transform,"Spell journal",new Vector2(0,-34),new Vector2(1080,164),Card);Copy(panel.transform,"本局魔法手册  "+(historyPage+1)+" / "+pages,0,21,1020,30,22,Gold);var entries=game.history.GetRange(historyPage*8,Mathf.Min(8,game.history.Count-historyPage*8));Copy(panel.transform,entries.Count==0?"尚未收录魔法":string.Join("  ·  ",entries),0,-41,1020,80,23,Cream);if(pages>1){Action("上一页",-175,-149,300,45,()=>{historyPage=Mathf.Max(0,historyPage-1);previous=(ScreenState)(-1);});Action("下一页",175,-149,300,45,()=>{historyPage=Mathf.Min(pages-1,historyPage+1);previous=(ScreenState)(-1);});}Action("重新开始",-370,-246,340,72,()=>{historyPage=0;game.StartRun();},true);Action("武器商店",0,-246,340,72,()=>OpenLibrary(ScreenState.Shop));Action("返回主菜单",370,-246,340,72,()=>game.Menu());}
}
}
