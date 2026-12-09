using System;
namespace ProbablyLegal {
    public static class CovertEvidence {
        // 0 ordinary, 1 concealed civilian recorder, 2 fictional undercover officer.
        public static int Assign(string group,bool eligible,int roll) {
            if(!eligible || roll<0 || roll>=100)return 0;
            int threshold=group=="resident"?15:group=="upper"?10:group=="crime"?3:group=="scavenger"?1:group=="lower"?2:0;
            if((group=="resident" || group=="upper" || group=="lower" || group=="scavenger") && roll<3)return 2;
            return threshold>0 && roll<(group=="resident" || group=="crime"?threshold:threshold+3)?1:0;
        }
        public static string Prompt(int kind) {
            return kind==2?"顾客：价格无所谓。你先亲口告诉我，你知道这些货来路不正吗？":kind==1?"顾客：请你亲口确认一下，货物的来源到底有没有问题？":"";
        }
        public static bool CounterEvidence(int kind,bool alreadyAsked,bool recording,bool room) { return kind==2 && !alreadyAsked && recording && room; }
        public static bool Records(int kind,bool completed,bool stolen,bool known) { return kind>0 && completed && stolen && known; }
    }
}


