using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;

namespace QuotaDragon {
internal enum Face { Idle, Joy, Wink, Wonder, Think, Pout, Sleep, Worry }
internal sealed class Jade : FrameworkElement {
    public static readonly string[] Expressions = {"微笑","开心","眨眼","惊讶","思考","气鼓鼓","打盹","担心"};
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
    Face temporary;
    double until;
    public int Pinned=-1;
    public bool Held { get; set; }
    public bool Paused { get; set; }
    public Skin Pack { get; set; }
    public Face Current {
        get {
            double t=clock.Elapsed.TotalSeconds;
            if(Paused) return Pinned>=0 && Pinned<8 ? (Face)Pinned : Face.Idle;
            if(Held) return Face.Wonder;
            if(t<until) return temporary;
            if(Pinned>=0 && Pinned<8) return (Face)Pinned;
            if(IsMouseOver && t%6 < 1.4) return Face.Wink;
            double m=t%60;
            return (m>45 && m<53) ? Face.Sleep : (m>20 && m<22.4) ? Face.Joy : Face.Idle;
        }
    }
    public Jade(){
        timer.Interval=TimeSpan.FromMilliseconds(70);
        timer.Tick+=delegate { InvalidateVisual(); };
        IsVisibleChanged+=delegate { Sync(); };
        MouseEnter+=delegate { if(!Paused && Pinned<0) React(Face.Wink,0.85); };
    }
    public void Sync(){
        if(IsVisible && !Paused)timer.Start();else timer.Stop();
        InvalidateVisual();
    }
    public void React(Face value,double seconds){
        temporary=value;until=clock.Elapsed.TotalSeconds+seconds;InvalidateVisual();
    }
    public void ResetFace(){ until=0; Sync(); }
    protected override void OnRender(DrawingContext d) {
        double scale=Math.Min(ActualWidth,ActualHeight)/256;
        if(scale<=0)return;
        d.PushTransform(new TranslateTransform((ActualWidth-256*scale)/2,(ActualHeight-256*scale)/2));
        d.PushTransform(new ScaleTransform(scale,scale));
        double t=Paused?0:clock.Elapsed.TotalSeconds;
        if(Pack==null) Draw(d,t,Current);
        else d.DrawImage(Pack.At(Current,t),new Rect(0,0,256,256));
        d.Pop();d.Pop();
    }
    const string Ink="26344C",White="FFFFFF",Gold="FFD976~FA9451",Dark="26455C~222D47",Teal="5BE4C4~208894";
    static readonly Dictionary<string,Geometry> paths=new Dictionary<string,Geometry>();
    static readonly Dictionary<string,Brush> fills=new Dictionary<string,Brush>();
    static readonly Dictionary<string,Pen> strokes=new Dictionary<string,Pen>();
    static Brush B(string spec){
        if(spec==null) return null;
        Brush b;
        if(fills.TryGetValue(spec,out b))return b;
        var a=spec.Split('~');
        Color c=(Color)ColorConverter.ConvertFromString("#"+a[0]);
        if(a.Length==1)b=new SolidColorBrush(c);
        else b=new LinearGradientBrush(c,(Color)ColorConverter.ConvertFromString("#"+a[1]),90);
        b.Freeze();fills[spec]=b;return b;
    }
    static Pen Line(string c,double w) {
        if(w<=0||c==null)return null;
        string key=c+w;
        Pen p;
        if(strokes.TryGetValue(key,out p))return p;
        p=new Pen(B(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        p.Freeze();strokes[key]=p;return p;
    }
    static void P(DrawingContext d,string s,string fill,double w=0,string color=Ink) {
        Geometry g;
        if(!paths.TryGetValue(s,out g)){ g=Geometry.Parse(s);g.Freeze();paths[s]=g; }
        d.DrawGeometry(B(fill),Line(color,w),g);
    }
    static void E(DrawingContext d,double x,double y,double rx,double ry,string fill,double w=0,string color=Ink){
        d.DrawEllipse(B(fill),Line(color,w),new Point(x,y),rx,ry);
    }
    static void Turn(DrawingContext d,double deg,double x,double y) { d.PushTransform(new RotateTransform(deg,x,y)); }
    static void Move(DrawingContext d,double x,double y){ d.PushTransform(new TranslateTransform(x,y)); }
    static void Reflect(DrawingContext d,int side){ d.PushTransform(new ScaleTransform(side,1,128,0)); }
    static void Star(DrawingContext d,double x,double y,double r,string fill) {
        Move(d,x,y);d.PushTransform(new ScaleTransform(r,r));
        P(d,"M0 -1 Q.17 -.14 .87 0 Q.17 .15 0 1 Q-.14 .15 -.87 0 Q-.14 -.15 0 -1Z",fill);
        d.Pop();d.Pop();
    }
    static double S(double t) {return Math.Sin(t);}
    static void Tail(DrawingContext d,double t){
        Turn(d,3*S(t*2.5),161,218);
        P(d,"M140 210 Q196 238 218 187 Q234 175 226 211 Q208 247 150 236 Z",Teal,4);
        P(d,"M160 228 Q204 241 223 201 Q218 239 160 235Z","B6F8D6");
        P(d,"M177 221 l10 -9 9 5 3 -11 10 4 2 -12 6 1 -4 13 -22 12Z",Gold,2.4);
        Turn(d,10*S(t*2.5-.5),220,196);
        P(d,"M219 202 Q197 187 216 165 Q220 180 229 169 L236 157 Q251 187 219 202Z","FFED91~FF925F",3.5);
        P(d,"M219 195 Q232 189 235 176",null,2.5,"FFFBDD");
        d.Pop();d.Pop();
    }
    static void Wing(DrawingContext d,double t){
        Turn(d,6*S(t*2.7),78,182);
        P(d,"M85 193 Q59 139 17 147 Q26 156 24 174 L16 191 Q38 184 44 201 Q62 188 72 205 Z",Dark,4);
        P(d,"M75 185 Q49 153 25 153 Q37 168 28 181 Q46 181 47 192 Q66 181 75 194Z",Teal,2);
        P(d,"M46 192 Q46 168 25 153",null,3);
        P(d,"M25 150 Q44 151 59 165",null,2,"B9FFF1");
        d.Pop();
    }
    static void Body(DrawingContext d,double t,Face f) {
        P(d,"M88 190 C90 213 66 207 65 226 Q71 243 109 240 H147 Q185 243 191 226 C190 207 166 213 168 190Z",Dark,4);
        P(d,"M73 224 Q91 231 105 223 L143 223 Q164 231 183 224 Q178 238 145 234 H111 Q78 239 73 224Z","68DBC3");
        for(int i=-1;i<=1;i+=2) {
            Reflect(d,i);
            Turn(d,4*S(t*2+i*.55),105,227);
            P(d,"M93 221 Q85 229 84 235 C79 252 118 252 119 236 L116 220 Z","FFFDDF~F3CDA7",3.8);
            P(d,"M85 234 Q97 238 108 226 L118 229 L117 241 Q97 251 85 240Z",Dark,2.8);
            E(d,103,235,4,3,Gold);
            d.Pop();d.Pop();
        }
        double bob=1.8*S(t*2.5);
        Move(d,0,bob);
        P(d,"M104 159 L152 159 Q162 188 172 213 Q156 229 128 225 Q100 229 84 213Z","FCFFEE~CAE9DA",4);
        P(d,"M87 210 Q101 219 128 216 Q155 219 169 210 L170 214 Q154 227 128 224 Q102 227 86 214Z",Gold,1.8);
        P(d,"M106 181 L148 181 156 210 Q128 218 100 210Z",Dark,2.6);
        for(int i=-1;i<=1;i+=2) {
            Reflect(d,i);
            bool wave=(i==1 && (f==Face.Wink||f==Face.Joy||f==Face.Wonder));
            Turn(d,wave?(45+S(t*9)*12):4*S(t*2.5),100,177);
            P(d,"M97 169 Q72 179 66 205 Q81 220 99 211 L111 180 Z",Teal,3.6);
            P(d,"M70 196 Q84 205 102 203 L99 213 Q82 220 65 206Z","FCFFE8",3);
            E(d,80,213,10,8,"FFF4D8~FFC1A2",3);
            P(d,"M71 193 L100 200",null,2.8,"FAE683");
            d.Pop();d.Pop();
        }
        P(d,"M88 166 Q128 147 168 166 L162 181 Q145 194 112 187 Q92 184 88 166Z","FF9857~ED5956",3);
        P(d,"M98 172 Q110 182 144 180",null,2.8,"FFDA80");
        Turn(d,6*S(t*2.5-.65),128,181);
        E(d,128,192,11,11,Gold,3);
        Star(d,128,191,7,"FFFAE3");
        d.Pop();d.Pop();
    }
    static void Horn(DrawingContext d){
        P(d,"M73 84 C59 71 47 53 57 23 Q58 19 62 22 L77 42 Q81 26 89 15 Q94 9 97 18 C102 38 93 68 91 78Z","FFF5B6~F49F48",4);
        P(d,"M62 32 Q61 50 74 64 L88 64 C79 60 69 49 62 32Z","FFDC6E");
        P(d,"M76 43 L84 52 M83 61 L92 56",null,2.5,"DB823F");
        P(d,"M92 24 L88 36 M60 32 L60 38",null,3.2,"FFFFED");
        E(d,79,72,19,10,"F89450",3);
        P(d,"M62 72 Q78 75 94 68",null,2.5,"FFDF7F");
    }
    static void Eye(DrawingContext d,double t,Face f,int side){
        Move(d,97,127);
        double blink=(t+0.58)%4.32;
        double open=blink<.21?Math.Min(1,Math.Abs(blink-.105)*10):1;
        if(f==Face.Sleep || f==Face.Joy || (f==Face.Wink&&side==1))open=0;
        if(f==Face.Pout||f==Face.Think) open*=.75;
        if(f==Face.Wonder)open*=1.17;
        if(open<.25){
            P(d,f==Face.Sleep?"M-15 1 Q-1 12 13 2":"M-15 4 Q-4 -12 12 2",null,5);
            P(d,"M-14 3 l-5 -3",null,3.4);
        } else {
            d.PushTransform(new ScaleTransform(1,open));
            E(d,0,1,16,18,"FFFDF7");
            double gaze=f==Face.Think ? -4*side : 1.4*side*S(t*1.5);
            Move(d,gaze, f==Face.Think?-3:0);
            E(d,0,0,12.3,16,"472745~FFAD37",2.8);
            E(d,0,-2,6.8,12,"39293E");
            P(d,"M-9 7 Q-2 13 9 7 Q2 22 -9 7Z","FFE978");
            E(d,-5*side,-8,4.8,5.6,White);
            E(d,6*side,4,2.6,2.8,"FFFECE");
            d.Pop();
            P(d,"M-16 -3 Q-14 -18 1 -17 Q10 -17 14 -10 Q7 -23 -7 -20 L-22 -20 L-16 -14 L-23 -14Z",Ink,1.8);
            P(d,"M-14 -7 C-12 -18 6 -20 13 -10",null,3.7);
            d.Pop();
        }
        double brow=(f==Face.Worry? -18 : f==Face.Pout? 24:0);
        Turn(d,brow,0,-24);
        P(d,"M-10 -23 Q-2 -28 6 -24",null,3.2,"7D5144");
        d.Pop();d.Pop();
    }
    static void Hair(DrawingContext d,double t){
        P(d,"M48 121 Q35 94 58 72 Q73 34 126 41 Q195 33 210 98 Q216 124 200 137 Q179 121 178 94 Q163 111 143 102 Q152 98 152 88 Q129 111 101 106 Q116 96 114 85 Q91 113 69 109 Q66 127 51 137Z","9CF4D9~31B5AB",3.2);
        P(d,"M63 78 Q90 42 129 47 Q190 44 200 91 Q177 70 158 71 Q126 58 110 72 Q87 61 63 78Z","C1FDE7");
        P(d,"M104 68 Q99 85 82 97 M150 69 Q148 81 129 93 M166 73 Q178 76 180 89",null,2.5,"359E9E");
        P(d,"M75 78 l11 -5 7 2 7 -2 M158 66 l8 1 M176 72 l6 4",null,4.4,"E4FFF5");
        Turn(d,8*S(t*2.5-.6),126,46);
        P(d,"M123 45 Q99 12 126 19 Q136 20 132 34 Q142 17 160 24 Q157 41 123 45Z","ACFBC9~48CBA6",3.5);
        P(d,"M125 39 L119 27 M134 38 L148 29",null,2.2,"299889");
        d.Pop();
        for(int i=-1;i<=1;i+=2) {
            Reflect(d,i);
            Turn(d,3.5*S(t*2.5+i*.35),56,100);
            P(d,"M58 87 Q32 117 50 147 Q48 155 37 153 Q46 173 69 160 Q77 148 66 134 Q62 122 72 104Z","56D6B9~207A8D",3.2);
            P(d,"M54 110 Q48 127 56 137",null,3.5,"ABF9DB");
            d.Pop();d.Pop();
        }
        Turn(d,9*S(t*2.5),193,102);
        P(d,"M194 99 Q202 121 196 145",null,3,"B66D42");
        P(d,"M196 130 L202 142 196 151 190 142Z",Gold,2);
        d.Pop();
        E(d,192,96,14,14,Gold,3);
        E(d,192,96,9,9,"F97352",2);
        Star(d,192,96,8,"FFFFD2");
    }
    static void Mouth(DrawingContext d,Face f,double t){
        switch(f){
        case Face.Joy:case Face.Wink:
            P(d,"M116 145 Q128 150 140 145 Q139 163 128 162 Q118 161 116 145Z","8B3E55",2.8);
            P(d,"M121 155 Q128 150 135 155 Q129 165 121 155Z","FF9293");
            P(d,"M119 147 L124 148 121 152Z",White);break;
        case Face.Pout:
            P(d,"M123 145 l7 2 -5 3 5 2",null,3);
            E(d,82,150,11,8,"FFAC92");break;
        case Face.Think: E(d,128,150,4,3,Ink);break;
        case Face.Sleep: E(d,128,150,3,2+S(t*2),Ink);break;
        case Face.Wonder: E(d,128,150,6,7,"E97174",2.8);break;
        case Face.Worry: P(d,"M119 153 Q128 144 137 153",null,3);break;
        default:
            P(d,"M116 146 Q120 154 128 147 Q134 154 140 146",null,3);break;
        }
    }
    public static void Draw(DrawingContext d,double t,Face f){
        double breath=S(t*2.5);
        double tilt=2.6*S(t*1.45)+(f==Face.Think?7:f==Face.Sleep?-6:f==Face.Wink?-6:0);
        double hop=f==Face.Joy? -4*Math.Abs(S(t*5.1)):0;
        E(d,129,240,84,10,"3221384B");
        Move(d,0,hop);
        for(int i=-1;i<=1;i+=2){Reflect(d,i);Wing(d,t);d.Pop();}
        Tail(d,t);
        P(d,"M58 110 Q33 143 57 165 L50 175 Q84 199 128 182 Q176 199 206 176 L200 165 Q225 132 193 103Z",Dark,4);
        Body(d,t,f);
        Move(d,0,breath*2.5+(f==Face.Sleep?5:0));Turn(d,tilt,128,155);
        E(d,128,104,85,66,"6FEAC6~218092",4);
        for(int i=-1;i<=1;i+=2){
            Reflect(d,i);
            Horn(d);
            P(d,"M60 112 Q40 117 21 106 Q23 134 58 138Z","FFF6D3~FFC39A",3.5);
            P(d,"M51 122 L32 116 Q40 129 51 129Z","F59681");
            d.Pop();
        }
        P(d,"M56 109 Q62 64 128 65 Q194 64 200 110 C206 161 169 174 128 174 C83 174 50 157 56 109Z","FFDFBE~FFF4DB",4);
        P(d,"M62 97 Q98 115 118 97 L118 110 Q138 112 156 96 L174 104 L196 123 L189 82 L103 60Z","F0B299");
        for(int i=-1;i<=1;i+=2){
            Reflect(d,i);
            E(d,83,145,12.6,6.1,"FFFFB298");
            P(d,"M76 147 l2 -4 M82 147 l2 -4 M88 147 l2 -4",null,1.8,"EE826C");
            Eye(d,t,f,i);d.Pop();
        }
        Mouth(d,f,t);Hair(d,t);
        if(f==Face.Worry) {
            E(d,173,143,3,6,"82DFFF",1.4);
            E(d,174,141,1,2,White);
        }
        d.Pop();d.Pop();d.Pop();
        if(f==Face.Joy||f==Face.Wink){
            Star(d,24,72,11+2*S(7*t),"FFB643");Star(d,35,57,6,"FFF0A1");
            Star(d,231,90,9+2*S(7*t),"F9A552");
        } else if(f==Face.Think){
            for(int i=0;i<3;i++) E(d,206+14*i,51-6*S(t*5-i),5,5,"FFF7D7",2);
        } else if(f==Face.Sleep){
            Move(d,212,74+4*S(t*2));Turn(d,10,0,0);
            P(d,"M0 0 H12 L0 14 H13 M12 -22 H28 L12 -5 H29",null,4.4,"3A89A1");d.Pop();d.Pop();
        } else if(f==Face.Wonder) {
            P(d,"M222 65 L230 44 M227 72 L244 62",null,6,"FFA64C");
        } else if(f==Face.Pout){
            P(d,"M215 53 l-2 9 -9 2 M223 52 l1 10 9 2 M206 72 l9 -1 2 9 M232 71 l-8 1 -1 9",null,4.2,"F86B58");
        }
    }
}
}
