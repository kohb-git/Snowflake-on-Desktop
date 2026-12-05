using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WinterDesktop
{
    internal sealed class WarmSeasons
    {
        private struct Seed { internal double X,Y,Phase,Speed; }
        private struct Plant { internal float X,Born,Height; internal int Kind; }
        private sealed class Flight {
            internal float Clock,Remaining,Wait=45;
            internal readonly Seed[] Seeds=new Seed[250];
            internal readonly List<Plant> Bed=new List<Plant>();
            internal Flight(Random random){
                for(int i=0;i<Seeds.Length;i++)Seeds[i]=new Seed {X=random.NextDouble(),Y=random.NextDouble(),
                    Phase=random.NextDouble()*Math.PI*2,Speed=random.NextDouble()};
            }
        }
        private readonly Random random=new Random();
        private static int Count(int width,int density){return Math.Min(125,12+width/22)*density/100;}
        private static float AirX(Seed seed,Rectangle a,double t,double wind,bool spring){
            return a.Left+(float)(Fraction(seed.X+t*(wind+(spring?13:3)*(0.5+seed.Speed))/a.Width)*a.Width);
        }
        private void Land(Flight f,Rectangle a,float x){
            if(x<a.Left || x>=a.Right)return;
            if(f.Bed.Count>=Math.Max(12,Math.Min(180,a.Width/8)))f.Bed.RemoveAt(0);
            bool bloom=random.Next(3)==0 && !f.Bed.Exists(p=>p.Kind!=0 && Math.Abs(p.X-x)<20);
            f.Bed.Add(new Plant {X=x,Born=f.Clock,Height=9+random.Next(10),Kind=bloom?1+random.Next(2):0});
        }
        private static void DrawBed(Graphics g,Flight f,Rectangle a){
            foreach(var plant in f.Bed){
                float x=plant.X,y=a.Bottom-2;
                g.FillEllipse(Brushes.OliveDrab,x-4,y-2,8,3);
                float growth=Math.Min(1,Math.Max(0,(f.Clock-plant.Born-1)/5));
                if(plant.Kind==0 || growth<=0)continue;
                float top=y-growth*plant.Height;
                g.DrawLine(Pens.SeaGreen,x,y,x+2,top);
                g.FillEllipse(Brushes.ForestGreen,x-3,(y+top)/2,5,2);
                if(growth<0.6f)continue;
                float r=(growth-0.6f)*8;
                if(plant.Kind==1){
                    for(int j=0;j<7;j++){
                        double angle=j*Math.PI*2/7;
                        g.FillEllipse(Brushes.Ivory,x+2+(float)Math.Cos(angle)*r-1.6f,top+(float)Math.Sin(angle)*r-1.6f,3.2f,3.2f);
                    }
                } else g.FillEllipse(Brushes.Gold,x+2-r,top-r,2*r,2*r);
                g.FillEllipse(Brushes.Goldenrod,x+0.5f,top-1.5f,3,3);
            }
        }
        private readonly Dictionary<ScreenArea,Flight> screens=new Dictionary<ScreenArea,Flight>();
        private int season;
        internal void SetSeason(int next){
            if(next==season)return;
            Clear();
            season=next;
        }
        internal void Clear(){screens.Clear();}
        private Flight Get(ScreenArea s){
            Flight f;
            if(!screens.TryGetValue(s,out f))screens.Add(s,f=new Flight(random));
            return f;
        }
        internal bool Available(ScreenArea s){return Get(s).Remaining<=0;}
        internal void Start(ScreenArea s){Get(s).Remaining=9;}
        internal void Step(World w,float dt){
            SetSeason(w.Display.Season);
            foreach(var s in w.Screens){
                if(!w.Display.SnowOn(s.Id) || w.FullScreenCovers.Exists(r=>r.Contains(s.SnowArea)))continue;
                var f=Get(s);float previous=f.Clock; f.Clock+=dt;
                var area=s.SnowArea;
                if(season==1 && area.Height>0 && area.Width>0){
                    for(int i=0;i<Count(area.Width,w.Display.PetalDensity);i++){
                        var seed=f.Seeds[i];
                        double rate=(24+18*seed.Speed)/area.Height;
                        if(Math.Floor(seed.Y+previous*rate)==Math.Floor(seed.Y+f.Clock*rate))continue;
                        float x=AirX(seed,area,f.Clock,(50-w.Display.WindPosition)*0.65,true)
                            +(float)Math.Sin(f.Clock*1.6+seed.Phase)*12;
                        Land(f,area,x);
                    }
                }
                if(f.Remaining>0){f.Remaining=Math.Max(0,f.Remaining-dt);f.Wait=65;}
                else if((f.Wait-=dt)<=0)Start(s);
            }
        }
        private static double Fraction(double v){return v-Math.Floor(v);}
        internal void Draw(Graphics g,World w){
            foreach(var s in w.Screens){
                if(!w.Display.SnowOn(s.Id))continue;
                var a=s.SnowArea;
                if(a.Width<=0 || a.Height<=0)continue;
                var state=g.Save();
                g.SetClip(a,CombineMode.Intersect);
                foreach(var rect in w.WindowCovers)g.ExcludeClip(rect);
                var f=Get(s); double t=f.Clock;
                double eventWeight=f.Remaining>0?Math.Sin(Math.PI*f.Remaining/9):0;
                bool spring=w.Display.Season==1;
                int density=spring?w.Display.PetalDensity:w.Display.FireflyDensity;
                int count=Count(a.Width,density); if(spring)DrawBed(g,f,a);
                using(var brush=new SolidBrush(Color.White)){
                    for(int i=0;i<count;i++){
                        var seed=f.Seeds[i]; double phase=seed.Phase, wind=(50-w.Display.WindPosition)*0.65;
                        float x=AirX(seed,a,t,wind,spring);
                        float y;
                        if(spring){
                            y=a.Top+(float)(Fraction(seed.Y+t*(24+18*seed.Speed)/a.Height)*a.Height);
                            x+=(float)(Math.Sin(t*1.6+phase)*12+eventWeight*45*Math.Sin(phase+t*2));
                            y-=(float)(eventWeight*(40+30*Math.Cos(phase+t*2)));
                            var petal=g.Save();g.TranslateTransform(x,y);g.RotateTransform((float)(55*Math.Sin(t+phase)+eventWeight*120));
                            brush.Color=i%3==0?Color.YellowGreen:i%2==0?Color.LightPink:Color.MistyRose;
                            g.FillEllipse(brush,-4,-2,8,4);g.Restore(petal);
                        }else{
                            x+=(float)((10+16*seed.Speed)*Math.Sin(t*(0.4+seed.Speed*0.4)+phase));
                            y=a.Top+a.Height*(float)(0.18+0.69*seed.Y)+10*(float)Math.Cos(t*(0.3+seed.Speed*0.35)+phase);
                            x+=(float)(eventWeight*(a.Left+a.Width*0.5+45*Math.Cos(t+phase)-x));
                            y+=(float)(eventWeight*(a.Top+a.Height*0.55+22*Math.Sin(t+phase)-y));
                            int glow=(int)(140+100*Math.Sin(t*2+phase*(1-eventWeight)));
                            brush.Color=Color.FromArgb(glow/6,240,215,100);g.FillEllipse(brush,x-5,y-5,10,10);
                            brush.Color=Color.FromArgb(glow,255,240,148);g.FillEllipse(brush,x-2,y-2,4,4);
                        }
                    }
                }
                g.Restore(state);
            }
        }
    }
}
