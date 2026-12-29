using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows.Media;
namespace QuotaDragon {
class Demo {
    [STAThread]
    static void Main(string[] args){
        using(var output=new BinaryWriter(File.Create(args[0]))) {
            bool first=true;
            foreach(var path in Directory.GetFiles("frames","*.png").OrderBy(x=>x)) {
                var src=BitmapFrame.Create(new Uri(Path.GetFullPath(path)));
                var pal=new BitmapPalette(src,256);
                var rgb=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
                int w=src.PixelWidth,h=src.PixelHeight;
                byte[] pixels=new byte[w*h*4],indexed=new byte[w*h];
                rgb.CopyPixels(pixels,w*4,0);
                int[] cache=new int[65536];
                for(int i=0;i<indexed.Length;i++){
                    int r=pixels[i*4+2],green=pixels[i*4+1],blue=pixels[i*4];
                    int hash=(r/8)*2048+(green/4)*32+blue/8;
                    if(cache[hash]==0){
                        int min=999999;
                        for(int j=0;j<pal.Colors.Count;j++){
                            var c=pal.Colors[j];int dr=r-c.R,dg=green-c.G,db=blue-c.B;
                            int distance=dr*dr+dg*dg+db*db;
                            if(distance<min){ min=distance;cache[hash]=j+1; }
                        }
                    }
                    indexed[i]=(byte)(cache[hash]-1);
                }
                var frame=BitmapSource.Create(w,h,96,96,PixelFormats.Indexed8,pal,indexed,w);
                var g=new GifBitmapEncoder();g.Frames.Add(BitmapFrame.Create(frame));
                var ms=new MemoryStream();g.Save(ms);byte[] b=ms.ToArray();
                if(first) {
                    output.Write(Encoding.ASCII.GetBytes("GIF89a"));
                    output.Write(b,6,4);output.Write(new byte[]{112,0,0,33,255,11});
                    output.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));output.Write(new byte[]{3,1,0,0,0});
                    first=false;
                }
                int idx=13;
                int p=b[10], offset=13;
                if((p&128)!=0)idx+=3*(2<<(p&7));
                while(b[idx]==33){idx+=2;while(b[idx]!=0)idx+=1+b[idx];idx++;}
                if(b[idx]!=44)throw new Exception();
                output.Write(new byte[]{33,249,4,4,9,0,0,0});
                output.Write(b,idx,9);
                if((b[idx+9]&128)!=0) {p=b[idx+9]; offset=idx+10;}
                output.Write((byte)(128|(p&7)));
                output.Write(b,offset,3*(2<<(p&7)));
                idx+=10;
                if(offset==idx)idx+=3*(2<<(p&7));
                output.Write(b,idx,b.Length-idx-1);
            }
            output.Write((byte)59);
        }
        using(var f=File.OpenRead(args[0])){
            var gif=new GifBitmapDecoder(f,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
            Console.WriteLine("frame count: "+gif.Frames.Count);
            var png=new PngBitmapEncoder();png.Frames.Add(gif.Frames[29]);
            using(var stream=File.Create("checkgif.png"))png.Save(stream);
        }
    }
}
}
