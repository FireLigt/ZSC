namespace ProbablyLegal {
    public static class ReliefConfession {
        public static bool Eligible(string group, int covert, bool special) {
            return !special && covert==0 && (group=="lower" || group=="scavenger");
        }
        public static bool Admits(int lawKnowledge, int roll) {
            return roll>=0 && roll< (100-lawKnowledge)/2;
        }
    }
}
