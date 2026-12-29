#if QA
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace QuotaDragon {
internal sealed partial class Pet {
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr window);
    static string FilePath(string name) { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name); }
    void Log(string s) { File.AppendAllText(FilePath("smoke.log"), DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\r\n"); }
    void SaveFrame(string name) {
        popup.UpdateLayout(); UpdateLayout();
        var x = Math.Min(Left,popup.Left);
        var y = Math.Min(Top,popup.Top);
        int w = (int)Math.Ceiling(Math.Max(Left+Width,popup.Left+popup.Width)-x+36);
        int h = (int)Math.Ceiling(Math.Max(Top+Height,popup.Top+popup.Height)-y+36);
        var visual = new DrawingVisual();
        using (var d = visual.RenderOpen()) {
            d.DrawRectangle(new VisualBrush(pet),null,new Rect(Left-x+22,Top-y+21,Width-8,Height-9));
            d.DrawRectangle(new VisualBrush(card){ ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,popup.Width,popup.Height) },
                null,new Rect(popup.Left-x+18, popup.Top-y+18,popup.Width,popup.Height));
        }
        var bmp = new RenderTargetBitmap(w*2,h*2,192,192,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using (var stream=File.Create(FilePath(name+".png"))) png.Save(stream);
    }
    void Check(bool ok, string what) { Log((ok?"OK ":"FAIL ")+what); if (!ok) throw new Exception(what); }
    void Click() {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        Log("Window " + IsWindowVisible(handle) + " WPF " + IsVisible);
        pet.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left){ RoutedEvent=Mouse.MouseDownEvent });
        Log("pressed " + pressed);
        pet.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left){ RoutedEvent=Mouse.MouseUpEvent });
        Log("loading " + loading);
    }
    public async void SmokeTest() {
        try {
            Log("Loaded. Pet " + Left + "," + Top + " DPI " + dx + "x" + dy);
            await Task.Delay(450);
            Check(!popup.IsVisible && !loading && tray.Visible && tray.Icon!=null,"idle without query");
            Check(jade.IsVisible && jade.Pack==null, "default animated character");
            for(int f=0;f<Jade.Expressions.Length;f++){
                jade.Pinned=f; jade.ResetFace();
                if((int)jade.Current!=f) throw new Exception("expression " + f);
            }
            jade.Pinned=-1;
            Log("OK all expressions");
            jade.Paused=true;jade.Sync();
            Check(jade.Current==Face.Idle,"paused");
            jade.Paused=false;jade.ResetFace();
            if(File.Exists(Classic)) {
                SetArt(Classic);
                Check(still.IsVisible && !jade.IsVisible,"static art");
                SetArt(null);
            }
            var testFolder=FilePath("fixture");
            if(Directory.Exists(testFolder)) {
                var custom=new Skin(testFolder);
                Check(custom.At(Face.Idle,0)!=custom.At(Face.Idle,.09) && custom.At(Face.Wink,0)==custom.At(Face.Idle,0),"local frame strip and idle fallback");
                jade.Pack=custom; jade.Sync();await Task.Delay(200);SetArt(null);
            }
            Click();
            await Task.Delay(150);
            Check(popup.IsVisible,"click displayed bubble");
            SaveFrame("pending");
            for (int i=0;i<220 && loading;i++) await Task.Delay(100);
            await Task.Delay(200);
            Check(!loading && card.Data != null, "response " + (card.Error??""));
            Check(jade.Current==(card.Data.Low||card.Data.Expired ? Face.Worry:Face.Joy),"reaction to quota");
            Log(card.Data.Summary);
            Check(card.PointsRight && popup.Left >= Area().Left && popup.Top+popup.Height<=Area().Bottom+1,"left of pet and within screen");
            SaveFrame("preview");
            await Task.Delay(8200);
            Check(!popup.IsVisible,"auto-hide");
            var data=card.Data;
            double before = Left;
            pet.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left){ RoutedEvent=Mouse.MouseDownEvent });
            DragTo(new System.Drawing.Point(start.X-80, start.Y-68));
            pet.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left){ RoutedEvent=Mouse.MouseUpEvent });
            Check(!loading && !popup.IsVisible && prefs.Moved && Left < before - 10, "drag moved pet without querying");
            SetSize(108);
            Left=Area().Left; Top=Area().Top;
            ShowBubble(data,null);
            await Task.Delay(200);
            Check(!card.PointsRight && popup.Left+popup.Width<Area().Right+1,"flips at left edge");
            SaveFrame("flipped");
            card.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left){ RoutedEvent=Mouse.MouseDownEvent });
            Check(!popup.IsVisible, "clicking the bubble dismisses it");
            Dismiss(); HidePet();
            Check(!IsVisible && !popup.IsVisible,"tray hide");
            Reveal();
            Check(IsVisible && !popup.IsVisible, "restore without query");
            Dismiss();
            ShowBubble(null,"请检查网络和 Codex 登录状态");
            await Task.Delay(120);
            SaveFrame("error");
            Dismiss(); Log("PASS");
        } catch(Exception e) { Log("FAILED "+e); Environment.ExitCode=1; }
        Close();
    }
}
}
#endif
