using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO.Compression;
using System.Web.Script.Serialization;
using System.Reflection;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("Vanta")]
[assembly: AssemblyProduct("Vanta")]
[assembly: AssemblyCompany("exuse")]
[assembly: AssemblyCopyright("Made by Winchester and exuse")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
static class T {
    public static Color Bg, Card, Btn, Hi, Fg, Muted, Accent, OnAccent; public static int Id; public static float S=1; public static bool Anim=true;
    public static int P(int v){return (int)(v*S);} public static float P(float v){return v*S;}
    static Color C(int r,int g,int b){return Color.FromArgb(r,g,b);}
    static T(){Set(1);}
    public static void Set(int id){ Id=id;
        if(id==0){Bg=C(237,242,249);Card=Color.White;Btn=C(214,230,250);Hi=C(228,240,255);Fg=C(24,33,49);Muted=C(91,104,126);Accent=C(32,112,214);OnAccent=Color.White;}
        else if(id>=2){Bg=Color.Black;Card=C(16,16,16);Btn=C(32,32,32);Hi=C(72,72,72);Fg=Color.White;Muted=C(225,225,225);Accent=id==3?C(0,240,255):C(255,230,0);OnAccent=Color.Black;}
        else{Bg=C(22,21,29);Card=C(33,31,43);Btn=Card;Hi=C(52,48,68);Fg=C(242,240,248);Muted=C(148,143,166);Accent=C(139,92,246);OnAccent=Color.White;} }
    public static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t)); }
    public static GraphicsPath Round(Rectangle r, int d) {
        var p=new GraphicsPath(); p.AddArc(r.X,r.Y,d,d,180,90); p.AddArc(r.Right-d,r.Y,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.X,r.Bottom-d,d,d,90,90); p.CloseFigure(); return p;
    }
}
class RButton : Control {
    public bool On; public string Glyph; float t; bool over; Anim tm=new Anim();
    public RButton(string text, Action a) {
        Text=text; DoubleBuffered=true; Cursor=Cursors.Hand; Click+=delegate{a();};
        tm.Tick+=delegate { t=Math.Max(0,Math.Min(1,t+(over?1:-1)*(T.Anim?.12f*Anim.K:1))); Invalidate(); if(t==0||t==1) tm.Stop(); };
    }
    protected override void OnMouseEnter(EventArgs e){over=true;tm.Start();}
    protected override void OnMouseLeave(EventArgs e){over=false;tm.Start();}
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; e.Graphics.Clear(T.Bg);
        var c=T.Mix(On?T.Accent:T.Btn, On?Color.White:T.Hi, On?t*.25f:t);
        using(var b=new SolidBrush(c)) e.Graphics.FillPath(b,T.Round(new Rectangle(0,0,Width-1,Height-1),Math.Min(Height-1,T.P(22))));
        if(T.Id>=2) using(var pen=new Pen(Color.White)) e.Graphics.DrawPath(pen,T.Round(new Rectangle(0,0,Width-1,Height-1),Math.Min(Height-1,T.P(22))));
        var label=Text.StartsWith("Made by")?Lang.Tr("Made by")+(Lang.Cur==0?" Winchester and exuse":" Winchester & exuse"):Lang.Tr(Text); var fg=On?T.OnAccent:T.Fg;
        var flat=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix;
        using(var f=new Font("Segoe MDL2 Assets",Font.Size)) {
            int gw=Glyph==null?0:TextRenderer.MeasureText(e.Graphics,Glyph,f,Size,flat).Width, gap=Glyph==null||label==""?0:T.P(8);
            var face=Face.For(label,Font); Font small=null; int room=Width-(Glyph==null?12:T.P(36)); float size=face.Size; while(size>7&&TextRenderer.MeasureText(e.Graphics,label,small??face,Size,flat).Width>room){ if(small!=null)small.Dispose(); size-=.5f; small=new Font(face.FontFamily,size,face.Style); } if(small!=null)face=small; var ts=TextRenderer.MeasureText(e.Graphics,label,face,Size,flat); int x=Math.Max(2,(Width-gw-gap-(label==""?0:ts.Width))/2);
            if(Glyph!=null) TextRenderer.DrawText(e.Graphics,Glyph,f,new Rectangle(x,0,gw,Height),fg,flat|TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics,label,face,new Rectangle(x+gw+gap,0,Width-x-gw-gap,Height),fg,flat|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        }
    }
}
class Table : Control {
    public string[] Heads; public float[] Widths; public List<string[]> Rows=new List<string[]>();
    public int Selected=-1; public Action<int> Pick; public Action Open; public Action<int,Point> Menu; public Action<int> Head; int head=-1; float shine; public int SortCol; public bool Asc; public int Filters;
    int hover=-1, top; float pos, glow, appear=1; Anim tm=new Anim();
    public Table(string[] h, float[] w) { Heads=h; Widths=w; DoubleBuffered=true; SetStyle(ControlStyles.Selectable,true);
        tm.Tick+=delegate{ pos+=(top-pos)*Math.Min(1,.2f*Anim.K); if(Math.Abs(top-pos)<.01f)pos=top; shine=Math.Min(1,shine+.1f*Anim.K); glow=Math.Min(1,glow+.12f*Anim.K); appear=Math.Min(1,appear+.04f*Anim.K); Invalidate(); if(glow==1&&appear==1&&shine==1&&pos==top) tm.Stop(); }; }
    bool Cards{get{return Heads.Length>2;}}
    int Column(int px){ float x=T.P(14); for(int c=0;c<Heads.Length;c++){ x+=(int)(Widths[c]*(Width-T.P(28))); if(px<x)return c; } return -1; }
    int Step{get{return T.P(Cards?46:34);}}
    int Page{get{return Math.Max(1,(Height-T.P(44))/Step);}}
    int At(int y){ int i=(int)(pos+(y-T.P(44))/(float)Step); return y>=T.P(44)&&y<T.P(44)+Page*Step&&i<Rows.Count?i:-1; }
    protected override void OnMouseMove(MouseEventArgs e){ int i=At(e.Y); Cursor=i<0||(!Cards&&Open==null&&Rows[i][0]!="weburl")?Cursors.Default:Cursors.Hand; int h=-1; if(Cards&&e.Y<T.P(44)){int c=Column(e.X); if(c==2||c==3||c==5){h=c;Cursor=Cursors.Hand;}}
        if(h!=head){head=h;shine=T.Anim?0:1;Invalidate();tm.Start();} if(i!=hover){hover=i;glow=T.Anim?0:1;Invalidate();tm.Start();} }
    protected override void OnMouseLeave(EventArgs e){hover=head=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){ Focus(); if(Cards&&e.Y<T.P(44)){ if(e.Button==MouseButtons.Left&&Head!=null)Head(Column(e.X)); return; } int i=At(e.Y); if(i<0)return; Selected=i; Invalidate(); if(Pick!=null)Pick(i);
        if(e.Button==MouseButtons.Right&&Menu!=null)Menu(i,PointToScreen(e.Location)); }
    protected override void OnMouseDoubleClick(MouseEventArgs e){ if(e.Button==MouseButtons.Left&&At(e.Y)>=0&&Open!=null)Open(); }
    protected override void OnMouseWheel(MouseEventArgs e){ top=Math.Max(0,Math.Min(Rows.Count-Page,top-Math.Sign(e.Delta)*3)); if(!T.Anim)pos=top; tm.Start(); Invalidate(); }
    public void Fill(List<string[]> rows){ if(rows.Count!=Rows.Count){top=0; pos=0; if(T.Anim){appear=0;tm.Start();}} Rows=rows; Selected=hover=-1; Invalidate(); }
    static void Round(Graphics g,Color c,Rectangle r,int d){ using(var b=new SolidBrush(c)) g.FillPath(b,T.Round(r,Math.Max(2,Math.Min(d,r.Height-1)))); }
    void Cell(Graphics g,string text,Font f,Rectangle r,Color c){ TextRenderer.DrawText(g,text,Face.For(text,f),r,c,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping); }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(T.Bg);
        if(!Cards) Round(g,T.Card,new Rectangle(0,0,Width-1,Height-1),T.P(28));
        float x=T.P(14);
        for(int c=0;c<Heads.Length;c++){ int w=(int)(Widths[c]*(Width-T.P(28))); var title=Lang.Tr(Heads[c])+(c==5&&Filters>0?" ("+Filters+")":""); bool sorted=SortCol==c&&c>0;
            if(c==head){ int gw=TextRenderer.MeasureText(g,title,Font).Width+T.P(24);
                for(int k=3;k>=1;k--) Round(g,Color.FromArgb((int)(shine*(k==1?60:22)),T.Accent),Rectangle.Inflate(new Rectangle((int)x-T.P(8),T.P(9),gw,T.P(28)),T.P((k-1)*2),T.P((k-1)*2)),T.P(28+k*4)); }
            Cell(g,title,Font,new Rectangle((int)x,T.P(6),w,T.P(34)),c==head?T.Mix(T.Muted,T.Fg,shine):sorted||(c==5&&Filters>0)?T.Fg:T.Muted);
            if(sorted){ float tx=x+TextRenderer.MeasureText(g,title,Font).Width+T.P(2), ty=T.P(23), d=T.P(5f);
                using(var b=new SolidBrush(T.Accent)) g.FillPolygon(b,Asc?new[]{new PointF(tx,ty+d*.7f),new PointF(tx+d*2,ty+d*.7f),new PointF(tx+d,ty-d*.7f)}:new[]{new PointF(tx,ty-d*.7f),new PointF(tx+d*2,ty-d*.7f),new PointF(tx+d,ty+d*.7f)}); } x+=w; }
        using(var icons=new Font("Segoe MDL2 Assets",11*T.S))
        { g.SetClip(new Rectangle(0,T.P(44),Width,Page*Step)); int start=(int)pos;
        for(int n=start;n<Rows.Count&&n<=start+Page;n++) {
            float k=Math.Max(0,Math.Min(1,appear*2-(n-start)*.06f)); int slide=(int)((1-k)*(1-k)*T.P(60)); if(k<=0)continue;
            bool sel=n==Selected; int y=T.P(44)+(int)((n-pos)*Step), lift=n==hover&&!sel?(int)(T.P(6)*glow):0;
            var row=new Rectangle(slide+lift+1,y,Width-slide-T.P(8)-2,Step-T.P(6)); var fg=sel?T.OnAccent:T.Fg;
            if(sel) Round(g,T.Accent,row,T.P(20)); else if(n==hover) Round(g,T.Mix(T.Card,T.Hi,glow),row,T.P(20)); else if(Cards) Round(g,T.Card,row,T.P(20));
            x=T.P(14)+slide+lift;
            for(int c=0;c<Heads.Length;c++){ int w=(int)(Widths[c]*(Width-T.P(28))); var box=new Rectangle((int)x,y,w,row.Height); var v=Rows[n][c]; x+=w;
                if(!Cards){ bool link=c==1&&Rows[n][0]=="weburl"; using(var u=new Font(Font,link?FontStyle.Underline:FontStyle.Regular)) Cell(g,v,u,box,link&&!sel?T.Accent:fg); continue; }
                if(c==0){ bool locked=v!=""; var tint=locked?Color.FromArgb(235,87,100):Color.FromArgb(72,201,140);
                    var badge=new Rectangle(box.X-T.P(4),y+(row.Height-T.P(28))/2,T.P(28),T.P(28)); Round(g,Color.FromArgb(sel?255:45,sel?T.Bg:tint),badge,T.P(12));
                    TextRenderer.DrawText(g,locked?"\uE72E":"\uE785",icons,badge,tint,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.PreserveGraphicsClipping); }
                else if(c==1){ Cell(g,v,Font,box,fg); }
                else if(c==2){ Cell(g,v,Font,new Rectangle(box.X,y-T.P(3),w,row.Height),fg);
                    var p=v.Split(new char[]{'/'}); int now,max; if(p.Length==2&&int.TryParse(p[0],out now)&&int.TryParse(p[1],out max)&&max>0){
                        int len=Math.Max(10,w*2/3), fill=len*Math.Min(now,max)/max; Round(g,T.Hi,new Rectangle(box.X+3,y+row.Height-T.P(9),len,T.P(4)),T.P(4));
                        if(fill>3) Round(g,sel?T.OnAccent:T.Accent,new Rectangle(box.X+3,y+row.Height-T.P(9),fill,T.P(4)),T.P(4)); } }
                else if(c==3){ int ms; var col=!int.TryParse(v,out ms)?T.Muted:ms<80?Color.FromArgb(72,201,140):ms<150?Color.FromArgb(245,178,50):Color.FromArgb(235,87,100); Cell(g,v,Font,box,sel?fg:col); }
                else Cell(g,v,Font,box,fg);
            }
        }
        g.ResetClip(); }
    }
}
class Picker : Control {
    public List<string> Names=new List<string>(), Picked; public Dictionary<string,int> Count; public Action Changed;
    int top, over=-1, dragY; float pos; Anim tm;
    public Picker(){ DoubleBuffered=true; Visible=false; SetStyle(ControlStyles.Selectable,true);
        tm=new Anim(); tm.Tick+=delegate{ pos+=(top-pos)*Math.Min(1,.2f*Anim.K); if(!T.Anim||Math.Abs(top-pos)<.01f){pos=top;tm.Stop();} Invalidate(); }; }
    int Row{get{return T.P(36);}}
    int Page{get{return Math.Max(1,(Height-T.P(16))/Row);}}
    public void Open(){ top=0; pos=0; over=-1; Height=Math.Min(12,Names.Count+1)*Row+T.P(16); Region=new Region(T.Round(new Rectangle(0,0,Width,Height),T.P(28))); Visible=true; BringToFront(); Focus(); Invalidate(); }
    void Scroll_(int by){ top=Math.Max(0,Math.Min(Names.Count+1-Page,top+by)); tm.Start(); }
    int At(int y){ int i=(int)(pos+(y-T.P(8))/(float)Row); return y>=T.P(8)&&y<T.P(8)+Page*Row&&i<=Names.Count?i:-1; }
    protected override void OnMouseEnter(EventArgs e){Focus();}
    protected override void OnMouseWheel(MouseEventArgs e){ Scroll_(-Math.Sign(e.Delta)*2); }
    protected override void OnMouseMove(MouseEventArgs e){
        if(e.Button==MouseButtons.Middle){ int steps=(dragY-e.Y)/(Row/2); if(steps!=0){Scroll_(steps);dragY=e.Y;} return; }
        int i=At(e.Y); Cursor=i<0?Cursors.Default:Cursors.Hand; if(i!=over){over=i;Invalidate();} }
    protected override void OnMouseDown(MouseEventArgs e){ dragY=e.Y; if(e.Button!=MouseButtons.Left)return; int i=At(e.Y); if(i<0)return;
        if(i==0)Picked.Clear(); else if(!Picked.Remove(Names[i-1]))Picked.Add(Names[i-1]); Invalidate(); Changed(); }
    protected override void OnPaint(PaintEventArgs e){ var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.Clear(T.Card);
        var f=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping;
        g.SetClip(new Rectangle(0,T.P(8),Width,Page*Row));
        for(int i=(int)pos;i<=Names.Count&&i<=(int)pos+Page;i++){ var box=new Rectangle(T.P(8),T.P(8)+(int)((i-pos)*Row),Width-T.P(22),Row-T.P(3));
            bool on=i>0&&Picked.Contains(Names[i-1]);
            if(on||i==over) using(var b=new SolidBrush(on?T.Accent:T.Hi)) g.FillPath(b,T.Round(box,T.P(16)));
            var text=i==0?"\u2715  "+Lang.Tr("All languages"):Names[i-1]+"  ("+Count[Names[i-1]]+")";
            var icon=i==0?null:Tongue.Icon(Names[i-1]); if(icon!=null) g.DrawImage(icon,new Rectangle(box.X+T.P(10),box.Y+(box.Height-T.P(20))/2,T.P(20),T.P(20)));
            TextRenderer.DrawText(g,text,Font,new Rectangle(box.X+(i==0?T.P(10):T.P(40)),box.Y,box.Width-T.P(44),box.Height),on?T.OnAccent:T.Fg,f); }
        g.ResetClip();
        if(Names.Count+1>Page){ int track=Height-T.P(24), len=Math.Max(T.P(24),track*Page/(Names.Count+1)), y=T.P(12)+(int)((track-len)*pos/(Names.Count+1-Page));
            using(var b=new SolidBrush(T.Muted)) g.FillPath(b,T.Round(new Rectangle(Width-T.P(10),y,T.P(5),len),T.P(5))); }
    }
}
class Mod { public string Id="",Name="",Author="",Summary="",Pic="",Dir=""; public bool Enabled=true; public Image Img; public Bitmap Card; public string Stamp; }
class ModView : Control {
    public List<Mod> Items=new List<Mod>(); public bool Local; public Action More; public Func<Mod,bool> Has; public Action<Mod,int> Act;
    float pos; int top, over=-1; Anim tm=new Anim();
    public ModView(){ DoubleBuffered=true; SetStyle(ControlStyles.Selectable|ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint,true);
        tm.Tick+=delegate{ pos+=(top-pos)*Math.Min(1,.2f*Anim.K); if(!T.Anim||Math.Abs(top-pos)<.5f){pos=top;tm.Stop();} Invalidate(); Update(); }; }
    // My mods is a list, Browse is a grid of picture cards
    int Cols{get{return Local?1:Math.Max(2,Width/T.P(360));}}
    int CardW{get{return (Width-T.P(4))/Cols;}}
    int PicH{get{return (CardW-T.P(12))*9/16;}}
    int Row{get{return Local?T.P(72):PicH+T.P(128);}}
    int Full{get{return (Items.Count+Cols-1)/Cols*Row;}}
    public void Fill(List<Mod> m){ foreach(var old in drawn)Drop(old); drawn.Clear(); Items=m; top=0; pos=0; over=-1; Invalidate(); }
    int At(Point p){ int col=p.X/CardW, i=(int)(p.Y+pos)/Row*Cols+col; return col<Cols&&i>=0&&i<Items.Count?i:-1; }
    protected override void OnMouseEnter(EventArgs e){Focus();}
    protected override void OnMouseWheel(MouseEventArgs e){ top=Math.Max(0,Math.Min(Full-Height,top-Math.Sign(e.Delta)*T.P(160))); tm.Start(); if(!Local&&More!=null&&top>=Full-Height-2*Row)More(); }
    protected override void OnMouseMove(MouseEventArgs e){ int i=At(e.Location); Cursor=i<0?Cursors.Default:Cursors.Hand; if(i!=over){over=i;Invalidate();} }
    protected override void OnMouseDown(MouseEventArgs e){ int i=At(e.Location); if(i<0||e.Button!=MouseButtons.Left)return;
        bool pill=Local?e.X>Width-T.P(160):(int)(e.Y+pos)%Row>PicH+T.P(70);
        Act(Items[i],pill?1:Local&&e.X<T.P(52)?2:0); }
    static void Say(Graphics g,string text,Font font,Rectangle r,Color color,TextFormatFlags flags){
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        using(var b=new SolidBrush(color)) using(var f=new StringFormat(StringFormatFlags.NoWrap){LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,
            Alignment=(flags&TextFormatFlags.HorizontalCenter)!=0?StringAlignment.Center:StringAlignment.Near}) g.DrawString(text,font,b,r,f); }
    void Picture(Graphics g,Mod m,Rectangle r,int round){
        var state=g.Save(); g.SetClip(T.Round(r,round),CombineMode.Intersect);
        if(m.Img!=null){ float k=Math.Max((float)r.Width/m.Img.Width,(float)r.Height/m.Img.Height); float w=m.Img.Width*k,h=m.Img.Height*k;
            g.DrawImage(m.Img,r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h); }
        else { using(var b=new SolidBrush(T.Bg)) g.FillRectangle(b,r); }
        g.Restore(state);
        if(m.Img==null) using(var icons=new Font("Segoe MDL2 Assets",16*T.S)) Say(g,"\uEB9F",icons,r,T.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter); }
    static void Edge(Graphics g,Rectangle r,int round,bool hot){
        if(T.Id==1)return;
        var color=T.Id==0?(hot?T.Accent:Color.FromArgb(206,217,233)):(hot?T.Accent:Color.FromArgb(120,120,120));
        using(var pen=new Pen(color,T.Id>=2&&hot?T.P(3f):T.P(1.5f))) g.DrawPath(pen,T.Round(new Rectangle(r.X+1,r.Y+1,r.Width-2,r.Height-2),round)); }
    void Pill(Graphics g,Mod m,Rectangle pill){
        bool has=!Local&&Has(m);
        using(var b=new SolidBrush(has||Local?T.Bg:T.Accent)) g.FillPath(b,T.Round(pill,T.P(20)));
        Say(g,Local?Lang.Tr("Remove"):has?"\u2713 "+Lang.Tr("Installed"):Lang.Tr("Download"),Font,pill,has?Color.FromArgb(72,201,140):Local?T.Fg:T.OnAccent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter); }
    List<Mod> drawn=new List<Mod>();
    void Drop(Mod m){ if(m.Card!=null){m.Card.Dispose();m.Card=null;} m.Stamp=null; }
    Bitmap Rendered(Mod m,int w,bool hot){
        var stamp=w+","+Row+","+T.Id+","+T.S+","+(!Local&&Has(m))+","+hot+","+(m.Img!=null)+","+m.Enabled+","+Local+","+Lang.Cur;
        if(m.Card!=null&&m.Stamp==stamp)return m.Card;
        Drop(m); var bmp=new Bitmap(w,Row,PixelFormat.Format32bppPArgb);
        using(var g=Graphics.FromImage(bmp)){ g.SmoothingMode=SmoothingMode.AntiAlias; g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.Clear(T.Bg); Draw(g,m,w,hot); }
        m.Card=bmp; m.Stamp=stamp; if(!drawn.Contains(m))drawn.Add(m); return bmp; }
    void Draw(Graphics g,Mod m,int width,bool hot){
        var f=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
        if(Local){ int x=T.P(14);
            using(var b=new SolidBrush(hot?T.Hi:T.Card)) g.FillPath(b,T.Round(new Rectangle(0,2,width-T.P(4),Row-T.P(6)),T.P(22)));
            Edge(g,new Rectangle(0,2,width-T.P(4),Row-T.P(6)),T.P(22),hot);
            var c=new Rectangle(x,T.P(24),T.P(22),T.P(22)); using(var b=new SolidBrush(m.Enabled?T.Accent:T.Bg)) g.FillPath(b,T.Round(c,T.P(8)));
            if(m.Enabled)Say(g,"\u2713",Font,c,T.OnAccent,f|TextFormatFlags.HorizontalCenter);
            Picture(g,m,new Rectangle(x+T.P(36),T.P(8),T.P(96),T.P(54)),T.P(14)); x+=T.P(148);
            Say(g,m.Name,Face.For(m.Name,Font),new Rectangle(x,T.P(10),width-x-T.P(170),T.P(26)),T.Fg,f);
            Say(g,m.Summary,Face.For(m.Summary,Font),new Rectangle(x,T.P(36),width-x-T.P(170),T.P(24)),T.Muted,f);
            Pill(g,m,new Rectangle(width-T.P(154),T.P(18),T.P(138),T.P(34))); return; }
        var card=new Rectangle(0,0,width-T.P(12),Row-T.P(12));
        using(var b=new SolidBrush(hot?T.Hi:T.Card)) g.FillPath(b,T.Round(card,T.P(26)));
        Picture(g,m,new Rectangle(0,0,card.Width,PicH),T.P(26));
        Edge(g,card,T.P(26),hot);
        int left=T.P(14), w=card.Width-T.P(28), ty=PicH+T.P(6);
        using(var bold=Face.Make(11*T.S,FontStyle.Bold)) Say(g,m.Name,Face.For(m.Name,bold),new Rectangle(left,ty,w,T.P(24)),T.Fg,f);
        Say(g,Lang.Tr("by")+" "+m.Author,Face.For(m.Author,Font),new Rectangle(left,ty+T.P(22),w,T.P(20)),T.Muted,f);
        Say(g,m.Summary,Face.For(m.Summary,Font),new Rectangle(left,ty+T.P(42),w,T.P(20)),T.Muted,f);
        Pill(g,m,new Rectangle(left,ty+T.P(70),w,T.P(32))); }
    protected override void OnPaint(PaintEventArgs e){ var g=e.Graphics; g.Clear(T.Bg);
        int shift=(int)Math.Round(pos), shown=0; var now=new List<Mod>();
        for(int i=shift/Row*Cols;i<Items.Count;i++){ int y=i/Cols*Row-shift; if(y>Height)break;
            var m=Items[i]; g.DrawImageUnscaled(Rendered(m,Local?Width:CardW,i==over),Local?0:i%Cols*CardW,y); now.Add(m); shown++; }
        // keep memory low: forget cards that are far off screen
        if(drawn.Count>shown+4*Cols) for(int k=drawn.Count-1;k>=0;k--) if(!now.Contains(drawn[k])){ Drop(drawn[k]); drawn.RemoveAt(k); } }
}
static class Pictures {
    // Nexus may serve WebP, which WinForms cannot read, so decode those with Windows' own imaging codecs
    public static Image Load(byte[] data){
        try{ return Image.FromStream(new MemoryStream(data)); }catch(ArgumentException){}
        var wpf=Assembly.Load("PresentationCore, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35");
        Func<string,Type> type=n=>wpf.GetType("System.Windows.Media.Imaging."+n,true);
        var create=type("BitmapDecoder").GetMethod("Create",new[]{typeof(Stream),type("BitmapCreateOptions"),type("BitmapCacheOption")});
        var decoder=create.Invoke(null,new object[]{new MemoryStream(data),Enum.ToObject(type("BitmapCreateOptions"),0),Enum.ToObject(type("BitmapCacheOption"),1)});
        var frames=(System.Collections.IList)type("BitmapDecoder").GetProperty("Frames").GetValue(decoder,null);
        var png=Activator.CreateInstance(type("PngBitmapEncoder"));
        var list=(System.Collections.IList)type("BitmapEncoder").GetProperty("Frames").GetValue(png,null); list.Add(frames[0]);
        var output=new MemoryStream(); type("BitmapEncoder").GetMethod("Save",new[]{typeof(Stream)}).Invoke(png,new object[]{output}); output.Position=0;
        return Image.FromStream(output); }
}
class Soft : ToolStripProfessionalRenderer {
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){ e.Graphics.Clear(T.Card); }
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){}
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){ if(!e.Item.Selected)return; e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new SolidBrush(T.Accent)) e.Graphics.FillPath(b,T.Round(new Rectangle(4,1,e.Item.Width-8,e.Item.Height-3),14)); }
    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){ e.TextColor=e.Item.Selected?T.OnAccent:T.Fg; base.OnRenderItemText(e); }
}
class Folder : Control {
    int N, Cols, Cw, Ch; Func<int,string> Label; Action<int> Act; public Color[] Dots; public bool Icon, Flags; public string[] Glyphs; public int Top_=56; public int Val=100; public Action<int> Slid; bool drag; public int Right_;
    float t; bool open; int over=-1; Anim tm=new Anim(); Image logo;
    public Folder(int n,int cols,int cw,int ch,Func<int,string> label,Action<int> act){ N=n;Cols=cols;Cw=cw;Ch=ch;Label=label;Act=act; DoubleBuffered=true; Visible=false;
        try{logo=Image.FromFile(Path.Combine(Application.StartupPath,"github.png"));}catch(Exception){}
        tm.Tick+=delegate{ t=Math.Max(0,Math.Min(1,t+(open?.08f:-.1f)*(T.Anim?Anim.K:20))); Grow(); if(t==0)Visible=false; if(t==0||t==1)tm.Stop(); }; }
    public void Shut(){ if(open)Toggle(); }
    public void Toggle(){ open=!open; if(open){Visible=true;BringToFront();} Grow(); tm.Start(); }
    public void Grow(){ float k=1-(1-t)*(1-t)*(1-t); int W=T.P(Cols*Cw+32), H=T.P((N+Cols-1)/Cols*Ch+48);
        int w=T.P(60)+(int)((W-T.P(60))*k), h=T.P(30)+(int)((H-T.P(30))*k); SetBounds(Right_-w,T.P(Top_),w,h); Region=new Region(Shape()); Invalidate(); }
    GraphicsPath Shape(){ var p=T.Round(new Rectangle(0,T.P(14),Width,Height-T.P(14)),T.P(18)); p.FillMode=FillMode.Winding;
        p.AddPath(T.Round(new Rectangle(0,0,Width/2,T.P(36)),T.P(18)),false); return p; }
    Rectangle Item(int i){return new Rectangle(T.P((Dots!=null||Icon?19:16)+i%Cols*Cw),T.P(36+i/Cols*Ch),T.P(Cw-6),T.P(Ch-6));}
    int At(Point pt){for(int i=0;i<N;i++)if(Item(i).Contains(pt))return i;return -1;}
    void Drag(int x){ var b=Item(0); float k=(x-b.X-T.P(150f))/(b.Width-T.P(164f)); Val=70+(int)Math.Round(Math.Max(0,Math.Min(1,k))*18)*5; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e){ if(Slid!=null&&At(e.Location)==0){drag=true;Drag(e.X);} }
    protected override void OnMouseUp(MouseEventArgs e){ if(drag){drag=false;Slid(Val);} }
    protected override void OnMouseMove(MouseEventArgs e){ if(drag){Drag(e.X);return;} int i=At(e.Location);if(i!=over){over=i;Cursor=i<0?Cursors.Default:Cursors.Hand;Invalidate();}}
    protected override void OnMouseLeave(EventArgs e){over=-1;Invalidate();}
    protected override void OnMouseClick(MouseEventArgs e){int i=At(e.Location); if(i>=0&&!(Slid!=null&&i==0)){Act(i);Invalidate();}}
    protected override void OnPaint(PaintEventArgs e){ var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new SolidBrush(T.Hi)) g.FillPath(b,Shape());
        var mid=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter;
        for(int i=0;i<N;i++){ var box=Item(i);
            if(Slid!=null&&i==0){ using(var b=new SolidBrush(T.Card)) g.FillPath(b,T.Round(box,T.P(16)));
                TextRenderer.DrawText(g,Lang.Tr("Scale")+": "+Val+"%",Font,new Rectangle(box.X+T.P(8),box.Y,T.P(136),box.Height),T.Fg,TextFormatFlags.VerticalCenter);
                int x0=box.X+T.P(150), x1=box.Right-T.P(14), y=box.Y+box.Height/2, bx=x0+(x1-x0)*(Val-70)/90;
                using(var pen=new Pen(T.Muted,T.P(4))) g.DrawLine(pen,x0,y,x1,y);
                using(var pen=new Pen(T.Accent,T.P(4))) g.DrawLine(pen,x0,y,bx,y);
                using(var b=new SolidBrush(T.Accent)) g.FillEllipse(b,bx-T.P(9),y-T.P(9),T.P(18),T.P(18)); continue; }
            if(Dots==null&&!Icon){ using(var b=new SolidBrush(over==i?T.Accent:T.Card)) g.FillPath(b,T.Round(box,T.P(16)));
                if(Flags){ Flag.Draw(g,i,new Rectangle(box.X+T.P(8),box.Y+(box.Height-T.P(22))/2,T.P(22),T.P(22))); }
                TextRenderer.DrawText(g,Label(i),Face.For(Label(i),Font),Flags?new Rectangle(box.X+T.P(34),box.Y,box.Width-T.P(34),box.Height):box,over==i?T.OnAccent:T.Fg,mid); continue; }
            var icon=new Rectangle(box.X+(box.Width-T.P(64))/2,box.Y+T.P(over==i?0:6),T.P(64),T.P(64));
            using(var b=new SolidBrush(Dots==null?T.Accent:Dots[i])) g.FillEllipse(b,icon);
            using(var pen=new Pen(T.Fg,Dots!=null&&T.Id==i?4:1)) g.DrawEllipse(pen,icon);
            if(Glyphs!=null){ using(var f=new Font("Segoe MDL2 Assets",18*T.S)) TextRenderer.DrawText(g,Glyphs[i],f,icon,T.OnAccent,mid); }
            else if(Icon&&i==1){ using(var pen=new Pen(T.OnAccent,T.P(4f))){ var box2=Rectangle.Inflate(icon,-T.P(15),-T.P(15));
                    g.DrawPath(pen,T.Round(box2,T.P(20))); g.DrawEllipse(pen,Rectangle.Inflate(box2,-T.P(9),-T.P(9))); }
                using(var b=new SolidBrush(T.OnAccent)) g.FillEllipse(b,icon.X+T.P(39),icon.Y+T.P(19),T.P(6),T.P(6)); }
            else if(Icon){ var c=T.OnAccent; var tint=new ImageAttributes();
                tint.SetColorMatrix(new ColorMatrix(new[]{new float[]{0,0,0,0,0},new float[]{0,0,0,0,0},new float[]{0,0,0,0,0},new float[]{0,0,0,1,0},new float[]{c.R/255f,c.G/255f,c.B/255f,0,1}}));
                var mark=Res.Get("github"); g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(mark,Rectangle.Inflate(icon,-T.P(11),-T.P(11)),0,0,mark.Width,mark.Height,GraphicsUnit.Pixel,tint); tint.Dispose(); }
            TextRenderer.DrawText(g,Label(i),Font,new Rectangle(box.X,box.Y+T.P(74),box.Width,T.P(24)),T.Fg,TextFormatFlags.HorizontalCenter); }
    }
}
class Server { public string Addr, Name, Mode="", Lang=""; public int Players, Max, Ping=-1; public bool Locked; }

