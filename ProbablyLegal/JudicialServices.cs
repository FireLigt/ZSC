using System;
namespace ProbablyLegal {
    [Serializable] public sealed class SelfCase {
        public string tradeId;
        public int filedDay, dueDay;
        public bool settled, dismissed;
        public string outcome;
    }
    public static class JudicialServices {
        public static SelfCase Open(TradeEvidence trade,int day) {
            if(trade==null || (!trade.recorded && !trade.covertRecorded) || !trade.stolen)return null;
            return new SelfCase{tradeId=trade.id,filedDay=day+(trade.recorded?0:1),dueDay=day+(trade.recorded?2:3)};
        }
        public static int Resolve(SelfCase charge,TradeEvidence trade,string article,bool accept,bool deadline) {
            if(charge==null || trade==null || charge.settled || charge.tradeId!=trade.id)return -1;
            if(!accept && !deadline && article!="G02" && article!="G09")return -1;
            charge.settled=true;
            if(trade.G02!="Established") {charge.dismissed=true;charge.outcome="证据不足：未证明交易时知情。";return 0;}
            charge.outcome="G02知情交易成立：罚款150，司法声望-4。";return 150;
        }
        public static int VandalismGrant(int reputation,bool vandalized,bool claimed) { return !vandalized || claimed || reputation<40?0:reputation>=100?600:300; }
        public static int ProtectionGrant(int reputation,int theftDay,int theftValue,int today,int lastClaimDay) {
            if(reputation<40 || theftValue<=0 || theftDay<0 || theftDay>today || today-theftDay>3 || theftDay<=lastClaimDay)return 0;
            int fraction=reputation>=100?75:50, cap=reputation>=100?2500:1000;
            return (int)Math.Min(cap,(long)theftValue*fraction/100);
        }
    }
}

