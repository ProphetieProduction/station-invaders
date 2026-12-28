#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;

namespace StationInvaders.Lab
{
    public partial class GlueLab
    {
        // Canon Station Invaders : la creature ne comprend aucune langue humaine. Zero dialogue humain lisible — uniquement cadences sonores, gestuelle et signaux de Pip.
        enum Inflection { Work, Question, Warm, Laugh, Tired, Pip }
        enum Business { None, Pump, Tap, Echo, Spill, Deal, Flip, Bell, Inspect }
        readonly struct Cue
        {
            public readonly int at,who;
            public readonly Inflection tone;
            public readonly Business job;
            public readonly string one,two,three;
            public Cue(int time,int speaker,Inflection voice,string first,string second,string third,Business activity=Business.None)
            {
                at=time;who=speaker;tone=voice;one=first;two=second;three=third;job=activity;
            }
        }
        const Inflection Talk=Inflection.Work, Ask=Inflection.Question, Smile=Inflection.Warm,
                         Laugh=Inflection.Laugh, Yawn=Inflection.Tired, Chime=Inflection.Pip;
        const int Mara=0, Idris=1, Soo=2, Pip=3;
        static readonly Cue[] Routine={
            new Cue(2,Soo,Talk,"~","~","~",Business.Tap),
            new Cue(8,Mara,Ask,"~","","~"),
            new Cue(15,Soo,Talk,"~","~","~",Business.Echo),
            new Cue(24,Mara,Talk,"~","~","~"),
            new Cue(36,Idris,Ask,"~","~","~"),
            new Cue(44,Pip,Chime,"~","~","~",Business.Inspect),
            new Cue(53,Idris,Laugh,"~","~","~"),
            new Cue(65,Mara,Talk,"~","~","~"),
            new Cue(71,Idris,Smile,"~","~","~"),
            new Cue(78,Mara,Talk,"~","~","~",Business.Pump),
            new Cue(86,Soo,Talk,"~","~","~",Business.Tap),
            new Cue(92,Pip,Chime,"~","~","~",Business.Echo),
            new Cue(99,Idris,Ask,"~","~","~"),
            new Cue(109,Mara,Talk,"~","~","~",Business.Pump),
            new Cue(122,Soo,Talk,"~","~","~",Business.Tap),
            new Cue(128,Mara,Ask,"~","~","~"),
            new Cue(135,Soo,Talk,"~","~","~"),
            new Cue(149,Idris,Talk,"~","~","~"),
            new Cue(164,Soo,Smile,"~","~","~",Business.Tap),
            new Cue(171,Pip,Chime,"~","~","~",Business.Echo),
            new Cue(180,Soo,Ask,"~","~","~"),
            new Cue(193,Idris,Talk,"~","~","~",Business.Inspect),
            new Cue(200,Mara,Talk,"~","~","~"),
            new Cue(207,Idris,Laugh,"~","~","~"),
            new Cue(216,Soo,Talk,"~","~","~",Business.Tap),
            new Cue(224,Pip,Chime,"~","~","~",Business.Echo),
            new Cue(234,Idris,Smile,"~","~","~"),
            new Cue(249,Pip,Chime,"~","~","~",Business.Bell),
            new Cue(262,Mara,Talk,"~","~","~"),
            new Cue(268,Soo,Smile,"~","~","~"),
            new Cue(278,Idris,Talk,"~","~","~"),
            new Cue(285,Pip,Chime,"~","~","~",Business.Bell),
            new Cue(291,Idris,Laugh,"~","~","~"),
            new Cue(302,Mara,Talk,"~","~","~"),
            new Cue(309,Mara,Ask,"~","~","~",Business.Spill),
            new Cue(316,Soo,Laugh,"~","~","~"),
            new Cue(328,Idris,Yawn,"~","~","~"),
            new Cue(340,Mara,Smile,"~","~","~"),
            new Cue(354,Soo,Talk,"~","~","~"),
            new Cue(369,Idris,Smile,"~","~","~",Business.Deal),
            new Cue(378,Mara,Ask,"~","~","~"),
            new Cue(384,Idris,Laugh,"~","~","~"),
            new Cue(396,Soo,Talk,"~","~","~",Business.Flip),
            new Cue(404,Idris,Ask,"~","~","~",Business.Flip),
            new Cue(412,Pip,Chime,"~","~","~",Business.Echo),
            new Cue(419,Mara,Laugh,"~","~","~"),
            new Cue(431,Soo,Talk,"~","~","~",Business.Flip),
            new Cue(439,Mara,Talk,"~","~","~"),
            new Cue(451,Idris,Smile,"~","~","~",Business.Flip),
            new Cue(460,Soo,Yawn,"~","~","~"),
            new Cue(471,Mara,Yawn,"~","~","~",Business.Bell),
            new Cue(486,Idris,Talk,"~","~","~"),
            new Cue(500,Pip,Chime,"~","~","~",Business.Inspect),
            new Cue(512,Idris,Yawn,"~","~","~"),
            new Cue(528,Idris,Ask,"~","~","~",Business.Inspect),
            new Cue(539,Pip,Chime,"~","~","~",Business.Bell),
            new Cue(551,Idris,Smile,"~","~","~"),
            new Cue(566,Pip,Chime,"~","~","~",Business.Inspect),
            new Cue(578,Idris,Talk,"~","~","~"),
            new Cue(595,Idris,Ask,"~","~","~",Business.Tap),
            new Cue(603,Pip,Chime,"~","~","~",Business.Echo),
            new Cue(614,Idris,Talk,"~","~","~"),
            new Cue(629,Idris,Yawn,"~","~","~"),
            new Cue(645,Pip,Chime,"~","~","~",Business.Echo),
            new Cue(659,Idris,Smile,"~","~","~"),
            new Cue(676,Idris,Talk,"~","~","~",Business.Inspect),
            new Cue(692,Pip,Chime,"~","~","~",Business.Bell),
            new Cue(708,Idris,Yawn,"~","~","~")
        };
    }
}
#endif