static class Face {
    static PrivateFontCollection fonts=new PrivateFontCollection();
    static Dictionary<string,Font> other=new Dictionary<string,Font>();
    [DllImport("gdi32")] static extern IntPtr AddFontMemResourceEx(IntPtr data,uint size,IntPtr reserved,ref uint count);
    static Face(){ foreach(var name in new[]{"Geist-Regular.ttf","Geist-Bold.ttf"}) try{
        using(var stream=typeof(Face).Assembly.GetManifestResourceStream(name)){ var bytes=new BinaryReader(stream).ReadBytes((int)stream.Length);
            var mem=Marshal.AllocCoTaskMem(bytes.Length); Marshal.Copy(bytes,0,mem,bytes.Length); fonts.AddMemoryFont(mem,bytes.Length); uint count=0; AddFontMemResourceEx(mem,(uint)bytes.Length,IntPtr.Zero,ref count); } }catch(Exception){} }
    public static Font Make(float size){return Make(size,FontStyle.Regular);}
    public static Font Make(float size,FontStyle style){ return fonts.Families.Length>0?new Font(fonts.Families[0],size,style):new Font("Segoe UI",size,style); }
    public static Font For(string text,Font f){ bool need=false; foreach(char c in text) if(c>=0x370&&!(c>=0x400&&c<0x530)&&!(c>=0x2000&&c<0x2200)){need=true;break;}
        if(!need)return f; var key=f.Size+":"+f.Style; Font x; if(!other.TryGetValue(key,out x))other[key]=x=new Font("Segoe UI",f.Size,f.Style); return x; }
}
class Anim {
    public static float K=1;
    public event Action Tick;
    static List<Anim> live=new List<Anim>(); static bool running; static AutoResetEvent wake=new AutoResetEvent(false);
    [DllImport("winmm")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("user32")] static extern IntPtr GetDC(IntPtr w);
    [DllImport("user32")] static extern int ReleaseDC(IntPtr w,IntPtr dc);
    [DllImport("gdi32")] static extern int GetDeviceCaps(IntPtr dc,int index);
    public void Start(){ if(!live.Contains(this))live.Add(this); if(!running){running=true;Run();} wake.Set(); }
    public void Stop(){ live.Remove(this); }
    public void Dispose(){ Stop(); }
    static void Run(){
        var ui=SynchronizationContext.Current; if(ui==null)SynchronizationContext.SetSynchronizationContext(ui=new WindowsFormsSynchronizationContext());
        var dc=GetDC(IntPtr.Zero); int hz=GetDeviceCaps(dc,116); ReleaseDC(IntPtr.Zero,dc);
        double frame=1000.0/Math.Max(60,Math.Min(240,hz)); timeBeginPeriod(1);
        new Thread(()=>{ var clock=Stopwatch.StartNew(); double last=0;
            while(true){ if(live.Count==0){ wake.WaitOne(); last=clock.Elapsed.TotalMilliseconds-frame; } double wait=frame-(clock.Elapsed.TotalMilliseconds-last); Thread.Sleep(Math.Max(1,(int)wait));
                double now=clock.Elapsed.TotalMilliseconds; float k=(float)(Math.Min(50,now-last)/15.6); last=now;
                try{ ui.Send(_=>{ K=k; foreach(var a in live.ToArray()) if(a.Tick!=null)a.Tick(); },null); }catch(Exception){ if(Application.OpenForms.Count==0)return; } }
        }){IsBackground=true}.Start(); }
}
static class Tongue {
    // name, then two-letter codes, then word beginnings
    static string[] Table={"English:en:eng,анг","Russian:ru:rus,рус","Spanish:es:esp,spa","Portuguese:pt,br:port,bras,brazil","Romanian:ro:rom,rum","Indonesian:id:indo,bahasa",
        "Polish:pl:pol","Turkish:tr:tur,tür","Arabic:ar:arab,عرب","German:de:ger,deu","French:fr:fre,fra","Italian:it:ita","Thai:th:thai,ไทย","Vietnamese:vn:viet,việt",
        "Czech:cz,cs:cze,čes,ces","Hungarian:hu:hun,magy","Ukrainian:ua,uk:ukr,укр","Serbian / Balkan:rs,sr:serb,srp,balkan,hrvat,bosn","Chinese:cn,zh:chin,中"};
    public static Image Icon(string name){
        string[] names={"English","Russian","Spanish","Portuguese","Romanian","Indonesian","Polish","Turkish","Arabic","German","French","Italian","Thai","Vietnamese","Czech","Hungarian","Ukrainian","Serbian / Balkan","Chinese"};
        int i=Array.IndexOf(names,name); return i<0?null:Res.Get("gb ru es pt ro id pl tr sa de fr it th vn cz hu ua rs cn".Split(new char[]{' '})[i]); }
    public static List<string> Of(string text){
        var found=new List<string>(); var t=(text??"").ToLowerInvariant(); var words=Regex.Split(t,@"[^\p{L}\p{M}]+");
        foreach(var row in Table){ var p=row.Split(new char[]{':'});
            foreach(var w in words){ if(w=="")continue;
                bool hit=(w.Length==2&&t.Length<=12&&Array.IndexOf(p[1].Split(new char[]{','}),w)>=0)||Array.Exists(p[2].Split(new char[]{','}),stem=>w.StartsWith(stem,StringComparison.Ordinal));
                if(hit){found.Add(p[0]);break;} } }
        if(found.Count==0)found.Add("Other"); return found; }
}
class Cover : Form {
    public Cover(){ FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual; ShowInTaskbar=false; DoubleBuffered=true; Opacity=1; }
    protected override bool ShowWithoutActivation{get{return true;}}
}
static class Res {
    static Dictionary<string,Image> cache=new Dictionary<string,Image>();
    public static Image Get(string name){ Image im; if(!cache.TryGetValue(name,out im)) cache[name]=im=Image.FromStream(typeof(Res).Assembly.GetManifestResourceStream(name+".png")); return im; }
}
static class Flag {
    static string[] F="gb cn in es fr sa bd pt ru pk id de jp tz in in tr in vn kr it th ir pl nl ua ro gr cz se".Split(new char[]{' '});
    public static void Draw(Graphics g,int i,Rectangle r){ g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.DrawImage(Res.Get(F[i]),r); }
}
static class Lang {
    public static int Cur;
    static string[] Keys="Favorites|Internet|Play|Refresh|Options|Themes|Game folder|Nickname|Server address|Password|Not full|Not empty|No password|Add favorite|Remove|Light|Dark|Contrast|Made by|Host name|Players|Ping|Mode|Language|Player|Score|Rule|Value|Scale|Save passwords|Animations|Close after Play|Auto refresh|Start fullscreen|On|Off|Enter a server like 127.0.0.1:7777|Choose the folder with gta_sa.exe and samp.exe.|Nickname: 3 to 20 characters, no spaces.|Pick a server first.|Password cannot contain spaces or quotes.|Starting game...|Added to favorites.|Loading server list...|Checking | servers|: no reply|: no player list (empty or too many players)|Could not load list: |Could not start: |Support|About|Contact|Connect|Copy server info|Single player".Split(new char[]{'|'});
    static string[] Full={"Nederlands|Favorieten|Internet|Spelen|Vernieuwen|Opties|Thema's|Spelmap|Bijnaam|Serveradres|Wachtwoord|Niet vol|Niet leeg|Geen wachtwoord|Favoriet toevoegen|Verwijderen|Licht|Donker|Contrast|Gemaakt door|Servernaam|Spelers|Ping|Modus|Taal|Speler|Score|Regel|Waarde|Schaal|Wachtwoorden bewaren|Animaties|Sluiten na start|Auto vernieuwen|Start schermvullend|Aan|Uit|Voer een server in zoals 127.0.0.1:7777|Kies de map met gta_sa.exe en samp.exe.|Bijnaam: 3 tot 20 tekens, zonder spaties.|Kies eerst een server.|Wachtwoord mag geen spaties of aanhalingstekens bevatten.|Spel starten...|Toegevoegd aan favorieten.|Serverlijst laden...|Controleren: | servers|: geen antwoord|: geen spelerslijst (leeg of te veel spelers)|Lijst laden mislukt: |Starten mislukt: |Steun|Over|Contact|Verbinden|Serverinfo kopiëren|Alleen spelen","Français|Favoris|Internet|Jouer|Actualiser|Options|Thèmes|Dossier du jeu|Pseudo|Adresse du serveur|Mot de passe|Non complet|Non vide|Sans mot de passe|Ajouter aux favoris|Retirer|Clair|Sombre|Contraste|Créé par|Nom du serveur|Joueurs|Ping|Mode|Langue|Joueur|Score|Règle|Valeur|Échelle|Garder les mots de passe|Animations|Fermer après lancement|Actualisation auto|Démarrer en plein écran|Oui|Non|Entrez un serveur comme 127.0.0.1:7777|Choisissez le dossier avec gta_sa.exe et samp.exe.|Pseudo : 3 à 20 caractères, sans espaces.|Choisissez d’abord un serveur.|Le mot de passe ne peut contenir ni espaces ni guillemets.|Lancement du jeu...|Ajouté aux favoris.|Chargement des serveurs...|Vérification de | serveurs|: aucune réponse|: pas de liste (vide ou trop de joueurs)|Échec du chargement : |Échec du lancement : |Soutenir|À propos|Contact|Se connecter|Copier les infos|Solo","Deutsch|Favoriten|Internet|Spielen|Aktualisieren|Optionen|Designs|Spielordner|Spitzname|Serveradresse|Passwort|Nicht voll|Nicht leer|Ohne Passwort|Favorit hinzufügen|Entfernen|Hell|Dunkel|Kontrast|Erstellt von|Servername|Spieler|Ping|Modus|Sprache|Spieler|Punkte|Regel|Wert|Größe|Passwörter speichern|Animationen|Nach Start schließen|Auto-Aktualisierung|Im Vollbild starten|An|Aus|Server eingeben, z. B. 127.0.0.1:7777|Ordner mit gta_sa.exe und samp.exe wählen.|Spitzname: 3 bis 20 Zeichen, ohne Leerzeichen.|Zuerst einen Server wählen.|Passwort darf keine Leer- oder Anführungszeichen enthalten.|Spiel startet...|Zu Favoriten hinzugefügt.|Serverliste wird geladen...|Prüfe | Server|: keine Antwort|: keine Spielerliste (leer oder zu viele)|Liste nicht geladen: |Start fehlgeschlagen: |Unterstützen|Über|Kontakt|Verbinden|Serverinfo kopieren|Einzelspieler","Español|Favoritos|Internet|Jugar|Actualizar|Opciones|Temas|Carpeta del juego|Apodo|Dirección del servidor|Contraseña|No lleno|No vacío|Sin contraseña|Añadir favorito|Quitar|Claro|Oscuro|Contraste|Hecho por|Nombre|Jugadores|Ping|Modo|Idioma|Jugador|Puntos|Regla|Valor|Escala|Guardar contraseñas|Animaciones|Cerrar al jugar|Actualización auto|Iniciar en pantalla completa|Sí|No|Escribe un servidor como 127.0.0.1:7777|Elige la carpeta con gta_sa.exe y samp.exe.|Apodo: de 3 a 20 caracteres, sin espacios.|Elige primero un servidor.|La contraseña no puede tener espacios ni comillas.|Iniciando el juego...|Añadido a favoritos.|Cargando servidores...|Comprobando | servidores|: sin respuesta|: sin lista de jugadores (vacío o demasiados)|No se pudo cargar: |No se pudo iniciar: |Apoyar|Acerca de|Contacto|Conectar|Copiar información|Un jugador"};
    static string[] K2="Single player|Mods|Not full|Not empty|No password|Add favorite|Remove|Host name|Players|Ping|Mode|Language|Light|Dark|Contrast|Made by|Browse|My mods|Open folder|Nexus API key|Add file|Get Mod Loader|Open Nexus Mods|Guide|Download|Installed|Popular|Downloads|Newest|Updated|Name|Scale|Save passwords|Animations|Close after Play|Auto refresh|Start fullscreen|On|Off|Default order|Connect|Copy server info|Support|About|Contact|Got it|All languages|Rule|Value|by|scroll down for more|Loading mods...|Starting game...|Choose your game folder first.".Split(new char[]{'|'});
    static string[] Rows={"中文|单人游戏|模组|未满|非空|无密码|收藏|删除|服务器名|玩家|延迟|模式|语言|浅色|深色|对比|制作者|浏览|我的模组|打开文件夹|Nexus API 密钥|添加文件|获取 Mod Loader|打开 Nexus Mods|指南|下载|已安装|热门|下载量|最新|最近更新|名称|缩放|保存密码|动画|启动后关闭|自动刷新|全屏启动|开|关|默认排序|连接|复制服务器信息|支持|关于|联系|知道了|所有语言|规则|值|作者|向下滚动查看更多|正在加载模组...|正在启动游戏...|请先选择游戏文件夹。","हिन्दी|सिंगल प्लेयर|मॉड|भरा नहीं|खाली नहीं|बिना पासवर्ड|पसंदीदा में जोड़ें|हटाएँ|सर्वर का नाम|खिलाड़ी|पिंग|मोड|भाषा|हल्का|गहरा|कंट्रास्ट|निर्माता|ब्राउज़|मेरे मॉड|फ़ोल्डर खोलें|Nexus API कुंजी|फ़ाइल जोड़ें|Mod Loader लें|Nexus Mods खोलें|गाइड|डाउनलोड|इंस्टॉल है|लोकप्रिय|डाउनलोड संख्या|नवीनतम|अपडेट हुए|नाम|आकार|पासवर्ड सहेजें|एनीमेशन|खेलने पर बंद करें|स्वतः रिफ़्रेश|फ़ुलस्क्रीन में खोलें|चालू|बंद|डिफ़ॉल्ट क्रम|जुड़ें|सर्वर जानकारी कॉपी करें|सहयोग|परिचय|संपर्क|समझ गया|सभी भाषाएँ|नियम|मान|द्वारा|और देखने के लिए नीचे स्क्रॉल करें|मॉड लोड हो रहे हैं...|गेम शुरू हो रहा है...|पहले गेम फ़ोल्डर चुनें।","Español|Un jugador|Mods|No lleno|No vacío|Sin contraseña|Añadir favorito|Quitar|Nombre del servidor|Jugadores|Ping|Modo|Idioma|Claro|Oscuro|Contraste|Hecho por|Explorar|Mis mods|Abrir carpeta|Clave API de Nexus|Añadir archivo|Obtener Mod Loader|Abrir Nexus Mods|Guía|Descargar|Instalado|Populares|Descargas|Más nuevos|Actualizados|Nombre|Escala|Guardar contraseñas|Animaciones|Cerrar al jugar|Actualización auto|Pantalla completa al iniciar|Sí|No|Orden predeterminado|Conectar|Copiar información|Apoyar|Acerca de|Contacto|Entendido|Todos los idiomas|Regla|Valor|por|baja para ver más|Cargando mods...|Iniciando el juego...|Elige primero la carpeta del juego.","Français|Solo|Mods|Non complet|Non vide|Sans mot de passe|Ajouter aux favoris|Retirer|Nom du serveur|Joueurs|Ping|Mode|Langue|Clair|Sombre|Contraste|Créé par|Parcourir|Mes mods|Ouvrir le dossier|Clé API Nexus|Ajouter un fichier|Obtenir Mod Loader|Ouvrir Nexus Mods|Guide|Télécharger|Installé|Populaires|Téléchargements|Nouveaux|Mis à jour|Nom|Échelle|Garder les mots de passe|Animations|Fermer après lancement|Actualisation auto|Plein écran au démarrage|Oui|Non|Ordre par défaut|Se connecter|Copier les infos|Soutenir|À propos|Contact|Compris|Toutes les langues|Règle|Valeur|par|faites défiler pour en voir plus|Chargement des mods...|Lancement du jeu...|Choisissez d’abord le dossier du jeu.","العربية|لعب فردي|التعديلات|غير ممتلئ|غير فارغ|بلا كلمة مرور|أضف للمفضلة|إزالة|اسم الخادم|اللاعبون|البنغ|النمط|اللغة|فاتح|داكن|تباين|من صنع|تصفح|تعديلاتي|فتح المجلد|مفتاح Nexus API|إضافة ملف|تحميل Mod Loader|فتح Nexus Mods|الدليل|تنزيل|مثبّت|الشائعة|التنزيلات|الأحدث|المحدّثة|الاسم|الحجم|حفظ كلمات المرور|الحركات|إغلاق بعد التشغيل|تحديث تلقائي|بدء بملء الشاشة|تشغيل|إيقاف|الترتيب الافتراضي|اتصال|نسخ معلومات الخادم|الدعم|حول|تواصل|فهمت|كل اللغات|القاعدة|القيمة|بواسطة|مرر للأسفل للمزيد|جارٍ تحميل التعديلات...|جارٍ تشغيل اللعبة...|اختر مجلد اللعبة أولاً.","বাংলা|একক খেলা|মড|পূর্ণ নয়|খালি নয়|পাসওয়ার্ড ছাড়া|প্রিয়তে যোগ|সরান|সার্ভারের নাম|খেলোয়াড়|পিং|মোড|ভাষা|হালকা|গাঢ়|কনট্রাস্ট|নির্মাতা|ব্রাউজ|আমার মড|ফোল্ডার খুলুন|Nexus API কী|ফাইল যোগ|Mod Loader নিন|Nexus Mods খুলুন|গাইড|ডাউনলোড|ইনস্টল আছে|জনপ্রিয়|ডাউনলোড সংখ্যা|নতুন|হালনাগাদ|নাম|স্কেল|পাসওয়ার্ড সংরক্ষণ|অ্যানিমেশন|খেলার পর বন্ধ|স্বয়ংক্রিয় রিফ্রেশ|পূর্ণ পর্দায় শুরু|চালু|বন্ধ|ডিফল্ট ক্রম|সংযোগ|সার্ভার তথ্য কপি|সহায়তা|সম্পর্কে|যোগাযোগ|বুঝেছি|সব ভাষা|নিয়ম|মান|লেখক|আরও দেখতে নিচে স্ক্রল করুন|মড লোড হচ্ছে...|গেম চালু হচ্ছে...|আগে গেম ফোল্ডার বেছে নিন।","Português|Um jogador|Mods|Não cheio|Não vazio|Sem senha|Adicionar favorito|Remover|Nome do servidor|Jogadores|Ping|Modo|Idioma|Claro|Escuro|Contraste|Feito por|Explorar|Meus mods|Abrir pasta|Chave API Nexus|Adicionar arquivo|Obter Mod Loader|Abrir Nexus Mods|Guia|Baixar|Instalado|Populares|Downloads|Mais novos|Atualizados|Nome|Escala|Salvar senhas|Animações|Fechar ao jogar|Atualização automática|Iniciar em tela cheia|Sim|Não|Ordem padrão|Conectar|Copiar informações|Apoiar|Sobre|Contato|Entendi|Todos os idiomas|Regra|Valor|por|role para ver mais|Carregando mods...|Iniciando o jogo...|Escolha primeiro a pasta do jogo.","Русский|Одиночная игра|Моды|Не полный|Не пустой|Без пароля|В избранное|Удалить|Название сервера|Игроки|Пинг|Режим|Язык|Светлая|Тёмная|Контраст|Автор:|Обзор|Мои моды|Открыть папку|Ключ Nexus API|Добавить файл|Скачать Mod Loader|Открыть Nexus Mods|Руководство|Скачать|Установлен|Популярные|Загрузки|Новые|Обновлённые|Имя|Масштаб|Сохранять пароли|Анимации|Закрывать после запуска|Автообновление|Полный экран при запуске|Вкл|Выкл|Порядок по умолчанию|Подключиться|Копировать данные|Поддержка|О программе|Связаться|Понятно|Все языки|Правило|Значение|автор|прокрутите, чтобы увидеть больше|Загрузка модов...|Запуск игры...|Сначала выберите папку игры.","اردو|سنگل پلیئر|موڈز|بھرا نہیں|خالی نہیں|بغیر پاس ورڈ|پسندیدہ میں شامل کریں|ہٹائیں|سرور کا نام|کھلاڑی|پنگ|موڈ|زبان|ہلکا|گہرا|کنٹراسٹ|تیار کردہ|براؤز|میرے موڈز|فولڈر کھولیں|Nexus API کلید|فائل شامل کریں|Mod Loader حاصل کریں|Nexus Mods کھولیں|رہنما|ڈاؤن لوڈ|انسٹال شدہ|مقبول|ڈاؤن لوڈز|تازہ ترین|اپ ڈیٹ شدہ|نام|سائز|پاس ورڈ محفوظ کریں|اینیمیشن|کھیلنے پر بند کریں|خودکار تازہ کاری|فل سکرین میں شروع|آن|آف|طے شدہ ترتیب|جڑیں|سرور معلومات نقل کریں|مدد|تعارف|رابطہ|سمجھ گیا|تمام زبانیں|قاعدہ|قدر|از|مزید کے لیے نیچے سکرول کریں|موڈز لوڈ ہو رہے ہیں...|گیم شروع ہو رہی ہے...|پہلے گیم فولڈر منتخب کریں۔","Indonesia|Pemain tunggal|Mod|Tidak penuh|Tidak kosong|Tanpa sandi|Tambah favorit|Hapus|Nama server|Pemain|Ping|Mode|Bahasa|Terang|Gelap|Kontras|Dibuat oleh|Jelajahi|Mod saya|Buka folder|Kunci API Nexus|Tambah file|Ambil Mod Loader|Buka Nexus Mods|Panduan|Unduh|Terpasang|Populer|Unduhan|Terbaru|Diperbarui|Nama|Skala|Simpan sandi|Animasi|Tutup setelah main|Segarkan otomatis|Mulai layar penuh|Nyala|Mati|Urutan bawaan|Sambung|Salin info server|Dukung|Tentang|Kontak|Mengerti|Semua bahasa|Aturan|Nilai|oleh|gulir ke bawah untuk lainnya|Memuat mod...|Memulai game...|Pilih folder game dulu.","Deutsch|Einzelspieler|Mods|Nicht voll|Nicht leer|Ohne Passwort|Als Favorit|Entfernen|Servername|Spieler|Ping|Modus|Sprache|Hell|Dunkel|Kontrast|Erstellt von|Durchsuchen|Meine Mods|Ordner öffnen|Nexus-API-Schlüssel|Datei hinzufügen|Mod Loader holen|Nexus Mods öffnen|Anleitung|Laden|Installiert|Beliebt|Downloads|Neueste|Aktualisiert|Name|Größe|Passwörter speichern|Animationen|Nach Start schließen|Auto-Aktualisierung|Im Vollbild starten|An|Aus|Standardsortierung|Verbinden|Serverinfo kopieren|Unterstützen|Über|Kontakt|Verstanden|Alle Sprachen|Regel|Wert|von|für mehr nach unten scrollen|Mods werden geladen...|Spiel startet...|Zuerst den Spielordner wählen.","日本語|シングルプレイ|MOD|満員以外|無人以外|パスワードなし|お気に入り追加|削除|サーバー名|プレイヤー|Ping|モード|言語|ライト|ダーク|コントラスト|作者|探す|自分のMOD|フォルダを開く|Nexus APIキー|ファイル追加|Mod Loaderを入手|Nexus Modsを開く|ガイド|ダウンロード|導入済み|人気|DL数|新着|更新順|名前|拡大率|パスワードを保存|アニメーション|起動後に閉じる|自動更新|全画面で起動|オン|オフ|既定の並び順|接続|サーバー情報をコピー|支援|概要|連絡|了解|すべての言語|ルール|値|作者|下にスクロールして続きを表示|MODを読み込み中...|ゲームを起動中...|先にゲームフォルダを選んでください。","Kiswahili|Mchezaji mmoja|Mod|Haijajaa|Si tupu|Bila nenosiri|Ongeza kipendwa|Ondoa|Jina la seva|Wachezaji|Ping|Hali|Lugha|Angavu|Giza|Utofautishaji|Imetengenezwa na|Vinjari|Mod zangu|Fungua folda|Ufunguo wa Nexus API|Ongeza faili|Pata Mod Loader|Fungua Nexus Mods|Mwongozo|Pakua|Imesakinishwa|Maarufu|Upakuaji|Mpya zaidi|Zilizosasishwa|Jina|Ukubwa|Hifadhi manenosiri|Uhuishaji|Funga baada ya kucheza|Onyesha upya kiotomatiki|Anza skrini nzima|Washa|Zima|Mpangilio chaguomsingi|Unganisha|Nakili taarifa za seva|Saidia|Kuhusu|Wasiliana|Sawa|Lugha zote|Kanuni|Thamani|na|sogeza chini kuona zaidi|Inapakia mod...|Inaanzisha mchezo...|Kwanza chagua folda ya mchezo.","मराठी|सिंगल प्लेयर|मॉड|भरलेले नाही|रिकामे नाही|पासवर्ड नाही|आवडत्यात जोडा|काढा|सर्व्हरचे नाव|खेळाडू|पिंग|मोड|भाषा|फिकट|गडद|कॉन्ट्रास्ट|निर्माता|ब्राउझ|माझे मॉड|फोल्डर उघडा|Nexus API की|फाइल जोडा|Mod Loader मिळवा|Nexus Mods उघडा|मार्गदर्शक|डाउनलोड|इन्स्टॉल आहे|लोकप्रिय|डाउनलोड संख्या|नवीन|अद्ययावत|नाव|आकार|पासवर्ड जतन करा|ॲनिमेशन|खेळल्यावर बंद करा|स्वयं रिफ्रेश|फुलस्क्रीनमध्ये सुरू करा|चालू|बंद|मूळ क्रम|जोडा|सर्व्हर माहिती कॉपी करा|मदत|माहिती|संपर्क|समजले|सर्व भाषा|नियम|मूल्य|द्वारे|अधिकसाठी खाली स्क्रोल करा|मॉड लोड होत आहेत...|गेम सुरू होत आहे...|आधी गेम फोल्डर निवडा.","తెలుగు|సింగిల్ ప్లేయర్|మాడ్‌లు|నిండనివి|ఖాళీ కానివి|పాస్‌వర్డ్ లేనివి|ఇష్టాల్లో చేర్చు|తొలగించు|సర్వర్ పేరు|ఆటగాళ్లు|పింగ్|మోడ్|భాష|లేత|ముదురు|కాంట్రాస్ట్|రూపొందించినవారు|బ్రౌజ్|నా మాడ్‌లు|ఫోల్డర్ తెరువు|Nexus API కీ|ఫైల్ చేర్చు|Mod Loader పొందు|Nexus Mods తెరువు|గైడ్|డౌన్‌లోడ్|ఇన్‌స్టాల్ అయింది|ప్రసిద్ధం|డౌన్‌లోడ్‌లు|కొత్తవి|నవీకరించినవి|పేరు|పరిమాణం|పాస్‌వర్డ్‌లు భద్రపరచు|యానిమేషన్లు|ఆడాక మూసివేయి|స్వయం రిఫ్రెష్|పూర్తి తెరలో ప్రారంభం|ఆన్|ఆఫ్|డిఫాల్ట్ క్రమం|కనెక్ట్|సర్వర్ సమాచారం కాపీ|మద్దతు|గురించి|సంప్రదించు|అర్థమైంది|అన్ని భాషలు|నియమం|విలువ|రచన|మరిన్నింటికి కిందికి స్క్రోల్ చేయండి|మాడ్‌లు లోడ్ అవుతున్నాయి...|గేమ్ ప్రారంభమవుతోంది...|ముందుగా గేమ్ ఫోల్డర్ ఎంచుకోండి.","Türkçe|Tek oyunculu|Modlar|Dolu değil|Boş değil|Şifresiz|Favorilere ekle|Kaldır|Sunucu adı|Oyuncular|Ping|Mod|Dil|Açık|Koyu|Kontrast|Yapan:|Göz at|Modlarım|Klasörü aç|Nexus API anahtarı|Dosya ekle|Mod Loader al|Nexus Mods aç|Rehber|İndir|Kurulu|Popüler|İndirme|En yeni|Güncellenen|Ad|Ölçek|Şifreleri kaydet|Animasyonlar|Oynayınca kapat|Otomatik yenile|Tam ekran başlat|Açık|Kapalı|Varsayılan sıralama|Bağlan|Sunucu bilgisini kopyala|Destek|Hakkında|İletişim|Anladım|Tüm diller|Kural|Değer|yapan|daha fazlası için aşağı kaydır|Modlar yükleniyor...|Oyun başlatılıyor...|Önce oyun klasörünü seç.","தமிழ்|தனி ஆட்டம்|மாட்கள்|நிரம்பாதவை|காலியற்றவை|கடவுச்சொல் இல்லை|பிடித்ததில் சேர்|அகற்று|சேவையக பெயர்|வீரர்கள்|பிங்|முறை|மொழி|வெளிர்|இருள்|மாறுபாடு|உருவாக்கியவர்|உலாவு|என் மாட்கள்|கோப்புறை திற|Nexus API சாவி|கோப்பு சேர்|Mod Loader பெறு|Nexus Mods திற|வழிகாட்டி|பதிவிறக்கு|நிறுவப்பட்டது|பிரபலம்|பதிவிறக்கங்கள்|புதியவை|புதுப்பித்தவை|பெயர்|அளவு|கடவுச்சொல் சேமி|அசைவூட்டங்கள்|விளையாடியதும் மூடு|தானாக புதுப்பி|முழுத்திரையில் தொடங்கு|ஆன்|ஆஃப்|இயல்பு வரிசை|இணை|சேவையக தகவல் நகலெடு|ஆதரவு|பற்றி|தொடர்பு|சரி|அனைத்து மொழிகள்|விதி|மதிப்பு|ஆக்கம்|மேலும் காண கீழே உருட்டவும்|மாட்கள் ஏற்றப்படுகின்றன...|விளையாட்டு தொடங்குகிறது...|முதலில் விளையாட்டு கோப்புறையைத் தேர்ந்தெடுக்கவும்.","Tiếng Việt|Chơi đơn|Mod|Chưa đầy|Không trống|Không mật khẩu|Thêm yêu thích|Xóa|Tên máy chủ|Người chơi|Ping|Chế độ|Ngôn ngữ|Sáng|Tối|Tương phản|Tạo bởi|Duyệt|Mod của tôi|Mở thư mục|Khóa API Nexus|Thêm tệp|Tải Mod Loader|Mở Nexus Mods|Hướng dẫn|Tải xuống|Đã cài|Phổ biến|Lượt tải|Mới nhất|Mới cập nhật|Tên|Tỷ lệ|Lưu mật khẩu|Hiệu ứng|Đóng sau khi chơi|Tự làm mới|Mở toàn màn hình|Bật|Tắt|Thứ tự mặc định|Kết nối|Sao chép thông tin|Ủng hộ|Giới thiệu|Liên hệ|Đã hiểu|Mọi ngôn ngữ|Luật|Giá trị|bởi|cuộn xuống để xem thêm|Đang tải mod...|Đang khởi động game...|Hãy chọn thư mục game trước.","한국어|싱글 플레이|모드|만원 아님|비어 있지 않음|비밀번호 없음|즐겨찾기 추가|삭제|서버 이름|플레이어|핑|게임 모드|언어|밝게|어둡게|고대비|제작|둘러보기|내 모드|폴더 열기|Nexus API 키|파일 추가|Mod Loader 받기|Nexus Mods 열기|안내|다운로드|설치됨|인기|다운로드 수|최신|업데이트순|이름|크기|비밀번호 저장|애니메이션|실행 후 닫기|자동 새로고침|전체 화면 시작|켬|끔|기본 정렬|접속|서버 정보 복사|후원|정보|연락|확인|모든 언어|규칙|값|제작:|아래로 스크롤하여 더 보기|모드 불러오는 중...|게임 시작 중...|먼저 게임 폴더를 선택하세요.","Italiano|Giocatore singolo|Mod|Non pieno|Non vuoto|Senza password|Aggiungi ai preferiti|Rimuovi|Nome server|Giocatori|Ping|Modalità|Lingua|Chiaro|Scuro|Contrasto|Creato da|Esplora|Le mie mod|Apri cartella|Chiave API Nexus|Aggiungi file|Ottieni Mod Loader|Apri Nexus Mods|Guida|Scarica|Installata|Popolari|Download|Più recenti|Aggiornate|Nome|Scala|Salva password|Animazioni|Chiudi dopo l’avvio|Aggiornamento auto|Avvia a schermo intero|Sì|No|Ordine predefinito|Connetti|Copia info server|Supporta|Informazioni|Contatto|Capito|Tutte le lingue|Regola|Valore|di|scorri per vederne altre|Caricamento mod...|Avvio del gioco...|Scegli prima la cartella del gioco.","ไทย|เล่นคนเดียว|ม็อด|ไม่เต็ม|ไม่ว่าง|ไม่มีรหัสผ่าน|เพิ่มรายการโปรด|ลบ|ชื่อเซิร์ฟเวอร์|ผู้เล่น|ปิง|โหมด|ภาษา|สว่าง|มืด|คอนทราสต์|สร้างโดย|เรียกดู|ม็อดของฉัน|เปิดโฟลเดอร์|คีย์ Nexus API|เพิ่มไฟล์|รับ Mod Loader|เปิด Nexus Mods|คู่มือ|ดาวน์โหลด|ติดตั้งแล้ว|ยอดนิยม|ยอดดาวน์โหลด|ใหม่สุด|อัปเดตล่าสุด|ชื่อ|ขนาด|บันทึกรหัสผ่าน|แอนิเมชัน|ปิดหลังเริ่มเล่น|รีเฟรชอัตโนมัติ|เริ่มแบบเต็มจอ|เปิด|ปิด|การเรียงเริ่มต้น|เชื่อมต่อ|คัดลอกข้อมูล|สนับสนุน|เกี่ยวกับ|ติดต่อ|เข้าใจแล้ว|ทุกภาษา|กฎ|ค่า|โดย|เลื่อนลงเพื่อดูเพิ่ม|กำลังโหลดม็อด...|กำลังเริ่มเกม...|เลือกโฟลเดอร์เกมก่อน","فارسی|تک‌نفره|مادها|پر نشده|خالی نیست|بدون رمز|افزودن به علاقه‌مندی|حذف|نام سرور|بازیکنان|پینگ|حالت|زبان|روشن|تیره|کنتراست|ساخته|مرور|مادهای من|باز کردن پوشه|کلید Nexus API|افزودن فایل|دریافت Mod Loader|باز کردن Nexus Mods|راهنما|دانلود|نصب شده|محبوب|دانلودها|جدیدترین|به‌روزشده|نام|اندازه|ذخیره رمزها|پویانمایی|بستن پس از اجرا|تازه‌سازی خودکار|شروع تمام‌صفحه|روشن|خاموش|ترتیب پیش‌فرض|اتصال|کپی اطلاعات سرور|حمایت|درباره|تماس|متوجه شدم|همه زبان‌ها|قانون|مقدار|از|برای دیدن بیشتر پایین بروید|در حال بارگذاری مادها...|در حال اجرای بازی...|ابتدا پوشه بازی را انتخاب کنید.","Polski|Tryb solo|Mody|Niepełne|Niepuste|Bez hasła|Dodaj do ulubionych|Usuń|Nazwa serwera|Gracze|Ping|Tryb|Język|Jasny|Ciemny|Kontrast|Autor:|Przeglądaj|Moje mody|Otwórz folder|Klucz API Nexus|Dodaj plik|Pobierz Mod Loader|Otwórz Nexus Mods|Poradnik|Pobierz|Zainstalowany|Popularne|Pobrania|Najnowsze|Zaktualizowane|Nazwa|Skala|Zapisuj hasła|Animacje|Zamknij po starcie|Autoodświeżanie|Start na pełnym ekranie|Wł.|Wył.|Domyślna kolejność|Połącz|Kopiuj dane serwera|Wsparcie|O programie|Kontakt|Rozumiem|Wszystkie języki|Reguła|Wartość|autor:|przewiń w dół po więcej|Wczytywanie modów...|Uruchamianie gry...|Najpierw wybierz folder gry.","Nederlands|Alleen spelen|Mods|Niet vol|Niet leeg|Geen wachtwoord|Favoriet toevoegen|Verwijderen|Servernaam|Spelers|Ping|Modus|Taal|Licht|Donker|Contrast|Gemaakt door|Bladeren|Mijn mods|Map openen|Nexus API-sleutel|Bestand toevoegen|Mod Loader halen|Nexus Mods openen|Uitleg|Downloaden|Geïnstalleerd|Populair|Downloads|Nieuwste|Bijgewerkt|Naam|Schaal|Wachtwoorden bewaren|Animaties|Sluiten na start|Auto vernieuwen|Start schermvullend|Aan|Uit|Standaardvolgorde|Verbinden|Serverinfo kopiëren|Steun|Over|Contact|Begrepen|Alle talen|Regel|Waarde|door|scrol omlaag voor meer|Mods laden...|Spel starten...|Kies eerst je spelmap.","Українська|Одиночна гра|Моди|Не повний|Не порожній|Без пароля|В обране|Вилучити|Назва сервера|Гравці|Пінг|Режим|Мова|Світла|Темна|Контраст|Автор:|Огляд|Мої моди|Відкрити теку|Ключ Nexus API|Додати файл|Отримати Mod Loader|Відкрити Nexus Mods|Довідка|Завантажити|Встановлено|Популярні|Завантаження|Нові|Оновлені|Назва|Масштаб|Зберігати паролі|Анімації|Закривати після запуску|Автооновлення|Повний екран під час запуску|Увімк|Вимк|Типовий порядок|Під’єднатися|Копіювати дані|Підтримка|Про програму|Зв’язок|Зрозуміло|Усі мови|Правило|Значення|автор|прокрутіть, щоб побачити більше|Завантаження модів...|Запуск гри...|Спершу виберіть теку гри.","Română|Un jucător|Moduri|Neplin|Negol|Fără parolă|Adaugă la favorite|Elimină|Numele serverului|Jucători|Ping|Mod|Limbă|Luminos|Întunecat|Contrast|Creat de|Răsfoiește|Modurile mele|Deschide dosarul|Cheie API Nexus|Adaugă fișier|Ia Mod Loader|Deschide Nexus Mods|Ghid|Descarcă|Instalat|Populare|Descărcări|Cele mai noi|Actualizate|Nume|Scală|Salvează parolele|Animații|Închide după pornire|Reîmprospătare automată|Pornire pe tot ecranul|Da|Nu|Ordine implicită|Conectare|Copiază datele serverului|Sprijin|Despre|Contact|Am înțeles|Toate limbile|Regulă|Valoare|de|derulează pentru mai multe|Se încarcă modurile...|Se pornește jocul...|Alege mai întâi dosarul jocului.","Ελληνικά|Ατομικό|Mods|Όχι γεμάτοι|Όχι άδειοι|Χωρίς κωδικό|Στα αγαπημένα|Αφαίρεση|Όνομα διακομιστή|Παίκτες|Ping|Λειτουργία|Γλώσσα|Ανοιχτό|Σκούρο|Αντίθεση|Δημιουργός:|Περιήγηση|Τα mods μου|Άνοιγμα φακέλου|Κλειδί Nexus API|Προσθήκη αρχείου|Λήψη Mod Loader|Άνοιγμα Nexus Mods|Οδηγός|Λήψη|Εγκατεστημένο|Δημοφιλή|Λήψεις|Νεότερα|Ενημερωμένα|Όνομα|Κλίμακα|Αποθήκευση κωδικών|Κινήσεις|Κλείσιμο μετά την εκκίνηση|Αυτόματη ανανέωση|Εκκίνηση σε πλήρη οθόνη|Ναι|Όχι|Προεπιλεγμένη σειρά|Σύνδεση|Αντιγραφή στοιχείων|Υποστήριξη|Σχετικά|Επικοινωνία|Εντάξει|Όλες οι γλώσσες|Κανόνας|Τιμή|από|κάντε κύλιση για περισσότερα|Φόρτωση mods...|Εκκίνηση παιχνιδιού...|Επιλέξτε πρώτα τον φάκελο του παιχνιδιού.","Čeština|Hra jednoho hráče|Mody|Neplné|Neprázdné|Bez hesla|Přidat do oblíbených|Odebrat|Název serveru|Hráči|Ping|Režim|Jazyk|Světlý|Tmavý|Kontrast|Vytvořil|Procházet|Moje mody|Otevřít složku|Klíč Nexus API|Přidat soubor|Získat Mod Loader|Otevřít Nexus Mods|Návod|Stáhnout|Nainstalováno|Oblíbené|Stažení|Nejnovější|Aktualizované|Název|Měřítko|Ukládat hesla|Animace|Zavřít po spuštění|Automatická obnova|Spustit na celou obrazovku|Zap|Vyp|Výchozí řazení|Připojit|Kopírovat údaje|Podpora|O aplikaci|Kontakt|Rozumím|Všechny jazyky|Pravidlo|Hodnota|od|posuňte dolů pro další|Načítání modů...|Spouštění hry...|Nejprve vyberte složku hry.","Svenska|Enspelarläge|Moddar|Inte full|Inte tom|Utan lösenord|Lägg till favorit|Ta bort|Servernamn|Spelare|Ping|Läge|Språk|Ljust|Mörkt|Kontrast|Skapad av|Bläddra|Mina moddar|Öppna mappen|Nexus API-nyckel|Lägg till fil|Hämta Mod Loader|Öppna Nexus Mods|Guide|Ladda ner|Installerad|Populära|Nedladdningar|Nyaste|Uppdaterade|Namn|Skala|Spara lösenord|Animationer|Stäng efter start|Uppdatera automatiskt|Starta i helskärm|På|Av|Standardordning|Anslut|Kopiera serverinfo|Stöd|Om|Kontakt|Uppfattat|Alla språk|Regel|Värde|av|rulla ner för fler|Läser in moddar...|Startar spelet...|Välj spelmappen först."};
    static int rowFor=-1; static string[] row;
    static string[] Guide_={"NederlandsZo mod je je spelVoor je begintGebruik voor mods een aparte kopie van GTA San Andreas 1.0, zodat je schone spel en SA-MP veilig blijven. Kies die met Spelmap.1. Installeer Mod Loader (één keer)Vanta biedt bij de eerste keer openen aan om Mod Loader en CLEO Redux te installeren. Kies Ja. Negeert het spel je mods, dan heb je ook een ASI Loader nodig.2. Haal een modZoek of scrol in Bladeren en klik op Downloaden.\nGratis Nexus-account: de pagina van de mod opent. Klik daar op Manual download, houd Vanta open en kies Ja als er gevraagd wordt om te installeren.\nPremium: klik op Sign in to Nexus en mods worden direct geïnstalleerd (zodra Nexus Mods Vanta heeft geregistreerd).\nHeb je al een bestand? Gebruik Bestand toevoegen.3. Gebruik je modsOpen Mijn mods. Vink een mod aan of uit, of klik op Verwijderen. Sluit daarna het spel en druk op Spelen bij Alleen spelen.Als een mod niet werktLees de pagina op Nexus. Sommige mods hebben extra’s nodig zoals CLEO, of moet je met de hand installeren. Crasht het spel, verwijder dan de laatst toegevoegde mod. Lukt een .7z of .rar niet, pak die dan zelf uit in de map modloader.Online serversMods kunnen SA-MP laten crashen of je op sommige servers een ban opleveren. Lees eerst de serverregels. Installeer alleen mods die je vertrouwt.","FrançaisComment modder votre jeuAvant de commencerUtilisez une copie séparée de GTA San Andreas 1.0 pour les mods, afin de garder votre jeu et SA-MP intacts. Choisissez-la avec Dossier du jeu.1. Installez Mod Loader (une fois)À la première ouverture, Vanta propose d’installer Mod Loader et CLEO Redux. Répondez Oui. Si le jeu ignore vos mods, il vous faut aussi un ASI Loader.2. Obtenez un modDans Parcourir, cherchez puis cliquez sur Télécharger.\nCompte Nexus gratuit : la page du mod s’ouvre. Cliquez sur Manual download, gardez Vanta ouvert et répondez Oui pour installer.\nPremium : cliquez sur Sign in to Nexus et les mods s’installent directement (une fois Vanta enregistré par Nexus Mods).\nFichier déjà téléchargé ? Utilisez Ajouter un fichier.3. Utilisez vos modsOuvrez Mes mods. Cochez ou décochez un mod, ou cliquez sur Retirer. Fermez ensuite le jeu et appuyez sur Jouer en mode Solo.Si un mod ne marche pasLisez sa page sur Nexus. Certains mods demandent CLEO ou une installation manuelle. Si le jeu plante, retirez le dernier mod ajouté. Si un .7z ou .rar ne s’installe pas, extrayez-le vous-même dans le dossier modloader.Serveurs en ligneLes mods peuvent faire planter SA-MP ou vous faire bannir de certains serveurs. Lisez leurs règles. N’installez que des mods de confiance.","DeutschSo moddest du dein SpielBevor du anfängstNutze für Mods eine eigene Kopie von GTA San Andreas 1.0, damit dein sauberes Spiel und SA-MP heil bleiben. Wähle sie mit Spielordner.1. Mod Loader installieren (einmalig)Beim ersten Start bietet Vanta an, Mod Loader und CLEO Redux zu installieren. Wähle Ja. Ignoriert das Spiel deine Mods, brauchst du auch einen ASI Loader.2. Eine Mod holenSuche unter Durchsuchen und klicke auf Laden.\nKostenloses Nexus-Konto: Die Seite der Mod öffnet sich. Klicke dort auf Manual download, lass Vanta offen und bestätige die Installation mit Ja.\nPremium: Klicke auf Sign in to Nexus, dann werden Mods direkt installiert (sobald Nexus Mods Vanta registriert hat).\nDatei schon da? Nutze Datei hinzufügen.3. Mods verwendenÖffne Meine Mods. Hake eine Mod an oder ab, oder klicke auf Entfernen. Schließe dann das Spiel und drücke Spielen unter Einzelspieler.Wenn eine Mod nicht gehtLies ihre Seite auf Nexus. Manche brauchen CLEO oder müssen von Hand installiert werden. Stürzt das Spiel ab, entferne die zuletzt hinzugefügte Mod. Klappt eine .7z oder .rar nicht, entpacke sie selbst in den Ordner modloader.Online-ServerMods können SA-MP zum Absturz bringen oder zu einem Bann führen. Lies zuerst die Serverregeln. Installiere nur Mods, denen du vertraust.","EspañolCómo modificar tu juegoAntes de empezarUsa una copia aparte de GTA San Andreas 1.0 para los mods, así tu juego limpio y SA-MP quedan a salvo. Elígela con Carpeta del juego.1. Instala Mod Loader (una vez)La primera vez que abres Vanta, ofrece instalar Mod Loader y CLEO Redux. Di Sí. Si el juego ignora los mods, también necesitas un ASI Loader.2. Consigue un modEn Explorar, busca y pulsa Descargar.\nCuenta gratuita de Nexus: se abre la página del mod. Pulsa Manual download, deja Vanta abierto y di Sí cuando pida instalar.\nPremium: pulsa Sign in to Nexus y los mods se instalan directamente (cuando Nexus Mods registre Vanta).\n¿Ya tienes el archivo? Usa Añadir archivo.3. Usa tus modsAbre Mis mods. Marca o desmarca un mod, o pulsa Quitar. Luego cierra el juego y pulsa Jugar en Un jugador.Si un mod no funcionaLee su página en Nexus. Algunos necesitan CLEO o instalación manual. Si el juego se cierra, quita el último mod añadido. Si un .7z o .rar no se instala, extráelo tú en la carpeta modloader.Servidores en líneaLos mods pueden colgar SA-MP o hacer que te expulsen de algunos servidores. Lee antes sus reglas. Instala solo mods de confianza."};
    public static string[] Guide(){ var name=Words(Cur)[0]; foreach(var g in Guide_){ var p=g.Split(new char[]{'\u0001'}); if(p[0]==name){ var t=new string[p.Length-1]; Array.Copy(p,1,t,0,t.Length); return t; } } return null; }
    public static string Tr(string k){
        if(rowFor!=Cur){ rowFor=Cur; row=null; var lang=Words(Cur)[0]; foreach(var line in Rows){ var p=line.Split(new char[]{'|'}); if(p[0]==lang)row=p; } }
        if(row!=null){ int j=Array.IndexOf(K2,k); if(j>=0)return row[j+1]; } int i=Array.IndexOf(Keys,k); if(i<0)return k; var name=Words(Cur)[0];
        foreach(var f in Full){var p=f.Split(new char[]{'|'}); if(p[0]==name)return p[i+1];}
        return i<10?Words(Cur)[i+1]:k; }
    public static string[] Words(int i){return All[i].Split(new char[]{'|'});}
    public static string[] All={
"English|Favorites|Internet|Play|Refresh|Options|Themes|Game folder|Nickname|Server address|Password",
"中文|收藏|互联网|开始|刷新|选项|主题|游戏目录|昵称|服务器地址|密码",
"हिन्दी|पसंदीदा|इंटरनेट|खेलें|ताज़ा करें|विकल्प|थीम|गेम फ़ोल्डर|उपनाम|सर्वर पता|पासवर्ड",
"Español|Favoritos|Internet|Jugar|Actualizar|Opciones|Temas|Carpeta del juego|Apodo|Dirección del servidor|Contraseña",
"Français|Favoris|Internet|Jouer|Actualiser|Options|Thèmes|Dossier du jeu|Pseudo|Adresse du serveur|Mot de passe",
"العربية|المفضلة|الإنترنت|العب|تحديث|خيارات|السمات|مجلد اللعبة|الاسم المستعار|عنوان الخادم|كلمة المرور",
"বাংলা|প্রিয়|ইন্টারনেট|খেলুন|রিফ্রেশ|বিকল্প|থিম|গেম ফোল্ডার|ডাকনাম|সার্ভার ঠিকানা|পাসওয়ার্ড",
"Português|Favoritos|Internet|Jogar|Atualizar|Opções|Temas|Pasta do jogo|Apelido|Endereço do servidor|Senha",
"Русский|Избранное|Интернет|Играть|Обновить|Настройки|Темы|Папка игры|Ник|Адрес сервера|Пароль",
"اردو|پسندیدہ|انٹرنیٹ|کھیلیں|تازہ کریں|اختیارات|تھیمز|گیم فولڈر|عرفیت|سرور پتہ|پاس ورڈ",
"Indonesia|Favorit|Internet|Main|Segarkan|Opsi|Tema|Folder game|Nama panggilan|Alamat server|Kata sandi",
"Deutsch|Favoriten|Internet|Spielen|Aktualisieren|Optionen|Designs|Spielordner|Spitzname|Serveradresse|Passwort",
"日本語|お気に入り|インターネット|プレイ|更新|設定|テーマ|ゲームフォルダ|ニックネーム|サーバーアドレス|パスワード",
"Kiswahili|Vipendwa|Intaneti|Cheza|Onyesha upya|Chaguo|Mandhari|Folda ya mchezo|Jina la utani|Anwani ya seva|Nenosiri",
"मराठी|आवडते|इंटरनेट|खेळा|रिफ्रेश|पर्याय|थीम|गेम फोल्डर|टोपणनाव|सर्व्हर पत्ता|पासवर्ड",
"తెలుగు|ఇష్టమైనవి|ఇంటర్నెట్|ఆడు|రిఫ్రెష్|ఎంపికలు|థీమ్‌లు|గేమ్ ఫోల్డర్|మారుపేరు|సర్వర్ చిరునామా|పాస్‌వర్డ్",
"Türkçe|Favoriler|İnternet|Oyna|Yenile|Seçenekler|Temalar|Oyun klasörü|Takma ad|Sunucu adresi|Şifre",
"தமிழ்|பிடித்தவை|இணையம்|விளையாடு|புதுப்பி|விருப்பங்கள்|தீம்கள்|விளையாட்டு கோப்புறை|புனைப்பெயர்|சேவையக முகவரி|கடவுச்சொல்",
"Tiếng Việt|Yêu thích|Internet|Chơi|Làm mới|Tùy chọn|Giao diện|Thư mục game|Biệt danh|Địa chỉ máy chủ|Mật khẩu",
"한국어|즐겨찾기|인터넷|플레이|새로고침|옵션|테마|게임 폴더|닉네임|서버 주소|비밀번호",
"Italiano|Preferiti|Internet|Gioca|Aggiorna|Opzioni|Temi|Cartella di gioco|Soprannome|Indirizzo server|Password",
"ไทย|รายการโปรด|อินเทอร์เน็ต|เล่น|รีเฟรช|ตัวเลือก|ธีม|โฟลเดอร์เกม|ชื่อเล่น|ที่อยู่เซิร์ฟเวอร์|รหัสผ่าน",
"فارسی|علاقه‌مندی‌ها|اینترنت|بازی|تازه‌سازی|گزینه‌ها|پوسته‌ها|پوشه بازی|نام مستعار|آدرس سرور|رمز عبور",
"Polski|Ulubione|Internet|Graj|Odśwież|Opcje|Motywy|Folder gry|Pseudonim|Adres serwera|Hasło",
"Nederlands|Favorieten|Internet|Spelen|Vernieuwen|Opties|Thema's|Spelmap|Bijnaam|Serveradres|Wachtwoord",
"Українська|Обране|Інтернет|Грати|Оновити|Налаштування|Теми|Тека гри|Нік|Адреса сервера|Пароль",
"Română|Favorite|Internet|Joacă|Reîmprospătează|Opțiuni|Teme|Dosarul jocului|Poreclă|Adresa serverului|Parolă",
"Ελληνικά|Αγαπημένα|Διαδίκτυο|Παίξε|Ανανέωση|Επιλογές|Θέματα|Φάκελος παιχνιδιού|Ψευδώνυμο|Διεύθυνση διακομιστή|Κωδικός",
"Čeština|Oblíbené|Internet|Hrát|Obnovit|Možnosti|Motivy|Složka hry|Přezdívka|Adresa serveru|Heslo",
"Svenska|Favoriter|Internet|Spela|Uppdatera|Alternativ|Teman|Spelmapp|Smeknamn|Serveradress|Lösenord"};
}
class Launcher : Form {
    string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"SampLauncher","settings.txt");
    string folder=""; List<string> favs=new List<string>(); List<Server> all=new List<Server>(), shown=new List<Server>(); bool internet;
    TextBox nick=Box(), addr=Box(), search=Box(); Label info=new Label{ForeColor=T.Muted};
    Table list=new Table(new[]{"","Host name","Players","Ping","Mode","Language"},new[]{.04f,.40f,.11f,.07f,.24f,.14f}),
        players=new Table(new[]{"Player","Score"},new[]{.7f,.3f}), rules=new Table(new[]{"Rule","Value"},new[]{.45f,.55f});
    RButton tabS, tabM, keyB, installB, nexusB; bool solo, modTab; ModView modList=new ModView(); RButton guideB, sortB; int modSort, modGen, modOffset, modTotal; bool modBusy; Timer typing; RButton browseB, mineB, dirB; List<Mod> online=new List<Mod>(); Timer watch; RButton tabF, tabI, fFull, fEmpty, fPass, play, add, del, refresh, game, min, close, themes, credit, options; Folder links, looks, opts, langs, more; RButton samp, savesB, toolsB;
    Dictionary<string,string> pw=new Dictionary<string,string>(); int scale=100, lang; bool savePw=true, quit, auto, full=true; Font title;
    static TextBox Box(){return new TextBox{BackColor=T.Card,ForeColor=T.Fg,BorderStyle=BorderStyle.None,Font=Face.Make(13)};}
    RButton B(string s, Action a){var b=new RButton(s,a);Controls.Add(b);return b;}

    Launcher() {
        Text="Vanta"; try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch(Exception){}; BackColor=T.Bg; ForeColor=T.Fg; Font=Face.Make(10);
        FormBorderStyle=FormBorderStyle.None; WindowState=FormWindowState.Maximized; KeyPreview=true; DoubleBuffered=true; Opacity=0;
        tabF=B("Favorites",()=>Tab(false)); tabI=B("Internet",()=>Tab(true)); tabS=B("Single player",()=>Solo(true)); tabM=B("Mods",ShowMods);
        keyB=B("Sign in to Nexus",NexusButton); installB=B("Add file",InstallMod);
        nexusB=B("Open Nexus Mods",()=>Web("https://www.nexusmods.com/games/gtasanandreas?modSort=trending"));
        sortB=B("Popular",()=>{ modSort=(modSort+1)%5; sortB.Text=SortNames[modSort]; sortB.Invalidate(); LoadMods(true); });
        typing=new Timer{Interval=450}; typing.Tick+=delegate{ typing.Stop(); if(modTab&&!modList.Local)LoadMods(true); }; modList.More=()=>LoadMods(false);
        guideB=B("Guide",ShowGuide); browseB=B("Browse",ShowMods); mineB=B("My mods",ShowInstalled); dirB=B("Open folder",()=>{ if(HasGame()){ Directory.CreateDirectory(ModDir(true)); Web(ModDir(true)); } });
        Controls.Add(modList); modList.Has=IsInstalled; modList.Act=ModAct;
        fFull=B("Not full",()=>Toggle(fFull)); fEmpty=B("Not empty",()=>Toggle(fEmpty)); fPass=B("No password",()=>Toggle(fPass));
        add=B("Add favorite",AddFav); del=B("Remove",RemoveFav); refresh=B("Refresh",()=>{ if(internet)netCache=null; Tab(internet); }); game=B("Game folder",Choose); savesB=B("Saves folder",()=>{ try{ Directory.CreateDirectory(SavesDir()); Web(SavesDir()); }catch(Exception e){info.Text="Could not open the saves folder: "+e.Message;} }); savesB.Visible=false; toolsB=B("Reinstall mod tools",Reinstall); toolsB.Visible=false;
        play=B("Play",Play); play.On=true; play.Font=Face.Make(14,FontStyle.Bold);
        links=new Folder(2,2,90,110,i=>i==0?"GitHub":"Instagram",i=>{ try{Process.Start(new ProcessStartInfo(i==0?"https://github.com/exus3":"https://www.instagram.com/pasha.exuse/"){UseShellExecute=true});}catch(Exception ex){info.Text="Could not open link: "+ex.Message;} }){Icon=true};
        looks=new Folder(4,4,90,110,i=>i<2?Lang.Tr(i==0?"Light":"Dark"):Lang.Tr("Contrast")+" "+(i-1),Theme){Dots=new[]{Color.White,Color.FromArgb(18,25,34),Color.FromArgb(255,230,0),Color.FromArgb(0,240,255)}};
        opts=new Folder(8,1,340,40,OptText,SetOpt){Slid=v=>{scale=v;Rescale();SaveOpts();}};
        langs=new Folder(30,3,160,34,i=>Lang.All[i].Split(new char[]{'|'})[0],i=>{lang=i;Words();SaveOpts();langs.Shut();}){Flags=true};
        more=new Folder(3,3,100,110,i=>Lang.Tr(new[]{"Support","About","Contact"}[i]),More){Icon=true,Top_=92,Glyphs=new[]{"\uEB51","\uE946","\uE715"}};
        samp=B("VantaLauncher:SAMP",()=>Open(more)); Controls.Add(more);
        themes=B("Themes",()=>Open(looks)); options=B("Options",()=>Open(opts));
        credit=B("Made by Winchester and exuse",()=>Open(links)); Controls.AddRange(new Control[]{links,looks,opts,langs});
        rules.Pick=OpenRule;
        min=B("–",()=>WindowState=FormWindowState.Minimized); close=B("✕",Close);
        Controls.AddRange(new Control[]{nick,addr,search,info,list,rules});
        list.Pick=i=>{menu.Hide();addr.Text=shown[i].Addr;Details();}; list.Open=Play; list.Menu=RowMenu; list.Head=HeaderClick; MouseDown+=delegate{menu.Hide();};
        search.TextChanged+=delegate{ if(!modTab){Show_();return;} typing.Stop(); typing.Start(); };
        KeyDown+=(s,e)=>{ if(e.KeyCode==Keys.Escape&&menu.Visible){menu.Hide();return;} if(e.KeyCode==Keys.F11||e.KeyCode==Keys.Escape){ bool full=FormBorderStyle==FormBorderStyle.None;
            WindowState=FormWindowState.Normal; FormBorderStyle=full?FormBorderStyle.Sizable:FormBorderStyle.None; if(!full)WindowState=FormWindowState.Maximized; } };
        try{ var l=File.ReadAllLines(file); folder=l[0]; nick.Text=l[1]; addr.Text=l[2]; for(int i=3;i<l.Length;i++)favs.Add(l[i]); }catch(Exception){}
        int id=1; try{id=int.Parse(File.ReadAllText(file+".theme2"));}catch(Exception){} Theme(id);
        LoadOpts(); scale=Math.Max(70,Math.Min(160,scale)); opts.Val=scale; Words(); Rescale();
        if(!full){WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.Sizable;WindowState=FormWindowState.Maximized;}
        var downloads=new Timer{Interval=2000}; downloads.Tick+=delegate{Offer();}; downloads.Start();
        var again=new Timer{Interval=30000}; again.Tick+=delegate{if(auto&&!internet&&!solo)Tab(false);}; again.Start();
        Action<RButton,string> G=(b,g)=>b.Glyph=g;
        var fade=new Anim(); fade.Tick+=delegate{ Opacity+=.07*Anim.K; if(Opacity>=1)fade.Stop(); };
        Shown+=delegate{ AutoDetect(); BeginInvoke((Action)OfferTools); G(tabF,"\uEB52"); G(tabI,"\uE774"); G(tabS,"\uE7FC"); G(tabM,"\uEA86"); NexusLabel(); G(keyB,"\uE8D7"); G(installB,"\uE896");  G(nexusB,"\uE8A7"); G(guideB,"\uE897"); G(play,"\uE768"); G(refresh,"\uE72C"); G(options,"\uE713"); G(themes,"\uE790"); G(game,"\uE8B7"); G(savesB,"\uE74E"); G(toolsB,"\uE72C");
            G(add,"\uE710"); G(del,"\uE74D"); G(credit,"\uE77B"); G(samp,"\uE7FC"); G(fFull,"\uE716"); G(fEmpty,"\uE77B"); G(fPass,"\uE72E"); Invalidate(true); fade.Start(); Tab(false); };
        FormClosing+=delegate{Store();};
    }
    void P(Control c,int x,int y,int w,int h){c.SetBounds(T.P(x),T.P(y),T.P(w),T.P(h));}
    void Anchor(Folder f,int right){f.Right_=T.P(right); if(f.Visible)f.Grow();}
    protected override void OnResize(EventArgs e){ base.OnResize(e); if(close==null)return;
        int W=(int)(ClientSize.Width/T.S),H=(int)(ClientSize.Height/T.S),side=Math.Max(260,W/4),lw=W-side-60;
        P(close,W-60,16,40,34); P(min,W-106,16,40,34); P(credit,W-400,16,280,34); P(options,W-518,16,110,34); P(themes,W-636,16,110,34);
        P(samp,W-388,58,228,30); Anchor(more,W-160); Anchor(links,W-120); Anchor(looks,W-526); Anchor(opts,W-408); Anchor(langs,W-120);
        P(tabF,20,64,130,38); P(tabI,158,64,130,38); P(tabS,296,64,170,38); P(search,634,71,Math.Max(120,lw-626),28); P(tabM,474,64,120,38);
        P(fFull,20,112,130,32); P(fEmpty,158,112,130,32); P(fPass,296,112,170,32);
        P(list,20,156,lw,H-300); P(rules,lw+40,100,side,H-244);
        int y=H-104; P(modList,20,112,W-40,H-232); P(browseB,20,y-4,110,38); P(mineB,138,y-4,130,38); P(dirB,276,y-4,140,38); P(keyB,424,y-4,160,38); P(installB,592,y-4,220,38); P(nexusB,300,y+48,190,38); P(sortB,20,y+48,110,38); P(guideB,498,y+48,110,38);
        P(nick,20,y,200,30); P(addr,260,y,240,30);
        P(add,536,y-4,150,38); P(del,698,y-4,110,38); P(refresh,20,y+48,110,38); P(game,138,y+48,150,38); P(savesB,296,y+48,160,38); P(toolsB,616,y+48,220,38);
        P(play,W-side-20,y-4,side,64); P(info,modTab?846:solo?468:300,y+50,Math.Max(100,modTab?W-866:solo?W-side-498:W-side-330),40); Invalidate(true);
    }
    protected override void OnPaint(PaintEventArgs e){
        TextRenderer.DrawText(e.Graphics,"Vanta",title,new Point(T.P(70),T.P(12)),T.Fg);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
        e.Graphics.FillPath(Brushes.White,T.Round(new Rectangle(T.P(20),T.P(10),T.P(44),T.P(44)),T.P(16)));
        e.Graphics.DrawImage(Res.Get("logo"),new Rectangle(T.P(23),T.P(13),T.P(38),T.P(38)));
        if(modTab){ if(search.Visible){ e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; var rr=Rectangle.Inflate(search.Bounds,T.P(8),T.P(6));
            using(var b=new SolidBrush(T.Card)) e.Graphics.FillPath(b,T.Round(rr,T.P(18)));
            using(var icons=new Font("Segoe MDL2 Assets",11*T.S)) TextRenderer.DrawText(e.Graphics,"\uE721",icons,new Point(search.Left-T.P(34),search.Top+T.P(2)),T.Muted); } return; }
        if(solo){ var card=new Rectangle(T.P(20),T.P(112),ClientSize.Width-T.P(40),play.Top-T.P(132));
            using(var b=new LinearGradientBrush(card,T.Mix(T.Card,T.Accent,.3f),T.Card,60f)) e.Graphics.FillPath(b,T.Round(card,T.P(36)));
            var centre=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter; int mid=card.Top+card.Height/2;
            using(var big=Face.Make(36*T.S,FontStyle.Bold)) TextRenderer.DrawText(e.Graphics,"GTA: San Andreas",big,new Rectangle(card.X,mid-T.P(80),card.Width,T.P(90)),T.Fg,centre);
            TextRenderer.DrawText(e.Graphics,Lang.Tr("Single player"),Font,new Rectangle(card.X,mid+T.P(20),card.Width,T.P(36)),T.Muted,centre);
            return; }
        foreach(var box in new[]{nick,addr,search}){ var rr=Rectangle.Inflate(box.Bounds,T.P(8),T.P(6)); using(var b=new SolidBrush(T.Card)) e.Graphics.FillPath(b,T.Round(rr,T.P(18))); }
        TextRenderer.DrawText(e.Graphics,"\uE721",new Font("Segoe MDL2 Assets",11*T.S),new Point(search.Left-T.P(34),search.Top+T.P(2)),T.Muted);
        using(var line=new LinearGradientBrush(new Rectangle(0,0,Width,4),T.Accent,Color.FromArgb(236,72,153),0f)) e.Graphics.FillRectangle(line,0,0,Width,T.P(4));
        int y=list.Bottom+T.P(14); 
        TextRenderer.DrawText(e.Graphics,Lang.Tr("Nickname"),Font,new Point(T.P(18),y),T.Muted);
        TextRenderer.DrawText(e.Graphics,Lang.Tr("Server address"),Font,new Point(T.P(258),y),T.Muted);
        
    }
    Cover cover;
    // cross-fade: keep a picture of the old look on top while the new theme paints underneath
    void Theme(int id){
        if(cover!=null){cover.Close();cover=null;}
        if(!Visible||!T.Anim||id==T.Id||WindowState==FormWindowState.Minimized){ApplyTheme(id);return;}
        try{ var area=RectangleToScreen(ClientRectangle); var shot=new Bitmap(area.Width,area.Height);
            using(var g=Graphics.FromImage(shot)) g.CopyFromScreen(area.Location,Point.Empty,area.Size);
            var c=cover=new Cover{Bounds=area,BackgroundImage=shot}; c.Show(this); c.Refresh();
            ApplyTheme(id); Refresh();
            float t=0; var fade=new Anim(); fade.Tick+=delegate{ t+=.05f*Anim.K;
                if(c.IsDisposed||t>=1){ fade.Stop(); if(!c.IsDisposed)c.Close(); shot.Dispose(); if(cover==c)cover=null; }
                else c.Opacity=1-t*t*(3-2*t); }; fade.Start(); }
        catch(Exception){ if(cover!=null){cover.Close();cover=null;} ApplyTheme(id); } }
    void ApplyTheme(int id){ T.Set(id); BackColor=T.Bg; ForeColor=T.Fg;
        foreach(var x in new[]{nick,addr,search}){x.BackColor=T.Card;x.ForeColor=T.Fg;} info.ForeColor=T.Muted; Invalidate(true);
        try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".theme2",id.ToString());}catch(Exception){} }
    void Solo(bool on){
        if(modTab){modTab=false; typing.Stop(); search.Text="";} play.Visible=true; savesB.Visible=on; solo=on; tabS.On=on; modTab=false; tabM.On=false; info.AutoEllipsis=true; OnResize(EventArgs.Empty); menu.Hide();
        foreach(var c in new Control[]{toolsB,modList,keyB,installB,nexusB,browseB,mineB,dirB,sortB,guideB}) c.Visible=false;
        foreach(var c in new Control[]{list,rules,search,fFull,fEmpty,fPass,nick,addr,add,del,refresh}) c.Visible=!on;
        if(on){ tabF.On=tabI.On=false; info.Text=""; }
        Invalidate(true); }
    void Web(string url){ try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception e){info.Text="Could not open link: "+e.Message;} }
    // ---- Nexus Mods sign-in: OAuth 2.0 with PKCE (public client, no secret) ----
    const string NexusClientId="";   // Nexus Mods sends this when Vanta is registered
    const int NexusPort=51771;
    static readonly string NexusRedirect="http://127.0.0.1:"+NexusPort+"/callback";
    const string NexusAuth="https://users.nexusmods.com/oauth/";
    readonly object nexusLock=new object(); bool signingIn;
    bool SignedIn(){ return File.Exists(file+".oauth"); }
    static string B64(byte[] b){ return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_'); }
    static string Random32(){ var b=new byte[32]; using(var r=new RNGCryptoServiceProvider()) r.GetBytes(b); return B64(b); }
    void SaveTokens(Dictionary<string,object> t){
        var expires=DateTime.UtcNow.AddSeconds(double.Parse(Get(t,"expires_in"),System.Globalization.CultureInfo.InvariantCulture));
        var text=Get(t,"access_token")+"\n"+Get(t,"refresh_token")+"\n"+expires.Ticks;
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllBytes(file+".oauth",ProtectedData.Protect(Encoding.UTF8.GetBytes(text),null,DataProtectionScope.CurrentUser)); }
    static Dictionary<string,object> TokenRequest(string form){
        ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
        using(var web=new WebClient{Encoding=Encoding.UTF8}){ web.Headers["Content-Type"]="application/x-www-form-urlencoded"; web.Headers["Application-Name"]="Vanta"; web.Headers["Application-Version"]="1.0";
            return (Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(web.UploadString(NexusAuth+"token",form)); } }
    // the current access token, renewed when it is about to run out; "" when signed out
    string AccessToken(){ lock(nexusLock){
        if(!SignedIn())return "";
        string[] l; try{ l=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file+".oauth"),null,DataProtectionScope.CurrentUser)).Split(new char[]{'\n'}); }catch(Exception){return "";}
        if(new DateTime(long.Parse(l[2]),DateTimeKind.Utc)>DateTime.UtcNow.AddMinutes(1))return l[0];
        try{ var t=TokenRequest("grant_type=refresh_token&client_id="+Uri.EscapeDataString(NexusClientId)+"&refresh_token="+Uri.EscapeDataString(l[1])); SaveTokens(t); return Get(t,"access_token"); }
        catch(WebException e){ var res=e.Response as HttpWebResponse; if(res!=null&&(res.StatusCode==HttpStatusCode.BadRequest||res.StatusCode==HttpStatusCode.Unauthorized))File.Delete(file+".oauth"); return ""; } } }
    void NexusButton(){
        if(SignedIn()){ if(MessageBox.Show(this,"Sign out of Nexus Mods?","Nexus Mods",MessageBoxButtons.YesNo)==DialogResult.Yes){ File.Delete(file+".oauth"); NexusLabel(); } return; }
#if TESTING
        if(NexusClientId==""){ SetKey(); return; }
#endif
        if(NexusClientId==""){ Note("Nexus Mods","Instant downloads are coming soon.\n\nVanta is waiting to be registered with Nexus Mods. Until then, press Download, get the file on the website, and Vanta installs it for you."); return; }
        SignIn(); }
    void NexusLabel(){ keyB.Text=SignedIn()?"Sign out of Nexus":"Sign in to Nexus"; keyB.Invalidate(); }
    void SignIn(){ if(signingIn)return;
        var verifier=Random32(); var state=Random32(); string challenge; using(var sha=SHA256.Create()) challenge=B64(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        TcpListener server; try{ server=new TcpListener(IPAddress.Loopback,NexusPort); server.Start(); }catch(SocketException){ info.Text="Could not start the sign-in. Close other copies of Vanta and try again."; return; }
        signingIn=true; info.Text="Finish signing in to Nexus Mods in your browser."; string err=null;
        Web(NexusAuth+"authorize?response_type=code&client_id="+Uri.EscapeDataString(NexusClientId)+"&redirect_uri="+Uri.EscapeDataString(NexusRedirect)
            +"&scope="+Uri.EscapeDataString("openid profile public")+"&state="+state+"&code_challenge="+challenge+"&code_challenge_method=S256");
        Run(()=>{ try{ var code=WaitForCode(server,state);
                SaveTokens(TokenRequest("grant_type=authorization_code&client_id="+Uri.EscapeDataString(NexusClientId)+"&code="+Uri.EscapeDataString(code)+"&redirect_uri="+Uri.EscapeDataString(NexusRedirect)+"&code_verifier="+verifier)); }
              catch(Exception e){err=e.Message;} finally{ server.Stop(); } },
          ()=>{ signingIn=false; NexusLabel(); info.Text=err!=null?"Sign-in failed: "+err:"Signed in to Nexus Mods."; }); }
    // the browser comes back to this PC with a one-time code
    static string WaitForCode(TcpListener server,string state){
        var until=DateTime.UtcNow.AddMinutes(3);
        while(DateTime.UtcNow<until){
            if(!server.Pending()){ Thread.Sleep(100); continue; }
            using(var client=server.AcceptTcpClient()){ client.ReceiveTimeout=3000;
                try{ var stream=client.GetStream(); var line=new StreamReader(stream,Encoding.ASCII).ReadLine();
                    if(line==null||!line.StartsWith("GET /callback?"))continue;
                    var query=line.Split(new char[]{' '})[1].Substring("/callback?".Length); var got=new Dictionary<string,string>();
                    foreach(var part in query.Split(new char[]{'&'})){ var i=part.IndexOf('='); if(i>0)got[part.Substring(0,i)]=Uri.UnescapeDataString(part.Substring(i+1)); }
                    string s,code; if(!got.TryGetValue("state",out s)||s!=state)continue;   // not our request
                    bool ok=got.TryGetValue("code",out code);
                    var body=Encoding.UTF8.GetBytes(ok?"Signed in. You can close this tab and go back to Vanta.":"Sign-in was cancelled. You can close this tab.");
                    var head=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: "+body.Length+"\r\nConnection: close\r\n\r\n");
                    stream.Write(head,0,head.Length); stream.Write(body,0,body.Length);
                    if(!ok)throw new InvalidOperationException("Sign-in was cancelled."); return code; }
                catch(IOException){} } }
        throw new TimeoutException("Sign-in took too long."); }
#if TESTING
    string Key_(){ try{ return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file+".nexus"),null,DataProtectionScope.CurrentUser)); }catch(Exception){return "";} }
    void SetKey(){ var k=AskPassword(Key_(),"Nexus personal API key"); if(k==null)return;
        try{ Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file+".nexus",ProtectedData.Protect(Encoding.UTF8.GetBytes(k.Trim()),null,DataProtectionScope.CurrentUser)); }catch(Exception e){info.Text="Could not save: "+e.Message;return;}
        ShowMods(); }
