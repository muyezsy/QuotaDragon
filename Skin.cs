using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace QuotaDragon {
// One horizontal strip of square frames per expression. No scripts or network resources.
internal sealed class Skin {
    static readonly string[] files={"idle","joy","wink","wonder","think","pout","sleep","worry"};
    readonly BitmapSource[][] tracks=new BitmapSource[8][];
    public Skin(string folder) {
        long pixels=0;
        for(int i=0;i<files.Length;i++) {
            string path=Path.Combine(folder,files[i]+".png");
            if(!File.Exists(path)){
                if(i==0)throw new InvalidDataException("缺少 idle.png");
                tracks[i]=tracks[0]; continue;
            }
            using(var source=File.OpenRead(path)) {
                if(source.Length>16777216)throw new InvalidDataException("图片过大");
                var decoder=new PngBitmapDecoder(source, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                var image=decoder.Frames[0];
                int n=image.PixelHeight,w=image.PixelWidth;
                pixels+=(long)n*w;
                if(n>1024||n<16||w%n!=0||w/n>64||pixels>20000000)
                    throw new InvalidDataException("需要横向排列的正方形帧");
                tracks[i]=new BitmapSource[w/n];
                for(int j=0;j<w/n;j++) {
                    var slice=new CroppedBitmap(image,new Int32Rect(j*n,0,n,n));
                    var copy=new WriteableBitmap(slice);
                    copy.Freeze();
                    tracks[i][j]=copy;
                }
            }
        }
    }
    public BitmapSource At(Face expression,double seconds) {
        var strip=tracks[(int)expression];
        return strip[(int)(seconds*12)%strip.Length];
    }
}
}
