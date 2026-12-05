using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WinterDesktop
{
    internal static class AutumnLeaf
    {
        private static readonly GraphicsPath Birch=BirchShape();
        private static readonly GraphicsPath Maple=MapleShape();
        private static readonly Color[] Tones={Color.Peru,Color.Goldenrod,Color.Chocolate,Color.IndianRed};
        internal static int ColorCount { get { return Tones.Length; } }
        private static GraphicsPath BirchShape(){
            var p=new GraphicsPath();
            p.AddBezier(-7,0,-6,-5,1,-6,9,-2);
            p.AddBezier(9,-2,4,0,1,7,-7,0);
            p.CloseFigure();return p;
        }
        private static GraphicsPath MapleShape(){
            var p=new GraphicsPath();
            p.AddPolygon(new[]{new PointF(-6,0),new PointF(-8,-4),new PointF(-5,-4),new PointF(-6,-8),
                new PointF(-1,-5),new PointF(0,-7),new PointF(2,-3),new PointF(5,-5),new PointF(5,-3),
                new PointF(10,-2),new PointF(6,1),new PointF(7,3),new PointF(2,3),new PointF(2,6),
                new PointF(0,5),new PointF(-3,9),new PointF(-4,5),new PointF(-7,6)});
            return p;
        }
        internal static void Draw(Graphics g,float x,float y,double phase,double time,int color,bool settled,bool blown,int opacity){
            double swing=time*(blown?7:1.55)+phase;
            float scale=0.79f+0.07f*(float)(phase%5);
            float angle=settled?(float)Math.Sin(phase)*17:blown?(float)(swing*57.3%360):(float)(Math.Sin(swing)*54+Math.Cos(phase)*17);
            float face=settled?0.48f:0.21f+0.79f*(float)Math.Abs(Math.Cos(swing*1.28+phase));
            var state=g.Save();
            g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(scale,scale*face);
            using(var body=new SolidBrush(Color.FromArgb(opacity,Tones[color])))
            using(var vein=new Pen(Color.FromArgb(opacity,104,62,33),0.85f)){
                g.FillPath(body,color%2==0?Maple:Birch);
                g.DrawLine(vein,-10,1,-6,0);g.DrawLine(vein,-6,0,7,-1.5f);
                g.DrawLine(vein,-2,-0.5f,0,-3.5f);g.DrawLine(vein,-3,0,-1,3.2f);
            }
            g.Restore(state);
        }
    }
}
