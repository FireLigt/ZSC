using System;
namespace ProbablyLegal {
    [Serializable] public sealed class CustomerKnowledge {
        public int law, stolen, contraband, counterfeit;
        public bool KnowsLaw { get { return law>=50; } }
        public static CustomerKnowledge Create(string group,int lawRoll,int stolenRoll,int contrabandRoll,int counterfeitRoll) {
            int l=50,s=50,c=50,f=50;
            switch(group){
                case "upper": l=80;s=30;c=30;f=25;break;
                case "lower": l=30;s=80;c=75;f=80;break;
                case "resident": l=55;s=55;c=55;f=55;break;
                case "crime": l=55;s=85;c=85;f=80;break;
                case "security": l=90;s=80;c=90;f=65;break;
                case "tourist": l=45;s=35;c=35;f=40;break;
            }
            return new CustomerKnowledge{law=Vary(l,lawRoll),stolen=Vary(s,stolenRoll),contraband=Vary(c,contrabandRoll),counterfeit=Vary(f,counterfeitRoll)};
        }
        private static int Vary(int baseline,int roll){return Math.Max(0,Math.Min(100,baseline+Math.Max(-20,Math.Min(20,roll))));}
        public int Expertise(string lawId){switch(lawId){case "G02":return stolen;case "G03":return counterfeit;case "G04":return contraband;default:return law;}}
        public bool Recognizes(string lawId,int roll){return roll>=0 && roll<Expertise(lawId);}
    }
}
