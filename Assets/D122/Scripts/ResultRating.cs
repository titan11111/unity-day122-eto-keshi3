using UnityEngine;
namespace D122 {
 public static class ResultRating {
  static readonly int[] thresholds={0,150,300,450,600};
  static readonly string[] names={"かけ出し","見習い","一人前","達人","名人"};
  public static int Tier(int count){for(int i=thresholds.Length-1;i>=0;i--)if(count>=thresholds[i])return i;return 0;}
  public static string Name(int count)=>names[Tier(count)];
  public static string Detail(int count){int i=Tier(count);return i==4?"600枚以上・最高評価です！":thresholds[i]+"〜"+(thresholds[i+1]-1)+"枚の評価\n次の「"+names[i+1]+"」まで あと"+Mathf.Max(0,thresholds[i+1]-count)+"枚";}
 }
}
