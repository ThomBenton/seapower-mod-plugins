using System;
static class T {
  static int bad;
  static void Ok(bool c, string s){ Console.WriteLine((c?"ok   ":"FAIL ")+s); if(!c) bad++; }
  static Body Land(Kind k,double v,double h,double dt,out double sink){ var b=new Body(k,v,h); sink=0; double t=0; while(!b.Down&&t<2000){ if(b.Height<200&&b.Height>60) sink=-b.Vy; b.Step(dt,b.Height); t+=dt; } return b; }
  // the loads of sov_il76: every man has a place without standing closer than planned, and they leave in order, with room between them
  static void Full(string name, int cars, double len, double gap, double nose, bool slim, int men, double firstCar, bool land){
    var beside=new System.Collections.Generic.List<double[]>(); double z=firstCar, block=-6.3, last=0;
    for(int i=0;i<cars;i++){ if(slim) beside.Add(new[]{z-len/2,z+nose}); block=z+nose+0.5; last=i*3; z+=len+gap; }
    var p=Deck.Places(men,-6.3,block,11.3,0.6,beside); double near=9; int inFront=0;
    for(int i=0;i<p.Count;i++){ if(p[i].Z>=block-0.01) inFront++; for(int j=0;j<i;j++) near=Math.Min(near,Math.Sqrt(Math.Pow(p[i].X-p[j].X,2)+Math.Pow(p[i].Z-p[j].Z,2))); }
    Ok(p.Count==men&&near>0.595&&p[men-1].Z<11.33,name+": "+men+" men stand, "+inFront+" ahead of the vehicles, nearest two "+near.ToString("0.00")+" m, last at "+p[men-1].Z.ToString("0.0")+" m");
    if(land) return;
    double lip=-11.7, walk=cars>0?3:1.8; var d=new double[men]; var lane=new int[men]; for(int i=0;i<men;i++){ d[i]=p[i].Z-lip; lane[i]=p[i].Lane; }
    double t0=cars>0?last:-d[0]/walk; var o=Drop.Exits(d,lane,t0,walk,0.4,0.08); bool ok=true; var of=new double[5]; for(int i=0;i<5;i++) of[i]=-99;
    for(int i=0;i<men;i++){ if(o[i]-d[i]/walk<t0-1e-9) ok=false; if(i>0&&o[i]-o[i-1]<0.0799) ok=false; if(o[i]-of[lane[i]]<0.3999) ok=false; of[lane[i]]=o[i]; }
    // nobody walks through the man ahead of him in his file: still behind him whenever both are on the way
    for(int i=0;i<men;i++) for(int j=0;j<i;j++) if(lane[i]==lane[j]) for(double t=t0;t<o[j];t+=0.1){ double a=Math.Min(d[i],(o[i]-t)*walk), b=Math.Min(d[j],(o[j]-t)*walk); if(a-b<0.5) { ok=false; } }
    var outs=new double[cars+men]; var car=new bool[cars+men]; for(int i=0;i<cars;i++){ outs[i]=i*3; car[i]=true; } for(int i=0;i<men;i++) outs[cars+i]=o[i];
    double l,m; Drop.Line(outs,car,97,600,out l,out m); Ok(ok,name+": last one out after "+o[men-1].ToString("0.0")+" s, they come down over "+l.ToString("0")+" m");
  }
  static void Fits(string name,int want,int n,double back=0,double nose=0,double over=0,double slim=0,double tons=0,double crew=0){
    var c=new System.Collections.Generic.List<double[]>(); for(int i=0;i<n;i++) c.Add(new[]{back,nose,over,slim,tons,crew}); int got=Deck.Squads(c); Ok(got==want,"room with "+name+": "+got+" squads"+(got==want?"":", expected "+want)); }
  static void Falls(string name,int want,double gap,int n=0,double len=0,double nose=0,double slim=0,double tons=0,double crew=0){
    var c=new System.Collections.Generic.List<double[]>(); for(int i=0;i<n;i++) c.Add(new[]{len,nose,slim,tons,crew}); int got=Deck.DropSquads(c,gap); Ok(got==want,"parachute load, room with "+name+": "+got+" squads"+(got==want?"":", expected "+want)); }
  static System.Collections.Generic.List<double[]> Cars(int n,params double[] c){ var l=new System.Collections.Generic.List<double[]>(); for(int i=0;i<n;i++) l.Add(c); return l; }
  static void Inside(string name,int men,double block,System.Collections.Generic.List<double[]> beside){ var h=Room.C130H; var p=Deck.Places(men,h.First,block,h.Front,0.6,beside,h); double near=9,wide=0,front=-9; int lanes=0;
    for(int i=0;i<p.Count;i++){ wide=Math.Max(wide,Math.Abs(p[i].X)); front=Math.Max(front,p[i].Z); lanes=Math.Max(lanes,p[i].Lane); for(int j=0;j<i;j++) near=Math.Min(near,Math.Sqrt(Math.Pow(p[i].X-p[j].X,2)+Math.Pow(p[i].Z-p[j].Z,2))); }
    Ok(p.Count==men&&wide<1.4&&front<h.Front+0.03&&near>0.5&&lanes<4,"C-130H, "+name+": "+men+" men stand, nearest two "+near.ToString("0.00")+" m, last at "+front.ToString("0.0")+" m"); }
  static void Hold(string name,int want,int x,int n,double back=0,double nose=0,double slim=0,double tons=0,double crew=0){ var h=Room.C130H; var c=Cars(n,back,nose,0,slim,tons,crew); int got=Deck.Squads(c,h);
    Ok(got==want,"C-130H, room with "+name+": "+got+" squads"+(got==want?"":", expected "+want)); double z=h.First; var b=new System.Collections.Generic.List<double[]>(); for(int i=0;i<n;i++){ if(slim>0) b.Add(new[]{z,z+nose-back}); z+=nose-back+0.3; } Inside(name,Math.Max(0,got)*8,n>0?z+0.2:h.First,b); }
  static void Hull(string name,int want,int n,double len=0,double nose=0,double slim=0,double tons=0,double crew=0){ var h=Room.C130H; var c=Cars(n,len,nose,slim,tons,crew); int got=Deck.DropSquads(c,0.15,h);
    Ok(got==want,"C-130H, parachute load, room with "+name+": "+got+" squads"+(got==want?"":", expected "+want)); double z=h.FirstCar,block=h.First; var b=new System.Collections.Generic.List<double[]>(); for(int i=0;i<n;i++){ if(slim>0) b.Add(new[]{z-len/2,z+nose}); block=z+nose+0.5; z+=len+0.15; } Inside(name+" (drop)",Math.Max(0,got)*8,block,b); }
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
    Full("Paradrop",0,0,0,0,false,120,0,false); Full("3 BMD-1",3,5.4,0.4,2.72,true,64,-4.2,false); Full("3 BMD-2",3,5.41,0.4,3.28,true,56,-4.2,false); Full("2 BMD-4M",2,6.16,0.15,3.8,false,40,-4.2,false); Full("2 BMP-1",2,6.75,0.15,3.39,false,40,-4.2,false);
    Full("2 BTR-ZD and a BTR-D",3,5.88,0.15,2.93,true,56,-4.2,false); Full("3 BTR-D",3,5.88,0.15,2.93,true,56,-4.2,false); Full("3 2S9",3,6.02,0.15,3.01,true,56,-4.2,false);
    Full("land 18 squads",0,0,0,0,false,144,0,true); Full("land 3 SA-9",3,5.65,0.3,2.83,true,57,-6.3+2.83,true); Full("land 2 Ural",2,7.51,0.3,3.76,true,72,-6.3+3.75,true);
    Full("land 2 PT-76",2,7.65,0.3,3.83,false,24,-7.2+3.83,true); Full("land 2 BMD-4M",2,6.93,0.3,3.47,false,32,-7.09+3.47,true); Full("land 2 BMP-1",2,6.81,0.3,3.41,false,24,-6.3+3.41,true); Full("land 2 BTR-90",2,7.8,0.3,3.9,false,8,-6.3+3.9,true);
    { double ln,mid; Drop.Line(new double[]{0,1,2},new bool[3],97,600,out ln,out mid); Ok(Math.Abs(ln-194)<1e-6&&Math.Abs(mid-Drop.Green(194,Drop.Throw(Kind.Man,97,600)))<1e-6,"a load of men only: the same line as before"); }
    // what fits by itself against the loads that were worked out by hand
    Fits("18 squads",18,0); Fits("3 SA-9",7,3,-2.5,3.15,0,1,7,3); Fits("2 Ural",9,2,-3.87,3.63,0,1,8.4,2); Fits("2 PT-76",3,2,-3.45,4.2,0.9,0,14,3); Fits("2 BMD-4M",4,2,-3.13,3.8,0.79,0,13.5,7);
    Fits("2 BMP-1",3,2,-3.42,3.39,0,0,13,11); Fits("2 BMP-2",3,2,-3.36,3.36,0,0,14.3,11); Fits("2 BTR-90",1,2,-3.84,3.96,0,0,21,11);
    Fits("1 T-54",11,1,-3.27,5.86,2.8,0,36,4); Fits("2 T-54: too heavy",-1,2,-3.27,5.86,2.8,0,36,4); Full("land a T-54",1,9.13,0.3,3.33,false,88,-9.1+5.8,true);
    Falls("nobody else",15,0.15); Falls("3 BMD-1",8,0.4,3,5.4,2.72,1,7.5,7); Falls("3 BMD-2",7,0.4,3,5.41,3.28,1,8.2,7); Falls("2 BMD-4M",5,0.15,2,6.16,3.8,0,13.5,7); Falls("2 BMP-1",5,0.15,2,6.75,3.39,0,13.2,11);
    Falls("3 BTR-D",7,0.15,3,5.88,2.93,1,8,11); Falls("3 2S9",7,0.15,3,6.02,3.01,1,8.7,4); Falls("3 BMD-4",0,0.15,3,5.92,3.8,0,13.6,7); Falls("2 T-54: too heavy",-1,0.15,2,6.33,5.86,0,36,4);
    // our C-130H (Room.C130H): what fits, and that everybody has a place inside its narrower hold
    Hold("nobody else, to land",10,64,0); Hold("2 HMMWV, to land",5,88,2,-2.3,2.3,1,3.2,4); Hold("an M113, to land",5,88,1,-2.45,2.45,0,10.4,3);
    Hull("2 HMMWV",6,2,4.6,2.3,1,3.2,4); Hull("an M113",5,1,4.9,2.45,0,10.4,3); Hull("nobody else",8,0);
    Console.WriteLine(bad==0?"ALL PASS":bad+" FAILED"); return bad; } }
