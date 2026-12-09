using System;
namespace ProbablyLegal {
    public static class GoodsDispute {
        public static int DetectionChance(int skill,int heat) { return Math.Max(0,Math.Min(100,(Math.Max(0,Math.Min(100,skill))*(50+Math.Max(0,Math.Min(100,heat))))/100)); }
        public static bool Detect(int skill,int heat,int roll) { return roll>=0 && roll<DetectionChance(skill,heat); }
        public static bool Bluff(int law,int roll) { return roll>=0 && roll<100-Math.Max(0,Math.Min(100,law)); }
    }
}
