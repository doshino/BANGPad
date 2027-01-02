using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace StickLab;
// Native WPF artwork generated from the six approved SVG masters.
internal sealed class ControllerArtwork
{
    readonly Canvas canvas;
    readonly Brush text, muted, panel, control, cyan;
    readonly Dictionary<PadButton,Shape> shapes;
    readonly List<(Ellipse Dot,double X,double Y)> sticks;
    readonly Action<PadButton> select;
    double ox,oy,scale;
    internal readonly Dictionary<PadButton,(Brush? Fill,Brush? Stroke,double Thickness)> Original=new();
    internal ControllerArtwork(Canvas canvas, Brush text, Brush muted, Brush panel, Brush control, Brush cyan, Dictionary<PadButton,Shape> shapes,List<(Ellipse Dot,double X,double Y)> sticks,Action<PadButton> select)
    {this.canvas=canvas;this.text=text;this.muted=muted;this.panel=panel;this.control=control;this.cyan=cyan;this.shapes=shapes;this.sticks=sticks;this.select=select;}
    internal bool Build(string model)
    {
        string m=model.ToLowerInvariant();
        if(m.Contains("dualshock 3")||m.Contains("dualshock3"))DualShock3();
        else if(m.Contains("dualshock 4")||m.Contains("dualshock4"))DualShock4();
        else if(m.Contains("dualsense"))DualSense();
        else if(m.Contains("stadia"))Stadia();
        else if(m.Contains("f310")||m.Contains("logitech"))LogitechF310();
        else if(m.Contains("xbox")||m.Contains("xinput")||m.Contains("switch pro"))XboxOne();
        else return false;
        if(m.Contains("switch pro"))foreach(var child in canvas.Children)if(child is TextBlock t)t.Text=t.Text switch {"A"=>"B","B"=>"A","X"=>"Y","Y"=>"X",_=>t.Text};
        return true;
    }
    void Begin(double x,double y,double s,double height){ox=x;oy=y;scale=s;canvas.Width=500;canvas.Height=height;}
    Brush? Paint(string value)=>value switch {"none"=>null,"#15191e"=>panel,"#11151a"=>control,"#1b2026"=>control,"#29c7df"=>cyan,"#b8c2cd"=>text,"#65717e"=>muted,"#9ca9b6"=>muted,"texture"=>Texture(),_=>muted};
    Brush Texture(){var b=new DrawingBrush(new GeometryDrawing(muted,null,new RectangleGeometry(new Rect(2,2,4,4)))){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,10*scale,10*scale),ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,10,10),Opacity=.45};return b;}
    void Add(Geometry g,string fill,string stroke,double width,PadButton? key,double sx,double sy,double tx,double ty)
    {
        g=g.Clone();g.Transform=new MatrixTransform(sx*scale,0,0,sy*scale,(tx-ox)*scale,(ty-oy)*scale);
        var p=new System.Windows.Shapes.Path{Data=g,Fill=Paint(fill),Stroke=Paint(stroke),StrokeThickness=width*scale,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=key.HasValue,Stretch=Stretch.None};
        if(key is PadButton k){p.Fill??=Brushes.Transparent;shapes[k]=p;Original[k]=(p.Fill,p.Stroke,p.StrokeThickness);p.MouseLeftButtonDown+=(s,e)=>{select(k);e.Handled=true;};}
        canvas.Children.Add(p);
    }
    void Label(string value,double x,double y,double size,double sx,double sy,double tx,double ty){var t=new TextBlock{Text=value,FontSize=size*scale,Foreground=text,IsHitTestVisible=false};t.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));Canvas.SetLeft(t,(x*sx+tx-ox)*scale-t.DesiredSize.Width/2);Canvas.SetTop(t,(y*sy+ty-oy)*scale-t.DesiredSize.Height*.82);canvas.Children.Add(t);}
    void Dot(double x,double y,double r,int layers,double travel){var motion=new TranslateTransform(); for(int i=canvas.Children.Count-layers;i<canvas.Children.Count;i++) canvas.Children[i].RenderTransform=motion; motions.Add((motion,travel*scale)); double px=(x-ox)*scale,py=(y-oy)*scale;var d=new Ellipse{Width=9,Height=9,Fill=cyan,IsHitTestVisible=false};Canvas.SetLeft(d,px-4.5);Canvas.SetTop(d,py-4.5);d.RenderTransform=motion;canvas.Children.Add(d);sticks.Add((d,px,py));}
    readonly List<(TranslateTransform Motion,double Travel)> motions=new();
    internal void MoveSticks(double lx,double ly,double rx,double ry)
    {
        for(int i=0;i<motions.Count;i++)
        {
            double x=i==0?lx:rx,y=i==0?ly:ry;
            x=double.IsFinite(x)?Math.Clamp(x,-1,1):0;
            y=double.IsFinite(y)?Math.Clamp(y,-1,1):0;
            double length=Math.Sqrt(x*x+y*y);
            if(length>1){x/=length;y/=length;}
            var m=motions[i];m.Motion.X=x*m.Travel;m.Motion.Y=y*m.Travel;
        }
    }
    void DualShock3()
    {
        Begin(210, 220, 0.609756098, 314.02439);
        Add(Geometry.Parse("M355 254 Q355 239 400 239 Q445 239 446 254 L438 260 H363Z"), "none", "#9ca9b6", 2.2, PadButton.LeftTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M795 254 Q795 239 840 239 Q885 239 886 254 L878 260 H803Z"), "none", "#9ca9b6", 2.2, PadButton.RightTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M333 312 L343 270 Q350 248 400 248 Q449 248 458 270 L470 312Z"), "none", "#9ca9b6", 2.2, PadButton.LeftBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M770 312 L782 270 Q791 248 840 248 Q890 248 897 270 L907 312Z"), "none", "#9ca9b6", 2.2, PadButton.RightBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M333 311 C351 299 375 294 400 294 Q444 294 470 312 H770 Q800 294 840 294 C902 294 952 340 966 409 L1005 615 C1018 674 980 712 925 712 Q888 713 868 691 Q834 652 797 580 C765 620 681 623 650 555 H589 C559 623 475 620 444 580 Q407 652 372 691 Q352 713 315 712 C260 712 222 674 235 615 L274 409 C282 365 303 329 333 311Z"), "#15191e", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M514 442 A120 119 0 1 0 432 526 C432 567 462 596 510 596 C554 596 588 564 588 520 C588 478 556 446 514 442Z"), "none", "#9ca9b6", 2.2, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M726 442 A120 119 0 1 1 808 526 C808 567 778 596 730 596 C686 596 652 564 652 520 C652 478 684 446 726 442Z"), "none", "#9ca9b6", 2.2, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M493 326 H747 M598 531 H643"), "none", "#9ca9b6", 1.3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M367 321 H432 V378 H490 V444 H432 V497 H367 V444 H309 V378 H367Z"), "none", "#9ca9b6", 1.8, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M379 347 H420 V382 L400 400 L379 382Z"), "none", "#9ca9b6", 1.8, PadButton.DPadUp, 1, 1, 0, 0);
        Add(Geometry.Parse("M379 435 L400 418 L420 435 V471 H379Z"), "none", "#9ca9b6", 1.8, PadButton.DPadDown, 1, 1, 0, 0);
        Add(Geometry.Parse("M335 389 H369 L388 410 L369 431 H335Z"), "none", "#9ca9b6", 1.8, PadButton.DPadLeft, 1, 1, 0, 0);
        Add(Geometry.Parse("M465 389 H431 L412 410 L431 431 H465Z"), "none", "#9ca9b6", 1.8, PadButton.DPadRight, 1, 1, 0, 0);
        Add(Geometry.Parse("M388 337 L400 327 L412 337Z M388 480 L400 490 L412 480Z M327 398 L317 410 L327 422Z M473 398 L483 410 L473 422Z"), "none", "#9ca9b6", 1.3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M809 321 H874 V378 H932 V444 H874 V497 H809 V444 H751 V378 H809Z"), "none", "#9ca9b6", 1.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(841, 352), 27, 27), "none", "#9ca9b6", 2.2, PadButton.FaceNorth, 1, 1, 0, 0);
        Add(Geometry.Parse("M841 334 L824 362 H858Z"), "none", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(782, 410), 27, 27), "none", "#9ca9b6", 2.2, PadButton.FaceWest, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(769, 397, 26, 26), 0, 0), "none", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(901, 410), 27, 27), "none", "#9ca9b6", 2.2, PadButton.FaceEast, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(901, 410), 16, 16), "none", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(841, 466), 27, 27), "none", "#9ca9b6", 2.2, PadButton.FaceSouth, 1, 1, 0, 0);
        Add(Geometry.Parse("M828 453 L854 479 M854 453 L828 479"), "none", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(510, 520), 58, 58), "none", "#9ca9b6", 2.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(510, 520), 50, 50), "#1b2026", "#9ca9b6", 4, PadButton.LeftStick, 1, 1, 0, 0);
        Dot(510, 520, 4, 1, 17);
        Add(new EllipseGeometry(new Point(730, 520), 58, 58), "none", "#9ca9b6", 2.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(730, 520), 50, 50), "#1b2026", "#9ca9b6", 4, PadButton.RightStick, 1, 1, 0, 0);
        Dot(730, 520, 4, 1, 17);
        Add(new RectangleGeometry(new Rect(535, 399, 40, 27), 8, 8), "none", "#9ca9b6", 2.2, PadButton.Select, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(539, 403, 32, 19), 5, 5), "none", "#9ca9b6", 2.2, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M669 399 L710 412 L669 426Z"), "none", "#9ca9b6", 2.2, PadButton.Start, 1, 1, 0, 0);
        Add(Geometry.Parse("M673 404 L700 412 L673 421Z"), "none", "#9ca9b6", 2.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(622, 454), 26, 26), "none", "#9ca9b6", 2.2, PadButton.Home, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(622, 454), 21, 21), "none", "#9ca9b6", 2.2, null, 1, 1, 0, 0);
        Label("PS", 622, 459, 14, 1, 1, 0, 0);
        Label("SELECT", 555, 392, 14, 1, 1, 0, 0);
        Label("START", 689, 392, 14, 1, 1, 0, 0);
        Label("L1", 400, 274, 14, 1, 1, 0, 0);
        Label("R1", 840, 274, 14, 1, 1, 0, 0);
        Label("L2", 400, 246, 9, 1, 1, 0, 0);
        Label("R2", 840, 246, 9, 1, 1, 0, 0);
        Label("DUALSHOCK 3", 620, 359, 18, 1, 1, 0, 0);
    }
    void DualShock4()
    {
        Begin(30, 45, 0.350140056, 316.876751);
        Add(Geometry.Parse("M245 110 V98 Q324 54 413 89 V110Z"), "#15191e", "#9ca9b6", 3.8, PadButton.LeftTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M1075 110 V89 Q1164 54 1243 98 V110Z"), "#15191e", "#9ca9b6", 3.8, PadButton.RightTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M231 116 Q327 71 445 116 H1043 Q1161 71 1257 116 C1300 182 1331 222 1351 322 C1385 456 1410 621 1424 770 C1428 855 1363 918 1273 918 C1200 918 1151 874 1131 812 L1070 635 Q1064 620 1047 611 H441 Q424 620 418 635 L357 812 C337 874 288 918 215 918 C125 918 60 855 64 770 C78 621 103 456 137 322 C157 222 188 182 231 116Z"), "#15191e", "#9ca9b6", 5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M231 116 Q327 71 445 116 L431 151 H215Z"), "#15191e", "#9ca9b6", 3.8, PadButton.LeftBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M1257 116 Q1161 71 1043 116 L1057 151 H1273Z"), "#15191e", "#9ca9b6", 3.8, PadButton.RightBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M69 713 C75 792 253 861 357 812 M1419 713 C1413 792 1235 861 1131 812"), "none", "#65717e", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(322, 312), 158, 158), "none", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1170, 312), 158, 158), "none", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(521, 112, 451, 248), 24, 24), "#11151a", "#9ca9b6", 3.8, PadButton.Touchpad, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(529, 114, 435, 236), 20, 20), "none", "#65717e", 3.8, null, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(535, 150, 423, 195), 14, 14), "texture", "none", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(318, 310), 50, 50), "none", "#65717e", 3.8, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M281 218 Q282 200 304 200 H333 Q356 200 356 218 L352 257 Q350 267 326 287 Q318 294 310 287 L285 263Z"), "#15191e", "#9ca9b6", 3.8, PadButton.DPadUp, 1, 1, 0, 0);
        Add(Geometry.Parse("M281 402 Q282 420 304 420 H333 Q356 420 356 402 L352 363 Q350 353 326 333 Q318 326 310 333 L285 357Z"), "#15191e", "#9ca9b6", 3.8, PadButton.DPadDown, 1, 1, 0, 0);
        Add(Geometry.Parse("M226 272 L263 275 Q272 276 294 302 Q301 310 294 318 L271 342 L226 347 Q207 346 207 325 V294 Q207 274 226 272Z"), "#15191e", "#9ca9b6", 3.8, PadButton.DPadLeft, 1, 1, 0, 0);
        Add(Geometry.Parse("M410 272 L373 275 Q364 276 342 302 Q335 310 342 318 L365 342 L410 347 Q429 346 429 325 V294 Q429 274 410 272Z"), "#15191e", "#9ca9b6", 3.8, PadButton.DPadRight, 1, 1, 0, 0);
        Add(Geometry.Parse("M300 190 L322 169 L344 190Z M300 434 L322 455 L344 434Z M198 289 L177 310 L198 331Z M442 289 L463 310 L442 331Z"), "none", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1170, 211), 43, 43), "none", "#9ca9b6", 3.8, PadButton.FaceNorth, 1, 1, 0, 0);
        Add(Geometry.Parse("M1170 178 L1142 226 H1198Z"), "none", "#9ca9b6", 5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1071, 310), 43, 43), "none", "#9ca9b6", 3.8, PadButton.FaceWest, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(1048, 287, 46, 46), 0, 0), "none", "#9ca9b6", 5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1272, 310), 43, 43), "none", "#9ca9b6", 3.8, PadButton.FaceEast, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1272, 310), 29, 29), "none", "#9ca9b6", 5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1170, 409), 43, 43), "none", "#9ca9b6", 3.8, PadButton.FaceSouth, 1, 1, 0, 0);
        Add(Geometry.Parse("M1147 386 L1193 432 M1193 386 L1147 432"), "none", "#9ca9b6", 5, null, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(446, 140, 44, 77), 22, 22), "none", "#9ca9b6", 3.8, PadButton.Select, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(1002, 140, 44, 77), 22, 22), "none", "#9ca9b6", 3.8, PadButton.Start, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(527, 510), 137, 137), "#15191e", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(527, 497), 122, 122), "none", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(527, 497), 89, 89), "none", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(527, 491), 80, 80), "#1b2026", "#9ca9b6", 5, PadButton.LeftStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(527, 491), 65, 65), "none", "#65717e", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(527, 491), 49, 49), "none", "#65717e", 3.8, null, 1, 1, 0, 0);
        Dot(527, 491, 7, 3, 22);
        Add(new EllipseGeometry(new Point(963, 510), 137, 137), "#15191e", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(963, 497), 122, 122), "none", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(963, 497), 89, 89), "none", "#9ca9b6", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(963, 491), 80, 80), "#1b2026", "#9ca9b6", 5, PadButton.RightStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(963, 491), 65, 65), "none", "#65717e", 3.8, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(963, 491), 49, 49), "none", "#65717e", 3.8, null, 1, 1, 0, 0);
        Dot(963, 491, 7, 3, 22);
        Add(new EllipseGeometry(new Point(696, 407), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(720, 407), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(744, 407), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(768, 407), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(792, 407), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(708, 425), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(732, 425), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(756, 425), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(780, 425), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(720, 443), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(744, 443), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(768, 443), 6, 6), "none", "#9ca9b6", 3.2, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(744, 505), 34, 34), "none", "#9ca9b6", 3.8, PadButton.Home, 1, 1, 0, 0);
        Label("L1", 330, 137, 23, 1, 1, 0, 0);
        Label("R1", 1158, 137, 23, 1, 1, 0, 0);
        Label("PS", 744, 514, 25, 1, 1, 0, 0);
        Label("SHARE", 468, 133, 19, 1, 1, 0, 0);
        Label("OPTIONS", 1024, 133, 19, 1, 1, 0, 0);
    }
    void DualSense()
    {
        Begin(0, 0, 0.390625, 351.5625);
        Add(Geometry.Parse("M180 124 L181 101 Q248 72 333 80 Q348 82 350 101 L350 121Z"), "#15191e", "#9ca9b6", 3.5, PadButton.LeftTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M160 145 Q235 103 350 104 L362 135 L165 166Z"), "#15191e", "#9ca9b6", 3.5, PadButton.LeftBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M180 124 L181 101 Q248 72 333 80 Q348 82 350 101 L350 121Z"), "#15191e", "#9ca9b6", 3.5, PadButton.RightTrigger, -1, 1, 1280, 0);
        Add(Geometry.Parse("M160 145 Q235 103 350 104 L362 135 L165 166Z"), "#15191e", "#9ca9b6", 3.5, PadButton.RightBumper, -1, 1, 1280, 0);
        Add(Geometry.Parse("M640 99 C546 98 454 102 390 119 Q367 124 350 124 C251 105 171 130 127 201 C75 285 49 421 39 565 C27 711 40 807 91 840 Q115 856 165 861 L245 681 C273 619 302 586 345 583 H935 C978 586 1007 619 1035 681 L1115 861 Q1165 856 1189 840 C1240 807 1253 711 1241 565 C1231 421 1205 285 1153 201 C1109 130 1029 105 930 124 Q913 124 890 119 C826 102 734 98 640 99Z"), "#15191e", "#9ca9b6", 5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M350 124 C310 171 300 228 273 296 C218 429 146 560 130 689 Q116 783 91 840 M165 861 C203 747 248 638 305 552 C335 506 366 480 407 460"), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M350 124 C310 171 300 228 273 296 C218 429 146 560 130 689 Q116 783 91 840 M165 861 C203 747 248 638 305 552 C335 506 366 480 407 460"), "none", "#65717e", 3.5, null, -1, 1, 1280, 0);
        Add(Geometry.Parse("M390 119 Q640 83 890 119 L858 298 Q850 357 803 367 H477 Q430 357 422 298Z"), "#11151a", "#9ca9b6", 5, PadButton.Touchpad, 1, 1, 0, 0);
        Add(Geometry.Parse("M399 158 Q640 198 881 158 M435 315 Q640 330 845 315"), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M382 127 L414 300 Q423 364 470 379 H810 Q857 364 866 300 L898 127"), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(344, 153, 32, 70), 16, 16), "none", "#9ca9b6", 3.5, PadButton.Select, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(904, 153, 32, 70), 16, 16), "none", "#9ca9b6", 3.5, PadButton.Start, 1, 1, 0, 0);
        Label("CREATE", 360, 143, 13, 1, 1, 0, 0);
        Label("OPTIONS", 920, 143, 13, 1, 1, 0, 0);
        Add(Geometry.Parse("M-30 -90 Q-30 -104 -15 -104 H15 Q30 -104 30 -90 L27 -52 Q25 -43 0 -25 Q-25 -43 -27 -52Z"), "#15191e", "#9ca9b6", 3.5, PadButton.DPadUp, 1, 1, 250, 300);
        Add(Geometry.Parse("M-10 -76 L0 -86 L10 -76"), "none", "#65717e", 3.5, null, 1, 1, 250, 300);
        Add(Geometry.Parse("M-30 -90 Q-30 -104 -15 -104 H15 Q30 -104 30 -90 L27 -52 Q25 -43 0 -25 Q-25 -43 -27 -52Z"), "#15191e", "#9ca9b6", 3.5, PadButton.DPadRight, 1, 1, 250, 300);
        Add(Geometry.Parse("M-10 -76 L0 -86 L10 -76"), "none", "#65717e", 3.5, null, 1, 1, 250, 300);
        Add(Geometry.Parse("M-30 -90 Q-30 -104 -15 -104 H15 Q30 -104 30 -90 L27 -52 Q25 -43 0 -25 Q-25 -43 -27 -52Z"), "#15191e", "#9ca9b6", 3.5, PadButton.DPadDown, 1, 1, 250, 300);
        Add(Geometry.Parse("M-10 -76 L0 -86 L10 -76"), "none", "#65717e", 3.5, null, 1, 1, 250, 300);
        Add(Geometry.Parse("M-30 -90 Q-30 -104 -15 -104 H15 Q30 -104 30 -90 L27 -52 Q25 -43 0 -25 Q-25 -43 -27 -52Z"), "#15191e", "#9ca9b6", 3.5, PadButton.DPadLeft, 1, 1, 250, 300);
        Add(Geometry.Parse("M-10 -76 L0 -86 L10 -76"), "none", "#65717e", 3.5, null, 1, 1, 250, 300);
        Add(new EllipseGeometry(new Point(1030, 210), 39, 39), "#15191e", "#9ca9b6", 3.5, PadButton.FaceNorth, 1, 1, 0, 0);
        Label("△", 1030, 223, 43, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(940, 300), 39, 39), "#15191e", "#9ca9b6", 3.5, PadButton.FaceWest, 1, 1, 0, 0);
        Label("□", 940, 313, 43, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1120, 300), 39, 39), "#15191e", "#9ca9b6", 3.5, PadButton.FaceEast, 1, 1, 0, 0);
        Label("○", 1120, 313, 43, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1030, 390), 39, 39), "#15191e", "#9ca9b6", 3.5, PadButton.FaceSouth, 1, 1, 0, 0);
        Label("×", 1030, 403, 43, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(450, 480), 112, 112), "#15191e", "#9ca9b6", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(450, 480), 92, 92), "none", "#9ca9b6", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(450, 480), 76, 76), "#1b2026", "#9ca9b6", 5, PadButton.LeftStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(450, 480), 62, 62), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Dot(450, 480, 7, 2, 20);
        Add(new EllipseGeometry(new Point(830, 480), 112, 112), "#15191e", "#9ca9b6", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(830, 480), 92, 92), "none", "#9ca9b6", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(830, 480), 76, 76), "#1b2026", "#9ca9b6", 5, PadButton.RightStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(830, 480), 62, 62), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Dot(830, 480, 7, 2, 20);
        Add(new EllipseGeometry(new Point(601.0, 391), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(614.0, 391), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(627.0, 391), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(640.0, 391), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(653.0, 391), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(666.0, 391), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(679.0, 391), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(614.0, 405), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(627.0, 405), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(640.0, 405), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(653.0, 405), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(666.0, 405), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(627.0, 419), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(640.0, 419), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(653.0, 419), 2.8, 2.8), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(640, 466), 28, 28), "none", "#9ca9b6", 3.5, PadButton.Home, 1, 1, 0, 0);
        Label("PS", 640, 474, 21, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(616, 520, 48, 15), 7, 7), "none", "#9ca9b6", 3.5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M640 545 v10 m-6 -5 q0 9 6 9 q6 0 6 -9 m-6 9 v5"), "none", "#65717e", 3.5, null, 1, 1, 0, 0);
    }
    void XboxOne()
    {
        Begin(30, 8, 1.2195122, 339.02439);
        Add(Geometry.Parse("M99 53 L106 39 Q130 25 150 20 Q165 16 184 28 L174 48 Z"), "#15191e", "#9ca9b6", 1.15, PadButton.LeftTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M283 29 Q298 16 312 20 Q338 26 362 40 L371 54 L294 48 Z"), "#15191e", "#9ca9b6", 1.15, PadButton.RightTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M99 53 Q128 40 149 36 Q163 32 174 45 L194 69 Q200 76 211 76 H254 Q265 76 272 68 L294 43 Q304 32 317 36 Q349 43 374 56 Q384 66 400 114 Q421 174 423 215 Q424 252 400 266 Q386 275 379 270 Q371 264 348 239 Q319 208 303 208 H167 Q153 208 124 235 L90 269 Q83 276 70 268 Q45 255 45 220 Q45 178 66 116 Q84 64 99 53 Z"), "#15191e", "#9ca9b6", 1.6, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M99 53 L106 39 Q130 25 150 20 Q165 16 184 28 L174 45 Q163 32 149 36 Q128 40 99 53 Z"), "#1b2026", "#9ca9b6", 1.15, PadButton.LeftBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M283 29 Q298 16 312 20 Q338 26 362 40 L374 56 Q349 43 317 36 Q304 32 294 43 Z"), "#1b2026", "#9ca9b6", 1.15, PadButton.RightBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M184 28 H283 L294 43 L272 68 Q265 76 254 76 H211 Q200 76 194 69 L174 45 Z"), "#1b2026", "#9ca9b6", 1.15, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(234, 54), 16.5, 16.5), "#15191e", "#9ca9b6", 1.15, PadButton.Home, 1, 1, 0, 0);
        Add(Geometry.Parse("M-10.8 -12.4 Q-5.8 -13.4 0 -8.4 Q5.8 -13.4 10.8 -12.4 M-14.1 -8.5 Q-10.1 -10.8 -4.1 -5.1 Q-11.8 2.8 -12.1 11.2 M14.1 -8.5 Q10.1 -10.8 4.1 -5.1 Q11.8 2.8 12.1 11.2 M-9.3 13.5 Q-7.1 5.6 0 -1.3 Q7.1 5.6 9.3 13.5"), "none", "#b8c2cd", 1.15, null, 1, 1, 234, 54);
        Add(new EllipseGeometry(new Point(139, 95), 28.5, 28.5), "none", "#9ca9b6", 1.15, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(139, 95), 21, 21), "none", "#65717e", 1.15, PadButton.LeftStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(139, 95), 15.5, 15.5), "#1b2026", "#9ca9b6", 1.15, null, 1, 1, 0, 0);
        Dot(139, 95, 2.2, 2, 11);
        Add(new EllipseGeometry(new Point(284, 153), 28.5, 28.5), "none", "#9ca9b6", 1.15, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(284, 153), 21, 21), "none", "#65717e", 1.15, PadButton.RightStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(284, 153), 15.5, 15.5), "#1b2026", "#9ca9b6", 1.15, null, 1, 1, 0, 0);
        Dot(284, 153, 2.2, 2, 11);
        Add(new EllipseGeometry(new Point(185.5, 156.5), 31.5, 31.5), "none", "#9ca9b6", 1.15, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M176 134 Q176 129 181 129 H190 Q195 129 195 134 V147 H208 Q212 147 212 152 V161 Q212 166 208 166 H195 V178 Q195 183 190 183 H181 Q176 183 176 178 V166 H163 Q159 166 159 161 V152 Q159 147 163 147 H176 Z"), "#1b2026", "#9ca9b6", 1.15, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M177 135 Q177 130 182 130 H189 Q194 130 194 135 V147 H177Z"), "#1b2026", "none", 1.15, PadButton.DPadUp, 1, 1, 0, 0);
        Add(Geometry.Parse("M177 166 H194 V178 Q194 182 189 182 H182 Q177 182 177 178Z"), "#1b2026", "none", 1.15, PadButton.DPadDown, 1, 1, 0, 0);
        Add(Geometry.Parse("M164 148 H176 V165 H164 Q160 165 160 160 V153 Q160 148 164 148Z"), "#1b2026", "none", 1.15, PadButton.DPadLeft, 1, 1, 0, 0);
        Add(Geometry.Parse("M195 148 H207 Q211 148 211 153 V160 Q211 165 207 165 H195Z"), "#1b2026", "none", 1.15, PadButton.DPadRight, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(206.5, 95), 7.5, 7.5), "#1b2026", "#9ca9b6", 1.15, PadButton.Select, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(261.5, 95), 7.5, 7.5), "#1b2026", "#9ca9b6", 1.15, PadButton.Start, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(331.5, 71), 13, 13), "#1b2026", "#9ca9b6", 1.15, PadButton.FaceNorth, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(305.5, 95.5), 13, 13), "#1b2026", "#9ca9b6", 1.15, PadButton.FaceWest, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(358.5, 95.5), 13, 13), "#1b2026", "#9ca9b6", 1.15, PadButton.FaceEast, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(331.5, 121), 13, 13), "#1b2026", "#9ca9b6", 1.15, PadButton.FaceSouth, 1, 1, 0, 0);
        Label("Y", 331.5, 76.5, 16, 1, 1, 0, 0);
        Label("X", 305.5, 101, 16, 1, 1, 0, 0);
        Label("B", 358.5, 101, 16, 1, 1, 0, 0);
        Label("A", 331.5, 126.5, 16, 1, 1, 0, 0);
        Add(Geometry.Parse("M203 93 h5 v4 h-5z M205 91 h5 v4 M258 92 h7 M258 95 h7 M258 98 h7"), "none", "#65717e", .8, null, 1, 1, 0, 0);
    }
    void Stadia()
    {
        Begin(145, 195, 0.476190476, 333.333333);
        Add(Geometry.Parse("M311 269 Q320 235 380 221 Q435 207 459 219 L449 242 Z"), "#15191e", "#9ca9b6", 3, PadButton.LeftTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M879 219 Q902 207 960 221 Q1019 235 1029 269 L891 242 Z"), "#15191e", "#9ca9b6", 3, PadButton.RightTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M470 219 Q670 215 870 219 Q963 219 1027 264 Q1084 306 1117 443 Q1153 577 1174 733 Q1187 820 1131 858 Q1071 894 1014 857 Q980 835 956 766 L920 673 Q899 609 836 606 H505 Q443 607 422 665 L383 772 Q359 838 325 859 Q268 895 211 859 Q155 825 168 735 Q188 579 225 443 Q258 307 311 264 Q376 219 470 219 Z"), "#15191e", "#9ca9b6", 4, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M311 264 Q325 234 380 221 Q432 208 459 219 Q376 221 311 264 Z"), "#1b2026", "#9ca9b6", 3, PadButton.LeftBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M879 219 Q907 208 960 221 Q1015 234 1029 264 Q964 221 879 219 Z"), "#1b2026", "#9ca9b6", 3, PadButton.RightBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M362 333 V312 Q362 285 389 285 Q417 285 417 312 V333 H443 Q470 333 470 357 Q470 383 443 383 H417 V405 Q417 432 389 432 Q362 432 362 405 V383 H335 Q308 383 308 357 Q308 333 335 333 Z"), "#1b2026", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M365 333 V312 Q365 288 389 288 Q414 288 414 312 V333 Z"), "#1b2026", "none", 3, PadButton.DPadUp, 1, 1, 0, 0);
        Add(Geometry.Parse("M365 383 H414 V405 Q414 429 389 429 Q365 429 365 405 Z"), "#1b2026", "none", 3, PadButton.DPadDown, 1, 1, 0, 0);
        Add(Geometry.Parse("M362 336 V380 H335 Q311 380 311 357 Q311 336 335 336 Z"), "#1b2026", "none", 3, PadButton.DPadLeft, 1, 1, 0, 0);
        Add(Geometry.Parse("M417 336 H443 Q467 336 467 357 Q467 380 443 380 H417 Z"), "#1b2026", "none", 3, PadButton.DPadRight, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(512, 474), 66, 66), "none", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(512, 466), 56, 56), "#1b2026", "#9ca9b6", 3, PadButton.LeftStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(512, 466), 42, 42), "none", "#65717e", 3, null, 1, 1, 0, 0);
        Dot(512, 466, 5, 2, 17);
        Add(new EllipseGeometry(new Point(830, 474), 66, 66), "none", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(830, 466), 56, 56), "#1b2026", "#9ca9b6", 3, PadButton.RightStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(830, 466), 42, 42), "none", "#65717e", 3, null, 1, 1, 0, 0);
        Dot(830, 466, 5, 2, 17);
        Add(new RectangleGeometry(new Rect(528, 278, 54, 28), 14, 14), "#1b2026", "#9ca9b6", 3, PadButton.Select, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(758, 278, 54, 28), 14, 14), "#1b2026", "#9ca9b6", 3, PadButton.Start, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(598, 356), 19, 19), "#1b2026", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(743, 356), 19, 19), "#1b2026", "#9ca9b6", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(953, 297), 31, 31), "#1b2026", "#9ca9b6", 3, PadButton.FaceNorth, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(888, 356), 31, 31), "#1b2026", "#9ca9b6", 3, PadButton.FaceWest, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(1020, 356), 31, 31), "#1b2026", "#9ca9b6", 3, PadButton.FaceEast, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(955, 416), 31, 31), "#1b2026", "#9ca9b6", 3, PadButton.FaceSouth, 1, 1, 0, 0);
        Label("Y", 953, 306, 25, 1, 1, 0, 0);
        Label("X", 888, 365, 25, 1, 1, 0, 0);
        Label("B", 1020, 365, 25, 1, 1, 0, 0);
        Label("A", 955, 425, 25, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(546, 292), 3, 3), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(555, 292), 3, 3), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(564, 292), 3, 3), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(592, 351), 5, 5), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(603, 349), 2.5, 2.5), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(606, 357), 3, 3), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(598, 363), 3, 3), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M776 286 H794 M776 292 H794 M776 298 H794 M733 351 V346 H739 M747 346 H753 V351 M753 361 V366 H747 M739 366 H733 V361"), "none", "#b8c2cd", 3, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(670, 485), 34, 34), "#1b2026", "#9ca9b6", 3, PadButton.Home, 1, 1, 0, 0);
        Add(Geometry.Parse("M651 476 Q671 463 689 474 L686 480 Q669 473 655 482 Z"), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M655 484 Q670 476 683 483 L680 489 Q669 484 658 490 Z"), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M662 491 Q671 486 680 490 L677 495 Q669 494 664 497 Z"), "#b8c2cd", "none", 3, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M651 610 Q670 604 689 610"), "none", "#65717e", 3, null, 1, 1, 0, 0);
    }
    void LogitechF310()
    {
        Begin(15, 72, 0.970873786, 325.242718);
        Add(Geometry.Parse("M103 101 Q115 87 143 88 Q151 88 153 103 Z"), "#15191e", "#9ca9b6", 1.5, PadButton.LeftTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M395 103 Q398 88 410 90 Q435 90 445 104 Z"), "#15191e", "#9ca9b6", 1.5, PadButton.RightTrigger, 1, 1, 0, 0);
        Add(Geometry.Parse("M94 102 Q120 97 159 101 Q183 103 198 125 Q207 139 229 139 H316 Q333 139 345 122 Q360 101 386 101 Q432 98 453 107 Q483 119 495 162 Q511 214 517 279 Q525 345 493 374 Q466 402 433 384 Q406 369 387 324 Q368 344 342 342 Q306 342 290 307 H254 Q237 342 201 340 Q178 339 159 321 Q144 365 111 380 Q76 397 52 374 Q24 349 30 291 Q32 229 51 163 Q65 115 94 102 Z"), "#15191e", "#9ca9b6", 2, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M104 101 Q124 94 151 96 L153 102 Z"), "#1b2026", "#9ca9b6", 1.5, PadButton.LeftBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M395 102 L398 96 Q427 95 444 104 Z"), "#1b2026", "#9ca9b6", 1.5, PadButton.RightBumper, 1, 1, 0, 0);
        Add(Geometry.Parse("M45 207 Q71 301 51 374 M502 207 Q478 301 493 374 M159 321 Q147 303 147 281 M387 324 Q400 305 397 282"), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M146 278 C94 292 58 249 59 207 C59 161 92 133 130 133 C179 133 208 170 207 211 Q207 230 196 242 M347 241 Q339 224 340 206 C340 161 374 136 415 136 C458 136 490 169 490 209 C490 253 455 288 398 281"), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(131, 205), 42, 42), "#1b2026", "#9ca9b6", 1.5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M119 168 Q131 164 143 168 V193 H168 Q172 205 168 217 H143 V242 Q131 246 119 242 V217 H94 Q90 205 94 193 H119 Z"), "#1b2026", "#9ca9b6", 1.5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M120 169 Q131 166 142 169 V193 H120 Z"), "#1b2026", "none", 1.5, PadButton.DPadUp, 1, 1, 0, 0);
        Add(Geometry.Parse("M120 217 H142 V241 Q131 244 120 241 Z"), "#1b2026", "none", 1.5, PadButton.DPadDown, 1, 1, 0, 0);
        Add(Geometry.Parse("M95 194 H119 V216 H95 Q92 205 95 194 Z"), "#1b2026", "none", 1.5, PadButton.DPadLeft, 1, 1, 0, 0);
        Add(Geometry.Parse("M143 194 H167 Q170 205 167 216 H143 Z"), "#1b2026", "none", 1.5, PadButton.DPadRight, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(201, 289), 51, 51), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(201, 289), 34, 34), "#1b2026", "#9ca9b6", 1.5, PadButton.LeftStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(201, 289), 27, 27), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Dot(201, 289, 3, 2, 15);
        Add(new EllipseGeometry(new Point(342, 289), 51, 51), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(342, 289), 34, 34), "#1b2026", "#9ca9b6", 1.5, PadButton.RightStick, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(342, 289), 27, 27), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Dot(342, 289, 3, 2, 15);
        Add(new RectangleGeometry(new Rect(209, 161, 28, 19), 8, 8), "#1b2026", "#9ca9b6", 1.5, PadButton.Select, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(310, 162, 28, 19), 8, 8), "#1b2026", "#9ca9b6", 1.5, PadButton.Start, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(219, 207, 24, 16), 6, 6), "#1b2026", "#9ca9b6", 1.5, null, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(414, 172), 15, 15), "#1b2026", "#9ca9b6", 1.5, PadButton.FaceNorth, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(378, 208), 15, 15), "#1b2026", "#9ca9b6", 1.5, PadButton.FaceWest, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(450, 208), 15, 15), "#1b2026", "#9ca9b6", 1.5, PadButton.FaceEast, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(414, 245), 15, 15), "#1b2026", "#9ca9b6", 1.5, PadButton.FaceSouth, 1, 1, 0, 0);
        Label("Y", 414, 177, 15, 1, 1, 0, 0);
        Label("X", 378, 213, 15, 1, 1, 0, 0);
        Label("B", 450, 213, 15, 1, 1, 0, 0);
        Label("A", 414, 250, 15, 1, 1, 0, 0);
        Label("BACK", 223, 189, 7, 1, 1, 0, 0);
        Label("START", 324, 190, 7, 1, 1, 0, 0);
        Label("MODE", 231, 232, 7, 1, 1, 0, 0);
        Add(new EllipseGeometry(new Point(255, 222), 2.5, 2.5), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Add(new RectangleGeometry(new Rect(245, 168, 56, 42), 19, 19), "none", "#65717e", 1.5, null, 1, 1, 0, 0);
        Add(Geometry.Parse("M272 175 Q263 176 263 184 Q264 190 270 190 L270 186 Q266 184 270 180 Z M274 176 L280 178 L277 181 L273 180 Z M273 183 L280 184 L276 188 L272 187 Z"), "#b8c2cd", "none", 1.5, null, 1, 1, 0, 0);
        Label("Logitech", 273, 201, 9, 1, 1, 0, 0);
        Add(Geometry.Parse("M269 134 V113 H277 V134 Z M261 137 Q273 131 285 137"), "#1b2026", "#9ca9b6", 1.5, null, 1, 1, 0, 0);
    }
}
