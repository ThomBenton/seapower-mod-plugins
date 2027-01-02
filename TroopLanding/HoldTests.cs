using System; using System.Collections.Generic;
static class T {
  static int bad;
  static void Fits(string id,string name,int want,int seats,params double[] c){ var l=new List<double[]>(); for(int i=0;i+2<c.Length;i+=3) l.Add(new[]{c[i],c[i+1],c[i+2]}); int got=HoldSize.Of(id).Fit(l,8,seats); bool ok=got==want; if(!ok) bad++; Console.WriteLine((ok?"ok   ":"FAIL ")+id+" with "+name+": "+got+" squads"+(ok?"":", expected "+want)); }
  static int Main(){
    // against the loads that were set by hand
    Fits("sov_mi26","nobody else",4,82); Fits("sov_mi26","BTR-152V1",2,82,6.9,8.6,18); Fits("sov_mi26","2P32 and BRDM-1",0,82,5.6,6,2,5.6,5.6,2); Fits("sov_mi26","2 SA-9",0,82,5.7,7,3,5.7,7,3); Fits("sov_mi26","Ural with S-60",1,82,7.35,13,7);
    Fits("sov_mi6","nobody else",6,65); Fits("sov_mi6","BRDM-1",2,65,5.6,5.6,2); Fits("sov_mi6","SA-9",2,65,5.8,7,3); Fits("sov_mi6","BMD-1",2,65,5.6,7.5,7); Fits("sov_mi6","2 ASU-57",1,65,4.6,3.35,3,4.6,3.35,3); Fits("sov_mi6","BRDM-1 and 2P32",0,65,5.6,5.6,2,5.6,6,2);
    // the limits
    Fits("sov_mi6","BMP-1: too heavy",-1,65,6.74,13.2,11); Fits("sov_mi26","BMP-1",2,82,6.78,13.2,11); Fits("sov_mi26","2 BMP-1: too heavy",-1,82,6.78,13.2,11,6.78,13.2,11); Fits("sov_mi26","T-54: too heavy",-1,82,9.13,36,4); Fits("sov_mi26","2 BTR-D: too long",-1,82,5.9,8,11,5.9,8,11);
    Fits("sov_mi6","BTR-D",2,65,5.88,8,11); Fits("sov_mi6","a few seats",1,12,5.6,5.6,2);
    Console.WriteLine(bad==0?"ALL PASS":bad+" FAILED"); return bad; } }
