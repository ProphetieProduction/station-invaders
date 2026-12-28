# Pure C# checks of the real input state machine. Requires PowerShell 7.
$ErrorActionPreference = 'Stop'
$src = Get-Content -Raw -LiteralPath "$PSScriptRoot/../Unity/Assets/Scripts/GlueLab/MeridianCall.cs"
$checks = @'
namespace StationInvaders.Lab
{
    public static class CallCheck
    {
        static void Assert(bool value,string check)
        {
            if(!value)throw new System.Exception(check);
        }
        public static int Run()
        {
            int count=0;
            foreach(int fps in new[] {30,60,72,90})
            for(int pattern=0;pattern<8;pattern++)
            {
                var a=new MeridianCall();
                float t=0;
                void Step(int note=0,bool use=false)
                {
                    t+=1f/fps;
                    a.Advance(t,use,note);
                }
                int WaitForInput()
                {
                    int calls=0;
                    for(int n=0;a.Active && !a.Receiving && n<fps*12;n++)
                    {
                        Step();
                        if(a.Sound!=0)calls=calls*10+a.Sound;
                    }
                    return calls;
                }
                Step(1);
                Assert(!a.Active,"Answer must be voluntary");
                Step(0,true);
                Step(1);
                a.Leave();
                Assert(!a.Active && a.Index==0,"Leaving comparator cancels phrase");
                Step(0,true);
                int x=1+((pattern>>2)&1),y=1+((pattern>>1)&1),z=1+(pattern&1);
                Step(x);
                for(int i=0;i<fps;i++)Step();
                Step(y);
                Step(z);
                int copy=x*100+y*10+z, question=copy-z+3-z;
                Assert(WaitForInput()==copy*1000+question,"Echo then changed ending");
                Step(0,true);
                Assert(WaitForInput()==question,"Request replay");
                Step(3-x);
                Assert(WaitForInput()==question,"Recover after mismatch");
                for(int i=0;i<fps*6+3;i++)Step();
                Assert(WaitForInput()==question,"Repeat after silence");
                Step(x);Step(y);Step(3-z);
                Assert(a.Phase==MeridianCall.Part.Together,"Recognize answer");
                Assert(WaitForInput()==question && !a.Active,"Finish together");
                count++;
            }
            return count;
        }
    }
}
'@
Add-Type -TypeDefinition ("#define UNITY_ANDROID`n" + $src + "`n" + $checks)
Write-Output "$([StationInvaders.Lab.CallCheck]::Run()) call and response paths passed"
