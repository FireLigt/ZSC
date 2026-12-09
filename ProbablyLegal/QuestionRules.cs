using System;
namespace ProbablyLegal {
    [Serializable] public sealed class QuestionRecord {
        public int askedMask;
        public bool admittedKnowledge, recordedAdmission;
    }
    public static class QuestionRules {
        public static int Ask(QuestionRecord q,int approach,bool stolenOffer,bool unfamiliar,bool recording,int roll) {
            if(q==null || approach<0 || approach>2 || (q.askedMask&(1<<approach))!=0)return -1;
            q.askedMask|=1<<approach;
            if(q.admittedKnowledge)return 2;
            if(!stolenOffer)return 0;
            int threshold=(unfamiliar?25:8)+(approach==2?12:approach==1?6:0);
            if(roll<0 || roll>=threshold)return 0;
            q.admittedKnowledge=true;q.recordedAdmission=recording;return 1;
        }
    }
}
