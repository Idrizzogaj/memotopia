using System.Linq;

public enum ChallengeAction { None, Waiting, Play, Accept, Choose, Finished }

// One action model is shared by the inbox, home shortcut and Live coordinator.
public static class ChallengeActionState {
 public static ChallengeAction For(SprintBattleView battle,int user) {
  if(battle==null || user<=0 || (user!=battle.ownerId && user!=battle.recipientId))return ChallengeAction.None;
  if(battle.done)return ChallengeAction.Finished;
  if(battle.invitation=="preparing")return user==battle.ownerId?ChallengeAction.Play:ChallengeAction.None;
  if(battle.invitation=="pending")return user==battle.recipientId?ChallengeAction.Accept:ChallengeAction.Waiting;
  if(!string.IsNullOrEmpty(battle.invitation) && battle.invitation!="accepted")return ChallengeAction.Waiting;
  if(battle.chooser==user)return ChallengeAction.Choose;
  if(battle.chooser!=0 || battle.legs==null || battle.legs.Length==0)return ChallengeAction.Waiting;
  var leg=battle.legs.Last();
  bool played=user==battle.ownerId?leg.ownerPlayed || leg.ownerResult!=null:leg.recipientPlayed || leg.recipientResult!=null;
  int pacer=leg.pacer==0?battle.ownerId:leg.pacer;
  bool paced=pacer==battle.ownerId?leg.ownerPlayed || leg.ownerResult!=null:leg.recipientPlayed || leg.recipientResult!=null;
  return !played && (battle.live || user==pacer || paced)?ChallengeAction.Play:ChallengeAction.Waiting;
 }
 public static bool CanAct(SprintBattleView battle,int user) {
  var action=For(battle,user);
  return action==ChallengeAction.Play || action==ChallengeAction.Accept || action==ChallengeAction.Choose;
 }
 public static string Caption(SprintBattleView battle,int user) {
  if(battle!=null && battle.invitation=="declined")return "Rejected";
  return CanAct(battle,user)?"Play":"Waiting";
 }
 public static string Opponent(SprintBattleView battle,int user) {return user==battle.ownerId?battle.recipientName:battle.ownerName;}
}

// Consent is scoped to one account and one explicitly opened Live match.
// Leaving its screen clears the intent; unrelated gameplay can never be interrupted.
public static class ChallengeLiveFlow {
 private static int account,battleId,lastLeg=-1;
 public static void Follow(SprintBattleView battle,int user) {
  if(battle==null || !battle.live || battle.done || (user!=battle.ownerId && user!=battle.recipientId))return;
  if(account!=user || battleId!=battle.id)lastLeg=-1;
  account=user;battleId=battle.id;
 }
 public static void Started(SprintBattleView battle,int user) {
  Follow(battle,user);
  if(account==user && battleId==battle.id)lastLeg=battle.legs.Length-1;
 }
 public static bool ShouldJoin(SprintBattleView battle,int user,bool screenOpen) {
  return screenOpen && account==user && battle!=null && battle.id==battleId && battle.live &&
   battle.invitation=="accepted" && battle.legs!=null && battle.legs.Length-1>lastLeg &&
   ChallengeActionState.For(battle,user)==ChallengeAction.Play;
 }
 public static void CheckAccount(int user) {if(account!=user)Clear();}
 public static void Clear() {account=0;battleId=0;lastLeg=-1;}
}