#endif
    bool HasGame(){ if(File.Exists(Path.Combine(folder,"gta_sa.exe")))return true; info.Text=Lang.Tr("Choose your game folder first."); return false; }
    string ModDir(bool on){ return Path.Combine(folder,on?"modloader":"modloader_disabled"); }
    List<Mod> Installed(){ var list=new List<Mod>(); if(folder=="")return list; list.AddRange(Tools());
        foreach(var on in new[]{true,false}) try{ foreach(var d in Directory.GetDirectories(ModDir(on))){ var n=Path.GetFileName(d); if(n.StartsWith("."))continue;
            var m=new Mod{Name=n,Dir=d,Enabled=on,Summary=on?"Enabled":"Disabled"}; var tag=Path.Combine(d,"vanta.txt");
            if(File.Exists(tag)){ var l=File.ReadAllLines(tag); if(l.Length>1){m.Id=l[0];m.Pic=l[1];} if(l.Length>2&&l[2]!="")m.Summary="Save game in slot "+l[2]; } list.Add(m); } }catch(Exception){}
        return list; }
    Dictionary<string,Image> thumbs=new Dictionary<string,Image>();
    void Thumbs(List<Mod> mods){ var copy=mods.FindAll(x=>x.Pic!=""&&x.Img==null).ToArray(); if(copy.Length==0)return;
        int gen=modGen, next=-1, failed=0, left=Math.Min(6,copy.Length); string why="";
        ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072; ServicePointManager.DefaultConnectionLimit=12;
        for(int w=left;w>0;w--) new Thread(()=>{
            for(int i;gen==modGen&&(i=Interlocked.Increment(ref next))<copy.Length;){ var m=copy[i];
                try{ Image im; lock(thumbs)thumbs.TryGetValue(m.Pic,out im);
                    if(im==null){ using(var web=new WebClient()){ web.Headers["User-Agent"]="Vanta/1.0";
                            using(var big=Pictures.Load(web.DownloadData(m.Pic))){ var small=new Bitmap(384,Math.Max(1,384*big.Height/big.Width),PixelFormat.Format32bppPArgb);
                                using(var g=Graphics.FromImage(small)){ g.InterpolationMode=InterpolationMode.HighQualityBicubic; g.DrawImage(big,0,0,small.Width,small.Height); } im=small; } }
                        lock(thumbs)thumbs[m.Pic]=im; }
                    m.Img=im; BeginInvoke((Action)(()=>modList.Invalidate())); }
                catch(Exception e){ Interlocked.Increment(ref failed); why=e.GetBaseException().Message; } }
            if(Interlocked.Decrement(ref left)==0) try{ BeginInvoke((Action)(()=>{ if(failed>0&&modTab&&gen==modGen)info.Text=failed+" pictures could not load: "+why; })); }catch(InvalidOperationException){}
        }){IsBackground=true}.Start(); }
    static string Plain(string html){ var t=WebUtility.HtmlDecode(WebUtility.HtmlDecode(html)); return Regex.Replace(Regex.Replace(t,"<[^>]*>"," "),@"\s+"," ").Trim(); }
    List<Mod> have=new List<Mod>(); DateTime checkedAt;
    bool IsInstalled(Mod m){ if((DateTime.UtcNow-checkedAt).TotalSeconds>1){have=Installed();checkedAt=DateTime.UtcNow;} return have.Exists(x=>x.Id==m.Id); }
    void ModsPage(){ if(!modTab)search.Text=""; Solo(true); savesB.Visible=false; play.Visible=false; modTab=true; checkedAt=DateTime.MinValue; OnResize(EventArgs.Empty); tabS.On=false; tabM.On=true; foreach(var c in new Control[]{toolsB,modList,keyB,installB,nexusB,browseB,mineB,dirB,sortB,guideB}) c.Visible=true; }
    void ShowInstalled(){ ModsPage(); mineB.On=true; browseB.On=false; modList.Local=true; search.Visible=sortB.Visible=false; modGen++; modBusy=false; var l=Installed(); modList.Fill(l); Thumbs(l); info.Text=l.Count+" installed mods"; Invalidate(true); }
    string Api(string path,string key){ ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072; using(var web=new WebClient{Encoding=Encoding.UTF8}){
        
#if TESTING
        if(!SignedIn()) web.Headers["apikey"]=key; else
#endif
        web.Headers["Authorization"]="Bearer "+key;
        web.Headers["Application-Name"]="Vanta"; web.Headers["Application-Version"]="1.0";
        return web.DownloadString("https://api.nexusmods.com/v1/games/gtasanandreas/mods/"+path); } }
    static string Get(object o,string k){ object v; var d=(Dictionary<string,object>)o; return d.TryGetValue(k,out v)&&v!=null?v.ToString():""; }
    static readonly string[] SortNames={"Popular","Downloads","Newest","Updated","Name"};
    void ShowMods(){ ModsPage(); browseB.On=true; mineB.On=false; modList.Local=false; search.Visible=sortB.Visible=true; Invalidate(true); LoadMods(true);
        if(!File.Exists(file+".modguide")){ try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".modguide","1");}catch(Exception){} BeginInvoke((Action)ShowGuide); } }
    // the whole catalogue, one page at a time, from the Nexus v2 GraphQL API
    void LoadMods(bool reset){
        if(!reset&&(modBusy||modOffset>=modTotal))return;
        if(reset){ modGen++; modOffset=0; modTotal=0; online=new List<Mod>(); modList.Fill(online); }
        modBusy=true; info.Text=Lang.Tr("Loading mods..."); int gen=modGen, offset=modOffset, total=0; var text=search.Text.Trim(); var got=new List<Mod>(); string err=null;
        var sort=new[]{"endorsements:{direction:DESC}","downloads:{direction:DESC}","createdAt:{direction:DESC}","updatedAt:{direction:DESC}","name:{direction:ASC}"}[modSort];
        Run(()=>{ try{ ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072; var js=new JavaScriptSerializer{MaxJsonLength=int.MaxValue};
                var filter="gameDomainName:[{value:\"gtasanandreas\"}]"+(text==""?"":", name:[{value:"+js.Serialize(text)+", op:WILDCARD}]");
                var query="{ mods(filter:{"+filter+"}, sort:[{"+sort+"}], count: 40, offset: "+offset+") { totalCount nodes { modId name summary author pictureUrl adultContent } } }";
                using(var web=new WebClient{Encoding=Encoding.UTF8}){ web.Headers["Content-Type"]="application/json"; web.Headers["Application-Name"]="Vanta"; web.Headers["Application-Version"]="1.0";
                    var reply=(Dictionary<string,object>)js.DeserializeObject(web.UploadString("https://api.nexusmods.com/v2/graphql",js.Serialize(new Dictionary<string,string>{{"query",query}})));
                    if(reply.ContainsKey("errors"))throw new InvalidOperationException(Get(((object[])reply["errors"])[0],"message"));
                    var page=(Dictionary<string,object>)((Dictionary<string,object>)reply["data"])["mods"]; total=Convert.ToInt32(page["totalCount"]);
                    foreach(var o in (object[])page["nodes"]){ if(Get(o,"adultContent")=="True")continue;
                        got.Add(new Mod{Id=Get(o,"modId"),Name=Get(o,"name"),Author=Get(o,"author"),Summary=Plain(Get(o,"summary")),Pic=Get(o,"pictureUrl")}); } } }
            catch(Exception e){err=e.Message;} },
          ()=>{ if(gen!=modGen)return; modBusy=false; if(!modTab||modList.Local)return;
                if(err!=null){info.Text="Could not load mods: "+err;return;}
                modOffset=offset+40; modTotal=total; online.AddRange(got); modList.Invalidate(); Thumbs(got);
                info.Text=online.Count+" / "+total+" "+Lang.Tr("Mods")+(modOffset<total?" · "+Lang.Tr("scroll down for more"):""); }); }
    void ModAct(Mod m,int what){
        if(m.Id=="tool"){ try{ if(what==0)Web(ToolPage(m.Name));
                else if(what==1){ if(MessageBox.Show(this,"Remove "+m.Name+"? Mods that need it will stop working.","Remove mod tool",MessageBoxButtons.YesNo)!=DialogResult.Yes)return; File.Delete(m.Dir); File.Delete(m.Dir+".off"); ShowInstalled(); }
                else if(what==2){ if(m.Enabled)File.Move(m.Dir,m.Dir+".off"); else File.Move(m.Dir+".off",m.Dir); ShowInstalled(); } }
            catch(Exception e){info.Text="Could not change the mod (is the game running?): "+e.Message;} return; }
        if(what==0){ long id; if(!long.TryParse(m.Id,out id)||id<=0){info.Text="This mod has no Nexus Mods page.";return;}
            if(!modList.Local&&!modList.Has(m)&&File.Exists(Path.Combine(folder,"gta_sa.exe"))) Watch(m,""); else Web("https://www.nexusmods.com/gtasanandreas/mods/"+m.Id); return; }
        if(modList.Local){
            try{ if(what==1){ if(MessageBox.Show(this,"Delete "+m.Name+"?"+(m.Summary.StartsWith("Save game")?"\nIts save game will be removed too.":""),"Remove mod",MessageBoxButtons.YesNo)!=DialogResult.Yes)return; RemoveSaves(m.Dir,slot=>MessageBox.Show(this,"The save in slot "+slot+" has changed since it was installed. You may have saved your own game over it.\n\nRemove it anyway?","Save changed",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes); Directory.Delete(m.Dir,true); ShowInstalled(); }
                else if(what==2){ Directory.CreateDirectory(ModDir(!m.Enabled)); Directory.Move(m.Dir,Path.Combine(ModDir(!m.Enabled),m.Name)); ShowInstalled(); } }
            catch(Exception e){info.Text="Could not change the mod (is the game running?): "+e.Message;}
            return; }
        if(what!=1||modList.Has(m)||!HasGame())return;
        bool signedIn=SignedIn();
#if TESTING
        signedIn=signedIn||Key_()!="";
#endif
        if(!signedIn){Watch(m,"?tab=files");return;} info.Text="Downloading "+m.Name+"..."; string file_=null, err=null;
        Run(()=>{ try{ var js=new JavaScriptSerializer{MaxJsonLength=int.MaxValue}; var key=AccessToken();
#if TESTING
                if(key=="")key=Key_();
#endif
                if(key=="")throw new InvalidOperationException("Please sign in to Nexus Mods again.");
                var files=(object[])((Dictionary<string,object>)js.DeserializeObject(Api(m.Id+"/files.json",key)))["files"]; object best=null;
                foreach(var o in files) if(Get(o,"category_name")=="MAIN"&&(best==null||long.Parse(Get(o,"uploaded_timestamp"))>long.Parse(Get(best,"uploaded_timestamp"))))best=o;
                if(best==null) foreach(var o in files){ var c=Get(o,"category_name"); if(c!=""&&c!="OLD_VERSION"&&c!="ARCHIVED"&&(best==null||long.Parse(Get(o,"uploaded_timestamp"))>long.Parse(Get(best,"uploaded_timestamp"))))best=o; }
                if(best==null)throw new InvalidOperationException("No file to download, open the mod page.");
                var links=(object[])js.DeserializeObject(Api(m.Id+"/files/"+Get(best,"file_id")+"/download_link.json",key));
                var temp=Path.Combine(Path.GetTempPath(),Path.GetFileName(Get(best,"file_name")));
                using(var web=new WebClient()) web.DownloadFile(Get(links[0],"URI"),temp); file_=temp;
            }catch(WebException e){ var res=e.Response as HttpWebResponse; err=res!=null&&res.StatusCode==HttpStatusCode.Forbidden?"premium":res!=null&&res.StatusCode==HttpStatusCode.Unauthorized?"Please sign in to Nexus Mods again.":e.Message; }
             catch(Exception e){err=e.Message;} },
          ()=>{ if(err=="premium"){ Watch(m,"?tab=files"); return; } if(err!=null){info.Text="Download failed: "+err;return;}
                Install(file_,m,true); }); }
    // free Nexus accounts download on the website: install the archive as soon as it lands in Downloads
    static readonly string[] ModTypes={".zip",".7z",".rar",".cs",".cleo",".asi",".fxt",".b"};
    static bool IsModFile(string path){ return Array.IndexOf(ModTypes,Path.GetExtension(path).ToLower())>=0; }
    static string DownloadsDir(){ var d=Reg(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders","{374DE290-123F-4565-9164-39C4925E467B}");
        return d!=""&&Directory.Exists(d)?d:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads"); }
    static string Mark(FileInfo f){ return f.Length+"/"+f.LastWriteTimeUtc.Ticks; }
    void Front(){ if(WindowState==FormWindowState.Minimized)WindowState=full?FormWindowState.Maximized:FormWindowState.Normal; TopMost=true; Activate(); }
    void Watch(Mod m,string tab){
        visited[m.Id]=m;
        var dir=DownloadsDir(); var before=new Dictionary<string,string>(); var seen=new Dictionary<string,string>();
        // remember what is already there, so only new or changed files count
        try{ foreach(var f in new DirectoryInfo(dir).GetFiles()) if(IsModFile(f.Name)) before[f.FullName]=Mark(f); }catch(Exception){}
        Web("https://www.nexusmods.com/gtasanandreas/mods/"+m.Id+tab);
        var start=DateTime.UtcNow;
        if(watch!=null)watch.Dispose(); var t=watch=new Timer{Interval=2000};
        t.Tick+=delegate{ try{ if((DateTime.UtcNow-start).TotalMinutes>30){t.Dispose();return;}
            foreach(var f in new DirectoryInfo(dir).GetFiles()){ if(!IsModFile(f.Name)||f.Length==0)continue;
                var now=Mark(f); string old; if(before.TryGetValue(f.FullName,out old)&&old==now)continue;
                if(!seen.TryGetValue(f.FullName,out old)||old!=now){ seen[f.FullName]=now; continue; }  // still downloading
                t.Dispose(); Front();
                var yes=MessageBox.Show(this,"Install "+f.Name+" as "+m.Name+"?","Mod downloaded",MessageBoxButtons.YesNo)==DialogResult.Yes; TopMost=false;
                handled.Add(f.FullName); if(yes)Install(f.FullName,m); return; } }catch(Exception){} };
        t.Start(); info.Text="Click Manual download on the website. Vanta then asks to install it. No question? Press Install downloaded mod."; }
    Dictionary<string,Mod> visited=new Dictionary<string,Mod>(); List<string> handled=new List<string>(); string offered="";
    FileInfo NewestDownload(){ FileInfo best=null; DateTime when=DateTime.UtcNow.AddHours(-24);
        try{ foreach(var f in new DirectoryInfo(DownloadsDir()).GetFiles()){ if(!IsModFile(f.Name)||f.Length==0||handled.Contains(f.FullName))continue;
            var t=f.CreationTimeUtc>f.LastWriteTimeUtc?f.CreationTimeUtc:f.LastWriteTimeUtc; if(t>when){when=t;best=f;} } }catch(Exception){}
        return best; }
    // Nexus puts the mod number in the file name, so match it to a mod you opened
    Mod ModFor(string path){ var name=Path.GetFileNameWithoutExtension(path); Mod m;
        foreach(Match hit in Regex.Matches(name,@"(?<=-)\d+(?=-|$| )")) if(visited.TryGetValue(hit.Value,out m))return m;
        return new Mod{Name=name}; }
    void Offer(){ if(!modTab||installB==null)return; var f=NewestDownload(); var path=f==null?"":f.FullName; if(path==offered)return; offered=path;
        installB.On=f!=null; installB.Text=f!=null?"Install downloaded mod":"Add file"; installB.Invalidate();
        if(f!=null)info.Text="Ready to install: "+f.Name; }
    void InstallMod(){ if(!HasGame())return;
        var f=NewestDownload();
        if(f!=null){ var m=ModFor(f.FullName);
            var answer=MessageBox.Show(this,"Install "+f.Name+" as "+m.Name+"?\n\nYes: install it\nNo: choose another file","Install mod",MessageBoxButtons.YesNoCancel);
            if(answer==DialogResult.Cancel)return;
            if(answer==DialogResult.Yes){ handled.Add(f.FullName); Install(f.FullName,m); offered="?"; Offer(); return; } }
        using(var d=new OpenFileDialog{Filter="Mods, scripts and saves|*.zip;*.7z;*.rar;*.cs;*.cleo;*.asi;*.fxt;*.b",Title="Only install mods you trust"}) if(d.ShowDialog()==DialogResult.OK)Install(d.FileName,new Mod{Name=Path.GetFileNameWithoutExtension(d.FileName)}); }
    void Install(string archive,Mod m,bool temporary=false){
        var name=string.Join("_",m.Name.Split(Path.GetInvalidFileNameChars())).Trim(' ','.'); if(name=="")name="mod";
        var dest=Path.Combine(ModDir(true),name); if(Directory.Exists(dest)){info.Text=name+" is already installed.";return;}
        info.Text="Installing "+name+"..."; string err=null, saved="", tool=""; bool needsCleo=false;
        Run(()=>{ try{ Directory.CreateDirectory(dest);
            if(archive.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){ var root=Path.GetFullPath(dest)+Path.DirectorySeparatorChar;
                using(var zip=new ZipArchive(File.OpenRead(archive),ZipArchiveMode.Read)) foreach(var entry in zip.Entries){
                    var target=Path.GetFullPath(Path.Combine(root,entry.FullName));
                    if(!target.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Unsafe file path inside the zip.");
                    if(entry.Name==""){Directory.CreateDirectory(target);continue;}
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using(var from=entry.Open()) using(var to=File.Create(target)) from.CopyTo(to); } }
            else if(!archive.EndsWith(".7z",StringComparison.OrdinalIgnoreCase)&&!archive.EndsWith(".rar",StringComparison.OrdinalIgnoreCase))
                File.Copy(archive,Path.Combine(dest,Path.GetFileName(archive)));
            else { var tar=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"tar.exe"),"-xf \""+archive+"\" -C \""+dest+"\""){UseShellExecute=false,CreateNoWindow=true});
                tar.WaitForExit(); if(tar.ExitCode!=0)throw new InvalidDataException("Windows could not open this archive. Extract it into the modloader folder yourself."); }
            tool=PlaceTool(dest,Path.GetFileName(archive),folder);
            if(tool!=""){ Directory.Delete(dest,true); }
            else { var slots=PlaceSaves(dest,archive.EndsWith(".b",StringComparison.OrdinalIgnoreCase));
            needsCleo=Directory.GetFiles(dest,"*.cs",SearchOption.AllDirectories).Length>0&&!File.Exists(Path.Combine(folder,"cleo.asi"));
            saved=slots;
            File.WriteAllLines(Path.Combine(dest,"vanta.txt"),new[]{m.Id,m.Pic,slots,Prints(slots)}); } }
        catch(Exception e){ err=e.Message; try{Directory.Delete(dest,true);}catch(Exception){} }
          if(temporary) try{File.Delete(archive);}catch(Exception){} },
          ()=>{ checkedAt=DateTime.MinValue;
                if(err!=null){info.Text="Could not install: "+err;return;}
                info.Text=tool!=""?tool+" installed into your game folder.":saved!=""?name+": save added in slot "+saved+". Load it from the game menu."
                    :name+" installed."+(File.Exists(Path.Combine(folder,"modloader.asi"))?"":" Mod Loader itself is not installed yet.")+(needsCleo?" This script also needs CLEO.":"");
                if(modTab){ if(modList.Local)ShowInstalled(); else modList.Invalidate(); } }); }
    // Mod Loader, CLEO and CLEO Redux belong next to gta_sa.exe, not inside modloader
    static string PlaceTool(string dest,string archive,string game){
        var n=archive.ToLower(); if(!n.StartsWith("modloader")&&!n.StartsWith("cleo"))return "";
        foreach(var asi in Directory.GetFiles(dest,"*",SearchOption.AllDirectories)){ var a=Path.GetFileName(asi).ToLower();
            var label=a=="modloader.asi"?"Mod Loader":a=="cleo.asi"?"CLEO":a.StartsWith("cleo_redux")&&a.EndsWith(".asi")?"CLEO Redux":""; if(label=="")continue;
            var from=Path.GetDirectoryName(asi);
            foreach(var file in Directory.GetFiles(from,"*",SearchOption.AllDirectories)){ if(file.ToLower().EndsWith(".exe"))continue;
                var to=Path.Combine(game,file.Substring(from.Length+1)); Directory.CreateDirectory(Path.GetDirectoryName(to));
                if(File.Exists(to)&&!File.Exists(to+".vanta-backup"))File.Copy(to,to+".vanta-backup");
                File.Copy(file,to,true); }
            return label; }
        return ""; }
    // asked once: Mod Loader and CLEO Redux from their official GitHub releases
    bool toolsBusy;
    void OfferTools(){
        if(toolsBusy||File.Exists(file+".tools")||!File.Exists(Path.Combine(folder,"gta_sa.exe")))return;
        bool loader=!File.Exists(Path.Combine(folder,"modloader.asi")), redux=!File.Exists(Path.Combine(folder,"cleo_redux.asi"));
        if(!loader&&!redux)return;
        var names=(loader&&redux?"Mod Loader and CLEO Redux":loader?"Mod Loader":"CLEO Redux");
        if(MessageBox.Show(this,"Install "+names+" into your game folder?\n\n"+folder+"\n\nThey are downloaded from their official GitHub pages. Some servers ban modified games.","Mod tools",MessageBoxButtons.YesNo)!=DialogResult.Yes){ MarkTools(); return; }
        InstallTools(loader,redux); }
    void InstallTools(bool loader,bool redux){
        toolsBusy=true; info.Text="Installing mod tools..."; var game=folder; var done=new List<string>(); var failed=new List<string>();
        Run(()=>{ if(loader)TryTool(game,"thelink2012/modloader","modloader","Mod Loader",done,failed);
                  if(redux)TryTool(game,"cleolibrary/CLEO-Redux","cleo_redux","CLEO Redux",done,failed); },
          ()=>{ toolsBusy=false; checkedAt=DateTime.MinValue;
                if(failed.Count==0){ MarkTools(); info.Text=string.Join(" and ",done.ToArray())+" installed."; }
                else { info.Text="Some mod tools could not be installed."; MessageBox.Show(this,(done.Count>0?"Installed: "+string.Join(", ",done.ToArray())+"\n\n":"")+"Not installed:\n"+string.Join("\n",failed.ToArray()),"Mod tools"); }
                if(modTab&&modList.Local)ShowInstalled(); }); }
    static void TryTool(string game,string repo,string prefix,string label,List<string> done,List<string> failed){
        try{ GetTool(game,repo,prefix); done.Add(label); }catch(Exception e){ failed.Add(label+": "+e.Message); } }
    void Reinstall(){ if(toolsBusy||!HasGame())return;
        if(MessageBox.Show(this,"Download Mod Loader and CLEO Redux again from their official GitHub pages?\n\n"+folder+"\n\nClose the game first.","Reinstall mod tools",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        // switched-off copies are replaced by the fresh ones
        try{ foreach(var f in Directory.GetFiles(folder,"*.asi.off")){ var n=Path.GetFileName(f).ToLower(); if(n.StartsWith("modloader")||n.StartsWith("cleo_redux"))File.Delete(f); } }catch(Exception e){info.Text="Could not reinstall: "+e.Message;return;}
        InstallTools(true,true); }
    // Mod Loader and CLEO show up in My mods; switching one off renames its .asi file
    List<Mod> Tools(){ var list=new List<Mod>();
        foreach(var tool in new[]{new[]{"Mod Loader","modloader.asi"},new[]{"CLEO Redux","cleo_redux.asi"},new[]{"CLEO","cleo.asi"}}){
            var path=Path.Combine(folder,tool[1]); bool on=File.Exists(path); if(!on&&!File.Exists(path+".off"))continue;
            list.Add(new Mod{Id="tool",Name=tool[0],Dir=path,Enabled=on,Summary=on?"Mod tool, enabled":"Mod tool, disabled"}); }
        return list; }
    static string ToolPage(string name){ return name=="Mod Loader"?"https://github.com/thelink2012/modloader":name=="CLEO Redux"?"https://github.com/cleolibrary/CLEO-Redux":"https://github.com/cleolibrary/CLEO5"; }
    void MarkTools(){ try{ Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file+".tools","1"); }catch(Exception){} }
    static WebClient Hub(){ var web=new WebClient{Encoding=Encoding.UTF8}; web.Headers["User-Agent"]="Vanta"; return web; }
    static void GetTool(string game,string repo,string prefix){
        ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
        string json; using(var web=Hub()) json=web.DownloadString("https://api.github.com/repos/"+repo+"/releases/latest");
        var release=(Dictionary<string,object>)new JavaScriptSerializer{MaxJsonLength=int.MaxValue}.DeserializeObject(json);
        string url=null;
        foreach(var o in (object[])release["assets"]){ var n=Get(o,"name").ToLower(); if(n.EndsWith(".zip")&&!n.Contains("x64")&&!n.Contains("pdb")&&!n.Contains("debug")){url=Get(o,"browser_download_url");break;} }
        if(url==null||!url.StartsWith("https://github.com/"+repo+"/",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("No download found for "+repo+".");
        var work=Path.Combine(Path.GetTempPath(),"vanta-"+Guid.NewGuid().ToString("N")); var zipFile=work+".zip";
        try{ using(var web=Hub()) web.DownloadFile(url,zipFile);
            var root=Path.GetFullPath(work)+Path.DirectorySeparatorChar; Directory.CreateDirectory(root);
            using(var zip=new ZipArchive(File.OpenRead(zipFile),ZipArchiveMode.Read)) foreach(var entry in zip.Entries){
                var target=Path.GetFullPath(Path.Combine(root,entry.FullName));
                if(!target.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Unsafe file path inside the zip.");
                if(entry.Name==""){Directory.CreateDirectory(target);continue;}
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using(var from=entry.Open()) using(var to=File.Create(target)) from.CopyTo(to); }
            if(PlaceTool(work,prefix+".zip",game)=="")throw new InvalidDataException("The download from "+repo+" did not contain the expected files.");
        }finally{ try{File.Delete(zipFile);}catch(Exception){} try{Directory.Delete(work,true);}catch(Exception){} } }
    static string SavesDir(){ return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"GTA San Andreas User Files"); }
    static string Print(string path){ using(var sha=System.Security.Cryptography.SHA256.Create()) using(var f=File.OpenRead(path)) return Convert.ToBase64String(sha.ComputeHash(f)); }
    static string Prints(string slots){ if(slots=="")return ""; var list=new List<string>();
        foreach(var n in slots.Split(new char[]{','})) list.Add(Print(Path.Combine(SavesDir(),"GTASAsf"+n.Trim()+".b")));
        return string.Join(",",list.ToArray()); }
    // removed saves are moved to a backup folder, so a mistake can be undone
    static void RemoveSaves(string modDir,Func<string,bool> removeChanged){
        var tag=Path.Combine(modDir,"vanta.txt"); if(!File.Exists(tag))return; var l=File.ReadAllLines(tag); if(l.Length<3||l[2]=="")return;
        var slots=l[2].Split(new char[]{','}); var prints=l.Length>3?l[3].Split(new char[]{','}):new string[0];
        for(int i=0;i<slots.Length;i++){ int n; if(!int.TryParse(slots[i].Trim(),out n)||n<1||n>8)continue;
            var save=Path.Combine(SavesDir(),"GTASAsf"+n+".b"); if(!File.Exists(save))continue;
            if((i>=prints.Length||prints[i]!=Print(save))&&!removeChanged(""+n))continue;
            var bin=Path.Combine(SavesDir(),"Removed saves"); Directory.CreateDirectory(bin);
            File.Move(save,Path.Combine(bin,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+" GTASAsf"+n+".b")); } }
    // save games belong in Documents, not in modloader. Existing saves are never overwritten.
    static string PlaceSaves(string dest,bool loose){
        var saves=Array.FindAll(Directory.GetFiles(dest,"*",SearchOption.AllDirectories),x=>Path.GetExtension(x).ToLower()==".b"&&(loose||Path.GetFileName(x).ToLower().StartsWith("gtasa")));
        if(saves.Length==0)return "";
        var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"GTA San Andreas User Files"); Directory.CreateDirectory(dir);
        var free=new List<int>(); for(int i=1;i<=8;i++) if(!File.Exists(Path.Combine(dir,"GTASAsf"+i+".b")))free.Add(i);
        if(free.Count<saves.Length)throw new IOException("Not enough empty save slots. Delete a save in the game first.");
        var used=new List<string>();
        foreach(var save in saves){ File.Copy(save,Path.Combine(dir,"GTASAsf"+free[0]+".b")); used.Add(""+free[0]); free.RemoveAt(0); File.Delete(save); }
        return string.Join(", ",used.ToArray()); }
    void PlaySolo(){
        var game=folder==""?"":Path.Combine(folder,"gta_sa.exe");
        if(!File.Exists(game)){info.Text=Lang.Tr("Choose the folder with your gta_sa.exe.");return;}
        try{ Process.Start(new ProcessStartInfo(game){WorkingDirectory=folder,UseShellExecute=true}); info.Text=Lang.Tr("Starting game..."); if(quit)Close(); }
        catch(Exception e){info.Text=Lang.Tr("Could not start: ")+e.Message;} }
    void Words(){ Lang.Cur=lang; Invalidate(true); foreach(var x in new Control[]{list,rules,opts,looks,more,modList})x.Invalidate(); }
    void Rescale(){ T.S=scale/100f; Font=Face.Make(10*T.S); title=Face.Make(20*T.S,FontStyle.Bold);
        play.Font=Face.Make(14*T.S,FontStyle.Bold); foreach(var x in new[]{nick,addr,search})x.Font=Face.Make(13*T.S); OnResize(EventArgs.Empty); }
    void Open(Folder f){ foreach(var x in new[]{links,looks,opts,langs,more}) if(x!=f)x.Shut(); f.Toggle(); }
    static string On(string k,bool b){return Lang.Tr(k)+": "+Lang.Tr(b?"On":"Off");}
    string OptText(int i){ switch(i){ case 1:return Lang.Tr("Language")+": "+Lang.Words(lang)[0]; case 2:return On("Save passwords",savePw); case 3:return On("Animations",T.Anim);
        case 4:return On("Close after Play",quit); case 5:return On("Auto refresh",auto); case 6:return On("Start fullscreen",full); case 7:return Lang.Tr("Default order")+": "+Lang.Tr(new[]{"Name","Ping","Players"}[order]); } return ""; }
    void More(int i){ more.Shut();
        if(i==0) Note("Support","Thank you for wanting to support Vanta!\n\nSupporting is not available yet, but it will be in the future.");
        else if(i==1) Note("About","Vanta 1.0\nA launcher for SA-MP, made by Winchester for exuse.\n\nYou need your own copy of GTA San Andreas 1.0 and SA-MP.\nVanta is not affiliated with or endorsed by any of the projects or companies below.\n\nCREDITS\nGTA San Andreas: Rockstar Games / Take-Two Interactive\nSA-MP (San Andreas Multiplayer): the SA-MP team\nInternet server list: open.mp (api.open.mp)\nMods, mod pictures and descriptions: Nexus Mods (nexusmods.com) and each mod's author\nMod Loader: LINK/2012 (thelink2012)\nGeist font: Vercel, SIL Open Font License 1.1\nGitHub mark: GitHub, Primer Octicons, MIT License\nFlag graphics: Twemoji, Twitter and contributors, CC-BY 4.0\nSymbols: Segoe MDL2 Assets, Microsoft (the font installed with Windows)\nGitHub and Instagram names and logos belong to their owners.\n\nSettings are kept in %AppData%\\SampLauncher.\n\nLICENCES\n\n"+Licences());
        else Note("Contact","Coming soon!\n\nLater you will be able to contact the creator through Discord or email. This is not available yet."); }
    static string Licences(){ using(var r=new StreamReader(typeof(Res).Assembly.GetManifestResourceStream("licences.txt"),Encoding.UTF8)) return r.ReadToEnd().Replace("\r",""); }
    void Note(string caption,string body){ bool big=body.Length>300;
        using(var d=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,BackColor=T.Card,ForeColor=T.Fg,
            ClientSize=new Size(Math.Min(T.P(big?600:440),ClientSize.Width-40),Math.Min(T.P(big?620:250),ClientSize.Height-40))}){
            d.Region=new Region(T.Round(new Rectangle(0,0,d.Width,d.Height),T.P(36)));
            var title=new Label{Text=Lang.Tr(caption),AutoSize=true,Font=Face.Make(17*T.S,FontStyle.Bold),Location=new Point(T.P(24),T.P(20))};
            var text=new RichTextBox{ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=T.Card,ForeColor=T.Fg,ScrollBars=RichTextBoxScrollBars.Vertical,TabStop=false,DetectUrls=false,Font=Face.Make(10.5f*T.S),Text=body};
            text.SetBounds(T.P(28),T.P(72),d.ClientSize.Width-T.P(48),d.ClientSize.Height-T.P(146));
            var ok=new Button{Text=Lang.Tr("Got it"),DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=T.Accent,ForeColor=T.OnAccent,Font=Face.Make(11*T.S,FontStyle.Bold)};
            ok.SetBounds(d.ClientSize.Width-T.P(164),d.ClientSize.Height-T.P(60),T.P(140),T.P(40)); ok.FlatAppearance.BorderSize=0; ok.Region=new Region(T.Round(new Rectangle(0,0,ok.Width,ok.Height),T.P(20)));
            d.Controls.AddRange(new Control[]{title,text,ok}); d.AcceptButton=ok; d.CancelButton=ok; d.Shown+=delegate{ok.Focus();};
            d.ShowDialog(this); } }
    void OpenRule(int i){ if(rules.Rows[i][0]!="weburl")return; var v=rules.Rows[i][1].Trim(); if(v.IndexOf("://")<0)v="https://"+v;
        Uri u; if(!Uri.TryCreate(v,UriKind.Absolute,out u)||(u.Scheme!="http"&&u.Scheme!="https")){info.Text="This is not a valid web link.";return;}
        try{Process.Start(new ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});}catch(Exception ex){info.Text="Could not open link: "+ex.Message;} }
    string AskPassword(string old,string caption="Password"){
        using(var d=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(T.P(360),T.P(170)),BackColor=T.Card,ForeColor=T.Fg,Font=Font,ShowInTaskbar=false}){
            d.Region=new Region(T.Round(new Rectangle(0,0,d.Width,d.Height),T.P(28)));
            var label=new Label{Text="\U0001F512  "+Lang.Tr(caption),AutoSize=true,Location=new Point(T.P(24),T.P(22))};
            var box=new TextBox{Text=old,UseSystemPasswordChar=true,BackColor=T.Bg,ForeColor=T.Fg,BorderStyle=BorderStyle.FixedSingle}; box.SetBounds(T.P(24),T.P(58),T.P(312),T.P(30));
            var ok=new Button{Text="OK",DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=T.Accent,ForeColor=T.OnAccent}; ok.SetBounds(T.P(226),T.P(112),T.P(110),T.P(38));
            var no=new Button{Text="✕",DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=T.Btn,ForeColor=T.Fg}; no.SetBounds(T.P(104),T.P(112),T.P(110),T.P(38));
            foreach(var b in new[]{ok,no}){ b.FlatAppearance.BorderSize=0; b.Region=new Region(T.Round(new Rectangle(0,0,b.Width,b.Height),T.P(18))); }
            d.Controls.AddRange(new Control[]{label,box,no,ok}); d.AcceptButton=ok; d.CancelButton=no;
            return d.ShowDialog(this)==DialogResult.OK?box.Text:null; } }
    void PingAll(List<Server> mine){
        // on-screen order first, then whatever the filters hide
        var queue=shown.FindAll(x=>x.Ping<0); var listed=new Dictionary<Server,bool>(); foreach(var x in queue)listed[x]=true;
        queue.AddRange(mine.FindAll(x=>x.Ping<0&&!listed.ContainsKey(x))); int running=1;
        new Thread(()=>{ try{ PingFast(queue,mine); }catch(Exception){} Interlocked.Decrement(ref running); }){IsBackground=true}.Start();
        var tick=new Timer{Interval=150}; tick.Tick+=delegate{ bool done=Thread.VolatileRead(ref running)==0;
            if(all==mine){ for(int i=0;i<shown.Count&&i<list.Rows.Count;i++) if(shown[i].Ping>=0)list.Rows[i][3]=shown[i].Ping.ToString(); list.Invalidate(); }
            if(done&&all==mine&&(list.SortCol==3||(list.SortCol==0&&this.order==1)))Show_();
            if(done||all!=mine){tick.Stop();tick.Dispose();} }; tick.Start(); }
    List<string> picked=new List<string>();
    void HeaderClick(int c){
        if(c==5){LanguageMenu();return;} if(c!=2&&c!=3)return;
        bool first=c==3;
        if(list.SortCol!=c){list.SortCol=c;list.Asc=first;} else if(list.Asc==first)list.Asc=!first; else list.SortCol=0;
        Show_(); }
    Picker menu=new Picker(); int order=2;
    void LanguageMenu(){
        if(menu.Visible){menu.Hide();return;}
        var count=new Dictionary<string,int>(); foreach(var sv in all) foreach(var l in Tongue.Of(sv.Lang)){ int n; count.TryGetValue(l,out n); count[l]=n+1; }
        var names=new List<string>(count.Keys); foreach(var p in picked) if(!count.ContainsKey(p)){names.Add(p);count[p]=0;}
        names.Sort((a,b)=>a=="Other"?1:b=="Other"?-1:count[b]-count[a]);
        menu.Names=names; menu.Count=count; menu.Picked=picked; menu.Changed=Show_; menu.Font=Face.Make(10.5f*T.S);
        float x=list.Left+T.P(14); for(int c=0;c<5;c++)x+=(int)(list.Widths[c]*(list.Width-T.P(28)));
        menu.Width=T.P(290); menu.Location=new Point(Math.Min((int)x-T.P(10),ClientSize.Width-menu.Width-T.P(8)),list.Top+T.P(42));
        if(!Controls.Contains(menu))Controls.Add(menu); menu.Open(); }
    static string Key(string name){ return Regex.Replace(name??"",@"^[^\p{L}\p{N}]+",""); }
    // one socket for every server: send in small batches and collect replies as they arrive
    void PingFast(List<Server> queue,List<Server> mine){
        using(var sock=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp)){
            sock.Bind(new IPEndPoint(IPAddress.Any,0)); sock.ReceiveBufferSize=1<<20;
            try{ sock.IOControl(-1744830452,new byte[]{0},null); }catch(Exception){} // ignore "port unreachable" resets
            var sent=new Dictionary<string,long>(); var who=new Dictionary<string,Server>(); var clock=Stopwatch.StartNew(); var data=new byte[2048];
            Action<int> listen=ms=>{ long until=clock.ElapsedMilliseconds+ms;
                while(clock.ElapsedMilliseconds<until){ if(!sock.Poll(2000,SelectMode.SelectRead))continue;
                    try{ EndPoint from=new IPEndPoint(IPAddress.Any,0); int n=sock.ReceiveFrom(data,ref from); Server sv; var key=from.ToString();
                        if(n>11&&data[10]=='i'&&who.TryGetValue(key,out sv)&&sv.Ping<0){ sv.Ping=(int)(clock.ElapsedMilliseconds-sent[key]); lock(seen)seen[sv.Addr]=sv.Ping; } }
                    catch(SocketException){} } };
            for(int attempt=0;attempt<2&&all==mine;attempt++){ int batch=0;
                foreach(var sv in queue){ if(all!=mine)return; if(sv.Ping>=0)continue;
                    try{ string host; int port; if(!Parse(sv.Addr,out host,out port))continue;
                        IPAddress ip; if(!IPAddress.TryParse(host,out ip)) ip=Array.Find(Dns.GetHostAddresses(host),x=>x.AddressFamily==AddressFamily.InterNetwork);
                        var m=new MemoryStream(); var w=new BinaryWriter(m); w.Write(Encoding.ASCII.GetBytes("SAMP")); w.Write(ip.GetAddressBytes()); w.Write((ushort)port); w.Write((byte)'i');
                        var to=new IPEndPoint(ip,port); who[to.ToString()]=sv; sent[to.ToString()]=clock.ElapsedMilliseconds; sock.SendTo(m.ToArray(),to); }
                    catch(Exception){}
                    if(++batch%10==0)listen(10); }
                listen(900); } } }
    void ShowGuide(){
        using(var d=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,BackColor=T.Card,ForeColor=T.Fg,KeyPreview=true,
            ClientSize=new Size(Math.Min(T.P(640),ClientSize.Width-40),Math.Min(T.P(660),ClientSize.Height-40))}){
            d.Region=new Region(T.Round(new Rectangle(0,0,d.Width,d.Height),T.P(36)));
            var local=Lang.Guide(); var title=new Label{Text=local!=null?local[0]:"How to mod your game",AutoSize=true,Font=Face.Make(17*T.S,FontStyle.Bold),Location=new Point(T.P(24),T.P(20))};
            var text=new RichTextBox{ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=T.Card,ForeColor=T.Fg,ScrollBars=RichTextBoxScrollBars.Vertical,TabStop=false,DetectUrls=false,Font=Face.Make(10.5f*T.S)};
            text.SetBounds(T.P(28),T.P(72),d.ClientSize.Width-T.P(48),d.ClientSize.Height-T.P(146));
            var head=Face.Make(11.5f*T.S,FontStyle.Bold);
            var steps=new[]{new[]{"Before you start","Use a separate copy of GTA San Andreas 1.0 for mods, so your clean game and SA-MP stay safe. Pick it with Game folder."},new[]{"1. Install Mod Loader (once)","Vanta offers to install Mod Loader and CLEO Redux the first time you open it. Say Yes. If the game ignores your mods, you also need an ASI Loader."},new[]{"2. Get a mod","In Browse, search or scroll, then click Download.\nFree Nexus account: the mod's page opens. Click Manual download there, keep Vanta open, and say Yes when it asks to install.\nPremium: press Sign in to Nexus and mods install directly (once Nexus Mods has registered Vanta).\nAlready downloaded a file? Use Add file."},new[]{"3. Use your mods","Open My mods. Tick or untick a mod to turn it on or off, or click Remove. Then close the game and press Play in Single player."},new[]{"If a mod does not work","Read its page on Nexus. Some mods need extra things such as CLEO, or must be installed by hand. Remove the last mod you added if the game crashes. If a .7z or .rar file will not install, extract it into the modloader folder yourself."},new[]{"Online servers","Mods can crash SA-MP or get you banned on some servers. Check the server rules first. Only install mods you trust."}};
            if(local!=null)for(int k=0;k<steps.Length;k++)steps[k]=new[]{local[1+k*2],local[2+k*2]};
            foreach(var step in steps){ text.SelectionFont=head; text.SelectionColor=T.Id==0?T.Fg:T.Accent; text.AppendText(step[0]+"\n"); text.SelectionFont=text.Font; text.SelectionColor=T.Fg; text.AppendText(step[1]+"\n\n"); }
            text.Select(0,0);
            var ok=new Button{Text=Lang.Tr("Got it"),DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=T.Accent,ForeColor=T.OnAccent,Font=Face.Make(11*T.S,FontStyle.Bold)};
            ok.SetBounds(d.ClientSize.Width-T.P(164),d.ClientSize.Height-T.P(60),T.P(140),T.P(40)); ok.FlatAppearance.BorderSize=0; ok.Region=new Region(T.Round(new Rectangle(0,0,ok.Width,ok.Height),T.P(20)));
            d.Controls.AddRange(new Control[]{title,text,ok}); d.AcceptButton=ok; d.CancelButton=ok; d.Shown+=delegate{ok.Focus();};
            d.ShowDialog(this); } }
    // find the game without asking: what SA-MP recorded, Steam libraries, then the usual folders
    static bool HasExe(string dir,string name){ try{ return !string.IsNullOrEmpty(dir)&&File.Exists(Path.Combine(dir,name)); }catch(ArgumentException){ return false; } }
    static string Reg(string key,string value){ try{ return Registry.GetValue(key,value,null) as string??""; }catch(Exception){ return ""; } }
    static void Scan(string dir,int depth,List<string> found,Stopwatch clock){
        if(clock.ElapsedMilliseconds>15000||found.Exists(x=>HasExe(x,"samp.exe")))return;
        if(HasExe(dir,"gta_sa.exe")){found.Add(dir);return;}
        if(depth<=0)return;
        try{ foreach(var sub in Directory.GetDirectories(dir)) if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)==0) Scan(sub,depth-1,found,clock); }catch(Exception){} }
    static string FindGame(){
        var found=new List<string>(); var clock=Stopwatch.StartNew();
        var exe=Reg(@"HKEY_CURRENT_USER\Software\SAMP","gta_sa_exe");
        try{ if(exe!="")Scan(Path.GetDirectoryName(exe),0,found,clock); }catch(ArgumentException){}
        var x86=Environment.GetEnvironmentVariable("ProgramFiles(x86)")??@"C:\Program Files (x86)";
        var steam=Reg(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath");
        if(steam!=""){ var libs=new List<string>{steam}; try{ foreach(Match m in Regex.Matches(File.ReadAllText(Path.Combine(steam,@"steamapps\libraryfolders.vdf")),"\"path\"\\s+\"([^\"]+)\""))libs.Add(m.Groups[1].Value.Replace(@"\\",@"\")); }catch(Exception){}
            foreach(var lib in libs) Scan(Path.Combine(lib,@"steamapps\common\Grand Theft Auto San Andreas"),0,found,clock); }
        Scan(Path.Combine(x86,@"Rockstar Games\GTA San Andreas"),0,found,clock);
        var user=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var drives=new List<string>(); try{ foreach(var d in DriveInfo.GetDrives()) if(d.DriveType==DriveType.Fixed&&d.IsReady)drives.Add(d.RootDirectory.FullName); }catch(Exception){}
        foreach(var d in drives){ Scan(Path.Combine(d,"Games"),3,found,clock); }
        Scan(Path.Combine(x86,"Rockstar Games"),2,found,clock);
        foreach(var n in new[]{"Desktop","Downloads","Documents"}) Scan(Path.Combine(user,n),3,found,clock);
        foreach(var d in drives){ Scan(d,2,found,clock); }
        return found.Find(x=>HasExe(x,"samp.exe"))??(found.Count>0?found[0]:""); }
    void AutoDetect(){
        if(nick.Text.Trim()=="")nick.Text=Reg(@"HKEY_CURRENT_USER\Software\SAMP","PlayerName");
        if(HasExe(folder,"gta_sa.exe"))return;
        var old=folder; var result=""; info.Text="...";
        Run(()=>{result=FindGame();},()=>{ if(folder!=old)return;
            if(result==""){info.Text=Lang.Tr("Choose your game folder first.");return;}
            folder=result; Store(); info.Text="\u2713 "+folder; OfferTools(); }); }
    void RowMenu(int i,Point at){ var sv=shown[i]; bool fav=favs.Contains(sv.Addr);
        var m=new ContextMenuStrip{Padding=new Padding(4,8,4,8),Renderer=new Soft(),BackColor=T.Card,Font=Face.Make(11*T.S),ShowImageMargin=true};
        m.ImageScalingSize=new Size(T.P(20),T.P(20));
        Action<string,string,Action> Add=(glyph,text,act)=>{ Func<Color,Bitmap> draw=color=>{ int n=m.ImageScalingSize.Width; var bmp=new Bitmap(n,n);
                using(var gr=Graphics.FromImage(bmp)) using(var f=new Font("Segoe MDL2 Assets",n*.85f,GraphicsUnit.Pixel)) using(var br=new SolidBrush(color))
                using(var mid=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){ gr.TextRenderingHint=TextRenderingHint.AntiAliasGridFit; gr.DrawString(glyph,f,br,new RectangleF(0,1,n,n),mid); }
                return bmp; };
            var normal=draw(T.Accent); var lit=draw(T.OnAccent);
            var item=new ToolStripMenuItem(Lang.Tr(text),normal){Tag=glyph,Padding=new Padding(0,T.P(6),0,T.P(6))}; item.MouseEnter+=delegate{item.Image=lit;}; item.MouseLeave+=delegate{item.Image=normal;}; item.Click+=delegate{act();}; m.Items.Add(item); };
        Add("\uE768","Connect",Play);
        Add(fav?"\uE74D":"\uEB51",fav?"Remove":"Add favorite",()=>{ if(fav)RemoveFav(); else AddFav(); });
        Add("\uE8C8","Copy server info",()=>{ try{Clipboard.SetText(sv.Name+"\r\n"+sv.Addr+"\r\n"+sv.Players+"/"+sv.Max+"  "+sv.Mode);}catch(Exception){info.Text="Clipboard is busy, try again.";} });
        m.Opened+=delegate{ var rg=T.Round(new Rectangle(0,0,m.Width,m.Height),18); m.Region=new Region(rg); };
        if(T.Anim){ m.Opacity=0; var fade=new Anim(); fade.Tick+=delegate{ m.Opacity+=.15*Anim.K; if(m.Opacity>=1){fade.Stop();fade.Dispose();} }; fade.Start(); }
        m.Show(at); }
    void SetOpt(int i){
        if(i==1){ Open(langs); if(!File.Exists(file+".langseen")){ MessageBox.Show(this,"Buttons, menus and headers are translated. The mod guide is available in English, Nederlands, Français, Deutsch and Español. Some messages and popups stay in English, and translations may contain mistakes.","Language"); try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".langseen","1");}catch(Exception){} } } else if(i==2){savePw=!savePw; if(!savePw){pw.Clear();SavePw();}}
        else if(i==3)T.Anim=!T.Anim; else if(i==4)quit=!quit; else if(i==5)auto=!auto; else if(i==7){order=(order+1)%3; list.SortCol=0; Show_();} else full=!full;
        SaveOpts(); }
    void SaveOpts(){ try{Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllLines(file+".opt",new[]{""+scale,""+lang,""+savePw,""+T.Anim,""+quit,""+auto,""+full,"v2",""+order});}catch(Exception){} }
    void LoadOpts(){
        try{var l=File.ReadAllLines(file+".opt"); scale=int.Parse(l[0]); lang=int.Parse(l[1]); savePw=bool.Parse(l[2]); T.Anim=bool.Parse(l[3]); quit=bool.Parse(l[4]); auto=bool.Parse(l[5]); full=bool.Parse(l[6]); if(l[7]=="v2")order=Math.Max(0,Math.Min(2,int.Parse(l[8])));}catch(Exception){}
        try{foreach(var line in File.ReadAllLines(file+".pw")){var p=line.Split(new char[]{'\t'});
            pw[p[0]]=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(p[1]),null,DataProtectionScope.CurrentUser));}}catch(Exception){} }
    void SavePw(){ try{var l=new List<string>(); foreach(var k in pw)l.Add(k.Key+"\t"+Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(k.Value),null,DataProtectionScope.CurrentUser)));
        Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllLines(file+".pw",l.ToArray());}catch(Exception e){info.Text=Lang.Tr("Could not save password: ")+e.Message;} }
    void Run(Action work, Action done){ new Thread(()=>{ try{work();}catch(Exception){} try{BeginInvoke(done);}catch(InvalidOperationException){} }){IsBackground=true}.Start(); }
    void Toggle(RButton b){b.On=!b.On;b.Invalidate();Show_();}
    List<Server> netCache; Dictionary<string,int> seen=new Dictionary<string,int>();
    void Tab(bool net){ Solo(false); menu.Hide();
        internet=net; tabF.On=!net; tabI.On=net; tabF.Invalidate(); tabI.Invalidate();
        var mine=all=new List<Server>(); Show_();
        if(!net){ foreach(var a in favs){ var s=new Server{Addr=a,Name=a}; mine.Add(s); int old; if(seen.TryGetValue(a,out old))s.Ping=old;
            Run(()=>{ try{Info(s);}catch(Exception){Info(s);} },()=>{ if(s.Ping>=0)seen[s.Addr]=s.Ping; if(all==mine)Show_(); }); } Show_(); return; }
        if(netCache!=null){ all=netCache; Show_(); PingAll(netCache); info.Text=all.Count+Lang.Tr(" servers"); return; }
        info.Text=Lang.Tr("Loading server list..."); var got=new List<Server>(); string err=null;
        Run(()=>{ try{
            ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
            var json=new WebClient{Encoding=Encoding.UTF8}.DownloadString("https://api.open.mp/servers");
            foreach(Match m in Regex.Matches(json,@"\{[^{}]*\}")){ var o=m.Value; int p,x;
                int.TryParse(J(o,"pc"),out p); int.TryParse(J(o,"pm"),out x);
                got.Add(new Server{Addr=J(o,"ip"),Name=J(o,"hn"),Mode=J(o,"gm"),Lang=J(o,"la"),Players=p,Max=x,Locked=J(o,"pa")=="true"}); }
        }catch(Exception ex){err=ex.Message;} },()=>{ foreach(var g in got){ int old; if(seen.TryGetValue(g.Addr,out old))g.Ping=old; } if(got.Count>0)netCache=got; if(all!=mine)return; all=mine=got; Show_(); PingAll(got); info.Text=err==null?mine.Count+Lang.Tr(" servers"):Lang.Tr("Could not load list: ")+err; });
    }
    static string J(string o,string k){ var m=Regex.Match(o,"\""+k+"\"\\s*:\\s*(\"((?:\\\\.|[^\"\\\\])*)\"|[^,}]+)");
        if(!m.Success)return ""; if(!m.Groups[2].Success)return m.Groups[1].Value;
        try{return Regex.Unescape(m.Groups[2].Value);}catch(ArgumentException){return m.Groups[2].Value;} }
    void Show_(){
        var q=search.Text.ToLower();
        shown=all.FindAll(s=>(s.Name+" "+s.Mode+" "+s.Lang).ToLower().Contains(q)&&(!fFull.On||s.Players<s.Max)&&(!fEmpty.On||s.Players>0)&&(!fPass.On||!s.Locked)&&(picked.Count==0||Tongue.Of(s.Lang).Exists(picked.Contains)));
        int by=list.SortCol==0?(order==0?1:order==1?3:2):list.SortCol; int dir=list.SortCol==0?(order==2?-1:1):list.Asc?1:-1;
        var seat=new Dictionary<Server,int>(); for(int i=0;i<shown.Count;i++)seat[shown[i]]=i;
        shown.Sort((a,b)=>{ int c=0;
            if(by==1)c=string.Compare(Key(a.Name),Key(b.Name),StringComparison.CurrentCultureIgnoreCase)*dir;
            else if(by==2)c=a.Players.CompareTo(b.Players)*dir;
            else if(a.Ping<0||b.Ping<0)c=(a.Ping<0?1:0)-(b.Ping<0?1:0);
            else c=a.Ping.CompareTo(b.Ping)*dir;
            return c!=0?c:seat[a]-seat[b]; });
        list.Filters=picked.Count;
        list.Fill(shown.ConvertAll(s=>new[]{s.Locked?"🔒":"",s.Name,s.Players+" / "+s.Max,s.Ping<0?"-":s.Ping.ToString(),s.Mode,s.Lang}));
        list.Selected=shown.FindIndex(s=>s.Addr==addr.Text);
    }
    static bool Parse(string a,out string host,out int port){ var p=a.Trim().Split(new char[]{':'}); host=p[0]; port=7777;
        return host!=""&&host.IndexOf(' ')<0&&p.Length<=2&&(p.Length==1||int.TryParse(p[1],out port))&&port>0&&port<65536; }
    static BinaryReader Ask(string a,char op,out int ms){
        string host;int port; if(!Parse(a,out host,out port))throw new FormatException();
        var ip=Array.Find(Dns.GetHostAddresses(host),x=>x.AddressFamily==AddressFamily.InterNetwork);
        var m=new MemoryStream(); var w=new BinaryWriter(m); w.Write(Encoding.ASCII.GetBytes("SAMP")); w.Write(ip.GetAddressBytes()); w.Write((ushort)port); w.Write((byte)op);
        using(var u=new UdpClient()){ u.Client.ReceiveTimeout=2000; u.Connect(ip,port); var sw=Stopwatch.StartNew(); u.Send(m.ToArray(),(int)m.Length);
            var from=new IPEndPoint(IPAddress.Any,0); var d=u.Receive(ref from); ms=(int)sw.ElapsedMilliseconds; return new BinaryReader(new MemoryStream(d,11,d.Length-11)); }
    }
    static string Str(BinaryReader r,int n){return Encoding.Default.GetString(r.ReadBytes(n));}
    static void Info(Server s){ int ms; var r=Ask(s.Addr,'i',out ms); s.Locked=r.ReadByte()!=0; s.Players=r.ReadUInt16(); s.Max=r.ReadUInt16();
        s.Name=Str(r,r.ReadInt32()); s.Mode=Str(r,r.ReadInt32()); s.Lang=Str(r,r.ReadInt32()); s.Ping=ms; }
    void Details(){
        var a=addr.Text; var pl=new List<string[]>(); var ru=new List<string[]>(); var s=shown.Find(x=>x.Addr==a);
        rules.Fill(ru); info.Text=Lang.Tr("Checking ")+a+"...";
        Run(()=>{ int ms; var q=Ask(a,'r',out ms); for(int n=q.ReadUInt16();n>0;n--)ru.Add(new[]{Str(q,q.ReadByte()),Str(q,q.ReadByte())}); if(s!=null)s.Ping=ms; },
          ()=>{ if(addr.Text!=a)return; rules.Fill(ru); info.Text=a+(ru.Count==0?Lang.Tr(": no reply"):""); });
    }
    void AddFav(){ string h;int p; var a=addr.Text.Trim(); if(!Parse(a,out h,out p)){info.Text=Lang.Tr("Enter a server like 127.0.0.1:7777");return;}
        if(!favs.Contains(a)){favs.Add(a);Store();} FlyHeart(); info.Text=Lang.Tr("Added to favorites."); if(!internet)Tab(false); }
    // a heart pops up where you clicked and flies into the Favorites tab
    void FlyHeart(){ if(!T.Anim||!Visible||WindowState==FormWindowState.Minimized)return;
        var from=PointToClient(Cursor.Position); if(!ClientRectangle.Contains(from))from=new Point(add.Left+add.Width/2,add.Top);
        var to=new Point(tabF.Left+tabF.Width/2,tabF.Top+tabF.Height/2);
        var heart=new Control{BackColor=T.Accent,Size=new Size(1,1),Location=from}; Controls.Add(heart); heart.BringToFront();
        float t=0; var fly=new Anim();
        fly.Tick+=delegate{ t=Math.Min(1,t+.022f*Anim.K);
            // grow with a little bounce, glide on an arc, shrink into the tab
            float pop=Math.Min(1,t/.25f), size=t<.25f?(float)(Math.Sin(pop*Math.PI*.65)/Math.Sin(Math.PI*.65))*1.25f:t<.35f?1.25f-(t-.25f)*2.5f:1f-Math.Max(0,t-.7f)*2f;
            float m=Math.Max(0,(t-.25f)/.75f), e=m*m*(3-2*m);
            float x=from.X+(to.X-from.X)*e, y=from.Y+(to.Y-from.Y)*e-(float)Math.Sin(e*Math.PI)*T.P(120);
            int w=Math.Max(2,(int)(T.P(44)*size));
            heart.SetBounds((int)x-w/2,(int)y-w/2,w,w);
            using(var path=HeartShape(w)){ var old=heart.Region; heart.Region=new Region(path); if(old!=null)old.Dispose(); }
            if(t>=1){ fly.Stop(); fly.Dispose(); Controls.Remove(heart); heart.Dispose(); } };
        fly.Start(); }
    static GraphicsPath HeartShape(float w){ var p=new GraphicsPath();
        p.AddBezier(w*.5f,w*.28f, w*.62f,w*.02f, w,w*.06f, w,w*.38f);
        p.AddBezier(w,w*.38f, w,w*.62f, w*.68f,w*.76f, w*.5f,w*.95f);
        p.AddBezier(w*.5f,w*.95f, w*.32f,w*.76f, 0,w*.62f, 0,w*.38f);
        p.AddBezier(0,w*.38f, 0,w*.06f, w*.38f,w*.02f, w*.5f,w*.28f);
        p.CloseFigure(); return p; }
    void RemoveFav(){ if(favs.Remove(addr.Text.Trim())){Store();if(!internet)Tab(false);} }
    void Choose(){ using(var d=new FolderBrowserDialog{Description="Select your GTA San Andreas folder"}) if(d.ShowDialog()==DialogResult.OK){folder=d.SelectedPath;info.Text=folder;Store();} }
    void Store(){ try{ Directory.CreateDirectory(Path.GetDirectoryName(file)); var l=new List<string>{folder,nick.Text.Trim(),addr.Text.Trim()}; l.AddRange(favs); File.WriteAllLines(file,l.ToArray()); }catch(Exception e){info.Text=Lang.Tr("Could not save: ")+e.Message;} }
    void Play(){ if(solo){PlaySolo();return;}
        string host;int port; var n=nick.Text.Trim();
        if(folder==""||!File.Exists(Path.Combine(folder,"samp.exe"))||!File.Exists(Path.Combine(folder,"gta_sa.exe"))){info.Text=Lang.Tr("Choose the folder with gta_sa.exe and samp.exe.");return;}
        if(n.Length<3||n.Length>20||n.Contains(" ")){info.Text=Lang.Tr("Nickname: 3 to 20 characters, no spaces.");return;}
        if(!Parse(addr.Text,out host,out port)){info.Text=Lang.Tr("Pick a server first.");return;}
        try{ using(var k=Registry.CurrentUser.CreateSubKey(@"Software\SAMP")){k.SetValue("PlayerName",n);k.SetValue("gta_sa_exe",Path.Combine(folder,"gta_sa.exe"));}
            Store(); var key=addr.Text.Trim(); var secret="";
            var known=shown.Find(x=>x.Addr==key); bool locked=known!=null&&known.Locked;
            try{ var probe=new Server{Addr=key}; Info(probe); locked=probe.Locked; }catch(Exception){}
            if(locked){ string old; pw.TryGetValue(key,out old); secret=AskPassword(old??""); if(secret==null)return; }
            if(savePw&&locked){ if(secret!="")pw[key]=secret; else pw.Remove(key); SavePw(); }
            Process.Start(new ProcessStartInfo(Path.Combine(folder,"samp.exe"),host+":"+port){WorkingDirectory=folder,UseShellExecute=true});
            if(secret!="")try{Clipboard.SetText(secret);}catch(Exception){}
            info.Text=secret!=""?"Starting game... Password copied: paste it in game with Ctrl+V, or type it.":Lang.Tr("Starting game..."); if(quit)Close(); }
        catch(Exception e){info.Text=Lang.Tr("Could not start: ")+e.Message;}
    }
    [STAThread] static void Main(){Application.EnableVisualStyles();Application.Run(new Launcher());}
}
