using System;
using System.Collections.Generic;
using System.Drawing;

namespace WinterDesktop
{
    internal sealed class AutumnScene
    {
        private sealed class Leaf
        {
            internal float X, Y, Phase, Speed;
            internal int Color;
            internal bool Settled;
            internal float GustSpeed, Rise;
        }
        private sealed class Lane
        {
            internal readonly List<Leaf> Leaves = new List<Leaf>();
            internal float Spawn, WorkerX, Wait;
            internal bool Sweeping;
        }
        private readonly Dictionary<ScreenArea,Lane> lanes = new Dictionary<ScreenArea,Lane>();
        private readonly Random random = new Random(194);
        internal void Clear() { lanes.Clear(); }

        internal bool CanStart(ScreenArea screen){
            Lane lane;
            return !lanes.TryGetValue(screen,out lane) || !lane.Sweeping;
        }
        internal void Demonstrate(ScreenArea screen){
            Lane lane;
            if(!lanes.TryGetValue(screen,out lane))lanes.Add(screen,lane=new Lane());
            if(lane.Sweeping)return;
            var area=screen.SnowArea;
            for(int i=0;i<24 && lane.Leaves.Count<600;i++){
                lane.Leaves.Add(new Leaf {X=area.Left+area.Width*(0.1f+i/48f),Y=area.Bottom-3,
                    Phase=random.Next(7),Color=random.Next(AutumnLeaf.ColorCount),Settled=true});
            }
            lane.WorkerX=area.Left-32;lane.Sweeping=true;
        }
        internal void Step(World world, float dt)
        {
            foreach (var screen in world.Screens){
                var area=screen.SnowArea;
                if (!world.Display.SnowOn(screen.Id) || area.Width<=0 || area.Height<=0) continue;
                Lane lane;
                if (!lanes.TryGetValue(screen,out lane)) lanes.Add(screen,lane=new Lane());
                float rate=Math.Min(18,area.Width/240f)*world.Display.LeafIntensity/100f;
                lane.Spawn+=rate*dt;
                while(lane.Spawn>=1){
                    lane.Spawn--;
                    if(lane.Leaves.Count>=600) continue;
                    lane.Leaves.Add(new Leaf { X=area.Left+(float)random.NextDouble()*area.Width,
                        Y=area.Top-5, Phase=(float)random.NextDouble()*6.28f, Speed=43+random.Next(42), Color=random.Next(AutumnLeaf.ColorCount) });
                }
                int settled=0;
                for(int i=lane.Leaves.Count-1;i>=0;i--){
                    var leaf=lane.Leaves[i];
                    if(leaf.GustSpeed>0){
                        leaf.X+=leaf.GustSpeed*dt;
                        leaf.Rise+=140*dt;
                        leaf.Y+=leaf.Rise*dt;
                        if(leaf.Y>=area.Bottom-3){
                            leaf.Y=area.Bottom-3;leaf.Rise=-36-random.Next(27);
                        }
                        if(leaf.X>area.Right+6)lane.Leaves.RemoveAt(i);
                        continue;
                    }
                    if(leaf.Settled){
                        if(!world.Display.LeafPiles){
                            lane.Leaves.RemoveAt(i); continue;
                        }
                        float distance=leaf.X-lane.WorkerX;
                        if(lane.Sweeping && distance>=0 && distance<=54){
                            leaf.Settled=false;leaf.GustSpeed=115+random.Next(65);
                            leaf.Rise=-65-random.Next(40);
                        } else settled++;
                    } else {
                        double t=world.AnimationTime;
                        leaf.X+=(float)((50-world.Display.WindPosition)*1.7+21*Math.Sin(t*0.43)+27*Math.Sin(t*1.55+leaf.Phase))*dt;
                        leaf.Y+=leaf.Speed*(0.78f+0.22f*(float)Math.Sin(t*3.1+2*leaf.Phase))*dt;
                        if(leaf.X<area.Left) leaf.X+=area.Width;
                        if(leaf.X>=area.Right) leaf.X-=area.Width;
                        if(leaf.Y>=area.Bottom-3){
                            if(!world.Display.LeafPiles){ lane.Leaves.RemoveAt(i); continue; }
                            leaf.Settled=true;
                            int nearby=0;
                            foreach(var other in lane.Leaves)
                                if(other!=leaf && other.Settled && Math.Abs(other.X-leaf.X)<7) nearby++;
                            leaf.Y=area.Bottom-2-Math.Min(12,nearby)*1.6f;
                        }
                    }
                }
                if(lane.Sweeping){
                    lane.WorkerX+=63*dt;
                    if(lane.WorkerX>area.Right+26){lane.Sweeping=false;lane.Wait=0;}
                } else if(settled>=12){
                    lane.Wait+=dt;
                    if(lane.Wait>=8){ lane.Sweeping=true; lane.WorkerX=area.Left-28; }
                }
            }
        }
        internal void Draw(Graphics g, World world)
        {
            foreach(var pair in lanes){
                var screen=pair.Key;
                if(!world.Display.SnowOn(screen.Id)) continue;
                var state=g.Save();
                g.SetClip(screen.SnowArea,System.Drawing.Drawing2D.CombineMode.Intersect);
                foreach(var cover in world.WindowCovers) g.ExcludeClip(cover);
                foreach(var leaf in pair.Value.Leaves){
                    AutumnLeaf.Draw(g,leaf.X,leaf.Y,leaf.Phase,world.AnimationTime,leaf.Color,leaf.Settled,leaf.GustSpeed>0,255);
                }
                if(pair.Value.Sweeping){
                    float x=pair.Value.WorkerX,y=screen.SnowArea.Bottom;
                    float stride=(float)Math.Sin((x-screen.SnowArea.Left)*0.13);
                    float bob=Math.Abs(stride)*1.5f;
                    using(var pants=new Pen(Color.FromArgb(57,66,79),3))
                    using(var nozzle=new Pen(Color.SlateGray,4)){
                        g.DrawLine(pants,x-2,y-13-bob,x-2-stride*5,y-2);
                        g.DrawLine(pants,x+2,y-13-bob,x+2+stride*5,y-2);
                        g.FillRectangle(Brushes.Black,x-3-stride*5,y-3,6,3);
                        g.FillRectangle(Brushes.Black,x+1+stride*5,y-3,6,3);
                        y-=bob;
                        g.FillEllipse(Brushes.DarkSlateGray,x-9,y-24,8,12);
                        g.FillRectangle(Brushes.DarkOrange,x-4,y-24,9,13);
                        g.FillRectangle(Brushes.LightYellow,x-4,y-17,9,2);
                        g.FillEllipse(Brushes.Wheat,x-2,y-32,8,9);
                        g.FillRectangle(Brushes.DarkOliveGreen,x-3,y-33,11,3);
                        g.DrawLine(nozzle,x+11,y-15,x+26,y-6);
                        g.FillEllipse(Brushes.OrangeRed,x+5,y-20,12,10);
                        g.DrawLine(Pens.Wheat,x+3,y-21,x+10,y-18);
                    }
                }
                g.Restore(state);
            }
        }
    }
}
