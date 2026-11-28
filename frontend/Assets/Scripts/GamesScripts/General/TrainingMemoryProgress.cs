using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Script.Controllers;
using UnityEngine;

// Uses the existing account-scoped level outbox and server XP rules; never invents game IDs.
public static class TrainingMemoryProgress
{
    static readonly HashSet<string> serverReady=new HashSet<string>();
#if UNITY_EDITOR
    public static bool SuppressNetworkForValidation;
#endif
    static bool NetworkEnabled {get{
#if UNITY_EDITOR
        if(SuppressNetworkForValidation)return false;
#endif
        return Application.isPlaying;
    }}
    public static bool IsNewGame(string game){return game=="FlashingPairs" || game=="Sort";}
    static string Prefix(string game){return game.ToLowerInvariant();}
    public static bool CanUpload(string game){return !IsNewGame(game) || serverReady.Contains(GameManager.AchievementUserId+":"+game);}
    public static int Stars(string game,int owner,int number){
        if(!IsNewGame(game) || owner<=0 || owner!=GameManager.AchievementUserId || number<1 || number>20)return 0;
        return StarRules.StarsOf(LevelProgress.Get(game),number);
    }
    public static void Refresh(string game,int owner,Action ready){
        if(!NetworkEnabled || owner<=0)return;
        ProgressSync.Instance.GetLevels(game,success=>{if(owner==GameManager.AchievementUserId && ready!=null)ready();});
    }
    // Called only after a successful server GET, not the immediate local-cache callback.
    public static void ServerRecognized(string game,int owner){if(IsNewGame(game) && owner==GameManager.AchievementUserId){serverReady.Add(owner+":"+game);FlushBadges();}}
    public static bool CanSyncBadge(string key){
        foreach(string game in new[]{"FlashingPairs","Sort"}){
            string prefix=Prefix(game);
            if(key.StartsWith(prefix+"-",StringComparison.Ordinal) || key=="athlete-one-heart-"+prefix){
                if(!CanUpload(game))return false;
                if(key.StartsWith("athlete-one-heart-",StringComparison.Ordinal) && LevelProgress.Pending.Any(e=>e.game==game && e.level==20))return false;
            }
        }
        return true;
    }
    public static void Complete(string game,int owner,int level,int stars,int score){
        if(!IsNewGame(game) || owner<=0 || owner!=GameManager.AchievementUserId)return;
        if(level==MemoryAthlete.Level)TrainingAthleteTile.Complete(game,true);
        else{
            if(level<1 || level>20 || stars<1 || stars>3)return;
            LevelProgress.Record(game,level,stars,score);
            GameManager.UnlockAchievement(Prefix(game)+"-first");
            if(Enumerable.Range(1,20).All(n=>Stars(game,owner,n)>0))GameManager.UnlockAchievement(Prefix(game)+"-all");
            if(Enumerable.Range(1,20).All(n=>Stars(game,owner,n)==3))GameManager.UnlockAchievement(Prefix(game)+"-star");
        }
        if(NetworkEnabled){ProgressSync.Instance.RetryPending();FlushBadges();}
    }
    public static void FlushBadges(){if(NetworkEnabled)ProgressSync.Instance.GetApi<AchievementsAPIController>().FlushPending();}
    public static void AfterLevelSynced(string game){if(IsNewGame(game))FlushBadges();}
}
