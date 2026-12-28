# Run with PowerShell 7. Only the production decision class is compiled here.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -LiteralPath "$PSScriptRoot/../Unity/Assets/Scripts/GlueLab/TerminusWitness.cs"
$checks = @'
namespace StationInvaders.Lab
{
    using Part = TerminusWitness.Part;
    public static class WitnessCheck
    {
        static void Check(bool okay,string reason)
        {
            if(!okay)throw new System.Exception(reason);
        }
        static int Watch(int day,float step,float readAt,bool dealt,bool together,bool interrupt)
        {
            var witness=new TerminusWitness();
            int take=0,land=0,discuss=0;
            float takenAt=0,seenAt=0;
            for(float t=340;t<910;t+=step)
            {
                bool morning=t>=720;
                float board=morning?t-720:t;
                var previous=witness.Phase;
                witness.Step((day-1)*720+t,morning?day+1:day,board,
                    t>=readAt,dealt && t>=369 && t<480,t>=492 && t<518,
                    together && morning && (day==1 ? board>=121 && board<139 : board>=20 && board<95),
                    interrupt && t>=494 && t<514);
                if(witness.Phase==previous)continue;
                if(witness.Phase==Part.Carry){take++;takenAt=t;}
                if(witness.Phase==Part.Listen)
                {
                    land++;
                    Check(t>=499 && t<503,"Tile must land during the first lab patrol");
                    Check(t-takenAt>33,"Card should stay in view during the walk");
                }
                if(witness.Phase==Part.Compare)
                {
                    discuss++;
                    seenAt=t;
                    Check(morning && land==1,"Only review a card that arrived last night");
                }
                if(witness.Phase==Part.Left)Check(t-seenAt>=10.9f,"Morning gesture ended early");
            }
            bool ready=dealt && readAt<461;
            Check(take==(ready?1:0),"One pickup after an actual hand and pulse");
            Check(land==(ready && !interrupt?1:0),"Interruptions before release take priority");
            Check(discuss==(land==1 && together?1:0),"Both scientists must attend");
            Check(witness.Kept==(land==1),"Evidence persists after the review");
            return 1;
        }
        public static int Run()
        {
            int count=0;
            foreach(int fps in new[]{30,60,72,90})
            foreach(int rate in new[]{1,18})
            foreach(int day in new[]{1,2})
            {
                float dt=(float)rate/fps;
                count+=Watch(day,dt,348,true,true,false);
                count+=Watch(day,dt,1000,true,true,false);
                count+=Watch(day,dt,470,true,true,false);
                count+=Watch(day,dt,348,false,true,false);
                count+=Watch(day,dt,348,true,false,false);
                count+=Watch(day,dt,348,true,true,true);
            }

            var late=new TerminusWitness();
            void Tick(int day,float board,bool table=false,bool atDesk=false,bool review=false,bool page=false)
                => late.Step((day-1)*720+board,day,board,true,table,atDesk,review,page);
            Tick(1,470,true);
            Tick(1,493,false,true);
            Check(!late.Kept,"No invisible pickup after packing");
            Tick(2,462,true);
            Tick(2,493,false,true);
            Tick(2,498,false,true);
            Check(late.Phase==Part.Fall,"Delayed reading can still lead to a throw");
            Tick(2,501,page:true);
            Tick(2,502,page:true);
            Check(late.Phase==Part.Display,"A page cannot recall a released card");
            Tick(3,30,review:true);
            Tick(3,31,review:true,page:true);
            Check(late.Phase==Part.Left,"Yield the gaze when the player pages Soo-jin");
            Tick(3,462,true);
            Check(late.Phase==Part.Left,"No new deal can take the card off the reader");
            return count+1;
        }
    }
}
'@
Add-Type -TypeDefinition ($source + "`n" + $checks)
Write-Output "$([StationInvaders.Lab.WitnessCheck]::Run()) crew memory paths passed"
