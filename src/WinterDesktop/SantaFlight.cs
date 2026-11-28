using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WinterDesktop
{
    internal sealed class SantaFlight
    {
        private const float GiftScale=1.65f, TeamScale=1.6f, FlightSeconds=8f, OpenDelay=0.55f;
        private static readonly Brush[] confetti={Brushes.Gold,Brushes.DeepSkyBlue,Brushes.HotPink,Brushes.SpringGreen};
        private sealed class Present { internal float X,Y,Vx,Vy,Rest,Angle,Spin,Scale,Gravity,Delay; internal Surface Shelf; internal Rectangle ShelfBounds; internal float ImpactDepth,OpeningAge; internal bool Opening; internal int Color; }
        private readonly List<Present> gifts=new List<Present>();
        private readonly Random random=new Random();
        private static readonly Brush[] wrapping={Brushes.Crimson,Brushes.SeaGreen,Brushes.RoyalBlue};
        private struct Spark { internal float X,Y,Vx,Vy,Age,Life; }
        private readonly List<Spark> trail=new List<Spark>();
        private float emission;
        private ScreenArea screen;
        private float wait=150, x, y, elapsed, nextDrop;
        private bool flying;
        private float lastThrow, sleighSpeedY, stretch, stretchSpeed;
        private readonly float[] deerY=new float[4], deerSpeedY=new float[4];
        private const float FirstDeer=39, Spacing=35;
        private float DeerX(int i) { return FirstDeer+i*Spacing+stretch; }
        private void MoveTeam(float dt,float height){
            // Small integration steps keep the springs stable at low frame rates.
            int steps=Math.Max(1,(int)Math.Ceiling(dt*90));
            float h=dt/steps;
            for(int step=0;step<steps;step++){
                float t=elapsed-dt+(step+1)*h;
                float target=Math.Min(28,height*0.075f)*(float)Math.Sin(t*0.75);
                for(int i=3;i>=0;i--){
                    float ahead=i==3 ? target : deerY[i+1];
                    deerSpeedY[i]+=((ahead-deerY[i])*55-12*deerSpeedY[i])*h;
                    deerY[i]+=deerSpeedY[i]*h;
                }
                float towHeight=screen.SnowArea.Top+height*0.22f+deerY[0];
                sleighSpeedY+=((towHeight-y)*22-7*sleighSpeedY)*h;
                y+=sleighSpeedY*h;
                float pull=(float)Math.Sin(t*7)*1.6f+(towHeight-y)*0.14f;
                stretchSpeed+=((pull-stretch)*28-7*stretchSpeed)*h;
                stretch+=stretchSpeed*h;
            }
        }
        private float HarnessY(int i){
            float baseline=screen.SnowArea.Top+screen.SnowArea.Height*0.22f;
            return -7-i*4+(baseline+deerY[i]-y)/TeamScale+2*(float)Math.Sin(elapsed*7+i*1.8);
        }
        private float Reach {
            get {
                var area=screen.SnowArea;
                float until=(area.Left+nextDrop*area.Width-x)*FlightSeconds/(area.Width+250*TeamScale);
                return nextDrop<0.9f ? Math.Max(0,1-Math.Max(0,until)/0.34f) : 0;
            }
        }
        private float Swing { get { return Math.Max(0,1-(elapsed-lastThrow)/0.34f); } }
        private float HandX { get { return -5-10*Reach+9*Swing; } }
        private float HandY { get { return -8+2*Reach-9*Swing; } }
        internal bool Available(World w, ScreenArea s){
            return s.SnowArea.Width>0 && s.SnowArea.Height>0 && w.Display.SnowOn(s.Id) &&
                !w.FullScreenCovers.Exists(r=>r.Contains(s.SnowArea));
        }
        internal bool Busy { get { return screen!=null; } }
        internal void Reset(){
            screen=null; flying=false; gifts.Clear(); trail.Clear(); emission=0; wait=150+random.Next(120);
        }
        internal void Start(ScreenArea target){
            if(Busy || target==null)return;
            screen=target; flying=true; elapsed=0; lastThrow=-1; nextDrop=0.13f;
            Array.Clear(deerY,0,4); Array.Clear(deerSpeedY,0,4); sleighSpeedY=stretch=stretchSpeed=0;
            x=target.SnowArea.Left-185*TeamScale; y=target.SnowArea.Top+target.SnowArea.Height*0.22f;
        }
        internal void Step(World w,float dt){
            if(!Busy){
                wait-=dt;
                if(wait>0)return;
                var choices=w.Screens.FindAll(s=>Available(w,s));
                if(choices.Count==0){ wait=5; return; }
                Start(choices[random.Next(choices.Count)]);
            }
            if(!Available(w,screen)){ Reset(); return; }
            var area=screen.SnowArea;
            if(flying){
                elapsed+=dt;
                x+=(area.Width+250*TeamScale)*dt/FlightSeconds;
                MoveTeam(dt,area.Height);
                emission+=dt*46;
                while(emission>=1){
                    emission--;
                    trail.Add(new Spark{X=x-21*TeamScale,Y=y+4*TeamScale,Vx=-10-random.Next(28),Vy=random.Next(-12,22),
                        Life=0.8f+(float)random.NextDouble()*1.3f});
                }
                if(x>=area.Left+nextDrop*area.Width && nextDrop<0.9f){
                    sleighSpeedY+=6; lastThrow=elapsed; nextDrop+=0.18f;
                    int count=3+random.Next(2);
                    float delay=0;
                    for(int j=0;j<count;j++){
                        gifts.Add(new Present {X=x+HandX*TeamScale,Y=y+HandY*TeamScale,Vx=j==0 ? 50+random.Next(15) : -65+j*29+random.Next(9),
                            Scale=GiftScale*(0.72f+0.60f*(float)random.NextDouble()), Gravity=110+random.Next(121), Delay=delay,
                            Vy=-28-random.Next(32),Angle=random.Next(-25,26),Spin=random.Next(-150,151),Color=(j+random.Next(2))%3});
                        delay+=0.06f+0.08f*(float)random.NextDouble();
                    }

                }
                flying=x<area.Right+65*TeamScale;
            }
            for(int i=trail.Count-1;i>=0;i--){
                var spark=trail[i]; spark.Age+=dt;
                if(spark.Age>=spark.Life){trail.RemoveAt(i);continue;}
                spark.X+=spark.Vx*dt; spark.Y+=spark.Vy*dt; trail[i]=spark;
            }
            var ground=w.Plows.Find(plow=>plow.Screen==screen);
            for(int i=gifts.Count-1;i>=0;i--){
                var gift=gifts[i];
                if(gift.Opening){
                    gift.OpeningAge+=dt;
                    if(gift.OpeningAge>=1.7f){ gifts.RemoveAt(i); continue; }
                }
                float fallTime=dt;
                if(gift.Delay>0){
                    fallTime=Math.Max(0,dt-gift.Delay);
                    gift.Delay=Math.Max(0,gift.Delay-dt);
                    gift.X=x+HandX*TeamScale; gift.Y=y+HandY*TeamScale;
                    if(fallTime==0)continue;
                }
                float radius=5*gift.Scale;
                if(gift.Shelf!=null && (!w.Surfaces.Contains(gift.Shelf) ||
                    gift.Shelf.Bounds.Top!=gift.ShelfBounds.Top || !gift.Shelf.Supports(gift.X,6*gift.Scale))){
                    gift.Shelf=null; gift.Rest=0; gift.Vy=0; gift.Vx=0; gift.ImpactDepth=0;
                }
                float previousY=gift.Y, previousX=gift.X;
                if(gift.Rest==0){
                    gift.X+=gift.Vx*fallTime;
                    gift.Angle+=gift.Spin*fallTime;
                    gift.Vy+=gift.Gravity*fallTime;
                    gift.Y+=gift.Vy*fallTime;
                }
                Surface support=gift.Shelf ?? (ground==null ? null : ground.Ground);
                float floor=(support==null ? area.Bottom : support.Top(gift.X))-radius-1;
                if(gift.Rest==0 && gift.Y>previousY){
                    foreach(var surface in w.Surfaces){
                        if(surface.Ground || gift.X<surface.Bounds.Left || gift.X>surface.Bounds.Right)continue;
                        float hitY=surface.Top(gift.X)-radius-1;
                        if(hitY>=floor || previousY>hitY || gift.Y<hitY)continue;
                        float hitX=previousX+(gift.X-previousX)*(hitY-previousY)/(gift.Y-previousY);
                        if(!area.Contains((int)hitX,(int)(hitY+radius)) ||
                            !surface.Supports(hitX,6*gift.Scale) || !surface.Supports(gift.X,6*gift.Scale))continue;
                        floor=hitY; support=surface;
                    }
                    if(support!=null && !support.Ground){
                        gift.Shelf=support; gift.ShelfBounds=support.Bounds;
                    }
                }
                float depth=support==null ? 0 : support.HeightAt(gift.X);
                if(gift.Rest>0 || (gift.Vy>=0 && gift.Y>=floor)){
                    if(gift.Rest==0)gift.ImpactDepth=depth;
                    gift.Rest+=dt;
                    float settle=Math.Min(1,gift.Rest*6);
                    gift.Y=floor+Math.Min(depth,radius*gift.Scale*0.22f)*settle;
                    float slope=depth>0 ? support.HeightAt(gift.X-radius)-support.HeightAt(gift.X+radius) : 0;
                    gift.Angle=Math.Max(-20,Math.Min(20,slope*2+Math.Sign(gift.Spin)*Math.Min(depth,gift.Scale*3)))*settle;
                    if(gift.Rest>=OpenDelay)gift.Opening=true;
                }
            }
            if(!flying && gifts.Count==0 && trail.Count==0)Reset();
        }
        // Cubic outlines are shared by all frames of the animation.
        private static GraphicsPath Outline(params float[] coordinates){
            var points=new PointF[coordinates.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=new PointF(coordinates[2*i],coordinates[2*i+1]);
            var path=new GraphicsPath();
            path.AddBeziers(points); path.CloseFigure(); return path;
        }
        private static readonly GraphicsPath Cap=Outline(-10,-22, -11,-28,-15,-25,-16,-21,
            -19,-29,-12,-32,-7,-31, -2,-31,1,-27,3,-23, -1,-25,-7,-25,-10,-22);
        private static readonly GraphicsPath Beard=Outline(-8,-20, -6,-16,-3,-16,-1,-18,
            1,-19,3,-17,5,-17, 4,-15,2,-15,2,-14, 3,-12,2,-10,1,-8,
            -5,-10,-9,-13,-8,-20);
        private static readonly GraphicsPath DeerBody=Outline(-8,-3, -8,-8,-4,-9,1,-8,
            6,-7,9,-8,12,-14, 12,-16,11,-18,12,-19, 15,-19,16,-17,16,-16,
            18,-16,20,-15,22,-14, 22,-12,20,-12,17,-12, 14,-12,14,-6,11,-2,
            9,1,6,1,3,0, 0,-1,-2,2,-5,2, -8,1,-9,-1,-8,-3);
        private static void Leg(Graphics g,Pen pen,float hip,float phase,bool hind){
            float swing=(float)Math.Sin(phase);
            float knee=hip+(hind?2:-1)+3*swing;
            float hoof=knee+(hind?-4:3)+4*swing;
            float height=7+2*(float)Math.Cos(phase);
            g.DrawBezier(pen,hip,-2,hip,0,knee,1,knee,3);
            g.DrawLine(pen,knee,3,hoof,height);
            g.DrawLine(pen,hoof,height,hoof-1.5f,height+0.5f);
        }
        private static void DrawDeer(Graphics g,float phase,bool leader){
            using(var far=new Pen(Color.FromArgb(79,50,41),1.4f))
            using(var near=new Pen(Color.FromArgb(152,95,58),1.6f))
            using(var antler=new Pen(Color.Wheat,1.1f)){
                Leg(g,far,-4,phase+2,true); Leg(g,far,8,phase+3,false);
                g.FillPath(Brushes.Sienna,DeerBody);
                g.DrawBezier(Pens.BurlyWood,-7,-5,-10,-6,-11,-7,-11,-8);
                Leg(g,near,-5,phase,true); Leg(g,near,9,phase+1.1f,false);
                g.FillEllipse(Brushes.Peru,9,-20,5,3);
                g.DrawBezier(antler,14,-18,13,-24,8,-22,6,-28);
                g.DrawLine(antler,10,-23,10,-27);
                g.DrawLine(antler,8,-25,4,-26);
                g.DrawBezier(antler,15,-18,17,-23,14,-24,15,-28);
                g.DrawLine(antler,16,-23,19,-26);
                g.DrawLine(Pens.Goldenrod,8,-8,12,-5);
                g.FillEllipse(Brushes.Gold,10,-5,2,2);
                g.FillEllipse(Brushes.Black,15,-16,1.4f,1.4f);
                g.FillEllipse(leader?Brushes.OrangeRed:Brushes.DarkSlateGray,20,-15,2.8f,2.2f);
            }
        }
        internal void Draw(Graphics g,World w){
            if(!Busy || !Available(w,screen))return;
            var state=g.Save();
            g.SetClip(screen.SnowArea,CombineMode.Intersect);
            foreach(var window in w.WindowCovers)g.ExcludeClip(window);
            using(var glow=new SolidBrush(Color.White)){
                foreach(var spark in trail){
                    float fade=1-spark.Age/spark.Life;
                    float twinkle=0.65f+0.35f*(float)Math.Cos(spark.Life*31+spark.Age*10);
                    glow.Color=Color.FromArgb((int)(60*fade),104,185,255);
                    g.FillEllipse(glow,spark.X-2,spark.Y-2,4,4);
                    glow.Color=Color.FromArgb((int)(248*fade*twinkle),219,245,255);
                    g.FillRectangle(glow,spark.X-1,spark.Y,3,1);
                    g.FillRectangle(glow,spark.X,spark.Y-1,1,3);
                }
            }
            foreach(var gift in gifts){
                if(gift.Delay>0)continue;
                if(gift.ImpactDepth>0.5f && gift.Rest<0.42f){
                    for(int i=0;i<(int)(3*gift.Scale);i++){
                        float age=gift.Rest;
                        float dx=(i%2==0 ? -1 : 1)*(5*gift.Scale+(17+i*5)*age);
                        float dy=5*gift.Scale-(28+i%3*12)*age+64*age*age;
                        float size=(1-age/0.42f)*gift.Scale;
                        g.FillEllipse(Brushes.WhiteSmoke,gift.X+dx,gift.Y+dy,size,size);
                    }
                }
                var local=g.Save(); g.TranslateTransform(gift.X,gift.Y); g.RotateTransform(gift.Angle);
                g.ScaleTransform(gift.Scale,gift.Scale);
                float opened=gift.OpeningAge;
                float burst=Math.Max(0,opened-0.10f);
                if(burst>0 && burst<1.2f){
                    for(int k=0;k<12;k++){
                        double phase=k*2.4+gift.Spin;
                        float vx=(float)Math.Cos(phase)*(26+k*2);
                        float vy=-50-(k*17%53);
                        float cy=-6+vy*burst+64*burst*burst;
                        if(cy>4)continue;
                        float cx=vx*burst+2*(float)Math.Sin(phase+burst*10)*burst;
                        float width=1+2*Math.Abs((float)Math.Cos(phase+opened*8));
                        g.FillRectangle(confetti[(k+gift.Color)%confetti.Length],cx,cy,width,2);
                    }
                }
                float scale=Math.Min(1,Math.Max(0,(1.7f-opened)/0.4f));
                if(scale>0){
                    g.TranslateTransform(0,5*(1-scale));
                    float anticipation=Math.Max(0,Math.Min(1,(gift.Rest-OpenDelay+0.22f)/0.22f));
                    float squash=0.18f*anticipation*(float)Math.Exp(-opened*12);
                    g.TranslateTransform(0,5*scale*squash);
                    g.ScaleTransform(scale*(1+squash*0.35f),scale*(1-squash));
                    g.FillRectangle(wrapping[gift.Color],-6,-4,12,9);
                    g.FillRectangle(Brushes.Gold,-1,-4,2,9);
                    if(opened>0)g.FillEllipse(Brushes.Maroon,-6,-5,12,3);
                    g.DrawLine(Pens.Goldenrod,-6,4,5,4);
                    float progress=Math.Min(1,opened/0.55f);
                    float lift=1-(1-progress)*(1-progress);
                    float arc=4*progress*(1-progress);
                    g.TranslateTransform(-10*lift,-6*lift-10*arc);
                    g.RotateTransform(-50*lift-15*arc);
                    g.FillRectangle(wrapping[gift.Color],-7,-6,14,3);
                    g.FillRectangle(Brushes.Gold,-1,-6,2,3);
                    g.DrawEllipse(Pens.Gold,-5,-9,5,3); g.DrawEllipse(Pens.Gold,0,-9,5,3);
                }
                g.Restore(local);
            }
            if(flying){
                g.TranslateTransform(x,y);
                g.ScaleTransform(TeamScale,TeamScale);
                float fromX=9, fromY=-5;
                for(int i=0;i<4;i++){
                    float toX=DeerX(i)+10, toY=HarnessY(i)-6;
                    float sag=Math.Max(0.5f,3-stretch*1.5f);
                    float span=toX-fromX;
                    g.DrawBezier(Pens.BurlyWood,fromX,fromY,fromX+span/3,fromY+sag,
                        toX-span/3,toY+sag,toX,toY);
                    fromX=toX; fromY=toY;
                }
                g.DrawBezier(Pens.Gold,-24,7,-12,10,12,10,17,2);
                g.FillEllipse(Brushes.SaddleBrown,-23,-13,13,15);
                var santa=g.Save(); g.TranslateTransform(-4*Reach,2*Reach);
                g.FillEllipse(Brushes.Maroon,-13,-14,16,18);
                g.FillEllipse(Brushes.Firebrick,-11,-14,15,17);
                g.FillEllipse(Brushes.Wheat,-6,-24,9,11);
                g.FillEllipse(Brushes.LightSalmon,1,-20,4,3);
                g.FillEllipse(Brushes.MidnightBlue,0,-21,1.3f,1.3f);
                g.FillPath(Brushes.Ivory,Beard);
                g.FillPath(Brushes.Crimson,Cap);
                g.FillEllipse(Brushes.FloralWhite,-18,-23,4,4);
                g.DrawBezier(Pens.Ivory,-9,-22,-7,-25,0,-25,3,-23);
                g.Restore(santa);
                using(var sleeve=new Pen(Color.Firebrick,4))g.DrawLine(sleeve,-5-4*Reach,-12+2*Reach,HandX,HandY);
                g.FillEllipse(Brushes.WhiteSmoke,HandX-2,HandY-2,4,4);
                g.FillPolygon(Brushes.DarkRed,new[]{new Point(-24,-4),new Point(7,-3),new Point(15,-9),new Point(10,4),new Point(-19,4)});
                for(int i=0;i<4;i++){
                    var local=g.Save();

                    g.TranslateTransform(DeerX(i),HarnessY(i));

                    DrawDeer(g,elapsed*7+i*1.8f,i==3);
                    g.Restore(local);
                }
            }
            g.Restore(state);
        }
    }
}
