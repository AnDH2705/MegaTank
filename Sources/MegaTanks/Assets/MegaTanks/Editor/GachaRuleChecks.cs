using System;
using System.Linq;

namespace MegaTanks.Editor
{
    public static class GachaRuleChecks
    {
        public sealed class Scripted : IGachaRandom
        {
            readonly double[] values; int index;
            public Scripted(params double[] values) { this.values=values; }
            public double Next() => values[index++ % values.Length];
        }
        static int assertions;
        static void Check(bool ok,string text) { assertions++;if(!ok)throw new Exception(text); }
        public static GachaConfig Config() => new GachaConfig {
            baseTable=new[] {
                new GachaOutcome{rarity=UnitRarity.Rare,weight=40},new GachaOutcome{rarity=UnitRarity.Epic,weight=33},new GachaOutcome{rarity=UnitRarity.Legendary,weight=10},
                new GachaOutcome{rarity=UnitRarity.Rare,unit=true,weight=8},new GachaOutcome{rarity=UnitRarity.Epic,unit=true,weight=7},new GachaOutcome{rarity=UnitRarity.Legendary,unit=true,weight=2}
            },unitPity=10,legendaryPity=60,singleCost=200,multiCost=1800,duplicateFragments=20,fragmentAmount=1,unlockFragments=20,
            unitPityWeights=new[]{60,40},wishlistChances=new[]{30,40,55,80,100},banners=new[]{new GachaBanner{id="test",gachaId="equipment",classes=new[]{"a","b"},units=new[]{
                new GachaUnit{id="r",classId="a",rarity=UnitRarity.Rare},new GachaUnit{id="e",classId="a",rarity=UnitRarity.Epic},
                new GachaUnit{id="la",classId="a",rarity=UnitRarity.Legendary},new GachaUnit{id="lb",classId="b",rarity=UnitRarity.Legendary},new GachaUnit{id="lc",classId="b",rarity=UnitRarity.Legendary}
            }}}
        };
        static GachaState State()=>new GachaState{gachaId="equipment"};
        public static void Run()
        {
            assertions=0;var c=Config();var b=c.banners[0];c.Validate();
            var invalid=Config();invalid.baseTable[0].weight=39;bool rejected=false;try{invalid.Validate();}catch(ArgumentException){rejected=true;}Check(rejected,"Reject invalid weights");
            var rules=new GachaRules(c,new Scripted(0));var s=State();
            for(int i=0;i<9;i++)Check(!rules.Roll(s,b).unit,"First nine fragments");
            var result=rules.Roll(s,b);Check(result.unit&&result.rarity==UnitRarity.Rare&&s.rollsSinceUnit==0,"10th unit pity");
            s.rollsSinceUnit=9;rules=new GachaRules(c,new Scripted(.99,0));result=rules.Roll(s,b);Check(result.unit&&result.rarity==UnitRarity.Epic,"Unit pity epic split");
            s.rollsSinceUnit=9;s.rollsSinceLegendary=59;result=rules.Roll(s,b);Check(result.unit&&result.rarity==UnitRarity.Legendary&&s.rollsSinceUnit==0&&s.rollsSinceLegendary==0,"Legendary pity wins");
            s=State();rules=new GachaRules(c,new Scripted(.75,0));result=rules.Roll(s,b);Check(!result.unit&&result.rarity==UnitRarity.Legendary&&s.rollsSinceUnit==1&&s.rollsSinceLegendary==1,"Legendary fragments never reset pity");
            s.wishlistLevel=2;s.rollsSinceLegendary=59;rules.Roll(s,b);Check(s.wishlistLevel==2,"Incomplete wishlist preserves tier");
            rules.SetWish(s,b,"a","la");rules.SetWish(s,b,"b","lb");Check(s.wishlistLevel==2,"Editing preserves tier");
            rules=new GachaRules(c,new Scripted(.99,.99));
            for(int i=0;i<2;i++){s.rollsSinceLegendary=59;rules.Roll(s,b);Check(s.wishlistLevel==Math.Min(3+i,4),"Miss raises tier");}
            s.wishlistLevel=4;s.rollsSinceLegendary=59;result=rules.Roll(s,b);Check(new[]{"la","lb"}.Contains(result.unitId)&&s.wishlistLevel==0,"Guaranteed resets");
            s.wishlistLevel=2;s.rollsSinceLegendary=59;rules=new GachaRules(c,new Scripted(.99,0));rules.Roll(s,b);Check(s.wishlistLevel==0,"Failed steering that hits wish resets");
            s.wishlistLevel=3;s.rollsSinceUnit=7;s.rollsSinceLegendary=45;
            var next=new GachaBanner{id="next",gachaId="equipment",classes=b.classes,units=b.units.Where(u=>u.id!="lb").ToArray()};
            rules.Reconcile(s,next);Check(s.rollsSinceUnit==7&&s.rollsSinceLegendary==45&&s.wishlistLevel==3&&rules.MissingClasses(s,next).SequenceEqual(new[]{"b"}),"Banner carry-over and invalidated wish");
            var rare=new GachaBanner{id="rare",gachaId="equipment",classes=b.classes,units=b.units.Where(u=>u.rarity==UnitRarity.Rare).ToArray()};
            s=State();rules=new GachaRules(c,new SeededGachaRandom(18));
            for(int i=0;i<10000;i++){result=rules.Roll(s,rare);Check(result.rarity==UnitRarity.Rare,"Empty pool reroll");Check(s.rollsSinceUnit<10,"Rare-only unit pity");}
            Check(s.rollsSinceLegendary==59,"Unavailable legendary pity pending");result=rules.Roll(s,b);Check(result.rarity==UnitRarity.Legendary&&result.unit,"Pending pity when pool populated");
            var a=State();var d=State();var ra=new GachaRules(c,new SeededGachaRandom(123));var rd=new GachaRules(c,new SeededGachaRandom(123));
            for(int i=0;i<10;i++){var x=ra.Roll(a,b);var y=rd.Roll(d,b);Check(x.unitId==y.unitId&&x.unit==y.unit&&x.after.rollsSinceUnit==y.after.rollsSinceUnit,"Deterministic sequential multi-roll");}
            var counts=new int[6];rules=new GachaRules(c,new SeededGachaRandom(761));
            for(int i=0;i<200000;i++){result=rules.Roll(State(),b);counts[(result.unit?3:0)+(int)result.rarity]++;}
            for(int i=0;i<6;i++)Check(Math.Abs(counts[i]/200000.0-c.baseTable[i].weight/100.0)<.004,"Seeded base frequency "+i);
            Console.WriteLine("GACHA_RULES_PASS assertions="+assertions+" frequencies="+string.Join(",",counts));
        }
    }
}
