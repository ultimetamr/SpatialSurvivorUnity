using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SpatialSurvivor.Tests {
 public class SurvivorLocalizationTests {
  const BindingFlags PrivateInstance=BindingFlags.Instance|BindingFlags.NonPublic;
  const BindingFlags PrivateStatic=BindingFlags.Static|BindingFlags.NonPublic;
  static readonly Regex Han=new Regex("[\\u3400-\\u4DBF\\u4E00-\\u9FFF\\uF900-\\uFAFF]");
  bool restoreLanguage;object previousLanguage,previousInitialized;

  [UnityTest] public IEnumerator EnglishUiAndGameDataContainNoChineseOrClippedText(){
   EditorSceneManager.OpenScene("Assets/Scenes/SpatialSurvivor.unity");
   yield return new EnterPlayMode();yield return null;yield return null;
   var languageField=typeof(SurvivorLocalization).GetField("language",PrivateStatic);
   var initializedField=typeof(SurvivorLocalization).GetField("initialized",PrivateStatic);
   previousLanguage=languageField.GetValue(null);previousInitialized=initializedField.GetValue(null);restoreLanguage=true;
   languageField.SetValue(null,SurvivorLanguage.English);initializedField.SetValue(null,true);

   var game=UnityEngine.Object.FindObjectOfType<SurvivorGame>();Assert.That(game,Is.Not.Null);
   var ui=game.GetComponent<SurvivorUI>();Assert.That(ui,Is.Not.Null);game.enabled=false;game.meta.showEnemyNames=true;game.StartRun();
   var issues=new List<string>();

   var exact=(Dictionary<string,string>)typeof(SurvivorLocalization).GetField("ExactEnglish",PrivateStatic).GetValue(null);
   foreach(var entry in exact)Check(issues,"Exact translation key",entry.Key);
   foreach(var mode in SurvivorModes.All){Check(issues,"Mode name",mode.name);Check(issues,"Mode description",mode.description);Check(issues,"Mode objective",mode.objective);}
   foreach(var card in SurvivorRules.Cards){Check(issues,"Spell title",card.title);Check(issues,"Spell description",card.description);Check(issues,"Spell evolution",SurvivorBestiary.Evolution(card.id));}
   for(int i=0;i<SurvivorBestiary.Creatures.Length;i++){
    var creature=SurvivorBestiary.Creatures[i];Check(issues,"Creature name",creature.name);Check(issues,"Creature description",creature.description);Check(issues,"Creature tactic",creature.tactic);Check(issues,"Elite ability",SurvivorBestiary.EliteSkills[i]);
    Check(issues,"Enemy nameplate",creature.name+" [晶盾 4]");
    foreach(var affix in SurvivorQualityRules.AffixNames)if(!string.IsNullOrEmpty(affix))Check(issues,"Elite nameplate", "精英 · "+affix+" · "+creature.name+" [晶盾 4]");
   }
   foreach(var weapon in SurvivorArmory.Weapons){Check(issues,"Weapon name",weapon.name);Check(issues,"Weapon description",weapon.description);}
   foreach(var name in SurvivorQualityRules.ChallengeNames)Check(issues,"Challenge name",name);
   foreach(var name in SurvivorQualityRules.ModNames)Check(issues,"Weapon core name",name);
   foreach(var description in SurvivorQualityRules.ModDescriptions)Check(issues,"Weapon core description",description);
   foreach(var message in RuntimeMessages)Check(issues,"Runtime status",message);
   Check(issues,"Language button",SurvivorLocalization.LanguageButtonText);
   Check(issues,"Boss name",game.BossName);Check(issues,"Boss action",game.BossAction);Check(issues,"Boss countdown",game.BossCountdown);
   Check(issues,"Run notice",game.notice);Check(issues,"Mode objective",game.ModeObjective);Check(issues,"Tactical status",game.TacticalStatus);
   Check(issues,"Platform status",game.platform.Status);Check(issues,"Pointer source",game.platform.PointerStatus);Check(issues,"MR diagnostics",game.platform.MR.Diagnostics);
   Check(issues,"Critical damage label",SurvivorLocalization.T("暴击 "+128));
   Check(issues,"Damage number label",SurvivorLocalization.T("受到伤害 "+12));
   Check(issues,"Defense core label",SurvivorLocalization.T("守护晶核  20 / 300"));

   foreach(ScreenState screen in Enum.GetValues(typeof(ScreenState))){
    game.screen=screen;
    if(screen==ScreenState.Upgrade)game.options=SurvivorRules.Draw(game.player,new System.Random(17));
    Build(ui);yield return null;CollectVisibleText(issues,screen.ToString());
   }

   for(int i=0;i<SurvivorRules.Cards.Length;i++){
    game.screen=ScreenState.Upgrade;game.options=new List<Card>{SurvivorRules.Cards[i]};
    Build(ui);yield return null;CollectVisibleText(issues,"Upgrade card "+i);
   }
   int libraryIndex=0;typeof(SurvivorUI).GetField("libraryIndex",PrivateInstance).SetValue(ui,libraryIndex);
   foreach(ScreenState page in new[]{ScreenState.Skills,ScreenState.Bestiary,ScreenState.Shop}){
    int count=page==ScreenState.Skills?SurvivorRules.Cards.Length:page==ScreenState.Bestiary?SurvivorBestiary.Creatures.Length:SurvivorArmory.Weapons.Length;
    for(int i=0;i<count;i++){
     typeof(SurvivorUI).GetField("libraryIndex",PrivateInstance).SetValue(ui,i);
     game.screen=page;
     if(page==ScreenState.Bestiary){
      if(i==4){
       typeof(SurvivorUI).GetField("elitePreview",PrivateInstance).SetValue(ui,false);
       for(int boss=0;boss<3;boss++){
        typeof(SurvivorUI).GetField("bossPreview",PrivateInstance).SetValue(ui,boss);
        Build(ui);yield return null;CollectVisibleText(issues,"Bestiary boss preview "+boss);
       }
      }else{
       for(int elite=0;elite<2;elite++){
        typeof(SurvivorUI).GetField("elitePreview",PrivateInstance).SetValue(ui,elite==1);
        Build(ui);yield return null;CollectVisibleText(issues,"Bestiary item "+i+(elite==1?" elite":" normal"));
       }
      }
     }else{Build(ui);yield return null;CollectVisibleText(issues,page+" item "+i);}
    }
   }
   for(int page=0;page<4;page++){typeof(SurvivorUI).GetField("guidePage",PrivateInstance).SetValue(ui,page);game.screen=ScreenState.Guide;Build(ui);yield return null;CollectVisibleText(issues,"Guide page "+page);}
   for(int mode=0;mode<4;mode++){
    game.screen=ScreenState.Menu;game.SelectMode((SurvivorMode)mode);game.StartRun();game.screen=ScreenState.Modes;Build(ui);yield return null;CollectVisibleText(issues,"Mode selection "+mode);
    Check(issues,"Mode runtime name",game.ModeName);Check(issues,"Mode runtime objective",game.ModeObjective);Check(issues,"Mode start notice",game.notice);Check(issues,"Tactical mode status",game.TacticalStatus);
    game.screen=ScreenState.Camp;Build(ui);yield return null;CollectVisibleText(issues,"Camp "+mode);
    for(int compact=0;compact<2;compact++){
     game.meta.compactHud=compact==1;game.screen=ScreenState.Playing;Build(ui);yield return null;yield return null;CollectVisibleText(issues,"Combat HUD "+mode+(compact==1?" compact":" full"));
    }
   }

   int[] savedLevels=(int[])game.meta.levels.Clone();
   for(int i=0;i<game.meta.levels.Length;i++)game.meta.levels[i]=MetaSave.Caps[i];
   game.screen=ScreenState.Progression;Build(ui);yield return null;CollectVisibleText(issues,"Progression maxed");
   for(int i=0;i<game.meta.levels.Length;i++)game.meta.levels[i]=Mathf.Max(0,MetaSave.Caps[i]-1);
   Build(ui);yield return null;CollectVisibleText(issues,"Progression one level below max");
   Array.Copy(savedLevels,game.meta.levels,savedLevels.Length);

   int savedKills=game.meta.totalKills,savedElites=game.meta.totalElites,savedBosses=game.meta.totalBosses,savedModes=game.meta.completedModes,savedClaims=game.meta.claimedChallenges,savedCoins=game.meta.coins,savedOwned=game.meta.ownedWeapons,savedEquipped=game.meta.equippedWeapon;
   game.screen=ScreenState.Journal;game.meta.totalKills=game.meta.totalElites=game.meta.totalBosses=game.meta.completedModes=0;game.meta.claimedChallenges=0;Build(ui);yield return null;CollectVisibleText(issues,"Journal incomplete challenges");
   game.meta.totalKills=50;game.meta.totalElites=8;game.meta.totalBosses=3;game.meta.completedModes=15;Build(ui);yield return null;CollectVisibleText(issues,"Journal claimable challenges");
   game.meta.claimedChallenges=15;Build(ui);yield return null;CollectVisibleText(issues,"Journal claimed challenges");
   game.meta.totalKills=savedKills;game.meta.totalElites=savedElites;game.meta.totalBosses=savedBosses;game.meta.completedModes=savedModes;game.meta.claimedChallenges=savedClaims;

   for(int i=0;i<SurvivorArmory.Weapons.Length;i++){
    typeof(SurvivorUI).GetField("libraryIndex",PrivateInstance).SetValue(ui,i);game.screen=ScreenState.Shop;
    game.meta.ownedWeapons=savedOwned;game.meta.equippedWeapon=savedEquipped;game.meta.coins=0;Build(ui);yield return null;CollectVisibleText(issues,"Shop locked weapon "+i);
    game.meta.ownedWeapons=savedOwned|(1<<i);game.meta.equippedWeapon=i;Build(ui);yield return null;CollectVisibleText(issues,"Shop equipped weapon "+i);
    game.meta.equippedWeapon=savedEquipped;Build(ui);yield return null;CollectVisibleText(issues,"Shop owned weapon "+i);
   }
   game.meta.coins=savedCoins;game.meta.ownedWeapons=savedOwned;game.meta.equippedWeapon=savedEquipped;

   Assert.That(issues,Is.Empty,"English localization issues:\n"+string.Join("\n",issues.Distinct()));
  }

  [UnityTearDown] public IEnumerator RestoreEditorState(){
   if(restoreLanguage){
    typeof(SurvivorLocalization).GetField("language",PrivateStatic).SetValue(null,previousLanguage);
    typeof(SurvivorLocalization).GetField("initialized",PrivateStatic).SetValue(null,previousInitialized);
    restoreLanguage=false;
   }
   if(Application.isPlaying)yield return new ExitPlayMode();
  }

  static void Build(SurvivorUI ui)=>typeof(SurvivorUI).GetMethod("Build",PrivateInstance).Invoke(ui,null);
  static void Check(List<string> issues,string label,string source){var result=SurvivorLocalization.T(source??"");if(Han.IsMatch(result)||result.Contains("English text unavailable"))issues.Add(label+": "+result);}
  static void CollectVisibleText(List<string> issues,string scene){
   foreach(var label in UnityEngine.Object.FindObjectsOfType<Text>()){
    if(!label||!label.gameObject.activeInHierarchy)continue;
    if(Han.IsMatch(label.text)||label.text.Contains("English text unavailable"))issues.Add(scene+" / "+label.name+": "+label.text);
    if(label.verticalOverflow==VerticalWrapMode.Truncate&&label.rectTransform&&label.preferredHeight>label.rectTransform.rect.height+2f)issues.Add(scene+" / clipped: "+label.text);
   }
  }
  static readonly string[] RuntimeMessages={
   "等待 PICO XR 初始化","正在启动 PICO XR（最长 20 秒）","请在系统弹窗中允许访问空间数据","未获得空间权限，请点击重新授权 / 重试",
   "空间权限已被关闭，请到系统应用权限开启后重试","空间权限已被关闭，请重新授权后重试","请允许手部追踪；拒绝时仍可使用手柄",
   "正在启动空间网格和场景捕获服务","环顾房间以更新网格；也可点击扫描 / 重扫房间","正在读取房间地面、墙壁和家具",
   "房间表面已加载；实时网格持续更新","房间扫描完成，等待地面网格就绪","没有已扫描房间，请点击扫描 / 重扫房间",
   "请扫描房间或重试","操作超时，请重试","操作已取消，请重试","空间服务异常","空间网格服务也不可用",
   "系统房间扫描中，完成或取消后返回游戏","保留原房间数据","扫描未完成：空间服务异常，可再次扫描",
   "读取场景失败：PermissionDenied","未检测到手柄 / 手势","编辑器模拟房间（不是头显 MR）",
   "MR 房间就绪 · 8 个通行格","定位丢失，战斗暂停"
  };
 }
}
