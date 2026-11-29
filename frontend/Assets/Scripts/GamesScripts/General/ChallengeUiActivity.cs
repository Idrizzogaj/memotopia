using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChallengeUiActivity {
 public static bool CanShowInvitation {
  get {
   return SceneManager.GetActiveScene().name=="GameMenu" && !SprintRuntime.Active &&
    !Object.FindObjectsOfType<SagaPage>().Any(value=>value.IsOpen) &&
    !Object.FindObjectsOfType<ChainGame>().Any(value=>value.IsOpen) &&
    !Object.FindObjectsOfType<FocusGame>().Any(value=>value.IsOpen) &&
    !Object.FindObjectsOfType<SaysGame>().Any(value=>value.IsOpen) &&
    !Object.FindObjectsOfType<TrainingMemoryGame>().Any(value=>value.IsOpen);
  }
 }
}
