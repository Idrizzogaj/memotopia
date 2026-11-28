using UnityEngine;

public static class FlashingPairsGame
{
    public static readonly Color Tone=new Color32(36,189,224,255);
    public static int Pairs(int level){TrainingMemoryGame.ValidateLevel(level);return Mathf.Min(level,20)+1;}
    public static int StudySeconds(int level){TrainingMemoryGame.ValidateLevel(level);return Mathf.Min(level,20)+2;}
    public static TrainingMemoryGame Open(RectTransform parent){return TrainingMemoryGame.Open(parent,TrainingMemoryGame.Kind.FlashingPairs);}
}
