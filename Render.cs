using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows;

namespace QuotaDragon {
internal static class Render {
    static void Save(string file,int width,int height,Action<DrawingContext> draw){
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) draw(dc);
        var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var fs=File.Create(file))encoder.Save(fs);
    }
    [STAThread]
    public static void Main(string[] args) {
        Save(args[0],512,512,delegate(DrawingContext dc) {
            dc.PushTransform(new ScaleTransform(2,2)); Jade.Draw(dc,.35,Face.Idle); dc.Pop();
        });
        if(args.Length<2)return;
        Save(args[1],4*264,2*268,delegate(DrawingContext dc){
            dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(234,246,243)),null,new Rect(0,0,1056,536),30,30);
            for(int i=0;i<8;i++){
                dc.PushTransform(new TranslateTransform(4+264*(i%4),4+268*(i/4)));
                Jade.Draw(dc,.3+i*.45,(Face)i);dc.Pop();
            }
        });
        if(args.Length<3)return;
        Directory.CreateDirectory(args[2]);
        for(int j=0;j<96;j++){
            int k=j;
            Save(Path.Combine(args[2],String.Format("{0:D3}.png",j)),312,312,delegate(DrawingContext d){
                d.DrawRectangle(new SolidColorBrush(Color.FromRgb(232,247,243)),null,new Rect(0,0,312,312));
                d.PushTransform(new TranslateTransform(2,2));d.PushTransform(new ScaleTransform(1.2,1.2));
                int[] stages={0,4,1,2,3,5,7,6};
                Jade.Draw(d,k/12.0,(Face)stages[k/12]);d.Pop();d.Pop();
            });
        }
    }
}
}
