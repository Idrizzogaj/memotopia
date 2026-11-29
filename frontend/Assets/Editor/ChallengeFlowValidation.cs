using System;
using UnityEngine;

public static class ChallengeFlowValidation {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 public static void Run(){
  var battle=new SprintBattleView{id=31,ownerId=41,recipientId=42,invitation="preparing",legs=new[]{new SprintLegView{game="Chain",pacer=41}}};
  Check(ChallengeActionState.For(battle,41)==ChallengeAction.Play && ChallengeActionState.For(battle,42)==ChallengeAction.None,"Private preplayed round");
  battle.invitation="pending";Check(ChallengeActionState.For(battle,41)==ChallengeAction.Waiting && ChallengeActionState.For(battle,42)==ChallengeAction.Accept,"Explicit recipient consent");
  battle.invitation="accepted";Check(ChallengeActionState.For(battle,42)==ChallengeAction.Waiting,"Recorded round waits for pacer");
  battle.legs[0].ownerPlayed=true;Check(ChallengeActionState.For(battle,41)==ChallengeAction.Waiting && ChallengeActionState.For(battle,42)==ChallengeAction.Play,"Recorded zero score still releases opponent");
  battle.live=true;battle.legs[0].ownerPlayed=false;ChallengeLiveFlow.Clear();
  Check(!ChallengeLiveFlow.ShouldJoin(battle,41,true),"Unopened Live match cannot interrupt another game");
  ChallengeLiveFlow.Follow(battle,41);Check(!ChallengeLiveFlow.ShouldJoin(battle,41,false) && ChallengeLiveFlow.ShouldJoin(battle,41,true),"Autojoin only explicitly followed open match");
  ChallengeLiveFlow.Started(battle,41);Check(!ChallengeLiveFlow.ShouldJoin(battle,41,true),"Do not start same live leg twice");
  battle.legs=new[]{battle.legs[0],new SprintLegView{game="Flash",pacer=42}};Check(ChallengeLiveFlow.ShouldJoin(battle,41,true),"Continue live after opponent chooses next leg");
  ChallengeLiveFlow.CheckAccount(42);Check(!ChallengeLiveFlow.ShouldJoin(battle,41,true),"Account change clears intent");
  battle.invitation="declined";battle.done=true;Check(ChallengeActionState.Caption(battle,41)=="Rejected" && !ChallengeActionState.CanAct(battle,41),"Rejected invitation is not playable");
  Check(SprintBackgroundPulse.Strength(11000,1,true)==0 && SprintBackgroundPulse.Strength(9000,0,true)==0 && SprintBackgroundPulse.Strength(9000,1,false)==0,"Pulse only enabled decisive final seconds");
  Check(Mathf.Approximately(SprintBackgroundPulse.Strength(9000,1,true),.18f) && Mathf.Approximately(SprintBackgroundPulse.Strength(8000,-1,true),0),"One second up and one second down, same strength for either lead");
  Debug.Log("CHALLENGE_FLOW_VALIDATION_PASSED: consent, private rounds, zero results, live continuation/account boundaries and final-seconds pulse.");
 }
}
