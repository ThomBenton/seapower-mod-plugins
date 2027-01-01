using System;
static class T {
  static int bad;
  static void Ok(bool c, string s){ Console.WriteLine((c?"ok   ":"FAIL ")+s); if(!c) bad++; }
  static Body Land(Kind k,double v,double h,double dt,out double sink){ var b=new Body(k,v,h); sink=0; double t=0; while(!b.Down&&t<2000){ if(b.Height<200&&b.Height>60) sink=-b.Vy; b.Step(dt,b.Height); t+=dt; } return b; }
  static int Main(){
    double s; var m=Land(Kind.Man,97,600,0.02,out s); Ok(m.Down&&m.Touch>4.5&&m.Touch<6.5,"man touches at "+m.Touch.ToString("0.0")+" m/s after "+m.Time.ToString("0")+" s, "+m.Ahead.ToString("0")+" m ahead");
    var b=Land(Kind.Vehicle,97,600,0.02,out s); Ok(b.Down&&b.Touch<2.5&&s>16&&s<20,"BMD-1 sinks "+s.ToString("0.0")+", touches at "+b.Touch.ToString("0.0")+" m/s after "+b.Time.ToString("0")+" s, "+b.Ahead.ToString("0")+" m ahead");
    foreach(Kind k in new[]{Kind.Man,Kind.Vehicle}){ double q; var a=Land(k,97,600,0.02,out q); var c=Land(k,97,600,0.4,out q); Ok(Math.Abs(a.Ahead-c.Ahead)/a.Ahead<0.03&&Math.Abs(a.Time-c.Time)/a.Time<0.03&&c.Touch<7,k+" same at 20x: "+a.Ahead.ToString("0.0")+" / "+c.Ahead.ToString("0.0")+" m, "+a.Time.ToString("0.0")+" / "+c.Time.ToString("0.0")+" s"); }
    foreach(double v in new[]{80.0,97,130}) foreach(double h in new[]{300.0,600,1200}) foreach(Kind k in new[]{Kind.Man,Kind.Vehicle}){
      int n=k==Kind.Man?48:3, files=k==Kind.Man?2:1; double iv=k==Kind.Man?0.4:3.0, len=Drop.Last(n,files,iv)*v, th=Drop.Throw(k,v,h), green=Drop.Green(len,th);
      double sum=0; for(int i=0;i<n;i++){ double z; var x=Land(k,v,h,0.05,out z); sum+=-green+Drop.ExitTime(i,files,iv)*v+x.Ahead; } Ok(Math.Abs(sum/n)<30,k+" "+v+" m/s "+h+" m: middle of the line "+(sum/n).ToString("0.0")+" m from the point, line "+len.ToString("0")+" m"); }
    Ok(Drop.ExitTime(0,2,0.4)==0&&Drop.ExitTime(1,2,0.4)<0.4&&Math.Abs(Drop.ExitTime(2,2,0.4)-0.4)<1e-9,"two files");
    var low=new Body(Kind.Man,97,20); double tt=0; while(!low.Down&&tt<60){ low.Step(0.02,low.Height); tt+=0.02; } Ok(low.Down&&!double.IsNaN(low.Ahead),"a drop far too low still ends");
    var g=new Grip(); for(int i=0;i<59;i++) g.Step(2,0,1); Ok(!g.Ready,"airfield: not ready after 59 s"); g.Step(2,0,1); Ok(g.Ready,"ready after 60 s"); g.Step(2,1,1); Ok(!g.Ready&&g.Held==0,"an enemy coming back starts it over");
    for(int i=0;i<60;i++) g.Step(1,0,1); Ok(!g.Ready,"one unit is not enough"); for(int i=0;i<12;i++) g.Step(3,0,5); Ok(g.Ready,"ready at fast time"); g.Step(1,0,1); Ok(!g.Ready,"lost when one of the two leaves"); g.Hold=0; g.Step(2,0,0); Ok(g.Ready,"no waiting when set to 0");
    Console.WriteLine(bad==0?"ALL PASS":bad+" FAILED"); return bad; } }
