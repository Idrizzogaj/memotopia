using UnityEngine;

public static class SortGame
{
    public static readonly Color Tone=new Color32(234,24,100,255);
    public static int Pictures(int level){TrainingMemoryGame.ValidateLevel(level);return 5+Mathf.RoundToInt((Mathf.Min(level,20)-1)*20f/19);}
    public static int StudySeconds(int level){TrainingMemoryGame.ValidateLevel(level);return 10+Mathf.RoundToInt((Mathf.Min(level,20)-1)*25f/19);}
    public static TrainingMemoryGame Open(RectTransform parent){return TrainingMemoryGame.Open(parent,TrainingMemoryGame.Kind.Sort);}
}
