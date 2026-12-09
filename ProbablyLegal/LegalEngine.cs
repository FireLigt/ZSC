using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    public enum Verdict { Unknown, NotApplicable, NotEstablished, Established, ReliefEstablished }
    // Facts are supplied by evidence, not inferred from a customer's faction.
    public sealed class FactSet {
        private readonly Dictionary<string,bool> facts = new Dictionary<string,bool>(StringComparer.Ordinal);
        private readonly HashSet<string> scopes = new HashSet<string>(StringComparer.Ordinal);
        public void Set(string fact, bool value) { facts[fact]=value; }
        public void AddScope(string scope) { scopes.Add(scope); }
        public bool Applies(string scope) { return scope=="*" || scopes.Contains(scope); }
        public bool? Get(string fact) { bool v; return facts.TryGetValue(fact,out v)?(bool?)v:null; }
    }
    public sealed class Rule {
        public readonly string Id, Scope; public readonly string[] Required, Exceptions; public readonly bool Relief;
        public Rule(string id,string scope,string required,string exceptions,bool relief) {
            Id=id; Scope=scope; Required=required.Split(','); Exceptions=exceptions.Length==0?new string[0]:exceptions.Split(','); Relief=relief;
        }
        public Verdict Evaluate(FactSet facts) {
            if (!facts.Applies(Scope)) return Verdict.NotApplicable;
            bool incomplete=false;
            foreach (var token in Required) { var v=facts.Get(token); if(v==false)return Verdict.NotEstablished; if(!v.HasValue)incomplete=true; }
            foreach (var token in Exceptions) { var v=facts.Get(token); if(v==true)return Verdict.NotEstablished; if(!v.HasValue)incomplete=true; }
            if(incomplete)return Verdict.Unknown;
            return Relief?Verdict.ReliefEstablished:Verdict.Established;
        }
    }
    public static class LegalEngine {
        public static readonly Rule[] Rules = {
            new Rule("G01", "*", "taking,otherOwner,unauthorized", "abandoned", false),
            new Rule("G02", "*", "trade,stolen,knowledge", "", false),
            new Rule("G03", "*", "trade,deception,intent", "", false),
            new Rule("G04", "*", "regulated,possessOrTrade", "validPermit", false),
            new Rule("G05", "*", "coercion", "proportionateDefense", false),
            new Rule("G06", "*", "privateBenefit,improperOfficialFavor", "lawfulFee", false),
            new Rule("G07", "*", "obstruction,intent", "lawfulRefusal", false),
            new Rule("G08", "*", "officialAction,abuseAuthority", "", false),
            new Rule("G09", "*", "charge", "", true),
            new Rule("G10", "*", "officer,provenOffense", "", true),
            new Rule("L01", "lower", "abandoned,ownerless", "", true),
            new Rule("L02", "lower", "taking,otherOwner,unauthorized", "abandoned", false),
            new Rule("L03", "lower", "survivalEmergency,nonviolent,proportionate", "", true),
            new Rule("L04", "lower", "reliefProperty,unauthorizedTradeOrTaking", "", false),
            new Rule("L05", "lower", "reasonableCheck,unawareAtPurchase", "", true),
            new Rule("L06", "lower", "ordinaryGoods,lawfulTrade", "", true),
            new Rule("L07", "lower", "disaster,essentialGoods,coerciveHoarding", "", false),
            new Rule("L08", "lower", "proportionateDefense,validPermit", "", true),
            new Rule("L09", "lower", "publicUtility,inUse,unauthorizedTakingOrDamage", "", false),
            new Rule("C01", "resident", "factionOnlyAccusation", "", true),
            new Rule("C02", "resident", "voluntaryContract,lawfulTrade", "", true),
            new Rule("C03", "resident", "privateTradeData,unauthorizedDisclosure", "lawfulEvidenceCollection", false),
            new Rule("C04", "resident", "trade,deception,intent,falseOrigin", "", false),
            new Rule("C05", "resident", "personalWeapon,validPermit", "", true),
            new Rule("C06", "resident", "coercedPropertyTransfer", "validAuthority", false),
            new Rule("C07", "resident", "groupOnlyAccusation", "individualEvidence", true),
            new Rule("C08", "resident", "militaryGoods,trade", "validPermit", false),
            new Rule("C09", "resident", "contractBreach,actualDamage", "justification", true),
            new Rule("U01", "upper", "registeredHighValue,trade", "ownershipProof", false),
            new Rule("U02", "upper", "registeredGoods,purchase", "reasonableCheck", false),
            new Rule("U03", "upper", "stolen,ownerClaim", "", true),
            new Rule("U04", "upper", "falseCertification,trade,intent", "", false),
            new Rule("U05", "upper", "protectedTechnology,unauthorizedCopySale", "", false),
            new Rule("U06", "upper", "privateIdentityOrAssetData,unauthorizedDisclosure", "lawfulEvidenceCollection", false),
            new Rule("U07", "upper", "regulated,trade", "validPermit", false),
            new Rule("U08", "upper", "maliciousDisruption,actualDisruption", "lawfulReport", false),
            new Rule("U09", "upper", "fraudOrBreach,actualDamage", "", true),
            new Rule("I01", "interstellar", "entry", "validEntry", false),
            new Rule("I02", "interstellar", "declarableGoods,entry", "declared", false),
            new Rule("I03", "interstellar", "declarableGoods,entry,intent,concealment", "", false),
            new Rule("I04", "interstellar", "dangerousAlienLife,possessOrTrade", "validPermit", false),
            new Rule("I05", "interstellar", "regulatedAlienTech,trade", "validPermit", false),
            new Rule("I06", "interstellar", "protectedHeritage,unauthorizedTrade", "", false),
            new Rule("I07", "interstellar", "legalEntry,lawfulOwnership,unregulatedSouvenir,lawfulTrade", "", true),
            new Rule("I08", "interstellar", "diplomaticStatus,commercialActivity", "specificTreaty", true),
            new Rule("I09", "interstellar", "registeredStolenForeign,trade", "", false),
            new Rule("W01", "labor", "lawfulPersonalProperty", "", true),
            new Rule("W02", "labor", "minedResource,validLaborContract,contractGrantsOwnership", "", true),
            new Rule("W03", "labor", "employerEquipment,trade", "disposalPermit", false),
            new Rule("W04", "labor", "industrialScrap,disposalPermit", "inUseOrRegulated", true),
            new Rule("W05", "labor", "safetyEquipment,inUse,unauthorizedRemovalOrSale", "", false),
            new Rule("W06", "labor", "regulatedMineralOrChemical,trade", "validPermit", false),
            new Rule("W07", "labor", "wageMisappropriation", "lawfulDeduction", false),
            new Rule("W08", "labor", "forcedLabor,coercion", "", false),
        };
        public static Rule Find(string id){ foreach(var r in Rules)if(r.Id==id)return r; return null; }
        public static Verdict Evaluate(string id,FactSet facts){var r=Find(id);return r==null?Verdict.NotApplicable:r.Evaluate(facts);}
    }
}



