using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace QuotaDragon {
internal sealed class Bubble : FrameworkElement {
    const double BodyWidth = 252;
    const double Pad = 21;
    public Snapshot Data;
    public string Error;
    public bool PointsRight = true;
    public double Tip = 64;
    public double BodyHeight { get { return Data == null ? 84 : 51 + 55 * Data.Rows.Count; } }
    public Bubble() {
        Width = BodyWidth + Pad * 2;
        Height = BodyHeight + 24;
        SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
    }
    public void Update(Snapshot data, string error) {
        Data = data; Error = error; Height = BodyHeight + 24; InvalidateVisual();
    }
    static Color ColorOf(string hex) { return (Color)ColorConverter.ConvertFromString("#" + hex); }
    static Brush Solid(string hex) {
        var b = new SolidColorBrush(ColorOf(hex)); b.Freeze(); return b;
    }
    static Brush Blend(string a, string b, double angle) {
        var brush = new LinearGradientBrush(ColorOf(a),ColorOf(b), angle);
        brush.Freeze(); return brush;
    }
    void Text(DrawingContext dc, string s, double x, double mid, double size, string ink,
                     bool bold, bool right = false, bool number = false, double maxWidth = 260) {
        var font = new Typeface(new FontFamily(number ? "Segoe UI, Microsoft YaHei UI" : "Microsoft YaHei UI, Segoe UI"),
                                FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var t = new FormattedText(s, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, font, size, Solid(ink), dpi);
        if (t.Width > maxWidth) {
            t = new FormattedText(s, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, font, size * maxWidth / t.Width, Solid(ink), dpi);
        }
        dc.DrawText(t, new Point(right ? x-t.Width : x, mid-t.Height/2));
    }
    static void Star(DrawingContext d, double x, double y, double radius, string color) {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new ScaleTransform(radius,radius));
        d.DrawGeometry(Solid(color), null, Geometry.Parse("M0,-1 C0.16,-0.36 0.31,-0.16 1,0 C0.31,0.16 0.16,0.36 0,1 C-0.16,0.36 -0.31,0.16 -1,0 C-0.31,-0.16 -0.16,-0.36 0,-1 Z"));
        d.Pop(); d.Pop();
    }
    void DrawRow(DrawingContext d, Period p, double center, bool weekly) {
        bool low = p.Left.HasValue && p.Left <= 15 && !p.Expired;
        string accent = low ? "C45443" : weekly ? "137D78" : "7750B9";
        string track = low ? "FFE4D9" : weekly ? "DBF2EE" : "EEE7FA";
        string start = low ? "FFAA74" : weekly ? "6FDCCA" : "C09BF8";
        string end = low ? "F16454" : weekly ? "2EB8AB" : "9065DE";
        Text(d, p.Name, 18, center, 13.25, "453859", true, false, false, 49);
        const double width = 106;
        const double barX = 73;
        d.DrawRoundedRectangle(Solid(track),null,new Rect(barX,center-4.5,width,9),4.5,4.5);
        if (!p.Expired && p.Left.HasValue && p.Left > 0) {
            double fill = width*p.Left.Value/100;
            d.DrawRoundedRectangle(Blend(start,end,0),null,new Rect(barX,center-4.5,fill,9),4.5,4.5);
        }
        Text(d, p.Percent, BodyWidth-18, center-0.5, 17, accent, true, true, true, 49);
        Text(d, p.When, 18, center+21, 11.7, "746A85", false);
        Text(d, p.Countdown, BodyWidth-18, center+21, 12, "746A85", false, true, true, 90);
    }
    protected override void OnRender(DrawingContext d) {
        base.OnRender(d);
        d.PushTransform(new TranslateTransform(Pad,10));
        double h = BodyHeight, w = BodyWidth;
        double y = Math.Min(h-24,Math.Max(24,Tip));
        var rect = new RectangleGeometry(new Rect(0,0,w,h), 20,20);
        var tail = Geometry.Parse(String.Format(CultureInfo.InvariantCulture,
            "M {0},{1} Q {2},{3} {4},{3} Q {5},{3} {6},{7} Q {2},{7} {0},{8} Z",
            w-2,y-12,w+1,y-2,w+11,w+16,w+11,y+2,y+12));
        var shape = Geometry.Combine(rect, tail, GeometryCombineMode.Union, null);
        if (!PointsRight) {
            d.PushTransform(new ScaleTransform(-1,1,w/2,0));
        }
        d.DrawGeometry(Blend("FFFDFF","FBF9FF",90),new Pen(Solid("C8BAE1"),1.2),shape);
        if (!PointsRight) d.Pop();
        Star(d,25,24,9,"9064D6");
        Star(d,33.5,16.5,4,"F1AC4C");
        Star(d,35,29,2.5,"B699E4");
        if (Data == null) {
            Text(d, Error == null ? "让本龙看看…" : "暂时没查到", 44,25,15,"3D3154",true);
            Text(d, Error ?? "正在查询 Codex 剩余额度", 18,55,13,"706383",false,false,false,w-36);
        } else {
            Text(d,"剩余额度",44,24,15,"3D3154",true);
            string label = Data.Plan.Length > 0 ? "Codex · " + Data.Plan : "Codex";
            double badge = Data.Plan.Length == 0 ? 59 : Data.Plan.Length > 5 ? 115 : 92;
            d.DrawRoundedRectangle(Solid("F0EAFB"),null,new Rect(w-17-badge,13,badge,22),11,11);
            Text(d,label,w-17-badge+10,23.4,12,"705392",true,false,true,badge-17);
            d.DrawLine(new Pen(Solid("EBE5F3"),1),new Point(18,44),new Point(w-18,44));
            for (int i=0; i<Data.Rows.Count; ++i) {
                Period row = Data.Rows[i];
                DrawRow(d, row, 65+i*55, row.Minutes == 10080 || i>0);
            }
        }
        d.Pop();
    }
}
}
