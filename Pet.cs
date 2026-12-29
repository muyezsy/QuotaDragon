using System;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Reflection;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

[assembly: AssemblyTitle("QuotaDragon · 额度桌宠")]
[assembly: AssemblyDescription("点击查看当前 ChatGPT 账号在 Codex 中的剩余额度")]
[assembly: AssemblyProduct("龙娘查额度")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace QuotaDragon {
public class Prefs {
    public double X = -1, Y = -1;
    public int Size = 164;
    public bool Front = true;
    public bool Moved = false;
    public string Picture = null;
    public string SkinName = null;
    public int Expression = -1;
    public bool Paused = false;
    static string FileName {
        get {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                "QuotaDragon", "preferences.json");
        }
    }
    public static Prefs Load() {
#if !QA
        try {
            if (File.Exists(FileName)) return new JavaScriptSerializer().Deserialize<Prefs>(File.ReadAllText(FileName)) ?? new Prefs();
        } catch { }
#endif
        return new Prefs();
    }
    public void Save() {
#if !QA
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            File.WriteAllText(FileName, new JavaScriptSerializer().Serialize(this));
        } catch { }
#endif
    }
}

internal class FloatWindow : Window {
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    static extern int GetStyle(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    static extern int SetStyle(IntPtr hwnd, int index, int value);
    public FloatWindow() {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        ResizeMode = ResizeMode.NoResize;
        Cursor = Cursors.Hand;
        SourceInitialized += delegate {
            IntPtr h = new WindowInteropHelper(this).Handle;
            const int ex = -20, tool = 0x80, noActivate = 0x08000000;
            SetStyle(h,ex,GetStyle(h,ex) | tool | noActivate);
        };
    }
}

internal sealed partial class Pet : FloatWindow {
    readonly Prefs prefs = Prefs.Load();
    readonly Feed feed = new Feed();
    readonly Grid pet = new Grid();
    readonly Jade jade = new Jade();
    readonly Image still = new Image { Stretch = Stretch.Uniform };
    static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuotaDragon");
    static readonly string Skins=Path.Combine(Home,"Skins");
    static readonly string Classic=Path.Combine(Home,"Classic.png");
    readonly Bubble card = new Bubble();
    readonly FloatWindow popup = new FloatWindow();
    readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
    readonly Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
    readonly DispatcherTimer ticks = new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
    readonly DispatcherTimer dismiss = new DispatcherTimer();
    readonly RegisteredWaitHandle wake;
    Drawing.Icon icon;
    bool dragging, pressed, loading, closing;
    Drawing.Point start;
    double firstX, firstY;
    double dx = 1, dy = 1;
    const string Caption = "QuotaDragon · 戳一下查额度";
    readonly int[] sizes = { 108, 136, 164, 204, 260 };
    public Pet(EventWaitHandle signal) {
        Title = Caption;
        Topmost = prefs.Front;
        if (Array.IndexOf(sizes,prefs.Size) < 0) prefs.Size = 164;
        Width = Height = prefs.Size;
        var source = new WindowInteropHelper(this);
        var transform = HwndSource.FromHwnd(source.EnsureHandle()).CompositionTarget.TransformToDevice;
        dx = transform.M11; dy = transform.M22;
        RenderOptions.SetBitmapScalingMode(pet, BitmapScalingMode.HighQuality);
        pet.Children.Add(jade);
        pet.Children.Add(still);
        if(prefs.Expression < -1 || prefs.Expression >= Jade.Expressions.Length) prefs.Expression=-1;
        jade.Pinned=prefs.Expression; jade.Paused=prefs.Paused;
        if(prefs.SkinName!=null) UsePack(prefs.SkinName,false); else SetArt(prefs.Picture);
        still.Effect = new DropShadowEffect { BlurRadius=5, ShadowDepth=2, Direction=270,
            Color=Color.FromRgb(52,29,83), Opacity=0.28 };
        pet.Margin = new Thickness(4,3,4,6);
        Content = pet;
        AllowDrop = false;
        card.Effect = new DropShadowEffect { BlurRadius=11, ShadowDepth=2.5, Direction=270,
            Color=Color.FromRgb(53,29,89), Opacity=0.21 };
        popup.Content = card;
        popup.Owner = this;
        popup.Title = "Codex 剩余额度";
        popup.Topmost = Topmost;
        popup.MouseLeftButtonDown += delegate { Dismiss(); };
        popup.MouseRightButtonDown += delegate { Dismiss(); };
        MouseLeftButtonDown += Down;
        MouseMove += MovePet;
        MouseLeftButtonUp += Up;
        LostMouseCapture += delegate { pressed = false; jade.Held=false; Cursor = Cursors.Hand; };
        MouseRightButtonUp += delegate { Dismiss(); menu.Show(Forms.Cursor.Position); };
        dismiss.Tick += delegate { Dismiss(); };
        ticks.Tick += delegate { card.InvalidateVisual(); };
        Closed += delegate { Finish(); };
        BuildMenu();
        CreateTray();
        Place(prefs.Moved);
        wake = ThreadPool.RegisterWaitForSingleObject(signal,delegate {
            if (!closing) Dispatcher.BeginInvoke((Action)Reveal);
        }, null, Timeout.Infinite, false);
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += Changed;
    }
    void Changed(object sender, EventArgs e) {
        if (!closing) Dispatcher.BeginInvoke((Action)delegate { Dismiss(); Constrain(); });
    }
    void Finish() {
        closing = true;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= Changed;
        if (wake != null) wake.Unregister(null);
        ticks.Stop(); dismiss.Stop();
        tray.Visible = false; tray.Dispose(); menu.Dispose();
        if (icon != null) icon.Dispose();
        feed.Dispose();
    }
    void SetArt(string file) {
        jade.Pack=null; prefs.SkinName=null;
        if(file==null) {
            still.Visibility=Visibility.Collapsed; still.Source=null;
            prefs.Picture=null; jade.Visibility=Visibility.Visible;
            jade.ResetFace(); return;
        }
        try {
            using (Stream stream = File.OpenRead(file)) {
                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.DecodePixelWidth = 640;
                img.StreamSource = stream;
                img.EndInit(); img.Freeze();
                still.Source = img;
                jade.Visibility=Visibility.Collapsed;
                still.Visibility=Visibility.Visible;
                prefs.Picture = file;
            }
        } catch {
            SetArt(null);
        }
    }
    void UsePack(string name,bool interactive) {
        try {
            if(name!=Path.GetFileName(name)||name=="."||name=="..")throw new InvalidDataException();
            var art=new Skin(Path.Combine(Skins,name));
            SetArt(null); prefs.SkinName=name; jade.Pack=art; jade.ResetFace();
            if(interactive)prefs.Save();
        } catch {
            if(interactive) Forms.MessageBox.Show("角色包无法加载，请检查 PNG 帧的尺寸和数量。","QuotaDragon");
            else SetArt(null);
        }
    }
    void ListPacks(Forms.ToolStripMenuItem list) {
        while(list.DropDownItems.Count>0) {
            var first=list.DropDownItems[0];
            list.DropDownItems.RemoveAt(0);first.Dispose();
        }
        list.DropDownItems.Add("打开角色包目录",null,delegate {
            try { Directory.CreateDirectory(Skins); Process.Start(new ProcessStartInfo(Skins){UseShellExecute=true}); }
            catch { Forms.MessageBox.Show("未能打开角色包目录。","QuotaDragon"); }
        });
        try {
            if(!Directory.Exists(Skins))return;
            foreach(string dir in Directory.GetDirectories(Skins)){
                if(!File.Exists(Path.Combine(dir,"idle.png")))continue;
                string name=Path.GetFileName(dir);
                var pack=new Forms.ToolStripMenuItem(name.Replace("&","&&")) {Checked=name==prefs.SkinName};
                pack.Click+=delegate { UsePack(name,true); };list.DropDownItems.Add(pack);
            }
        } catch { }
    }
    void ChooseArt() {
        Dismiss();
        using (var pick = new Forms.OpenFileDialog {
            Title="选择桌宠图片，推荐透明底 PNG", Filter="静态图片 (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
            CheckFileExists=true, Multiselect=false, RestoreDirectory=true
        }) {
            if (pick.ShowDialog() != Forms.DialogResult.OK) return;
            SetArt(pick.FileName);
            prefs.Save();
            if (prefs.Picture == null)
                Forms.MessageBox.Show("图片未能打开，已恢复默认龙娘。","龙娘查额度");
        }
    }
    void CreateTray() {
        try { icon = Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch { }
        tray.Icon = icon ?? Drawing.SystemIcons.Information;
        tray.Text = Caption;
        tray.ContextMenuStrip = menu;
        tray.MouseClick += delegate(object sender,Forms.MouseEventArgs args) {
            if (args.Button == Forms.MouseButtons.Left) {
                if (IsVisible) HidePet(); else Reveal();
            }
        };
        tray.Visible = true;
    }
    Forms.ToolStripMenuItem Item(string title, Action act) {
        var m = new Forms.ToolStripMenuItem(title);
        m.Click += delegate { Dispatcher.BeginInvoke(act); };
        menu.Items.Add(m);
        return m;
    }
    void BuildMenu() {
        menu.Font = new Drawing.Font("Microsoft YaHei UI",9.3f);
        menu.ShowImageMargin = true;
        Item("查询剩余额度",delegate { Reveal(); Query(); });
        menu.Items.Add(new Forms.ToolStripSeparator());
        var pin = Item("始终置顶",delegate {
            prefs.Front = !prefs.Front;
            Topmost = popup.Topmost = prefs.Front;
            prefs.Save();
        });
        var scale = new Forms.ToolStripMenuItem("桌宠大小");
        menu.Items.Add(scale);
        string[] labels = { "迷你", "小", "标准", "大", "超大" };
        for (int i=0;i<sizes.Length;++i) {
            int size = sizes[i];
            var sub = new Forms.ToolStripMenuItem(labels[i] + "    " + size);
            sub.Tag = size;
            sub.Click += delegate { SetSize(size); };
            scale.DropDownItems.Add(sub);
        }
        var expressions = new Forms.ToolStripMenuItem("表情");
        menu.Items.Add(expressions);
        for(int j=-1;j<Jade.Expressions.Length;j++){
            int choice=j;
            var option=new Forms.ToolStripMenuItem(choice<0?"自动反应":Jade.Expressions[choice]) {Tag=choice};
            option.Click+=delegate {
                jade.Pinned=prefs.Expression=choice; jade.ResetFace();prefs.Save();
            };
            expressions.DropDownItems.Add(option);
        }
        var pause=Item("暂停动画",delegate {
            jade.Paused=prefs.Paused=!prefs.Paused; jade.ResetFace(); prefs.Save();
        });
        var pic = new Forms.ToolStripMenuItem("选择角色");
        var original=new Forms.ToolStripMenuItem("青芽 · 动态龙娘");
        original.Click+=delegate { SetArt(null); prefs.Save(); };
        pic.DropDownItems.Add(original);
        var classic=new Forms.ToolStripMenuItem("白发龙娘 · 静态");
        classic.Click+=delegate { SetArt(Classic);prefs.Save(); };
        if(File.Exists(Classic))pic.DropDownItems.Add(classic);
        var packs=new Forms.ToolStripMenuItem("本地角色包");
        pic.DropDownItems.Add(packs);
        pic.DropDownItems.Add("选择本地图片…",null,delegate { Dispatcher.BeginInvoke((Action)ChooseArt); });
        menu.Items.Add(pic);
        Item("移回右下角", delegate { Dismiss(); Place(false); SavePosition(); Reveal(); });
        menu.Items.Add(new Forms.ToolStripSeparator());
        var hide = Item("隐藏到托盘",delegate { if (IsVisible) HidePet(); else Reveal(); });
        Item("退出桌宠",Close);
        menu.Opening += delegate {
            pin.Checked = Topmost;
            foreach (Forms.ToolStripMenuItem s in scale.DropDownItems) s.Checked = (int)s.Tag == prefs.Size;
            hide.Text = IsVisible ? "隐藏到托盘" : "显示桌宠";
            pause.Checked=jade.Paused;
            pause.Enabled=expressions.Enabled=prefs.Picture==null;
            foreach(Forms.ToolStripMenuItem m in expressions.DropDownItems)m.Checked=(int)m.Tag==jade.Pinned;
            original.Checked=prefs.Picture==null&&prefs.SkinName==null;
            classic.Checked=prefs.Picture==Classic;
            ListPacks(packs);
        };
    }
    Rect WorkArea(Forms.Screen screen) {
        var b = screen.WorkingArea;
        return new Rect(b.X/dx, b.Y/dy, b.Width/dx, b.Height/dy);
    }
    Rect Area() {
        var p = new Drawing.Point((int)((Left+Width/2)*dx), (int)((Top+Height/2)*dy));
        return WorkArea(Forms.Screen.FromPoint(p));
    }
    static double Fit(double p, double a, double b) { return Math.Max(a,Math.Min(p,b)); }
    void Place(bool saved) {
        Rect work = WorkArea(Forms.Screen.PrimaryScreen);
        Left = saved ? prefs.X : work.Right-Width-26;
        Top = saved ? prefs.Y : work.Bottom-Height-16;
        Constrain();
    }
    void Constrain() {
        var a = Area();
        Left = Fit(Left, a.Left, a.Right-Width);
        Top = Fit(Top, a.Top, a.Bottom-Height);
    }
    void SavePosition() {
        prefs.X = Left; prefs.Y = Top;
        prefs.Moved = true; prefs.Save();
    }
    void SetSize(int size) {
        Dismiss();
        Left += (Width-size)/2; Top += Height-size;
        Width = Height = prefs.Size = size;
        Constrain(); SavePosition();
    }
    void HidePet() { Dismiss(); Hide(); }
    public void Reveal() {
        if (closing) return;
        Constrain();
        if (!IsVisible) Show();
        if (!prefs.Front) { Topmost = true; Topmost = false; }
    }
    void Down(object sender, MouseButtonEventArgs e) {
        start = Forms.Cursor.Position;
        dragging = false; firstX=Left; firstY=Top;
        pressed = CaptureMouse();
        jade.Held=pressed;
        e.Handled = true;
    }
    void MovePet(object sender, MouseEventArgs e) {
        if (!pressed || e.LeftButton != MouseButtonState.Pressed) return;
        DragTo(Forms.Cursor.Position);
    }
    void DragTo(Drawing.Point p) {
        double x = (p.X-start.X)/dx, y = (p.Y-start.Y)/dy;
        if (!dragging && Math.Abs(x)<4 && Math.Abs(y)<4) return;
        if (!dragging) { Dismiss(); Cursor = Cursors.SizeAll; }
        dragging = true; Left = firstX+x; Top = firstY+y;
    }
    void Up(object sender, MouseButtonEventArgs e) {
        if (!pressed) return;
        pressed = false; ReleaseMouseCapture(); Cursor = Cursors.Hand;
        if (dragging) { Constrain(); SavePosition(); jade.React(Face.Pout,1.35); }
        else Query();
        e.Handled = true;
    }
    void ShowBubble(Snapshot s, string error) {
        card.Update(s,error);
        popup.Width = card.Width; popup.Height = card.Height;
        Rect a = Area();
        double left = Left-popup.Width+10;
        double right = Left+Width-10;
        bool pointsRight = left >= a.Left || (right+popup.Width>a.Right && Left-a.Left>a.Right-Left-Width);
        popup.Left = Fit(pointsRight ? left : right, a.Left, a.Right-popup.Width);
        double cy = Top+Height*0.45;
        popup.Top = Fit(cy-popup.Height*0.46, a.Top, a.Bottom-popup.Height);
        card.PointsRight = pointsRight;
        card.Tip = cy-popup.Top-10;
        if (!popup.IsVisible) popup.Show();
        if (s != null) ticks.Start();
    }
    void Dismiss() {
        dismiss.Stop(); ticks.Stop();
        if(popup.IsVisible)jade.ResetFace();
        if (popup.IsVisible) popup.Hide();
    }
    async void Query() {
        if (closing) return;
        ticks.Stop(); dismiss.Stop();
        jade.React(Face.Think,21);
        ShowBubble(null,null);
        if (loading) return;
        loading = true;
        Snapshot result = null;
        string error = null;
        try { result = await Task.Run(() => feed.Read()); }
        catch (InvalidDataException e) { error = e.Message; }
        catch (TimeoutException) { error = "连接超时，请稍后再戳我一下"; }
        catch { error = "请检查网络和 Codex 登录状态"; }
        finally { loading=false; }
        if (closing || !IsVisible || !popup.IsVisible) return;
        jade.React(result==null || result.Low || result.Expired ? Face.Worry : Face.Joy,2.8);
        ShowBubble(result,error);
        dismiss.Interval = TimeSpan.FromSeconds(8);
        dismiss.Start();
    }
}

internal static class Program {
    [STAThread]
    public static void Main() {
#if QA
        string name = @"Local\QuotaDragon.UITest.4180";
#else
        string name = @"Local\QuotaDragon.Show.1.4F10AAA8C081";
#endif
        bool created;
        using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, name, out created)) {
            if (!created) { signal.Set(); return; }
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            var pet = new Pet(signal);
            app.MainWindow = pet;
#if QA
            pet.Loaded += delegate { pet.SmokeTest(); };
#endif
            app.Run(pet);
        }
    }
}
}
